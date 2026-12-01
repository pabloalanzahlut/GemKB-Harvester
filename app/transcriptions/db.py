import os
import sqlite3
import json
from typing import List, Optional

DB_PATH = os.path.join(os.path.dirname(__file__), "..", "..", "data", "knowledge_base.db")

def get_connection() -> sqlite3.Connection:
    os.makedirs(os.path.dirname(DB_PATH), exist_ok=True)
    conn = sqlite3.connect(DB_PATH)
    conn.row_factory = sqlite3.Row
    return conn

def ensure_schema() -> None:
    with get_connection() as conn:
        cur = conn.cursor()
        cur.execute(
            """
            CREATE TABLE IF NOT EXISTS knowledge_base (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                project_id INTEGER,
                video_id INTEGER,
                content_type TEXT,
                content TEXT,
                checksum_md5 TEXT,
                module_metadata TEXT,
                created_at TEXT DEFAULT CURRENT_TIMESTAMP,
                updated_at TEXT DEFAULT CURRENT_TIMESTAMP
            )
            """
        )
        cur.execute(
            "CREATE INDEX IF NOT EXISTS idx_kb_content_type ON knowledge_base(content_type)"
        )
        cur.execute(
            "CREATE INDEX IF NOT EXISTS idx_kb_checksum ON knowledge_base(checksum_md5)"
        )
        cur.execute(
            "CREATE INDEX IF NOT EXISTS idx_kb_video ON knowledge_base(video_id)"
        )
        conn.commit()

def insert_knowledge_entry(video_id: int,
                          project_id: Optional[int],
                          content_type: str,
                          content: str,
                          checksum_md5: Optional[str],
                          module_metadata_json: Optional[str] = None) -> int:
    with get_connection() as conn:
        cur = conn.cursor()
        cur.execute(
            "INSERT INTO knowledge_base (project_id, video_id, content_type, content, checksum_md5, module_metadata) VALUES (?,?,?,?,?,?)",
            (project_id, video_id, content_type, content, checksum_md5, module_metadata_json),
        )
        conn.commit()
        return int(cur.lastrowid)

def find_by_checksum(checksum_md5: str) -> List[int]:
    with get_connection() as conn:
        cur = conn.cursor()
        cur.execute("SELECT id FROM knowledge_base WHERE checksum_md5 = ?", (checksum_md5,))
        rows = cur.fetchall()
        return [int(r[0]) for r in rows]

def get_all_by_video(video_id: int) -> List[sqlite3.Row]:
    with get_connection() as conn:
        cur = conn.cursor()
        cur.execute("SELECT * FROM knowledge_base WHERE video_id = ?", (video_id,))
        return cur.fetchall()
