"""
Ejemplo de uso del servicio de descarga YouTube y sistema de logging

Este archivo demuestra cómo usar:
1. Servicio de descarga de YouTube
2. Sistema de logging estructurado
3. Pipeline completo de procesamiento
"""

import sys
from pathlib import Path

# Agregar el directorio raíz al path para importaciones
sys.path.insert(0, str(Path(__file__).parent.parent))

from app.logging_config import configure_logging, get_logger, get_youtube_logger
from app.transcriptions.youtube_downloader import (
    YouTubeDownloadService,
    download_video,
    get_transcript,
    process_youtube_url
)


def ejemplo_basico_logging():
    """Ejemplo básico de uso del sistema de logging"""
    print("=" * 60)
    print("EJEMPLO 1: Sistema de Logging Estructurado")
    print("=" * 60)
    
    # Configurar logging con formato legible
    configure_logging(
        level=20,  # INFO
        use_json=False,
        console_output=True
    )
    
    # Obtener logger
    logger = get_logger('ejemplo')
    
    # Diferentes niveles de log
    logger.debug("Este es un mensaje DEBUG (no se mostrará)")
    logger.info("✅ Iniciando procesamiento de video")
    logger.warning("⚠️  Este es un mensaje de advertencia")
    logger.error("❌ Este es un mensaje de error")
    
    # Logging con datos estructurados
    logger.info(
        "Procesamiento completado",
        extra={'extra_data': {
            'video_id': 'abc123',
            'duracion': 3600,
            'modulos_generados': 5
        }}
    )
    
    print("\nRevisa la carpeta 'logs/' para ver los archivos generados\n")


def ejemplo_descarga_metadatos():
    """Ejemplo de descarga de metadatos de un video"""
    print("=" * 60)
    print("EJEMPLO 2: Obtención de Metadatos de Video")
    print("=" * 60)
    
    # URL de ejemplo (video educativo de Python)
    url = "https://www.youtube.com/watch?v=rfscVS0vtbw"
    
    try:
        # Inicializar servicio
        service = YouTubeDownloadService()
        
        print(f"\nObteniendo metadatos de: {url}")
        metadata = service.get_metadata(url)
        
        print(f"\n📹 Información del Video:")
        print(f"  Título: {metadata.title}")
        print(f"  Canal: {metadata.uploader}")
        print(f"  Duración: {metadata.duration_formatted}")
        print(f"  Vistas: {metadata.view_count:,}")
        print(f"  ID: {metadata.video_id}")
        
    except Exception as e:
        print(f"❌ Error: {e}")
        print("\nNota: Este ejemplo requiere conexión a Internet y yt-dlp instalado")
        print("Instala yt-dlp con: pip install yt-dlp")


def ejemplo_extraccion_transcripcion():
    """Ejemplo de extracción de transcripción"""
    print("\n" + "=" * 60)
    print("EJEMPLO 3: Extracción de Transcripción")
    print("=" * 60)
    
    url = "https://www.youtube.com/watch?v=rfscVS0vtbw"
    
    try:
        service = YouTubeDownloadService()
        
        print(f"\nObteniendo transcripción de: {url}")
        print("Buscando subtítulos en español e inglés...\n")
        
        transcript = service.get_transcript(url, languages=['es', 'en'])
        
        print(f"✅ Transcripción obtenida: {len(transcript)} segmentos")
        print("\nPrimeros 3 segmentos:")
        
        for i, segment in enumerate(transcript[:3]):
            print(f"  {segment.start_formatted} {segment.text[:80]}...")
        
        if len(transcript) > 3:
            print(f"  ... y {len(transcript) - 3} segmentos más")
            
    except Exception as e:
        print(f"❌ Error: {e}")
        print("\nNota: No todos los videos tienen subtítulos disponibles")


