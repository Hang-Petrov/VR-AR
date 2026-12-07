#!/usr/bin/env python3
"""Локальний мок-сервер для лабораторної 5 (тільки стандартна бібліотека Python).

Запуск:  python Server/mock_server.py [порт]     (порт за замовчуванням 8765)

GET  /api/sensors?stand=1  -> JSON з показаннями датчиків стенду
POST /api/report           -> звіт про проходження візарда (JSON)
POST /api/telemetry        -> подія зі сцени (встановлення деталі тощо, JSON)
GET  /api/health           -> {"ok": true}

Прийняті звіти й події дописуються у Server/data/*.jsonl.
"""
import json
import math
import os
import random
import sys
import time
from datetime import datetime
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8")  # щоб кирилиця не ламала вивід у консолі Windows

PORT = int(sys.argv[1]) if len(sys.argv) > 1 else 8765
DATA_DIR = os.path.join(os.path.dirname(os.path.abspath(__file__)), "data")
START = time.time()
_report_id = 0
try:  # щоб номери звітів не починалися з 1 після перезапуску сервера
    with open(os.path.join(DATA_DIR, "reports.jsonl"), encoding="utf-8") as _f:
        _report_id = sum(1 for _ in _f)
except OSError:
    pass


def sensors(stand):
    """Показання датчиків: повільні коливання + невеликий шум, щоб значення були «живими»."""
    t = time.time() - START
    cpu = 46 + 9 * math.sin(t / 7.0) + random.uniform(-0.8, 0.8)
    fan = 1150 + 260 * math.sin(t / 11.0 + 1) + random.uniform(-20, 20)
    volt = 12.0 + 0.08 * math.sin(t / 5.0) + random.uniform(-0.02, 0.02)
    ram = 38 + 12 * math.sin(t / 9.0 + 2) + random.uniform(-1, 1)
    status = "OK"
    if cpu > 52:
        status = "WARN"
    return {
        "stand": "Стенд №%s" % stand,
        "cpuTemp": round(cpu, 1),
        "fanRpm": int(fan),
        "psuVoltage": round(volt, 2),
        "ramUsage": int(max(0, min(100, ram))),
        "status": status,
        "timestamp": datetime.now().strftime("%Y-%m-%d %H:%M:%S"),
    }


def append(name, obj):
    os.makedirs(DATA_DIR, exist_ok=True)
    with open(os.path.join(DATA_DIR, name), "a", encoding="utf-8") as f:
        f.write(json.dumps(obj, ensure_ascii=False) + "\n")


class Handler(BaseHTTPRequestHandler):
    protocol_version = "HTTP/1.1"

    def _send(self, code, obj):
        body = json.dumps(obj, ensure_ascii=False).encode("utf-8")
        self.send_response(code)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def do_GET(self):
        path, _, query = self.path.partition("?")
        params = dict(p.split("=", 1) for p in query.split("&") if "=" in p)
        if path == "/api/sensors":
            self._send(200, sensors(params.get("stand", "1")))
        elif path == "/api/health":
            self._send(200, {"ok": True})
        else:
            self._send(404, {"ok": False, "error": "not found"})

    def do_POST(self):
        global _report_id
        length = int(self.headers.get("Content-Length", 0))
        raw = self.rfile.read(length) if length else b""
        try:
            data = json.loads(raw.decode("utf-8"))
        except (ValueError, UnicodeDecodeError):
            self._send(400, {"ok": False, "error": "invalid json"})
            return
        if self.path == "/api/report":
            _report_id += 1
            data["receivedAt"] = datetime.now().strftime("%Y-%m-%d %H:%M:%S")
            data["reportId"] = _report_id
            append("reports.jsonl", data)
            self._send(200, {"ok": True, "reportId": _report_id})
        elif self.path == "/api/telemetry":
            data["receivedAt"] = datetime.now().strftime("%Y-%m-%d %H:%M:%S")
            append("events.jsonl", data)
            self._send(200, {"ok": True})
        else:
            self._send(404, {"ok": False, "error": "not found"})

    def log_message(self, fmt, *args):
        # Запис у файл, а вивід у консоль - «як вийде»: якщо консоль закрито (наприклад, сервер запущено з Unity), сервер не падає
        line = "[%s] %s" % (datetime.now().strftime("%H:%M:%S"), fmt % args)
        try:
            os.makedirs(DATA_DIR, exist_ok=True)
            with open(os.path.join(DATA_DIR, "server.log"), "a", encoding="utf-8") as f:
                f.write(line + "\n")
        except OSError:
            pass
        try:
            sys.stdout.write(line + "\n")
            sys.stdout.flush()
        except (OSError, ValueError):
            pass


if __name__ == "__main__":
    server = ThreadingHTTPServer(("127.0.0.1", PORT), Handler)
    try:
        print("Мок-сервер запущено: http://127.0.0.1:%d  (Ctrl+C для зупинки)" % PORT)
        sys.stdout.flush()
    except (OSError, ValueError):
        pass
    try:
        server.serve_forever()
    except KeyboardInterrupt:
        pass
