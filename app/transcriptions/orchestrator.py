import time
import logging
from typing import Optional
from .cleaner import TranscriptCleaner
from .dedup import DedupService
from .modulegen import ModuleGenerationService
from .knowledge import store_modules
from ..logging_config import get_transcription_logger
import os

logger = get_transcription_logger()

class TranscriptOrchestrator:
    def __init__(self, language: str = "es"):
        self.cleaner = TranscriptCleaner()
        self.dedup = DedupService()
        self.generator = ModuleGenerationService(mode="LITE", language=language)
        logger.info(f"TranscriptOrchestrator inicializado - idioma: {language}")

    def process_transcription_file(self, file_path: str, video_id: int, project_id: Optional[int] = None, mode: str = "LITE") -> dict:
        logger.info(
            f"Iniciando procesamiento de transcripción",
            extra={'extra_data': {
                'file_path': file_path,
                'video_id': video_id,
                'project_id': project_id,
                'mode': mode
            }}
        )
        
        start_time = time.time()
        
        try:
            # Step 1: cleanup
            logger.debug(f"Paso 1/4: Limpiando transcripción - {file_path}")
            cleaning = self.cleaner.clean_transcription_file(file_path)
            text_clean = cleaning.get("cleaned_text", "")
            md5 = cleaning.get("md5_checksum")
            
            logger.debug(
                f"Limpieza completada",
                extra={'extra_data': {
                    'original_length': cleaning.get('original_length'),
                    'cleaned_length': cleaning.get('cleaned_length'),
                    'quality_score': cleaning.get('quality_score'),
                    'md5': md5
                }}
            )

            # Step 2: dedup
            logger.debug(f"Paso 2/4: Verificando duplicados")
            if self.dedup.is_duplicate(text_clean):
                logger.warning(
                    f"Transcripción duplicada detectada - descartando",
                    extra={'extra_data': {
                        'video_id': video_id,
                        'md5': md5
                    }}
                )
                return {
                    "status": "duplicate",
                    "md5": md5,
                    "video_id": video_id
                }

            # Step 3: Module generation
            logger.debug(f"Paso 3/4: Generando módulos - modo {mode}")
            self.generator.mode = mode
            gen_result = self.generator.generate_modules(text_clean, config=None)
            modules = gen_result.get("modules", [])
            
            logger.debug(
                f"Módulos generados",
                extra={'extra_data': {
                    'modules_count': len(modules),
                    'used_ai': gen_result.get('used_ai', False)
                }}
            )

            # Step 4: Persist modules
            logger.debug(f"Paso 4/4: Almacenando módulos en Knowledge Base")
            module_ids = store_modules(int(video_id), modules, int(project_id) if project_id is not None else None)
            
            processing_time = time.time() - start_time
            
            logger.info(
                f"Procesamiento completado exitosamente",
                extra={'extra_data': {
                    'video_id': video_id,
                    'project_id': project_id,
                    'modules_count': len(modules),
                    'module_ids': module_ids,
                    'processing_time_seconds': round(processing_time, 2),
                    'status': 'success'
                }}
            )
            
            return {
                "status": "success",
                "video_id": video_id,
                "project_id": project_id,
                "module_ids": module_ids,
                "cleaning": cleaning,
                "modules_generated": modules
            }
            
        except Exception as e:
            processing_time = time.time() - start_time
            logger.error(
                f"Error en procesamiento de transcripción",
                extra={'extra_data': {
                    'video_id': video_id,
                    'file_path': file_path,
                    'error': str(e),
                    'processing_time_seconds': round(processing_time, 2)
                }},
                exc_info=True
            )
            raise
