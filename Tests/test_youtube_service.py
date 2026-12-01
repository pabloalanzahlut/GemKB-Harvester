"""
Tests para el servicio de descarga YouTube y sistema de logging

Ejecutar con: pytest tests/test_youtube_service.py -v
"""

import pytest
import json
import tempfile
from pathlib import Path
from unittest.mock import patch, MagicMock

# Importar módulos a testear
import sys
sys.path.insert(0, str(Path(__file__).parent.parent))

from app.logging_config import (
    get_logger, 
    configure_logging, 
    LoggerManager,
    LogLevel
)
from app.transcriptions.youtube_downloader import (
    YouTubeDownloadService,
    VideoMetadata,
    TranscriptSegment,
    DownloadStatus,
    YouTubeError,
    VideoNotFoundError
)


class TestLoggingSystem:
    """Tests para el sistema de logging"""
    
    def test_logger_manager_singleton(self):
        """Verifica que LoggerManager es singleton"""
        manager1 = LoggerManager()
        manager2 = LoggerManager()
        assert manager1 is manager2
    
    def test_get_logger_creates_logger(self):
        """Verifica que se puede crear un logger"""
        logger = get_logger('test')
        assert logger is not None
        assert logger.name == 'gemkb.test'
    
    def test_logger_has_handlers(self):
        """Verifica que el logger tiene handlers configurados"""
        logger = get_logger('test_handlers')
        assert len(logger.handlers) > 0
    
    def test_configure_logging_changes_settings(self):
        """Verifica que configure_logging actualiza la configuración"""
        configure_logging(level=10, use_json=False)  # DEBUG level
        logger = get_logger('test_config')
        assert logger.level == 10
    
    def test_logger_with_extra_data(self, tmp_path):
        """Verifica que se pueden agregar datos extra a los logs"""
        configure_logging(log_dir=str(tmp_path))
        logger = get_logger('test_extra')
        
        # Este log debería funcionar sin errores
        logger.info(
            "Test message",
            extra={'extra_data': {'key': 'value', 'number': 42}}
        )
        
        # Verificar que se escribió al archivo
        log_file = tmp_path / 'test_extra.log'
        assert log_file.exists()


class TestYouTubeUrlExtraction:
    """Tests para extracción de IDs de video"""
    
    def test_extract_from_standard_url(self):
        """Extrae ID de URL estándar"""
        url = "https://www.youtube.com/watch?v=dQw4w9WgXcQ"
        video_id = YouTubeDownloadService.extract_video_id(url)
        assert video_id == "dQw4w9WgXcQ"
    
    def test_extract_from_short_url(self):
        """Extrae ID de URL corta (youtu.be)"""
        url = "https://youtu.be/dQw4w9WgXcQ"
        video_id = YouTubeDownloadService.extract_video_id(url)
        assert video_id == "dQw4w9WgXcQ"
    
    def test_extract_from_embed_url(self):
        """Extrae ID de URL de embed"""
        url = "https://www.youtube.com/embed/dQw4w9WgXcQ"
        video_id = YouTubeDownloadService.extract_video_id(url)
        assert video_id == "dQw4w9WgXcQ"
    
    def test_extract_from_shorts_url(self):
        """Extrae ID de URL de shorts"""
        url = "https://www.youtube.com/shorts/dQw4w9WgXcQ"
        video_id = YouTubeDownloadService.extract_video_id(url)
        assert video_id == "dQw4w9WgXcQ"
    
    def test_invalid_url_raises_error(self):
        """URL inválida lanza ValueError"""
        with pytest.raises(ValueError):
            YouTubeDownloadService.extract_video_id("https://google.com")
    
    def test_invalid_url_raises_error_with_message(self):
        """URL inválida lanza error con mensaje apropiado"""
        with pytest.raises(ValueError) as exc_info:
            YouTubeDownloadService.extract_video_id("not-a-url")
        assert "URL de YouTube inválida" in str(exc_info.value)


