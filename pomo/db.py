import sqlite3
from datetime import datetime
from .config import DB_FILE, CONFIG_DIR


def _connect() -> sqlite3.Connection:
    CONFIG_DIR.mkdir(exist_ok=True)
    return sqlite3.connect(DB_FILE)


def init_db() -> None:
    with _connect() as conn:
        conn.execute("""
            CREATE TABLE IF NOT EXISTS sessions (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                started_at TEXT NOT NULL,
                ended_at   TEXT NOT NULL,
                duration_minutes INTEGER NOT NULL,
                type TEXT NOT NULL,
                completed INTEGER NOT NULL DEFAULT 1
            )
        """)


def save_session(duration_minutes: int, session_type: str, completed: bool = True) -> None:
    now = datetime.now().isoformat(timespec="seconds")
    with _connect() as conn:
        conn.execute(
            "INSERT INTO sessions (started_at, ended_at, duration_minutes, type, completed) "
            "VALUES (?, ?, ?, ?, ?)",
            (now, now, duration_minutes, session_type, int(completed)),
        )


def get_stats() -> dict:
    with _connect() as conn:
        cur = conn.execute("""
            SELECT
                SUM(CASE WHEN type='work' AND completed=1 THEN 1 ELSE 0 END) AS total_sessions,
                SUM(CASE WHEN type='work' AND completed=1 THEN duration_minutes ELSE 0 END) AS total_minutes,
                SUM(CASE WHEN type='work' AND completed=1 AND DATE(started_at)=DATE('now') THEN 1 ELSE 0 END) AS today_sessions,
                SUM(CASE WHEN type='work' AND completed=1 AND DATE(started_at)=DATE('now') THEN duration_minutes ELSE 0 END) AS today_minutes
            FROM sessions
        """)
        row = cur.fetchone()
    return {
        "total_sessions": row[0] or 0,
        "total_minutes": row[1] or 0,
        "today_sessions": row[2] or 0,
        "today_minutes": row[3] or 0,
    }