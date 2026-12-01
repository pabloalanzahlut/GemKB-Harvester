"""
Knowledge Base Repository Optimizado
Queries parametrizadas, índices optimizados, transacciones explícitas
"""

import os
import sqlite3
import json
import hashlib
from typing import List, Optional, Dict, Any, Tuple
from contextlib import contextmanager
from datetime import datetime
from ..db import get_connection, DB_PATH

class KnowledgeBaseRepository:
    """
    Repositorio optimizado para Knowledge Base
    - Queries parametrizadas (anti SQL injection)
    - Índices optimizados: content_type, checksum_md5, video_id
    - Transacciones explícitas para batch operations
    """
    
    def __init__(self, db_path: Optional[str] = None):
        self.db_path = db_path or DB_PATH
        self._ensure_connection_pool()
    
    def _ensure_connection_pool(self):
        """Asegura pool de conexiones"""
        os.makedirs(os.path.dirname(self.db_path), exist_ok=True)
    
    @contextmanager
    def _get_connection(self):
        """Context manager para conexiones con row_factory"""
        conn = sqlite3.connect(self.db_path)
        conn.row_factory = sqlite3.Row
        try:
            yield conn
        finally:
            conn.close()
    
    def _compute_checksum(self, content: str) -> str:
        """Calcula MD5 checksum de contenido"""
        return hashlib.md5(content.encode('utf-8')).hexdigest()
    
    # ============ CRUD BÁSICO ============
    
    def insert_entry(self, 
                     video_id: int,
                     project_id: Optional[int],
                     content_type: str,
                     content: str,
                     checksum_md5: Optional[str] = None,
                     module_metadata: Optional[Dict] = None) -> int:
        """
        Inserta entrada individual con transacción implícita
        
        Args:
            video_id: ID del video relacionado
            project_id: ID del proyecto (opcional)
            content_type: Tipo de contenido
            content: Contenido textual
            checksum_md5: Checksum MD5 (calculado si no proporcionado)
            module_metadata: Metadatos del módulo (dict o JSON string)
        
        Returns:
            ID de la entrada insertada
        """
        if checksum_md5 is None:
            checksum_md5 = self._compute_checksum(content)
        
        if isinstance(module_metadata, dict):
            module_metadata = json.dumps(module_metadata)
        
        with self._get_connection() as conn:
            cur = conn.cursor()
            cur.execute("""
                INSERT INTO knowledge_base 
                (project_id, video_id, content_type, content, checksum_md5, module_metadata, updated_at)
                VALUES (?, ?, ?, ?, ?, ?, CURRENT_TIMESTAMP)
            """, (project_id, video_id, content_type, content, checksum_md5, module_metadata))
            
            entry_id = cur.lastrowid
            conn.commit()
            return int(entry_id)
    
    def insert_batch(self, entries: List[Dict[str, Any]]) -> List[int]:
        """
        Inserción batch atómica - todo o nada
        
        Args:
            entries: Lista de diccionarios con keys:
                     video_id, project_id, content_type, content, checksum_md5, module_metadata
        
        Returns:
            Lista de IDs insertados
        """
        if not entries:
            return []
        
        ids = []
        
        with self._get_connection() as conn:
            try:
                cur = conn.cursor()
                
                for entry in entries:
                    video_id = entry['video_id']
                    project_id = entry.get('project_id')
                    content_type = entry['content_type']
                    content = entry['content']
                    checksum_md5 = entry.get('checksum_md5') or self._compute_checksum(content)
                    
                    module_metadata = entry.get('module_metadata')
                    if isinstance(module_metadata, dict):
                        module_metadata = json.dumps(module_metadata)
                    
                    cur.execute("""
                        INSERT INTO knowledge_base 
                        (project_id, video_id, content_type, content, checksum_md5, module_metadata, updated_at)
                        VALUES (?, ?, ?, ?, ?, ?, CURRENT_TIMESTAMP)
                    """, (project_id, video_id, content_type, content, checksum_md5, module_metadata))
                    
                    ids.append(int(cur.lastrowid))
                
                conn.commit()
                return ids
                
            except Exception as e:
                conn.rollback()
                raise e
    
    def update_entry(self, entry_id: int, **kwargs) -> bool:
        """
        Actualiza entrada existente
        
        Args:
            entry_id: ID de la entrada
            kwargs: Campos a actualizar (content, content_type, module_metadata, etc.)
        
        Returns:
            True si se actualizó, False si no existe
        """
        allowed_fields = {'content', 'content_type', 'module_metadata', 'project_id'}
        updates = {k: v for k, v in kwargs.items() if k in allowed_fields}
        
        if not updates:
            return False
        
        # Si actualiza content, recalcular checksum
        if 'content' in updates:
            updates['checksum_md5'] = self._compute_checksum(updates['content'])
        
        if 'module_metadata' in updates and isinstance(updates['module_metadata'], dict):
            updates['module_metadata'] = json.dumps(updates['module_metadata'])
        
        updates['updated_at'] = datetime.now().isoformat()
        
        fields = ', '.join([f"{k} = ?" for k in updates.keys()])
        values = list(updates.values()) + [entry_id]
        
        with self._get_connection() as conn:
            cur = conn.cursor()
            cur.execute(f"""
                UPDATE knowledge_base 
                SET {fields}
                WHERE id = ?
            """, values)
            
            conn.commit()
            return cur.rowcount > 0
    
    def delete_entry(self, entry_id: int) -> bool:
        """Elimina entrada por ID"""
        with self._get_connection() as conn:
            cur = conn.cursor()
            cur.execute("DELETE FROM knowledge_base WHERE id = ?", (entry_id,))
            conn.commit()
            return cur.rowcount > 0
    
    def get_by_id(self, entry_id: int) -> Optional[Dict[str, Any]]:
        """Obtiene entrada por ID"""
        with self._get_connection() as conn:
            cur = conn.cursor()
            cur.execute("""
                SELECT * FROM knowledge_base 
                WHERE id = ?
            """, (entry_id,))
            
            row = cur.fetchone()
            if row:
                return dict(row)
            return None
    
    # ============ BÚSQUEDAS OPTIMIZADAS ============
    
    def find_by_checksum(self, checksum_md5: str) -> List[Dict[str, Any]]:
        """
        Busca por checksum MD5 (usa índice idx_kb_checksum)
        """
        with self._get_connection() as conn:
            cur = conn.cursor()
            cur.execute("""
                SELECT * FROM knowledge_base 
                WHERE checksum_md5 = ?
            """, (checksum_md5,))
            
            return [dict(row) for row in cur.fetchall()]
    
    def find_by_video(self, video_id: int) -> List[Dict[str, Any]]:
        """
        Busca por video_id (usa índice idx_kb_video)
        """
        with self._get_connection() as conn:
            cur = conn.cursor()
            cur.execute("""
                SELECT * FROM knowledge_base 
                WHERE video_id = ?
                ORDER BY created_at DESC
            """, (video_id,))
            
            return [dict(row) for row in cur.fetchall()]
    
    def find_by_project(self, project_id: int) -> List[Dict[str, Any]]:
        """
        Busca por project_id (usa índice idx_kb_project)
        """
        with self._get_connection() as conn:
            cur = conn.cursor()
            cur.execute("""
                SELECT * FROM knowledge_base 
                WHERE project_id = ?
                ORDER BY created_at DESC
            """, (project_id,))
            
            return [dict(row) for row in cur.fetchall()]
    
    def find_by_content_type(self, content_type: str, limit: int = 100) -> List[Dict[str, Any]]:
        """
        Busca por tipo de contenido (usa índice idx_kb_content_type)
        """
        with self._get_connection() as conn:
            cur = conn.cursor()
            cur.execute("""
                SELECT * FROM knowledge_base 
                WHERE content_type = ?
                ORDER BY created_at DESC
                LIMIT ?
            """, (content_type, limit))
            
            return [dict(row) for row in cur.fetchall()]
    
    def find_duplicates_by_checksum(self, checksum_md5: str) -> int:
        """Cuenta duplicados por checksum"""
        with self._get_connection() as conn:
            cur = conn.cursor()
            cur.execute("""
                SELECT COUNT(*) FROM knowledge_base 
                WHERE checksum_md5 = ?
            """, (checksum_md5,))
            
            return int(cur.fetchone()[0])
    
    def get_linked_data(self, entry_id: int) -> Dict[str, Any]:
        """
        Obtiene datos enlazados: módulo ↔ video ↔ proyecto
        
        Returns:
            Dict con información de relaciones
        """
        with self._get_connection() as conn:
            cur = conn.cursor()
            cur.execute("""
                SELECT 
                    kb.*,
                    v.id as video_id,
                    v.title as video_title,
                    v.youtube_id,
                    p.id as project_id,
                    p.name as project_name
                FROM knowledge_base kb
                LEFT JOIN videos v ON kb.video_id = v.id
                LEFT JOIN projects p ON kb.project_id = p.id
                WHERE kb.id = ?
            """, (entry_id,))
            
            row = cur.fetchone()
            if row:
                return {
                    'entry': dict(row),
                    'video': {
                        'id': row['video_id'],
                        'title': row['video_title'],
                        'youtube_id': row['youtube_id']
                    } if row['video_id'] else None,
                    'project': {
                        'id': row['project_id'],
                        'name': row['project_name']
                    } if row['project_id'] else None
                }
            return {}
    
    # ============ OPERACIONES BATCH ============
    
    def delete_by_video(self, video_id: int) -> int:
        """Elimina todas las entradas de un video"""
        with self._get_connection() as conn:
            cur = conn.cursor()
            cur.execute("DELETE FROM knowledge_base WHERE video_id = ?", (video_id,))
            conn.commit()
            return cur.rowcount
    
    def delete_by_project(self, project_id: int) -> int:
        """Elimina todas las entradas de un proyecto"""
        with self._get_connection() as conn:
            cur = conn.cursor()
            cur.execute("DELETE FROM knowledge_base WHERE project_id = ?", (project_id,))
            conn.commit()
            return cur.rowcount
    
    def count_by_video(self, video_id: int) -> int:
        """Cuenta entradas por video"""
        with self._get_connection() as conn:
            cur = conn.cursor()
            cur.execute("SELECT COUNT(*) FROM knowledge_base WHERE video_id = ?", (video_id,))
            return int(cur.fetchone()[0])
    
    def count_by_project(self, project_id: int) -> int:
        """Cuenta entradas por proyecto"""
        with self._get_connection() as conn:
            cur = conn.cursor()
            cur.execute("SELECT COUNT(*) FROM knowledge_base WHERE project_id = ?", (project_id,))
            return int(cur.fetchone()[0])
    
    def get_stats(self) -> Dict[str, Any]:
        """Obtiene estadísticas de la KB"""
        with self._get_connection() as conn:
            cur = conn.cursor()
            
            # Total entradas
            cur.execute("SELECT COUNT(*) FROM knowledge_base")
            total = cur.fetchone()[0]
            
            # Por tipo de contenido
            cur.execute("""
                SELECT content_type, COUNT(*) as count 
                FROM knowledge_base 
                GROUP BY content_type
            """)
            by_type = {row[0]: row[1] for row in cur.fetchall()}
            
            # Videos únicos
            cur.execute("SELECT COUNT(DISTINCT video_id) FROM knowledge_base")
            unique_videos = cur.fetchone()[0]
            
            # Proyectos únicos
            cur.execute("SELECT COUNT(DISTINCT project_id) FROM knowledge_base")
            unique_projects = cur.fetchone()[0]
            
            # Última actualización
            cur.execute("""
                SELECT MAX(updated_at) FROM knowledge_base
            """)
            last_update = cur.fetchone()[0]
            
            return {
                'total_entries': total,
                'by_content_type': by_type,
                'unique_videos': unique_videos,
                'unique_projects': unique_projects,
                'last_update': last_update
            }

# Singleton para uso global
_repository_instance = None

def get_repository() -> KnowledgeBaseRepository:
    """Obtiene instancia singleton del repositorio"""
    global _repository_instance
    if _repository_instance is None:
        _repository_instance = KnowledgeBaseRepository()
    return _repository_instance
