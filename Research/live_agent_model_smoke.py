"""Real CLIP + HTTP smoke check on a previously published game frame.
The packet stream is synthetic: this is NOT a live Unity test or a new experiment.
"""
import base64
import hashlib
import json
from pathlib import Path
import re
import tempfile
import threading
import time
from http.server import HTTPServer
from urllib.request import Request, urlopen
from live_agent_server import LiveClip, Service, make_handler


def main():
    page = (Path(__file__).parent / "Submission_2026-12-13" / "RECORDED_AGENT_DEMO.html").read_text(encoding="utf-8")
    match = re.search(r'<script type="application/json" id="evidence">(.*?)</script>', page, re.S)
    sample = json.loads(match.group(1))["snapshots"][0]
    raw = base64.b64decode(sample["image"].split(",", 1)[1], validate=True)
    assert hashlib.sha256(raw).hexdigest() == sample["image_sha256"]
    model = LiveClip()
    with tempfile.TemporaryDirectory() as tmp:
        root = Path(tmp)
        session = root / "session_smoke_abcdef"
        (session / "frames").mkdir(parents=True)
        (session / "session_metadata.json").write_text(json.dumps({
            "session_id": "abcdef", "state": "recording",
            "real_world_capture": False, "passthrough_api_used": False}))
        journal = session / "events.jsonl"
        journal.write_text("")
        service = Service(root, model)
        server = HTTPServer(("127.0.0.1", 0), make_handler(service))
        thread = threading.Thread(target=server.serve_forever, daemon=True)
        thread.start()
        start = time.monotonic()
        results = []
        try:
            for index in range(2):
                t = 26 + time.monotonic() - start
                frame_id = "synthetic_packet_" + str(index)
                relative = "frames/" + frame_id + ".jpg"
                (session / relative).write_bytes(raw)
                with journal.open("a") as stream:
                    stream.write(json.dumps({"session_id": "abcdef", "time_s": t, "event_type": "frame_saved",
                        "frame": {"frame_id": frame_id, "capture_time_s": t, "relative_path": relative,
                                  "width": 512, "height": 288}}) + "\n")
                body = json.dumps({"session_directory": str(session), "time_s": t}).encode()
                url = "http://127.0.0.1:" + str(server.server_port) + "/decision"
                with urlopen(Request(url, body, {"Content-Type": "application/json"}), timeout=60) as response:
                    result = json.load(response)
                    assert result["model"] == model.provenance["model"]
                    assert result["frame_id"] == frame_id
                    if result["level"]:
                        assert result["time_s"] - result["capture_time_s"] <= 3
                    results.append(result)
                time.sleep(.25)
        finally:
            server.shutdown()
            server.server_close()
            thread.join(timeout=5)
        observations = [json.loads(line) for line in (root / "LiveAgent" / "abcdef" / "vision.jsonl").read_text().splitlines()]
        assert len(observations) == 2
        assert all(abs(sum(row["scores"].values()) - 1) < .001 for row in observations)
        print(json.dumps({"scope": "real CLIP/HTTP software smoke; synthetic stream of a published game frame, NOT Unity gameplay",
                          "model": model.provenance, "processed_frames": len(observations),
                          "inference_seconds": [row["inference_seconds"] for row in observations],
                          "levels": [row["level"] for row in results],
                          "reasons": [row["reason"] for row in results]}, indent=2))


if __name__ == "__main__":
    main()