def ejemplo_pipeline_completo():
    """Ejemplo de pipeline completo: descargar → procesar → almacenar"""
    print("\n" + "=" * 60)
    print("EJEMPLO 4: Pipeline Completo")
    print("=" * 60)
    
    url = "https://www.youtube.com/watch?v=rfscVS0vtbw"
    
    try:
        service = YouTubeDownloadService()
        
        print(f"\n🚀 Iniciando pipeline completo")
        print(f"URL: {url}")
        print("\nPasos:")
        print("  1. Descargar metadatos")
        print("  2. Extraer transcripción")
        print("  3. Limpiar y procesar")
        print("  4. Generar módulos")
        print("  5. Almacenar en Knowledge Base")
        
        # Callback de progreso
        def mostrar_progreso(porcentaje):
            print(f"  Progreso: {porcentaje:.1f}%")
        
        # Ejecutar pipeline
        resultado = service.download_and_process(
            url=url,
            project_id=1,
            mode="LITE",
            progress_callback=mostrar_progreso
        )
        
        if resultado['success']:
            print(f"\n✅ Pipeline completado exitosamente!")
            print(f"   Video ID: {resultado['video_id']}")
            print(f"   Título: {resultado['metadata'].title}")
            print(f"   Módulos generados: {len(resultado['result'].get('modules_generated', []))}")
        else:
            print(f"\n❌ Error: {resultado.get('error', 'Desconocido')}")
            
    except Exception as e:
        print(f"\n❌ Error: {e}")


def ejemplo_validacion_url():
    """Ejemplo de validación de URLs de YouTube"""
    print("\n" + "=" * 60)
    print("EJEMPLO 5: Validación de URLs")
    print("=" * 60)
    
    urls = [
        "https://www.youtube.com/watch?v=dQw4w9WgXcQ",
        "https://youtu.be/dQw4w9WgXcQ",
        "https://www.youtube.com/embed/dQw4w9WgXcQ",
        "https://www.youtube.com/shorts/dQw4w9WgXcQ",
        "https://www.google.com",  # URL inválida
    ]
    
    print("\nValidando URLs:")
    for url in urls:
        try:
            video_id = YouTubeDownloadService.extract_video_id(url)
            print(f"  ✅ {url}")
            print(f"     ID: {video_id}")
        except ValueError as e:
            print(f"  ❌ {url}")
            print(f"     Error: {e}")


def mostrar_ayuda():
    """Muestra información de ayuda"""
    print("""
====================================================================
                    GemKB Harvester - YouTube Service
====================================================================

Servicios implementados:

1. 📥 YouTubeDownloadService
   - Descarga de videos
   - Extracción de metadatos
   - Obtención de transcripciones/subtítulos
   - Cache local offline-first
   - Reintentos automáticos

2. 📝 Sistema de Logging Estructurado
   - Rotación de archivos automática
   - Formatos: texto legible o JSON
   - Múltiples niveles: DEBUG, INFO, WARNING, ERROR
   - Contexto enriquecido en cada log

3. 🔄 Pipeline Completo
   - download_and_process(): URL → KB en un solo paso
   - Integración con orchestrator existente
   - Progreso en tiempo real

Archivos creados:
  - app/logging_config.py         # Sistema de logging
  - app/transcriptions/youtube_downloader.py  # Servicio YouTube
  - logs/*.log                    # Archivos de log (generados)
  - data/cache/                   # Cache de transcripciones
  - data/downloads/               # Videos descargados

Requisitos:
  pip install yt-dlp

Uso:
  from app.transcriptions.youtube_downloader import YouTubeDownloadService
  
  service = YouTubeDownloadService()
  metadata = service.get_metadata("https://youtube.com/watch?v=...")
  transcript = service.get_transcript("https://youtube.com/watch?v=...")

====================================================================
""")


if __name__ == "__main__":
    # Mostrar ayuda primero
    mostrar_ayuda()
    
    # Ejecutar ejemplos
    print("\nPresiona ENTER para ejecutar los ejemplos (o Ctrl+C para salir)...")
    try:
        input()
        
        ejemplo_basico_logging()
        ejemplo_validacion_url()
        ejemplo_descarga_metadatos()
        ejemplo_extraccion_transcripcion()
        ejemplo_pipeline_completo()
        
        print("\n" + "=" * 60)
        print("✅ Todos los ejemplos completados!")
        print("=" * 60)
        print("\nRevisa los archivos en:")
        print("  - logs/           Archivos de log")
        print("  - data/cache/     Cache de transcripciones")
        
    except KeyboardInterrupt:
        print("\n\n👋 Ejemplos cancelados por el usuario")
    except Exception as e:
        print(f"\n\n❌ Error ejecutando ejemplos: {e}")
        import traceback
        traceback.print_exc()
