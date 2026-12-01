from typing import List, Optional, Dict, Any
import json
from .db import insert_knowledge_entry, ensure_schema

def store_modules(video_id: int, modules: List[Dict[str, Any]], project_id: Optional[int] = None) -> List[int]:
    ensure_schema()
    ids: List[int] = []
    for m in modules:
        content_type = m.get("content_type", "module")
        content = m.get("content", "")
        module_metadata = m.get("metadata")
        if isinstance(module_metadata, dict):
            module_metadata = json.dumps(module_metadata)
        if module_metadata is None:
            module_metadata = json.dumps({})
        entry_id = insert_knowledge_entry(
            video_id=video_id,
            project_id=project_id,
            content_type=content_type,
            content=content,
            checksum_md5=None,
            module_metadata_json=module_metadata,
        )
        ids.append(entry_id)
    return ids
