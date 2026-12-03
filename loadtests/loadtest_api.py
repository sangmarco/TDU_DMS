#!/usr/bin/env python3
"""Load tester toi gian (chi dung thu vien chuan) cho QLKTX API.

Vi du:
  QLKTX_LOAD_USER=admin QLKTX_LOAD_PASS=*** python loadtests/loadtest_api.py \
      --base-url http://localhost:5024 --duration 20 --workers 10

  # Hoac dung JWT co san, khong can dang nhap:
  python loadtests/loadtest_api.py --token "<jwt>" --duration 20 --workers 10

Ket qua: RPS, p50/p95/p99, so request loi; exit code 1 neu ty le loi > 1%
hoac p95 > 500ms. Ghi them JSON bang --json-out results.json.

Luu y: API gioi han 100 request/phut/IP. Khi load test can khoi dong API voi
  RateLimiting__GlobalPermitLimit=100000
"""
import argparse
import json
import os
import statistics
import threading
import time
import urllib.error
import urllib.request
from collections import Counter

TARGETS = [
    ("/health", False),
    ("/api/reports/dashboard", True),
    ("/api/rooms?page=1&pageSize=10", True),
    ("/api/areas?page=1&pageSize=20", True),
]


def login(base_url: str, user: str, password: str) -> str:
    payload = json.dumps({"UserName": user, "Password": password}).encode("utf-8")
    request = urllib.request.Request(
        f"{base_url}/api/auth/login",
        data=payload,
        headers={"Content-Type": "application/json"},
        method="POST",
    )
    with urllib.request.urlopen(request, timeout=10) as response:
        body = json.loads(response.read().decode("utf-8"))
    if not body.get("IsSuccess"):
        raise SystemExit(f"Dang nhap that bai: {body.get('ErrorCode') or body.get('Error')}")
    return body["Value"]["AccessToken"]


class Stats:
    def __init__(self) -> None:
        self.lock = threading.Lock()
        self.latencies = []
        self.statuses = Counter()
        self.paths = Counter()

    def record(self, path: str, status: int, elapsed_ms: float) -> None:
        with self.lock:
            self.latencies.append(elapsed_ms)
            self.statuses[status] += 1
            self.paths[path] += 1


def worker(stop_at: float, token: str, stats: Stats) -> None:
    headers = {"Authorization": f"Bearer {token}"} if token else {}
    while time.time() < stop_at:
        for path, needs_auth in TARGETS:
            if needs_auth and not token:
                continue
            request = urllib.request.Request(
                PATH_PREFIX + path, headers=headers if needs_auth else {}
            )
            start = time.perf_counter()
            try:
                with urllib.request.urlopen(request, timeout=10) as response:
                    response.read()
                    status = response.status
            except urllib.error.HTTPError as exc:
                status = exc.code
            except Exception:
                status = 0
            stats.record(path, status, (time.perf_counter() - start) * 1000)


def percentile(values, key: float) -> float:
    if not values:
        return 0.0
    ordered = sorted(values)
    index = min(len(ordered) - 1, int(round(key * (len(ordered) - 1))))
    return ordered[index]


PATH_PREFIX = ""


def main() -> int:
    global PATH_PREFIX
    parser = argparse.ArgumentParser(description="QLKTX API load tester")
    parser.add_argument("--base-url", default=os.environ.get("BASE_URL", "http://localhost:5024"))
    parser.add_argument("--duration", type=int, default=20, help="giay")
    parser.add_argument("--workers", type=int, default=10)
    parser.add_argument("--token", default=os.environ.get("K6_TOKEN", ""), help="JWT co san")
    parser.add_argument("--user", default=os.environ.get("QLKTX_LOAD_USER", ""))
    parser.add_argument("--password", default=os.environ.get("QLKTX_LOAD_PASS", ""))
    parser.add_argument("--json-out", default="")
    args = parser.parse_args()

    base_url = args.base_url.rstrip("/")
    PATH_PREFIX = base_url

    token = args.token
    if not token and args.user and args.password:
        token = login(base_url, args.user, args.password)

    stats = Stats()
    stop_at = time.time() + args.duration
    started = time.perf_counter()

    threads = [
        threading.Thread(target=worker, args=(stop_at, token, stats), daemon=True)
        for _ in range(max(1, args.workers))
    ]
    for thread in threads:
        thread.start()
    for thread in threads:
        thread.join()

    elapsed = time.perf_counter() - started
    total = len(stats.latencies)
    failed = sum(count for status, count in stats.statuses.items() if status != 200)
    error_rate = failed / total if total else 1.0
    p95 = percentile(stats.latencies, 0.95)

    summary = {
        "base_url": base_url,
        "duration_seconds": round(elapsed, 2),
        "workers": args.workers,
        "total_requests": total,
        "rps": round(total / elapsed, 1) if elapsed else 0,
        "p50_ms": round(percentile(stats.latencies, 0.50), 1),
        "p95_ms": round(p95, 1),
        "p99_ms": round(percentile(stats.latencies, 0.99), 1),
        "error_rate": round(error_rate, 4),
        "statuses": dict(sorted(stats.statuses.items())),
        "paths": dict(sorted(stats.paths.items())),
    }

    print(json.dumps(summary, indent=2, ensure_ascii=False))
    if args.json_out:
        with open(args.json_out, "w", encoding="utf-8") as handle:
            json.dump(summary, handle, indent=2, ensure_ascii=False)

    return 0 if error_rate <= 0.01 and p95 <= 500 else 1


if __name__ == "__main__":
    raise SystemExit(main())
