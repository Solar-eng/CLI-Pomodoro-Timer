import json
from pathlib import Path

CONFIG_DIR = Path.home() / ".pomo"
CONFIG_FILE = CONFIG_DIR / "config.json"
DB_FILE = CONFIG_DIR / "sessions.db"

DEFAULT_CONFIG = {
    "work_minutes": 25,
    "short_break_minutes": 5,
    "long_break_minutes": 15,
    "sessions_before_long_break": 4,
    "sound": True,
    "notifications": True,
}


def load_config() -> dict:
    CONFIG_DIR.mkdir(exist_ok=True)
    if not CONFIG_FILE.exists():
        CONFIG_FILE.write_text(json.dumps(DEFAULT_CONFIG, indent=2, ensure_ascii=False))
        return DEFAULT_CONFIG.copy()
    return {**DEFAULT_CONFIG, **json.loads(CONFIG_FILE.read_text())}