"""Encode with hosted Chrome/WebCodecs and mux its AVC samples without installing tools."""
import errno
import gzip
import json
import os
import signal
import struct
import subprocess
import tempfile
import time
from contextlib import contextmanager, suppress
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path


def u32(*values):
    return struct.pack(">" + "I" * len(values), *values)


def box(kind, *payload):
    content = b"".join(payload)
    return u32(len(content) + 8) + kind.encode("ascii") + content


def mp4(samples, keys, avcc, width, height, fps):
    # One video track and one chunk. Baseline AVC has no reordered frames.
    count = len(samples)
    matrix = u32(65536, 0, 0, 0, 65536, 0, 0, 0, 1 << 30)
    ftyp = box("ftyp", b"isom", u32(512), b"isomiso2avc1mp41")
    mvhd = box("mvhd", u32(0, 0, 0, fps, count, 65536), b"\x01\x00" + bytes(10),
               matrix, bytes(24), u32(2))
    tkhd = box("tkhd", u32(7, 0, 0, 1, 0, count), bytes(16), matrix, u32(width << 16, height << 16))
    mdhd = box("mdhd", u32(0, 0, 0, fps, count), bytes.fromhex("55c40000"))
    hdlr = box("hdlr", u32(0, 0), b"vide", bytes(12), b"Video\0")
    avc1 = box("avc1", bytes(6), b"\x00\x01", bytes(16), struct.pack(">HH", width, height),
               u32(72 << 16, 72 << 16, 0), b"\x00\x01", bytes(32), bytes.fromhex("0018ffff"),
               box("avcC", avcc))
    tables = box("stbl", box("stsd", u32(0, 1), avc1), box("stts", u32(0, 1, count, 1)),
                 box("stss", u32(0, len(keys), *keys)), box("stsc", u32(0, 1, 1, count, 1)),
                 box("stsz", u32(0, 0, count, *map(len, samples))),
                 box("stco", u32(0, 1, len(ftyp) + 8)))
    dinf = box("dinf", box("dref", u32(0, 1), box("url ", u32(1))))
    minf = box("minf", box("vmhd", u32(1), bytes(8)), dinf, tables)
    track = box("trak", tkhd, box("mdia", mdhd, hdlr, minf))
    return ftyp + box("mdat", *samples) + box("moov", mvhd, track)


@contextmanager
def browser_profile():
    profile = tempfile.TemporaryDirectory()
    try:
        yield profile.name
    finally:
        for attempt in range(4):
            try:
                profile.cleanup()
                break
            except OSError as error:
                # A Chromium helper can still be finishing a write during shutdown.
                if error.errno != errno.ENOTEMPTY or attempt == 3:
                    raise
                time.sleep(0.1)


def stop_browser(process):
    # Reap the browser and stop any helpers left in its dedicated process group
    # before the temporary profile is removed.
    with suppress(ProcessLookupError):
        os.killpg(process.pid, signal.SIGTERM)
    try:
        process.wait(timeout=5)
    except subprocess.TimeoutExpired:
        pass
    finally:
        with suppress(ProcessLookupError):
            os.killpg(process.pid, signal.SIGKILL)
        process.wait(timeout=5)


def encode(browser, frames, output, width, height, fps):
    samples, keys = [], []
    avcc = None
    done = False
    error = None
    page = Path(__file__).with_name("chrome.html").read_bytes()

    class Handler(BaseHTTPRequestHandler):
        def log_message(self, *args):
            pass

        def reply(self, data, mime):
            self.send_response(200)
            self.send_header("Content-Type", mime)
            self.send_header("Content-Length", str(len(data)))
            self.end_headers()
            self.wfile.write(data)

        def do_GET(self):
            if self.path == "/":
                self.reply(page, "text/html")
            elif self.path == "/config":
                self.reply(json.dumps(dict(count=len(frames), width=width, height=height,
                                           fps=fps)).encode(), "application/json")
            elif self.path.startswith("/frame/"):
                index = int(self.path.rsplit("/", 1)[1])
                self.reply(gzip.decompress(frames[index].read_bytes()), "application/octet-stream")
            else:
                self.send_error(404)

        def do_POST(self):
            nonlocal done, error, avcc
            data = self.rfile.read(int(self.headers["Content-Length"]))
            if self.path == "/avcc":
                avcc = data
            elif self.path.startswith("/sample/"):
                _, _, index, kind = self.path.split("/")
                if int(index) != len(samples):
                    return self.send_error(409)
                samples.append(data)
                if kind == "key":
                    keys.append(len(samples))
            elif self.path == "/error":
                error = data.decode()
            elif self.path == "/done":
                done = True
            else:
                return self.send_error(404)
            self.reply(b"", "text/plain")

    with ThreadingHTTPServer(("127.0.0.1", 0), Handler) as server, browser_profile() as profile:
        server.timeout = 1
        url = f"http://127.0.0.1:{server.server_port}/"
        args = [browser, "--headless", "--disable-background-networking",
                "--disable-dev-shm-usage", "--no-first-run", "--user-data-dir=" + profile, url]
        with subprocess.Popen(args, stdout=subprocess.DEVNULL, start_new_session=True) as process:
            try:
                deadline = time.monotonic() + 180
                while not done and not error and time.monotonic() < deadline and process.poll() is None:
                    server.handle_request()
            finally:
                stop_browser(process)
        if not done or error or not avcc or len(samples) != len(frames) or not keys or keys[0] != 1:
            raise RuntimeError(error or "Incomplete browser capture")
        output.write_bytes(mp4(samples, keys, avcc, width, height, fps))
