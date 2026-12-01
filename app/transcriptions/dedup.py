from __future__ import annotations
import hashlib
from typing import Optional
import sqlite3
from .db import get_connection, ensure_schema
from ..logging_config import get_kb_logger

logger = get_kb_logger()

class DedupService:
    def __init__(self, db_path: Optional[str] = None):
        # DB path is resolved by db.py; ensure schema exists on init
        ensure_schema()
        logger.debug("DedupService inicializado")

    @staticmethod
    def compute_md5(content: str) -> str:
        return hashlib.md5(content.encode('utf-8')).hexdigest()

    def is_duplicate(self, content: str) -> bool:
        md5 = self.compute_md5(content)
        logger.debug(f"Verificando duplicado - MD5: {md5[:8]}...")
        
        try:
            with get_connection() as conn:
                cur = conn.cursor()
                cur.execute("SELECT COUNT(1) FROM knowledge_base WHERE checksum_md5 = ?", (md5,))
                row = cur.fetchone()
                is_dup = bool(row[0])
                
                if is_dup:
                    logger.info(f"Duplicado encontrado - MD5: {md5[:8]}...")
                else:
                    logger.debug(f"Contenido único - MD5: {md5[:8]}...")
                
                return is_dup
        except Exception as e:
            logger.error(f"Error verificando duplicado: {e}", exc_info=True)
            raise

    def get_duplicate_count(self, content: str) -> int:
        md5 = self.compute_md5(content)
        logger.debug(f"Contando duplicados - MD5: {md5[:8]}...")
        
        try:
            with get_connection() as conn:
                cur = conn.cursor()
                cur.execute("SELECT COUNT(1) FROM knowledge_base WHERE checksum_md5 = ?", (md5,))
                row = cur.fetchone()
                count = int(row[0])
                logger.debug(f"Duplicados encontrados: {count}")
                return count
        except Exception as e:
            logger.error(f"Error contando duplicados: {e}", exc_info=True)
            raise