class TestVideoMetadata:
    """Tests para metadatos de video"""
    
    def test_metadata_creation(self):
        """Crea objeto VideoMetadata correctamente"""
        metadata = VideoMetadata(
            video_id="abc123",
            title="Test Video",
            description="A test video",
            duration=3661,  # 1h 1m 1s
            uploader="TestChannel",
            upload_date="20240101",
            view_count=1000,
            like_count=100,
            thumbnail_url="https://example.com/thumb.jpg",
            tags=["test", "video"],
            categories=["Education"],
            webpage_url="https://youtube.com/watch?v=abc123"
        )
        
        assert metadata.video_id == "abc123"
        assert metadata.title == "Test Video"
        assert metadata.duration == 3661
    
    def test_duration_formatted_with_hours(self):
        """Formatea duración con horas correctamente"""
        metadata = VideoMetadata(
            video_id="test",
            title="Test",
            description="",
            duration=3661,  # 1h 1m 1s
            uploader="",
            upload_date="",
            view_count=0,
            like_count=None,
            thumbnail_url="",
            tags=[],
            categories=[],
            webpage_url=""
        )
        
        assert metadata.duration_formatted == "01:01:01"
    
    def test_duration_formatted_without_hours(self):
        """Formatea duración sin horas correctamente"""
        metadata = VideoMetadata(
            video_id="test",
            title="Test",
            description="",
            duration=185,  # 3m 5s
            uploader="",
            upload_date="",
            view_count=0,
            like_count=None,
            thumbnail_url="",
            tags=[],
            categories=[],
            webpage_url=""
        )
        
        assert metadata.duration_formatted == "03:05"


class TestTranscriptSegment:
    """Tests para segmentos de transcripción"""
    
    def test_segment_creation(self):
        """Crea segmento correctamente"""
        segment = TranscriptSegment(
            start=125.5,
            end=130.0,
            text="Hello world"
        )
        
        assert segment.start == 125.5
        assert segment.end == 130.0
        assert segment.text == "Hello world"
    
    def test_timestamp_formatting_with_hours(self):
        """Formatea timestamp con horas"""
        segment = TranscriptSegment(
            start=3661.0,  # 1h 1m 1s
            end=3665.0,
            text="Test"
        )
        
        assert segment.start_formatted == "[01:01:01]"
    
    def test_timestamp_formatting_without_hours(self):
        """Formatea timestamp sin horas"""
        segment = TranscriptSegment(
            start=185.0,  # 3m 5s
            end=190.0,
            text="Test"
        )
        
        assert segment.start_formatted == "[03:05]"


class TestYouTubeDownloadServiceInitialization:
    """Tests para inicialización del servicio"""
    
    def test_service_creation_with_defaults(self, tmp_path):
        """Crea servicio con valores por defecto"""
        with patch('subprocess.run') as mock_run:
            mock_run.return_value = MagicMock(stdout="2024.01.01\n", returncode=0)
            
            service = YouTubeDownloadService()
            
            assert service.download_dir.exists()
            assert service.cache_dir.exists()
            assert service.max_retries == 3
            assert service.timeout == 120
    
    def test_service_creation_with_custom_paths(self, tmp_path):
        """Crea servicio con paths personalizados"""
        with patch('subprocess.run') as mock_run:
            mock_run.return_value = MagicMock(stdout="2024.01.01\n", returncode=0)
            
            download_dir = tmp_path / "downloads"
            cache_dir = tmp_path / "cache"
            
            service = YouTubeDownloadService(
                download_dir=str(download_dir),
                cache_dir=str(cache_dir),
                max_retries=5,
                timeout=60
            )
            
            assert service.download_dir == download_dir
            assert service.cache_dir == cache_dir
            assert service.max_retries == 5
            assert service.timeout == 60
    
    def test_service_checks_yt_dlp(self):
        """Verifica que yt-dlp está instalado al crear servicio"""
        with patch('subprocess.run') as mock_run:
            mock_run.return_value = MagicMock(stdout="2024.01.01\n", returncode=0)
            
            service = YouTubeDownloadService()
            mock_run.assert_called_once_with(
                ['yt-dlp', '--version'],
                capture_output=True,
                text=True,
                check=True
            )
    
    def test_service_raises_if_yt_dlp_missing(self):
        """Lanza error si yt-dlp no está instalado"""
        with patch('subprocess.run') as mock_run:
            mock_run.side_effect = FileNotFoundError("yt-dlp not found")
            
            with pytest.raises(RuntimeError) as exc_info:
                YouTubeDownloadService()
            
            assert "yt-dlp es requerido" in str(exc_info.value)


