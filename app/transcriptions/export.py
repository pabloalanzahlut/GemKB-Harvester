import json
import os
from typing import List, Dict

try:
    from openpyxl import Workbook
    from openpyxl.styles import PatternFill
except Exception:  # graceful degradation if openpyxl not installed
    Workbook = None  # type: ignore

from .db import get_connection, ensure_schema

def _fetch_modules_for_export() -> List[Dict]:
    ensure_schema()
    modules: List[Dict] = []
    with get_connection() as conn:
        cur = conn.cursor()
        cur.execute("SELECT id, video_id, content, module_metadata FROM knowledge_base WHERE content_type = 'module'")
        rows = cur.fetchall()
        for row in rows:
            module_metadata = row[3]
            try:
                meta = json.loads(module_metadata) if module_metadata else {}
            except Exception:
                meta = {}
            modules.append({
                "id": row[0],
                "video_id": row[1],
                "content": row[2],
                "metadata": meta,
            })
    return modules

def export_modules_to_excel_async(output_path: str, file_name_prefix: str = "modules_export", include_metadata: bool = True, include_quality_metrics: bool = True, columns_to_export: List[str] | None = None) -> str:
    if Workbook is None:
        raise RuntimeError("openpyxl is not installed. Install openpyxl to enable Excel export.")

    modules = _fetch_modules_for_export()
    if not os.path.isdir(output_path):
        os.makedirs(output_path, exist_ok=True)

    filename = f"{file_name_prefix}_{__import__('datetime').datetime.now().strftime('%Y%m%d_%H%M%S')}.xlsx"
    file_path = os.path.join(output_path, filename)

    wb = Workbook()
    ws = wb.active
    ws.title = "Módulos"
    # Encabezados básicos
    headers = ["ModuleIndex", "Title", "WordCount"]
    if include_quality_metrics:
        headers += ["QualityScore"]
    if include_metadata:
        headers += ["Keywords", "Prerequisites", "Objectives"]
    ws.append(headers)

    for m in modules:
        meta = m["metadata"] or {}
        row = []
        row.append(meta.get("ModuleIndex", meta.get("ModuleIndex", 0)))
        row.append(meta.get("Title", ""))
        row.append(meta.get("WordCount", 0))
        if include_quality_metrics:
            row.append(meta.get("QualityScore", 0.0))
        if include_metadata:
            row.append(", ".join(meta.get("Keywords", []))
                       )
            row.append(";".join(meta.get("Prerequisites", [])))
            row.append(";".join(meta.get("Objectives", [])))
        ws.append(row)

    wb.save(file_path)
    return file_path
