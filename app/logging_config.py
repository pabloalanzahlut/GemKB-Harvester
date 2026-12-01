"""
Sistema de Logging Estructurado para GemKB Harvester

Características:
- Logging con rotación de archivos
- Niveles: DEBUG, INFO, WARNING, ERROR, CRITICAL
- Formato JSON opcional para análisis
- Integración con transcripción pipeline
"""

import logging
import logging.handlers
import json
import os
import sys
from datetime import datetime
from pathlib import Path
from typing import Any, Dict, Optional
from enum import Enum


class LogLevel(Enum):
    DEBUG = logging.DEBUG
    INFO = logging.INFO
    WARNING = logging.WARNING
    ERROR = logging.ERROR
    CRITICAL = logging.CRITICAL


class StructuredFormatter(logging.Formatter):
    """Formatter que soporta tanto formato legible como JSON"""
    
    def __init__(self, use_json: bool = False):
        super().__init__()
        self.use_json = use_json
        
    def format(self, record: logging.LogRecord) -> str:
        if self.use_json:
            log_data = {
                'timestamp': datetime.fromtimestamp(record.created).isoformat(),
                'level': record.levelname,
                'logger': record.name,
                'message': record.getMessage(),
                'module': record.module,
                'function': record.funcName,
                'line': record.lineno,
            }
            
            # Añadir campos extras si existen
            extra_data = getattr(record, 'extra_data', None)
            if extra_data is not None:
                log_data['extra'] = extra_data
                
            if record.exc_info:
                log_data['exception'] = self.formatException(record.exc_info)
                
            return json.dumps(log_data, ensure_ascii=False)
        else:
            return super().format(record)


class LoggerManager:
    """Manager centralizado para configuración de loggers"""
    
    _instance: Optional['LoggerManager'] = None
    _loggers: Dict[str, logging.Logger] = {}
    _default_config: Dict[str, Any] = {
        'log_dir': None,
        'level': logging.INFO,
        'use_json': False,
        'max_bytes': 10 * 1024 * 1024,  # 10MB
        'backup_count': 5,
        'console_output': True,
    }
    
    def __new__(cls):
        if cls._instance is None:
            cls._instance = super().__new__(cls)
        return cls._instance
    
    def __init__(self):
        if not hasattr(self, '_initialized'):
            self._initialized = True
            self._setup_default_log_dir()
    
    def _setup_default_log_dir(self):
        """Configura directorio de logs por defecto"""
        base_dir = Path(__file__).parent.parent.parent
        log_dir = base_dir / 'logs'
        log_dir.mkdir(exist_ok=True)
        self._default_config['log_dir'] = str(log_dir)
    
    def configure(self, 
                  log_dir: Optional[str] = None,
                  level: int = logging.INFO,
                  use_json: bool = False,
                  max_bytes: int = 10 * 1024 * 1024,
                  backup_count: int = 5,
                  console_output: bool = True):
        """Configura el manager con parámetros personalizados"""
        if log_dir:
            Path(log_dir).mkdir(parents=True, exist_ok=True)
            self._default_config['log_dir'] = log_dir
        
        self._default_config.update({
            'level': level,
            'use_json': use_json,
            'max_bytes': max_bytes,
            'backup_count': backup_count,
            'console_output': console_output,
        })
    
    def get_logger(self, name: str) -> logging.Logger:
        """Obtiene o crea un logger configurado"""
        if name in self._loggers:
            return self._loggers[name]
        
        logger = logging.getLogger(f'gemkb.{name}')
        logger.setLevel(self._default_config['level'])
        
        # Evitar handlers duplicados
        if logger.handlers:
            return logger
        
        # Formato
        formatter = StructuredFormatter(use_json=self._default_config['use_json'])
        
        if not self._default_config['use_json']:
            formatter = logging.Formatter(
                '%(asctime)s | %(levelname)-8s | %(name)s | %(message)s',
                datefmt='%Y-%m-%d %H:%M:%S'
            )
        
        # Handler de archivo con rotación
        log_file = Path(self._default_config['log_dir']) / f'{name}.log'
        file_handler = logging.handlers.RotatingFileHandler(
            log_file,
            maxBytes=self._default_config['max_bytes'],
            backupCount=self._default_config['backup_count'],
            encoding='utf-8'
        )
        file_handler.setFormatter(formatter)
        logger.addHandler(file_handler)
        
        # Handler de consola (opcional)
        if self._default_config['console_output']:
            console_handler = logging.StreamHandler(sys.stdout)
            console_handler.setFormatter(formatter)
            logger.addHandler(console_handler)
        
        self._loggers[name] = logger
        return logger


# Instancia global del manager
_logger_manager = LoggerManager()


def get_logger(name: str) -> logging.Logger:
    """
    Obtiene un logger configurado
    
    Args:
        name: Nombre del logger (será prefijado con 'gemkb.')
    
    Returns:
        Logger configurado con rotación de archivos
        
    Example:
        >>> logger = get_logger('youtube')
        >>> logger.info("Iniciando descarga", extra={'extra_data': {'video_id': 'abc123'}})
    """
    return _logger_manager.get_logger(name)


def configure_logging(**kwargs):
    """
    Configura el sistema de logging global
    
    Args:
        log_dir: Directorio para archivos de log
        level: Nivel de logging (logging.DEBUG, logging.INFO, etc.)
        use_json: Si True, usa formato JSON para logs
        max_bytes: Tamaño máximo de archivo antes de rotar
        backup_count: Número de archivos de backup a mantener
        console_output: Si True, muestra logs en consola
    """
    _logger_manager.configure(**kwargs)


class ContextAdapter(logging.LoggerAdapter):
    """Adapter que añade contexto a todos los mensajes de log"""
    
    def __init__(self, logger: logging.Logger, context: Dict[str, Any]):
        super().__init__(logger, context)
    
    def process(self, msg: str, kwargs: Any) -> tuple:
        # Añadir contexto como extra_data
        extra = kwargs.get('extra', {})
        if 'extra_data' not in extra:
            extra['extra_data'] = {}
        extra['extra_data'].update(self.extra)
        kwargs['extra'] = extra
        return msg, kwargs


def get_logger_with_context(name: str, **context) -> ContextAdapter:
    """
    Obtiene un logger con contexto pre-configurado
    
    Args:
        name: Nombre del logger
        **context: Datos de contexto a incluir en cada log
        
    Example:
        >>> logger = get_logger_with_context('transcription', video_id='abc123', user='john')
        >>> logger.info("Procesando video")  # Incluirá video_id y user automáticamente
    """
    logger = get_logger(name)
    return ContextAdapter(logger, context)


# Logger específicos para módulos principales
def get_youtube_logger() -> logging.Logger:
    """Logger para operaciones de YouTube"""
    return get_logger('youtube')


def get_transcription_logger() -> logging.Logger:
    """Logger para procesamiento de transcripciones"""
    return get_logger('transcription')


def get_kb_logger() -> logging.Logger:
    """Logger para operaciones de Knowledge Base"""
    return get_logger('knowledge_base')


def get_security_logger() -> logging.Logger:
    """Logger para eventos de seguridad"""
    return get_logger('security')
