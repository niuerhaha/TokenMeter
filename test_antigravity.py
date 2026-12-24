"""Synthetic SQLite fixture. No Antigravity installation or live data required."""
import sqlite3
import subprocess
import tempfile
import time
from pathlib import Path
from contextlib import closing
from readers import records


def number(n):
    return bytes([n]) if n < 128 else bytes([128 | (n & 127)]) + number(n >> 7)


def field(key, value):
    if isinstance(value, int):
        return number(key << 3) + number(value)
    return number((key << 3) | 2) + number(len(value)) + value


def generation(step):
    usage = field(2, 100) + field(3, 10) + field(4, 5) + field(5, 30) + field(9, 4)
    chat = field(4, usage) + field(19, b"demo")
    return field(1, chat) + field(2, number(step) + number(step + 1))


with tempfile.TemporaryDirectory() as temp:
    root = Path(temp)
    path = root / ".gemini/antigravity/conversations/demo.db"
    path.parent.mkdir(parents=True)
    with closing(sqlite3.connect(path)) as db:
        db.execute("PRAGMA journal_mode=WAL")
        db.execute("PRAGMA wal_autocheckpoint=0")
        db.execute("CREATE TABLE gen_metadata(idx INTEGER PRIMARY KEY, data BLOB)")
        db.execute("CREATE TABLE steps(idx INTEGER PRIMARY KEY, metadata BLOB)")
        db.executemany("INSERT INTO steps VALUES (?,?)",
                       [(n, field(1, field(1, 1700000000+n))) for n in range(128,132)])
        db.executemany("INSERT INTO gen_metadata VALUES (?,?)",
                       [(0, b'\x0a\xff'), (1, field(1, field(4, field(1, 99)))), (2, generation(128))])
        db.commit()
        assert list(records(str(path), "Antigravity")) == [[1700000128, "demo", "demo:2", 135, 10, 30]]
        result = root / "check"
        exe = Path(__file__).resolve().with_name("TokenMeter.exe")
        with subprocess.Popen([str(exe), str(result), temp, "--refresh-test"]) as proc:
            for _ in range(150):
                if result.exists() and result.stat().st_size:
                    break
                time.sleep(.1)
            assert result.read_text() == "1"
            db.execute("INSERT INTO gen_metadata VALUES (3,?)", (generation(130),))
            db.commit()
            (root / "check.ready").touch()
            assert proc.wait(timeout=20) == 0
            assert result.read_text() == "1|2|290|60", result.read_text()
print("PASS: Antigravity SQLite, WAL refresh, multi-step deduplication, cache and malformed rows")
