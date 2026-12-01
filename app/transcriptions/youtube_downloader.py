"""
Servicio de Descarga de YouTube usando yt-dlp

Características:
- Descarga de videos de YouTube
- Extracción de metadatos
- Soporte para subtítulos/transcripciones
- Progreso en tiempo real
- Manejo de errores y reintentos
- Modo offline-first (cache local)
"""

import os
import re
import json
import hashlib
import subprocess
from pathlib import Path
from typing import Optional, Dict, Any, List, Callable
from dataclasses import dataclass
from enum import Enum
from datetime import datetime

from ..logging_config import get_youtube_logger

logger = get_youtube_logger()


class DownloadStatus(Enum):
    PENDING = "pending"
    DOWNLOADING = "downloading"
    COMPLETED = "completed"
    FAILED = "failed"
    CANCELLED = "cancelled"


class YouTubeError(Exception):
    """Excepción base para errores de YouTube"""
    pass


class VideoNotFoundError(YouTubeError):
    """Video no encontrado o no disponible"""
    pass


class DownloadError(YouTubeError):
    """Error durante la descarga"""
    pass


@dataclass
class VideoMetadata:
    """Metadatos de un video de YouTube"""
    video_id: str
    title: str
    description: str
    duration: int  # segundos
    uploader: str
    upload_date: str
    view_count: int
    like_count: Optional[int]
    thumbnail_url: str
    tags: List[str]
    categories: List[str]
    webpage_url: str
    
    @property
    def duration_formatted(self) -> str:
        """Retorna duración en formato HH:MM:SS"""
        hours = self.duration // 3600
        minutes = (self.duration % 3600) // 60
        seconds = self.duration % 60
        if hours > 0:
            return f"{hours:02d}:{minutes:02d}:{seconds:02d}"
        return f"{minutes:02d}:{seconds:02d}"


