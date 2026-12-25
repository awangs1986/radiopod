"""Serve a generated 440 Hz diagnostic tone. No external audio/music is fetched."""
import argparse
import array
import math
from pathlib import Path
import subprocess
import tempfile
import threading
import wave
from http.server import ThreadingHTTPServer, SimpleHTTPRequestHandler
from functools import partial

def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--exe", default="radioPod.exe")
    parser.add_argument("--backend", choices=("native", "mpv", "wmp"), default="native")
    args = parser.parse_args()
    exe = Path(args.exe).resolve(strict=True)
    with tempfile.TemporaryDirectory(prefix="radiopod-offline-") as folder:
        rate = 22050
        with wave.open(str(Path(folder) / "tone.wav"), "wb") as tone:
            tone.setparams((1, 2, rate, 0, "NONE", "not compressed"))
            samples = array.array("h", (int(1000 * math.sin(2 * math.pi * 440 * i / rate)) for i in range(30 * rate)))
            tone.writeframes(samples.tobytes())
        server = ThreadingHTTPServer(("127.0.0.1", 0), partial(SimpleHTTPRequestHandler, directory=folder))
        thread = threading.Thread(target=server.serve_forever, daemon=True)
        thread.start()
        try:
            url = f"http://127.0.0.1:{server.server_port}/tone.wav"
            result = subprocess.run([str(exe), f"--backend={args.backend}", f"--offline-check={url}"], cwd=folder, timeout=60)
            report = Path(folder) / "offline-playback-report.txt"
            print(report.read_text(encoding="utf-8") if report.exists() else "No playback report")
            return result.returncode if report.exists() else 1
        finally:
            server.shutdown()
            server.server_close()

if __name__ == "__main__":
    raise SystemExit(main())