class TestCacheSystem:
    """Tests para el sistema de cache"""
    
    def test_cache_path_generation(self, tmp_path):
        """Genera path de cache correctamente"""
        with patch('subprocess.run') as mock_run:
            mock_run.return_value = MagicMock(stdout="2024.01.01\n", returncode=0)
            
            service = YouTubeDownloadService(cache_dir=str(tmp_path))
            cache_path = service._get_cache_path("abc123")
            
            assert cache_path == tmp_path / "abc123.json"
    
    def test_is_cached_returns_true_if_exists(self, tmp_path):
        """Detecta si video está en cache"""
        with patch('subprocess.run') as mock_run:
            mock_run.return_value = MagicMock(stdout="2024.01.01\n", returncode=0)
            
            service = YouTubeDownloadService(cache_dir=str(tmp_path))
            cache_file = tmp_path / "abc123.json"
            cache_file.write_text('{}')
            
            assert service._is_cached("abc123") is True
    
    def test_is_cached_returns_false_if_not_exists(self, tmp_path):
        """Detecta si video no está en cache"""
        with patch('subprocess.run') as mock_run:
            mock_run.return_value = MagicMock(stdout="2024.01.01\n", returncode=0)
            
            service = YouTubeDownloadService(cache_dir=str(tmp_path))
            
            assert service._is_cached("xyz789") is False
    
    def test_save_and_load_cache(self, tmp_path):
        """Guarda y carga datos de cache"""
        with patch('subprocess.run') as mock_run:
            mock_run.return_value = MagicMock(stdout="2024.01.01\n", returncode=0)
            
            service = YouTubeDownloadService(cache_dir=str(tmp_path))
            test_data = {'metadata': {'title': 'Test Video'}}
            
            service._save_to_cache("test123", test_data)
            loaded = service._load_from_cache("test123")
            
            assert loaded == test_data
    
    def test_clear_cache_removes_files(self, tmp_path):
        """Limpia archivos de cache"""
        with patch('subprocess.run') as mock_run:
            mock_run.return_value = MagicMock(stdout="2024.01.01\n", returncode=0)
            
            service = YouTubeDownloadService(cache_dir=str(tmp_path))
            
            # Crear archivos de prueba
            (tmp_path / "video1.json").write_text('{}')
            (tmp_path / "video2.json").write_text('{}')
            (tmp_path / "other.txt").write_text('')  # No debería ser eliminado
            
            count = service.clear_cache()
            
            assert count == 2
            assert not (tmp_path / "video1.json").exists()
            assert not (tmp_path / "video2.json").exists()
            assert (tmp_path / "other.txt").exists()  # Archivo no-.json permanece


class TestExceptions:
    """Tests para excepciones personalizadas"""
    
    def test_youtube_error_is_exception(self):
        """YouTubeError es una Exception"""
        assert issubclass(YouTubeError, Exception)
    
    def test_video_not_found_error_is_youtube_error(self):
        """VideoNotFoundError es YouTubeError"""
        assert issubclass(VideoNotFoundError, YouTubeError)
    
    def test_can_raise_and_catch_custom_exceptions(self):
        """Se pueden lanzar y capturar excepciones personalizadas"""
        with pytest.raises(VideoNotFoundError):
            raise VideoNotFoundError("Video not found")


# Ejecutar tests si se corre directamente
if __name__ == "__main__":
    pytest.main([__file__, "-v"])