@dataclass
class TranscriptSegment:
    """Segmento de transcripción con timestamp"""
    start: float  # segundos
    end: float    # segundos
    text: str
    
    @property
    def start_formatted(self) -> str:
        """Timestamp formateado [HH:MM:SS]"""
        return self._format_timestamp(self.start)
    
    @property
    def end_formatted(self) -> str:
        """Timestamp formateado [HH:MM:SS]"""
        return self._format_timestamp(self.end)
    
    def _format_timestamp(self, seconds: float) -> str:
        hours = int(seconds // 3600)
        minutes = int((seconds % 3600) // 60)
        secs = int(seconds % 60)
        if hours > 0:
            return f"[{hours:02d}:{minutes:02d}:{secs:02d}]"
        return f"[{minutes:02d}:{secs:02d}]"


@dataclass
class DownloadResult:
    """Resultado de una descarga"""
    success: bool
    video_id: str
    status: DownloadStatus
    file_path: Optional[str] = None
    metadata: Optional[VideoMetadata] = None
    transcript: Optional[List[TranscriptSegment]] = None
    error_message: Optional[str] = None
    download_time: Optional[float] = None  # segundos


class YouTubeDownloadService:
    """
    Servicio de descarga de videos de YouTube usando yt-dlp
    
    Características:
    - Extracción de metadatos
    - Descarga de subtítulos/transcripciones
    - Progreso en tiempo real
    - Manejo de errores con reintentos
    - Cache local de transcripciones
    """
    
    def __init__(self, 
                 download_dir: Optional[str] = None,
                 cache_dir: Optional[str] = None,
                 max_retries: int = 3,
                 timeout: int = 120):
        """
        Inicializa el servicio de descarga
        
        Args:
            download_dir: Directorio para descargas (default: data/downloads)
            cache_dir: Directorio para cache de transcripciones (default: data/cache)
            max_retries: Número máximo de reintentos
            timeout: Timeout en segundos para operaciones
        """
        # Configurar directorios
        base_dir = Path(__file__).parent.parent.parent
        
        self.download_dir = Path(download_dir) if download_dir else base_dir / 'data' / 'downloads'
        self.cache_dir = Path(cache_dir) if cache_dir else base_dir / 'data' / 'cache'
        
        self.download_dir.mkdir(parents=True, exist_ok=True)
        self.cache_dir.mkdir(parents=True, exist_ok=True)
        
        self.max_retries = max_retries
        self.timeout = timeout
        
        # Verificar que yt-dlp está instalado
        self._check_yt_dlp()
        
        logger.info(
            "Servicio de descarga inicializado",
            extra={'extra_data': {
                'download_dir': str(self.download_dir),
                'cache_dir': str(self.cache_dir),
                'max_retries': max_retries
            }}
        )
    
    def _check_yt_dlp(self) -> None:
        """Verifica que yt-dlp esté instalado"""
        try:
            result = subprocess.run(
                ['yt-dlp', '--version'],
                capture_output=True,
                text=True,
                check=True
            )
            version = result.stdout.strip()
            logger.info(f"yt-dlp version: {version}")
        except (subprocess.CalledProcessError, FileNotFoundError):
            logger.error("yt-dlp no está instalado. Instálalo con: pip install yt-dlp")
            raise RuntimeError("yt-dlp es requerido pero no está instalado")
    
    @staticmethod
    def extract_video_id(url: str) -> str:
        """
        Extrae el ID del video de una URL de YouTube
        
        Args:
            url: URL de YouTube (youtube.com o youtu.be)
            
        Returns:
            ID del video
            
        Raises:
            ValueError: Si la URL no es válida
        """
        # Patrones de URL de YouTube
        patterns = [
            r'(?:youtube\.com\/watch\?v=|youtu\.be\/|youtube\.com\/embed\/|youtube\.com\/v\/|youtube\.com\/shorts\/)([a-zA-Z0-9_-]{11})',
            r'youtube\.com\/watch\?.*v=([a-zA-Z0-9_-]{11})',
        ]
        
        for pattern in patterns:
            match = re.search(pattern, url)
            if match:
                return match.group(1)
        
        raise ValueError(f"URL de YouTube inválida: {url}")
    
    def _get_cache_path(self, video_id: str) -> Path:
        """Obtiene la ruta del archivo de cache para un video"""
        return self.cache_dir / f"{video_id}.json"
    
    def _is_cached(self, video_id: str) -> bool:
        """Verifica si el video está en cache"""
        cache_path = self._get_cache_path(video_id)
        return cache_path.exists()
    
    def _load_from_cache(self, video_id: str) -> Optional[Dict]:
        """Carga metadatos desde cache"""
        cache_path = self._get_cache_path(video_id)
        if cache_path.exists():
            try:
                with open(cache_path, 'r', encoding='utf-8') as f:
                    return json.load(f)
            except Exception as e:
                logger.warning(f"Error cargando cache para {video_id}: {e}")
        return None
    
    def _save_to_cache(self, video_id: str, data: Dict) -> None:
        """Guarda metadatos en cache"""
        cache_path = self._get_cache_path(video_id)
        try:
            with open(cache_path, 'w', encoding='utf-8') as f:
                json.dump(data, f, ensure_ascii=False, indent=2)
        except Exception as e:
            logger.warning(f"Error guardando cache para {video_id}: {e}")
    
    def get_metadata(self, url: str, use_cache: bool = True) -> VideoMetadata:
        """
        Obtiene metadatos de un video
        
        Args:
            url: URL del video
            use_cache: Si True, usa cache si está disponible
            
        Returns:
            Metadatos del video
            
        Raises:
            VideoNotFoundError: Si el video no existe
            DownloadError: Si hay error al obtener metadatos
        """
        video_id = self.extract_video_id(url)
        
        # Verificar cache
        if use_cache:
            cached = self._load_from_cache(video_id)
            if cached and 'metadata' in cached:
                logger.debug(f"Metadatos cargados desde cache: {video_id}")
                return VideoMetadata(**cached['metadata'])
        
        # Ejecutar yt-dlp para obtener metadatos
        for attempt in range(self.max_retries):
            try:
                logger.info(f"Obteniendo metadatos: {video_id} (intento {attempt + 1})")
                
                cmd = [
                    'yt-dlp',
                    '--dump-json',
                    '--no-download',
                    '--no-warnings',
                    url
                ]
                
                result = subprocess.run(
                    cmd,
                    capture_output=True,
                    text=True,
                    timeout=self.timeout
                )
                
                if result.returncode != 0:
                    error_msg = result.stderr.strip()
                    if 'Video unavailable' in error_msg:
                        raise VideoNotFoundError(f"Video no disponible: {video_id}")
                    raise DownloadError(f"yt-dlp error: {error_msg}")
                
                # Parsear JSON
                info = json.loads(result.stdout.strip().split('\n')[0])
                
                metadata = VideoMetadata(
                    video_id=video_id,
                    title=info.get('title', 'Unknown'),
                    description=info.get('description', ''),
                    duration=info.get('duration', 0),
                    uploader=info.get('uploader', 'Unknown'),
                    upload_date=info.get('upload_date', ''),
                    view_count=info.get('view_count', 0),
                    like_count=info.get('like_count'),
                    thumbnail_url=info.get('thumbnail', ''),
                    tags=info.get('tags', []),
                    categories=info.get('categories', []),
                    webpage_url=info.get('webpage_url', url)
                )
                
                # Guardar en cache
                if use_cache:
                    self._save_to_cache(video_id, {'metadata': info})
                
                logger.info(
                    f"Metadatos obtenidos exitosamente: {metadata.title}",
                    extra={'extra_data': {
                        'video_id': video_id,
                        'duration': metadata.duration,
                        'uploader': metadata.uploader
                    }}
                )
                
                return metadata
                
            except (VideoNotFoundError, DownloadError):
                raise
            except Exception as e:
                logger.warning(f"Error en intento {attempt + 1}: {e}")
                if attempt == self.max_retries - 1:
                    raise DownloadError(f"Error después de {self.max_retries} intentos: {e}")
        
        raise DownloadError("No se pudieron obtener los metadatos")
    
    def get_transcript(self, url: str, languages: List[str] = None, use_cache: bool = True) -> List[TranscriptSegment]:
        """
        Obtiene la transcripción/subtítulos de un video
        
        Args:
            url: URL del video
            languages: Lista de códigos de idioma preferidos (default: ['es', 'en'])
            use_cache: Si True, usa cache si está disponible
            
        Returns:
            Lista de segmentos de transcripción
            
        Raises:
            VideoNotFoundError: Si el video no existe
            DownloadError: Si no hay subtítulos disponibles
        """
        video_id = self.extract_video_id(url)
        languages = languages or ['es', 'en']
        
        # Verificar cache
        if use_cache:
            cached = self._load_from_cache(video_id)
            if cached and 'transcript' in cached:
                logger.debug(f"Transcripción cargada desde cache: {video_id}")
                segments = cached['transcript']
                return [TranscriptSegment(**seg) for seg in segments]
        
        # Intentar obtener subtítulos automáticos
        for attempt in range(self.max_retries):
            try:
                logger.info(f"Obteniendo transcripción: {video_id} (intento {attempt + 1})")
                
                # Crear archivo temporal para subtítulos
                output_template = str(self.cache_dir / f"{video_id}_%(ext)s")
                
                cmd = [
                    'yt-dlp',
                    '--write-auto-subs',
                    '--write-subs',
                    '--sub-langs', ','.join(languages),
                    '--sub-format', 'json3',
                    '--skip-download',
                    '--output', output_template,
                    '--no-warnings',
                    url
                ]
                
                result = subprocess.run(
                    cmd,
                    capture_output=True,
                    text=True,
                    timeout=self.timeout
                )
                
                # Buscar archivo de subtítulos generado
                transcript_file = None
                for lang in languages:
                    possible_files = [
                        self.cache_dir / f"{video_id}.{lang}.json3",
                        self.cache_dir / f"{video_id}.{lang}.json",
                    ]
                    for pf in possible_files:
                        if pf.exists():
                            transcript_file = pf
                            break
                    if transcript_file:
                        break
                
                if not transcript_file:
                    # Intentar con --list-subs para ver disponibles
                    raise DownloadError(f"No se encontraron subtítulos para el video {video_id}")
                
                # Parsear subtítulos
                with open(transcript_file, 'r', encoding='utf-8') as f:
                    subs_data = json.load(f)
                
                segments = []
                if 'events' in subs_data:
                    for event in subs_data['events']:
                        if 'segs' in event:
                            start = event.get('tStartMs', 0) / 1000.0
                            duration = event.get('dDurationMs', 0) / 1000.0
                            end = start + duration
                            
                            text = ''.join(seg.get('utf8', '') for seg in event['segs'])
                            text = text.strip()
                            
                            if text:
                                segments.append(TranscriptSegment(
                                    start=start,
                                    end=end,
                                    text=text
                                ))
                
                # Limpiar archivo temporal
                transcript_file.unlink(missing_ok=True)
                
                if not segments:
                    raise DownloadError(f"No se pudieron extraer segmentos de transcripción")
                
                # Guardar en cache
                if use_cache:
                    cached_data = self._load_from_cache(video_id) or {}
                    cached_data['transcript'] = [
                        {'start': seg.start, 'end': seg.end, 'text': seg.text}
                        for seg in segments
                    ]
                    self._save_to_cache(video_id, cached_data)
                
                logger.info(
                    f"Transcripción obtenida exitosamente: {len(segments)} segmentos",
                    extra={'extra_data': {
                        'video_id': video_id,
                        'segments_count': len(segments),
                        'language': transcript_file.stem.split('.')[-1]
                    }}
                )
                
                return segments
                
            except (VideoNotFoundError, DownloadError):
                raise
            except Exception as e:
                logger.warning(f"Error en intento {attempt + 1}: {e}")
                if attempt == self.max_retries - 1:
                    raise DownloadError(f"Error después de {self.max_retries} intentos: {e}")
        
        raise DownloadError("No se pudo obtener la transcripción")
    
    def download_video(self, 
                      url: str, 
                      format_code: str = 'bestaudio/best',
                      progress_callback: Optional[Callable[[float], None]] = None) -> DownloadResult:
        """
        Descarga un video de YouTube
        
        Args:
            url: URL del video
            format_code: Calidad/formato a descargar
            progress_callback: Función callback para progreso (0.0 - 100.0)
            
        Returns:
            Resultado de la descarga
        """
        import time
        start_time = time.time()
        
        try:
            video_id = self.extract_video_id(url)
            
            # Obtener metadatos primero
            logger.info(f"Iniciando descarga: {video_id}")
            metadata = self.get_metadata(url)
            
            # Preparar nombre de archivo seguro
            safe_title = re.sub(r'[^\w\s-]', '', metadata.title).strip().replace(' ', '_')
            output_file = self.download_dir / f"{safe_title}_{video_id}.%(ext)s"
            
            cmd = [
                'yt-dlp',
                '-f', format_code,
                '-o', str(output_file),
                '--no-warnings',
                '--progress',
                '--newline',
                url
            ]
            
            # Ejecutar descarga con progreso
            process = subprocess.Popen(
                cmd,
                stdout=subprocess.PIPE,
                stderr=subprocess.PIPE,
                text=True,
                encoding='utf-8',
                errors='replace'
            )
            
            last_progress = 0.0
            while True:
                output = process.stdout.readline()
                if output == '' and process.poll() is not None:
                    break
                
                if output:
                    # Parsear progreso
                    progress_match = re.search(r'(\d+\.?\d*)%', output)
                    if progress_match:
                        progress = float(progress_match.group(1))
                        if progress_callback and progress > last_progress:
                            progress_callback(progress)
                            last_progress = progress
            
            return_code = process.poll()
            
            if return_code != 0:
                stderr = process.stderr.read() if process.stderr else ""
                raise DownloadError(f"Error en descarga: {stderr}")
            
            # Encontrar archivo descargado
            downloaded_files = list(self.download_dir.glob(f"{safe_title}_{video_id}.*"))
            if not downloaded_files:
                raise DownloadError("Archivo descargado no encontrado")
            
            download_time = time.time() - start_time
            
            logger.info(
                f"Descarga completada exitosamente",
                extra={'extra_data': {
                    'video_id': video_id,
                    'file_path': str(downloaded_files[0]),
                    'download_time': download_time
                }}
            )
            
            return DownloadResult(
                success=True,
                video_id=video_id,
                status=DownloadStatus.COMPLETED,
                file_path=str(downloaded_files[0]),
                metadata=metadata,
                download_time=download_time
            )
            
        except VideoNotFoundError as e:
            logger.error(f"Video no encontrado: {e}")
            return DownloadResult(
                success=False,
                video_id=video_id if 'video_id' in locals() else '',
                status=DownloadStatus.FAILED,
                error_message=str(e)
            )
        except Exception as e:
            logger.error(f"Error en descarga: {e}", exc_info=True)
            return DownloadResult(
                success=False,
                video_id=video_id if 'video_id' in locals() else '',
                status=DownloadStatus.FAILED,
                error_message=str(e)
            )
    
    def download_and_process(self, 
                           url: str,
                           project_id: Optional[int] = None,
                           mode: str = "LITE",
                           progress_callback: Optional[Callable[[float], None]] = None) -> Dict[str, Any]:
        """
        Pipeline completo: descargar → transcribir → procesar → almacenar
        
        Args:
            url: URL del video
            project_id: ID del proyecto (opcional)
            mode: Modo de generación (LITE o FULL)
            progress_callback: Callback de progreso
            
        Returns:
            Resultado del procesamiento completo
        """
        from .orchestrator import TranscriptOrchestrator
        from .knowledge import store_modules
        
        logger.info(f"Iniciando pipeline completo: {url}")
        
        try:
            # Paso 1: Obtener metadatos y transcripción
            video_id = self.extract_video_id(url)
            metadata = self.get_metadata(url)
            transcript_segments = self.get_transcript(url)
            
            if progress_callback:
                progress_callback(25.0)
            
            # Paso 2: Convertir transcripción a formato texto
            transcript_text = '\n'.join([
                f"{seg.start_formatted} {seg.text}"
                for seg in transcript_segments
            ])
            
            # Paso 3: Guardar temporalmente para procesamiento
            temp_file = self.cache_dir / f"{video_id}_transcript.txt"
            with open(temp_file, 'w', encoding='utf-8') as f:
                f.write(f"Título: {metadata.title}\n")
                f.write(f"Canal: {metadata.uploader}\n")
                f.write(f"Duración: {metadata.duration_formatted}\n")
                f.write(f"URL: {url}\n")
                f.write("=" * 50 + "\n\n")
                f.write(transcript_text)
            
            if progress_callback:
                progress_callback(50.0)
            
            # Paso 4: Procesar con orchestrator
            orchestrator = TranscriptOrchestrator(language="es")
            result = orchestrator.process_transcription_file(
                str(temp_file),
                video_id=hash(video_id) % (2**31),  # Convertir a int
                project_id=project_id,
                mode=mode
            )
            
            if progress_callback:
                progress_callback(100.0)
            
            # Limpiar archivo temporal
            temp_file.unlink(missing_ok=True)
            
            logger.info(
                "Pipeline completado exitosamente",
                extra={'extra_data': {
                    'video_id': video_id,
                    'status': result.get('status'),
                    'modules_count': len(result.get('modules_generated', []))
                }}
            )
            
            return {
                'success': True,
                'video_id': video_id,
                'metadata': metadata,
                'result': result
            }
            
        except Exception as e:
            logger.error(f"Error en pipeline: {e}", exc_info=True)
            return {
                'success': False,
                'error': str(e),
                'video_id': video_id if 'video_id' in locals() else None
            }
    
    def clear_cache(self) -> int:
        """Limpia todos los archivos de cache y retorna cantidad eliminada"""
        count = 0
        for cache_file in self.cache_dir.glob('*.json'):
            try:
                cache_file.unlink()
                count += 1
            except Exception as e:
                logger.warning(f"Error eliminando {cache_file}: {e}")
        
        logger.info(f"Cache limpiado: {count} archivos eliminados")
        return count


# Funciones de conveniencia
_service_instance: Optional[YouTubeDownloadService] = None


def get_service() -> YouTubeDownloadService:
    """Obtiene instancia singleton del servicio"""
    global _service_instance
    if _service_instance is None:
        _service_instance = YouTubeDownloadService()
    return _service_instance


def download_video(url: str, **kwargs) -> DownloadResult:
    """Función de conveniencia para descargar un video"""
    service = get_service()
    return service.download_video(url, **kwargs)


def get_transcript(url: str, **kwargs) -> List[TranscriptSegment]:
    """Función de conveniencia para obtener transcripción"""
    service = get_service()
    return service.get_transcript(url, **kwargs)


def process_youtube_url(url: str, **kwargs) -> Dict[str, Any]:
    """Función de conveniencia para pipeline completo"""
    service = get_service()
    return service.download_and_process(url, **kwargs)
