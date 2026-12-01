"""
Sistema de migraciones para Knowledge Base
Gestiona versiones de schema con soporte para rollback
"""

import os
import sqlite3
import json
import hashlib
from typing import List, Dict, Any, Optional, Tuple
from datetime import datetime
from ..db import get_connection, DB_PATH

MIGRATIONS_DIR = os.path.join(os.path.dirname(__file__), "scripts")

class MigrationManager:
    """
    Gestor de migraciones con soporte para:
    - Versionado de schema
    - Rollback automático
    - Backward compatibility
    """
    
    CURRENT_VERSION = "3.0.0"
    SUPPORTED_VERSIONS = ["2.5.0", "3.0.0"]
    
    def __init__(self):
        self.conn = get_connection()
        self._ensure_migration_table()
    
    def _ensure_migration_table(self) -> None:
        """Crea tabla de control de migraciones si no existe"""
        cur = self.conn.cursor()
        cur.execute("""
            CREATE TABLE IF NOT EXISTS schema_migrations (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                version TEXT NOT NULL UNIQUE,
                applied_at TEXT DEFAULT CURRENT_TIMESTAMP,
                checksum TEXT,
                rollback_sql TEXT,
                status TEXT DEFAULT 'pending'
            )
        """)
        self.conn.commit()
    
    def get_current_version(self) -> Optional[str]:
        """Obtiene la versión actual del schema"""
        cur = self.conn.cursor()
        cur.execute("""
            SELECT version FROM schema_migrations 
            WHERE status = 'completed' 
            ORDER BY applied_at DESC 
            LIMIT 1
        """)
        row = cur.fetchone()
        return row[0] if row else None
    
    def _compute_checksum(self, sql_content: str) -> str:
        """Calcula checksum MD5 del SQL para detectar modificaciones"""
        return hashlib.md5(sql_content.encode('utf-8')).hexdigest()
    
    def _backup_before_migration(self, version: str) -> str:
        """Crea backup atómico antes de migrar"""
        timestamp = datetime.now().strftime("%Y%m%d_%H%M%S")
        backup_path = f"{DB_PATH}.backup_{version}_{timestamp}.db"
        
        # Backup atómico usando SQLite
        with sqlite3.connect(backup_path) as backup_conn:
            self.conn.backup(backup_conn)
        
        return backup_path
    
    def migrate_v2_5_to_v3_0(self) -> Tuple[bool, str]:
        """
        Migración v2.5 → v3.0
        - Agrega columna module_metadata
        - Backward compatible (registros antiguos = NULL)
        - Rollback automático si falla
        """
        migration_version = "3.0.0"
        
        # SQL de migración
        migration_sql = """
            -- Paso 1: Verificar si la columna existe
            SELECT COUNT(*) FROM pragma_table_info('knowledge_base') 
            WHERE name = 'module_metadata';
        """
        
        # SQL de rollback
        rollback_sql = """
            ALTER TABLE knowledge_base DROP COLUMN module_metadata;
        """
        
        try:
            # Verificar si ya está migrado
            current = self.get_current_version()
            if current == migration_version:
                return True, "Ya está en v3.0.0"
            
            # Backup antes de migrar
            backup_path = self._backup_before_migration(migration_version)
            
            cur = self.conn.cursor()
            
            # Verificar si columna ya existe
            cur.execute("""
                SELECT COUNT(*) FROM pragma_table_info('knowledge_base') 
                WHERE name = 'module_metadata'
            """)
            column_exists = cur.fetchone()[0] > 0
            
            if not column_exists:
                # Ejecutar migración
                cur.execute("""
                    ALTER TABLE knowledge_base 
                    ADD COLUMN module_metadata TEXT NULL
                """)
                
                # Actualizar registros existentes con valor por defecto
                cur.execute("""
                    UPDATE knowledge_base 
                    SET module_metadata = '{}' 
                    WHERE module_metadata IS NULL
                """)
            
            # Actualizar índices optimizados
            cur.execute("""
                CREATE INDEX IF NOT EXISTS idx_kb_content_type 
                ON knowledge_base(content_type)
            """)
            cur.execute("""
                CREATE INDEX IF NOT EXISTS idx_kb_checksum 
                ON knowledge_base(checksum_md5)
            """)
            cur.execute("""
                CREATE INDEX IF NOT EXISTS idx_kb_video 
                ON knowledge_base(video_id)
            """)
            cur.execute("""
                CREATE INDEX IF NOT EXISTS idx_kb_project 
                ON knowledge_base(project_id)
            """)
            cur.execute("""
                CREATE INDEX IF NOT EXISTS idx_kb_created 
                ON knowledge_base(created_at)
            """)
            
            # Registrar migración exitosa
            checksum = self._compute_checksum(migration_sql)
            cur.execute("""
                INSERT OR REPLACE INTO schema_migrations 
                (version, checksum, rollback_sql, status) 
                VALUES (?, ?, ?, 'completed')
            """, (migration_version, checksum, rollback_sql))
            
            self.conn.commit()
            
            return True, f"Migración exitosa v2.5→v3.0. Backup: {backup_path}"
            
        except Exception as e:
            self.conn.rollback()
            
            # Registrar fallo
            try:
                cur = self.conn.cursor()
                cur.execute("""
                    INSERT INTO schema_migrations 
                    (version, checksum, rollback_sql, status) 
                    VALUES (?, ?, ?, 'failed')
                """, (migration_version, "", rollback_sql))
                self.conn.commit()
            except:
                pass
            
            return False, f"Error en migración: {str(e)}"
    
    def rollback_last_migration(self) -> Tuple[bool, str]:
        """Rollback automático de la última migración"""
        cur = self.conn.cursor()
        cur.execute("""
            SELECT version, rollback_sql FROM schema_migrations 
            WHERE status = 'completed' 
            ORDER BY applied_at DESC 
            LIMIT 1
        """)
        row = cur.fetchone()
        
        if not row:
            return False, "No hay migraciones para hacer rollback"
        
        version, rollback_sql = row
        
        try:
            if rollback_sql:
                cur.executescript(rollback_sql)
            
            # Marcar como rollback
            cur.execute("""
                UPDATE schema_migrations 
                SET status = 'rolled_back' 
                WHERE version = ?
            """, (version,))
            
            self.conn.commit()
            return True, f"Rollback exitoso de v{version}"
            
        except Exception as e:
            self.conn.rollback()
            return False, f"Error en rollback: {str(e)}"
    
    def ensure_latest(self) -> Tuple[bool, str]:
        """Asegura que el schema esté en la última versión"""
        current = self.get_current_version()
        
        if current == self.CURRENT_VERSION:
            return True, f"Schema actualizado (v{current})"
        
        if current is None or current == "2.5.0":
            return self.migrate_v2_5_to_v3_0()
        
        return False, f"Versión no soportada: {current}"
    
    def get_migration_history(self) -> List[Dict[str, Any]]:
        """Obtiene historial de migraciones"""
        cur = self.conn.cursor()
        cur.execute("""
            SELECT version, applied_at, status, checksum 
            FROM schema_migrations 
            ORDER BY applied_at DESC
        """)
        
        columns = [desc[0] for desc in cur.description]
        rows = cur.fetchall()
        
        return [dict(zip(columns, row)) for row in rows]

# Función de conveniencia
def run_migrations() -> Tuple[bool, str]:
    """Ejecuta migraciones pendientes"""
    manager = MigrationManager()
    return manager.ensure_latest()
