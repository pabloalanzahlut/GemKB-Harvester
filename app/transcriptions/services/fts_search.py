"""
FTS5 Search Service - Búsqueda semántica full-text
Tabla virtual kb_fts con triggers para sincronización automática
"""

import os
import sqlite3
import json
from typing import List, Dict, Any, Optional, Tuple
from contextlib import contextmanager
from ..db import get_connection, DB_PATH

class FTSSearchService:
    """
    Servicio de búsqueda semántica usando FTS5
    - Tabla virtual kb_fts con contenido indexado
    - Triggers automáticos para sincronización
    - Búsqueda por keywords + contenido
    - Ranking por relevancia (BM25)
    """
    
    def __init__(self, db_path: Optional[str] = None):
        self.db_path = db_path or DB_PATH
        self._ensure_fts_schema()
    
    @contextmanager
    def _get_connection(self):
        """Context manager para conexiones"""
        conn = sqlite3.connect(self.db_path)
        conn.row_factory = sqlite3.Row
        try:
            yield conn
        finally:
            conn.close()
    
    def _ensure_fts_schema(self) -> None:
        """Crea tabla FTS5 y triggers de sincronización"""
        with self._get_connection() as conn:
            cur = conn.cursor()
            
            # Verificar si FTS5 está disponible
            try:
                cur.execute("SELECT fts5(?)", ("test",))
            except sqlite3.OperationalError:
                raise RuntimeError("FTS5 no está disponible en esta compilación de SQLite")
            
            # Crear tabla virtual FTS5
            cur.execute("""
                CREATE VIRTUAL TABLE IF NOT EXISTS kb_fts USING fts5(
                    content,
                    content_type,
                    entry_id UNINDEXED,
                    video_id UNINDEXED,
                    project_id UNINDEXED,
                    tokenize='porter unicode61'
                )
            """)
            
            # Tabla de contenido para mantener sincronización
            cur.execute("""
                CREATE TABLE IF NOT EXISTS kb_fts_docsize(
                    docid INTEGER PRIMARY KEY,
                    size INTEGER
                )
            """)
            
            # Trigger: INSERT en knowledge_base → INSERT en kb_fts
            cur.execute("""
                CREATE TRIGGER IF NOT EXISTS kb_fts_insert_trigger
                AFTER INSERT ON knowledge_base
                BEGIN
                    INSERT INTO kb_fts(content, content_type, entry_id, video_id, project_id)
                    VALUES (NEW.content, NEW.content_type, NEW.id, NEW.video_id, NEW.project_id);
                END
            """)
            
            # Trigger: DELETE en knowledge_base → DELETE en kb_fts
            cur.execute("""
                CREATE TRIGGER IF NOT EXISTS kb_fts_delete_trigger
                AFTER DELETE ON knowledge_base
                BEGIN
                    DELETE FROM kb_fts WHERE entry_id = OLD.id;
                END
            """)
            
            # Trigger: UPDATE en knowledge_base → UPDATE en kb_fts
            cur.execute("""
                CREATE TRIGGER IF NOT EXISTS kb_fts_update_trigger
                AFTER UPDATE ON knowledge_base
                BEGIN
                    UPDATE kb_fts 
                    SET content = NEW.content,
                        content_type = NEW.content_type,
                        video_id = NEW.video_id,
                        project_id = NEW.project_id
                    WHERE entry_id = OLD.id;
                END
            """)
            
            conn.commit()
    
    def rebuild_index(self) -> int:
        """
        Reconstruye índice FTS5 desde cero
        Útil para reindexar datos existentes
        
        Returns:
            Número de registros indexados
        """
        with self._get_connection() as conn:
            cur = conn.cursor()
            
            # Limpiar índice existente
            cur.execute("DELETE FROM kb_fts")
            
            # Reindexar desde knowledge_base
            cur.execute("""
                INSERT INTO kb_fts(content, content_type, entry_id, video_id, project_id)
                SELECT content, content_type, id, video_id, project_id
                FROM knowledge_base
            """)
            
            conn.commit()
            
            # Optimizar índice
            cur.execute("INSERT INTO kb_fts(kb_fts) VALUES('optimize')")
            
            # Contar registros indexados
            cur.execute("SELECT COUNT(*) FROM kb_fts")
            count = cur.fetchone()[0]
            
            return count
    
    def search(self, 
               query: str, 
               content_type: Optional[str] = None,
               video_id: Optional[int] = None,
               project_id: Optional[int] = None,
               limit: int = 20,
               offset: int = 0) -> List[Dict[str, Any]]:
        """
        Búsqueda semántica con ranking por relevancia
        
        Args:
            query: Términos de búsqueda
            content_type: Filtrar por tipo de contenido (opcional)
            video_id: Filtrar por video (opcional)
            project_id: Filtrar por proyecto (opcional)
            limit: Máximo resultados
            offset: Offset para paginación
        
        Returns:
            Lista de resultados con ranking de relevancia
        """
        if not query or not query.strip():
            return []
        
        with self._get_connection() as conn:
            cur = conn.cursor()
            
            # Construir query base con ranking BM25
            base_query = """
                SELECT 
                    kb.*,
                    kb_fts.rank as relevance_score,
                    snippet(kb_fts, 0, '<mark>', '</mark>', '...', 32) as snippet
                FROM kb_fts
                JOIN knowledge_base kb ON kb_fts.entry_id = kb.id
                WHERE kb_fts MATCH ?
            """
            
            params = [query]
            
            # Aplicar filtros
            if content_type:
                base_query += " AND kb_fts.content_type = ?"
                params.append(content_type)
            
            if video_id is not None:
                base_query += " AND kb_fts.video_id = ?"
                params.append(video_id)
            
            if project_id is not None:
                base_query += " AND kb_fts.project_id = ?"
                params.append(project_id)
            
            # Ordenar por relevancia y agregar paginación
            base_query += " ORDER BY kb_fts.rank LIMIT ? OFFSET ?"
            params.extend([limit, offset])
            
            cur.execute(base_query, params)
            
            results = []
            for row in cur.fetchall():
                result = dict(row)
                # Parsear metadata JSON si existe
                if result.get('module_metadata'):
                    try:
                        result['module_metadata'] = json.loads(result['module_metadata'])
                    except:
                        pass
                results.append(result)
            
            return results
    
    def search_with_highlight(self, 
                             query: str,
                             highlight_start: str = "**",
                             highlight_end: str = "**",
                             limit: int = 10) -> List[Dict[str, Any]]:
        """
        Búsqueda con highlight personalizado
        
        Args:
            query: Términos de búsqueda
            highlight_start: Marcador de inicio de match
            highlight_end: Marcador de fin de match
            limit: Máximo resultados
        
        Returns:
            Resultados con highlights personalizados
        """
        if not query or not query.strip():
            return []
        
        with self._get_connection() as conn:
            cur = conn.cursor()
            
            cur.execute("""
                SELECT 
                    kb.id,
                    kb.content_type,
                    kb.video_id,
                    kb.project_id,
                    kb.checksum_md5,
                    kb.created_at,
                    kb_fts.rank as relevance_score,
                    highlight(kb_fts, 0, ?, ?) as highlighted_content
                FROM kb_fts
                JOIN knowledge_base kb ON kb_fts.entry_id = kb.id
                WHERE kb_fts MATCH ?
                ORDER BY kb_fts.rank
                LIMIT ?
            """, (highlight_start, highlight_end, query, limit))
            
            return [dict(row) for row in cur.fetchall()]
    
    def get_search_suggestions(self, prefix: str, limit: int = 10) -> List[str]:
        """
        Obtiene sugerencias de búsqueda basadas en prefijo
        
        Args:
            prefix: Prefijo a buscar
            limit: Máximo sugerencias
        
        Returns:
            Lista de sugerencias
        """
        if not prefix or len(prefix) < 2:
            return []
        
        with self._get_connection() as conn:
            cur = conn.cursor()
            
            # Buscar términos que coincidan con el prefijo
            cur.execute("""
                SELECT DISTINCT term 
                FROM kb_fts_vocab 
                WHERE term LIKE ? 
                ORDER BY doc_count DESC 
                LIMIT ?
            """, (f"{prefix}%", limit))
            
            return [row[0] for row in cur.fetchall()]
    
    def get_stats(self) -> Dict[str, Any]:
        """Obtiene estadísticas del índice FTS5"""
        with self._get_connection() as conn:
            cur = conn.cursor()
            
            # Total documentos indexados
            cur.execute("SELECT COUNT(*) FROM kb_fts")
            total_docs = cur.fetchone()[0]
            
            # Tamaño del índice
            cur.execute("SELECT SUM(size) FROM kb_fts_docsize")
            index_size = cur.fetchone()[0] or 0
            
            # Términos únicos
            try:
                cur.execute("SELECT COUNT(DISTINCT term) FROM kb_fts_vocab")
                unique_terms = cur.fetchone()[0]
            except:
                unique_terms = 0
            
            return {
                'total_indexed': total_docs,
                'index_size_bytes': index_size,
                'unique_terms': unique_terms,
                'fts_version': 'FTS5'
            }
    
    def optimize_index(self) -> None:
        """Optimiza el índice FTS5 para mejor rendimiento"""
        with self._get_connection() as conn:
            cur = conn.cursor()
            cur.execute("INSERT INTO kb_fts(kb_fts) VALUES('optimize')")
            conn.commit()
    
    def delete_index(self) -> None:
        """Elimina todo el índice FTS5 (reconstrucción completa)"""
        with self._get_connection() as conn:
            cur = conn.cursor()
            cur.execute("DELETE FROM kb_fts")
            conn.commit()

# Funciones de conveniencia
_fts_service_instance = None

def get_fts_service() -> FTSSearchService:
    """Obtiene instancia singleton del servicio FTS"""
    global _fts_service_instance
    if _fts_service_instance is None:
        _fts_service_instance = FTSSearchService()
    return _fts_service_instance

def search_knowledge(query: str, 
                    content_type: Optional[str] = None,
                    limit: int = 20) -> List[Dict[str, Any]]:
    """
    Función de conveniencia para buscar en la KB
    
    Args:
        query: Términos de búsqueda
        content_type: Filtrar por tipo
        limit: Máximo resultados
    
    Returns:
        Resultados de búsqueda
    """
    service = get_fts_service()
    return service.search(query, content_type=content_type, limit=limit)

def rebuild_search_index() -> int:
    """Reconstruye índice de búsqueda completo"""
    service = get_fts_service()
    return service.rebuild_index()
