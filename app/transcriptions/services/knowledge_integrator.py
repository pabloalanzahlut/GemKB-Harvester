"""
Knowledge Integrator Service
Deduplicación, enlaces entre entidades y atomicidad garantizada
"""

import hashlib
import json
from typing import List, Dict, Any, Optional, Tuple
from datetime import datetime
from ..repositories.kb_repository import KnowledgeBaseRepository, get_repository

class KnowledgeIntegratorService:
    """
    Servicio de integración de conocimiento con:
    - Deduplicación antes de insertar
    - Enlace módulos ↔ video ↔ proyecto
    - Atomicidad: todo o nada
    """
    
    def __init__(self, repository: Optional[KnowledgeBaseRepository] = None):
        self.repository = repository or get_repository()
        self._integration_stats = {
            'processed': 0,
            'duplicates': 0,
            'inserted': 0,
            'failed': 0
        }
    
    def _compute_checksum(self, content: str) -> str:
        """Calcula MD5 checksum del contenido"""
        return hashlib.md5(content.encode('utf-8')).hexdigest()
    
    def _is_duplicate(self, content: str) -> Tuple[bool, Optional[str]]:
        """
        Verifica si el contenido ya existe en la KB
        
        Returns:
            Tuple[bool, Optional[str]]: (es_duplicado, checksum)
        """
        checksum = self._compute_checksum(content)
        count = self.repository.find_duplicates_by_checksum(checksum)
        return count > 0, checksum
    
    def integrate_module(self,
                        video_id: int,
                        project_id: Optional[int],
                        content_type: str,
                        content: str,
                        module_metadata: Optional[Dict] = None,
                        skip_duplicates: bool = True) -> Dict[str, Any]:
        """
        Integra un módulo individual con deduplicación
        
        Args:
            video_id: ID del video fuente
            project_id: ID del proyecto (opcional)
            content_type: Tipo de contenido
            content: Contenido textual
            module_metadata: Metadatos adicionales
            skip_duplicates: Si True, ignora duplicados
        
        Returns:
            Dict con resultado de la integración
        """
        self._integration_stats['processed'] += 1
        
        # Deduplicación
        is_dup, checksum = self._is_duplicate(content)
        
        if is_dup and skip_duplicates:
            self._integration_stats['duplicates'] += 1
            return {
                'success': False,
                'status': 'duplicate',
                'checksum': checksum,
                'video_id': video_id,
                'message': 'Contenido duplicado detectado'
            }
        
        # Preparar metadata con enlace
        if module_metadata is None:
            module_metadata = {}
        
        # Agregar información de enlaces
        module_metadata['_links'] = {
            'video_id': video_id,
            'project_id': project_id,
            'integrated_at': datetime.now().isoformat(),
            'checksum': checksum
        }
        
        try:
            # Insertar en base de datos
            entry_id = self.repository.insert_entry(
                video_id=video_id,
                project_id=project_id,
                content_type=content_type,
                content=content,
                checksum_md5=checksum,
                module_metadata=module_metadata
            )
            
            self._integration_stats['inserted'] += 1
            
            return {
                'success': True,
                'status': 'integrated',
                'entry_id': entry_id,
                'checksum': checksum,
                'video_id': video_id,
                'project_id': project_id,
                'message': 'Módulo integrado exitosamente'
            }
            
        except Exception as e:
            self._integration_stats['failed'] += 1
            return {
                'success': False,
                'status': 'error',
                'checksum': checksum,
                'video_id': video_id,
                'error': str(e),
                'message': f'Error al integrar: {str(e)}'
            }
    
    def integrate_batch(self,
                       video_id: int,
                       project_id: Optional[int],
                       modules: List[Dict[str, Any]],
                       skip_duplicates: bool = True,
                       atomic: bool = True) -> Dict[str, Any]:
        """
        Integra múltiples módulos con atomicidad garantizada
        
        Args:
            video_id: ID del video fuente
            project_id: ID del proyecto
            modules: Lista de módulos (dict con content_type, content, metadata)
            skip_duplicates: Si True, filtra duplicados antes de insertar
            atomic: Si True, usa transacción todo-o-nada
        
        Returns:
            Dict con resultados detallados de la integración batch
        """
        if not modules:
            return {
                'success': True,
                'status': 'empty',
                'message': 'No hay módulos para integrar',
                'stats': self._integration_stats.copy()
            }
        
        results = []
        entries_to_insert = []
        
        # Fase 1: Pre-procesamiento y deduplicación
        for idx, module in enumerate(modules):
            content_type = module.get('content_type', 'module')
            content = module.get('content', '')
            metadata = module.get('metadata', {})
            
            if not content.strip():
                results.append({
                    'index': idx,
                    'success': False,
                    'status': 'skipped',
                    'reason': 'contenido vacío'
                })
                continue
            
            # Verificar duplicado
            is_dup, checksum = self._is_duplicate(content)
            
            if is_dup and skip_duplicates:
                self._integration_stats['duplicates'] += 1
                results.append({
                    'index': idx,
                    'success': False,
                    'status': 'duplicate',
                    'checksum': checksum,
                    'reason': 'duplicado detectado'
                })
                continue
            
            # Preparar metadata con enlaces
            metadata['_links'] = {
                'video_id': video_id,
                'project_id': project_id,
                'integrated_at': datetime.now().isoformat(),
                'checksum': checksum,
                'batch_index': idx
            }
            
            entry = {
                'video_id': video_id,
                'project_id': project_id,
                'content_type': content_type,
                'content': content,
                'checksum_md5': checksum,
                'module_metadata': metadata
            }
            
            entries_to_insert.append(entry)
            self._integration_stats['processed'] += 1
        
        # Fase 2: Inserción atómica
        if entries_to_insert:
            try:
                if atomic:
                    # Usar inserción batch atómica
                    inserted_ids = self.repository.insert_batch(entries_to_insert)
                    
                    for idx, entry_id in enumerate(inserted_ids):
                        results.append({
                            'index': entries_to_insert[idx]['module_metadata']['_links']['batch_index'],
                            'success': True,
                            'status': 'integrated',
                            'entry_id': entry_id,
                            'checksum': entries_to_insert[idx]['checksum_md5']
                        })
                        self._integration_stats['inserted'] += 1
                else:
                    # Inserción individual (no atómica)
                    for entry in entries_to_insert:
                        entry_id = self.repository.insert_entry(**entry)
                        results.append({
                            'index': entry['module_metadata']['_links']['batch_index'],
                            'success': True,
                            'status': 'integrated',
                            'entry_id': entry_id,
                            'checksum': entry['checksum_md5']
                        })
                        self._integration_stats['inserted'] += 1
                        
            except Exception as e:
                # Si falla en modo atómico, ningún registro se insertó
                self._integration_stats['failed'] += len(entries_to_insert)
                
                for entry in entries_to_insert:
                    results.append({
                        'index': entry['module_metadata']['_links']['batch_index'],
                        'success': False,
                        'status': 'error',
                        'checksum': entry['checksum_md5'],
                        'error': str(e),
                        'reason': f'Fallo en batch atómico: {str(e)}'
                    })
                
                return {
                    'success': False,
                    'status': 'batch_failed',
                    'message': f'Error en integración batch: {str(e)}',
                    'results': results,
                    'stats': self._integration_stats.copy(),
                    'atomic_rollback': atomic
                }
        
        # Calcular éxito general
        success_count = sum(1 for r in results if r.get('success'))
        total_count = len(results)
        
        return {
            'success': success_count > 0,
            'status': 'completed' if success_count == total_count else 'partial',
            'message': f'Integración completada: {success_count}/{total_count} exitosos',
            'video_id': video_id,
            'project_id': project_id,
            'results': results,
            'stats': {
                'total': total_count,
                'successful': success_count,
                'duplicates': self._integration_stats['duplicates'],
                'failed': self._integration_stats['failed'],
                'processed': self._integration_stats['processed']
            },
            'atomic': atomic
        }
    
    def get_module_links(self, entry_id: int) -> Dict[str, Any]:
        """
        Obtiene información de enlaces de un módulo
        
        Returns:
            Dict con video y proyecto relacionados
        """
        return self.repository.get_linked_data(entry_id)
    
    def get_stats(self) -> Dict[str, Any]:
        """Obtiene estadísticas de integración"""
        return self._integration_stats.copy()
    
    def reset_stats(self) -> None:
        """Reinicia estadísticas de integración"""
        self._integration_stats = {
            'processed': 0,
            'duplicates': 0,
            'inserted': 0,
            'failed': 0
        }
    
    def reintegrate_video(self, 
                         video_id: int, 
                         project_id: Optional[int],
                         modules: List[Dict[str, Any]],
                         delete_existing: bool = True) -> Dict[str, Any]:
        """
        Re-integra módulos de un video (elimina existentes + inserta nuevos)
        
        Args:
            video_id: ID del video
            project_id: ID del proyecto
            modules: Nuevos módulos a integrar
            delete_existing: Si True, elimina entradas existentes del video
        
        Returns:
            Dict con resultados de la re-integración
        """
        # Eliminar existentes si se solicita
        deleted_count = 0
        if delete_existing:
            deleted_count = self.repository.delete_by_video(video_id)
        
        # Integrar nuevos módulos
        result = self.integrate_batch(
            video_id=video_id,
            project_id=project_id,
            modules=modules,
            skip_duplicates=True,
            atomic=True
        )
        
        result['deleted_existing'] = deleted_count
        result['reintegration'] = True
        
        return result

# Funciones de conveniencia
_integrator_instance = None

def get_integrator() -> KnowledgeIntegratorService:
    """Obtiene instancia singleton del integrador"""
    global _integrator_instance
    if _integrator_instance is None:
        _integrator_instance = KnowledgeIntegratorService()
    return _integrator_instance

def integrate_modules(video_id: int,
                     project_id: Optional[int],
                     modules: List[Dict[str, Any]],
                     skip_duplicates: bool = True) -> Dict[str, Any]:
    """
    Función de conveniencia para integrar módulos
    
    Args:
        video_id: ID del video
        project_id: ID del proyecto
        modules: Lista de módulos
        skip_duplicates: Ignorar duplicados
    
    Returns:
        Resultado de la integración
    """
    integrator = get_integrator()
    return integrator.integrate_batch(
        video_id=video_id,
        project_id=project_id,
        modules=modules,
        skip_duplicates=skip_duplicates,
        atomic=True
    )
