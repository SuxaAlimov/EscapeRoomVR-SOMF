"""Desktop live bridge: current Unity recording -> pinned CLIP -> existing policy.
No prerecorded decisions or fake inference. Bind loopback only.
python Research/live_agent_server.py --root "C:/.../ResearchData"
"""
import argparse
import hashlib
import json
import math
import os
from pathlib import Path
import time
import uuid
from http.server import BaseHTTPRequestHandler, HTTPServer
from assistant.core import Assistant
from assistant.live_context import ContextPolicy, POLICY_VERSION, clean_context

os.environ.setdefault("USE_TF", "0")
os.environ.setdefault("USE_FLAX", "0")


class LiveClip:
    def __init__(self):
        import torch
        from transformers import CLIPModel, CLIPProcessor
        from assistant.vision import MODEL, REVISION, LABELS, load_checkpoint
        self.torch = torch
        self.device = "cuda" if torch.cuda.is_available() else "cpu"
        if self.device == "cpu":
            torch.set_num_threads(min(4, torch.get_num_threads()))
        self.processor = CLIPProcessor.from_pretrained(MODEL, revision=REVISION, use_fast=False)
        self.model = load_checkpoint(CLIPModel, torch.__version__).to(self.device).eval()
        self.labels = list(LABELS)
        inputs = self.processor(text=list(LABELS.values()), return_tensors="pt", padding=True).to(self.device)
        with torch.inference_mode():
            self.text = self.model.get_text_features(**inputs)
            self.text /= self.text.norm(dim=-1, keepdim=True)
        self.provenance = {"model": MODEL, "revision": REVISION, "device": self.device,
                           "torch": torch.__version__, "prompts": LABELS,
                           "scope": "live desktop; closed-set similarity, not calibrated confidence"}

    def predict(self, path):
        from PIL import Image
        with Image.open(path) as image:
            if image.width > 1920 or image.height > 1080:
                raise ValueError("Unexpected frame dimensions")
            inputs = self.processor(images=image.convert("RGB"), return_tensors="pt").to(self.device)
        with self.torch.inference_mode():
            features = self.model.get_image_features(**inputs)
            features /= features.norm(dim=-1, keepdim=True)
            scores = (self.model.logit_scale.exp() * features @ self.text.T).softmax(dim=-1)[0].cpu().tolist()
        return dict(zip(self.labels, scores))


def append_json(path, value):
    with Path(path).open("a", encoding="utf-8") as stream:
        stream.write(json.dumps(value, ensure_ascii=False, allow_nan=False) + "\n")


def checked_session(root, directory):
    root = Path(root).resolve()
    path = Path(directory).resolve()
    if path.parent != root or not path.name.startswith("session_"):
        raise ValueError("Session must be an immediate session_* directory of --root")
    metadata_path = (path / "session_metadata.json").resolve()
    if metadata_path.parent != path:
        raise ValueError("Unsafe metadata path")
    metadata = json.loads(metadata_path.read_text(encoding="utf-8-sig"))
    sid = metadata.get("session_id", "")
    if not sid or len(sid) > 100 or any(c not in "0123456789abcdefABCDEF-_" for c in sid):
        raise ValueError("Invalid session ID")
    if metadata.get("real_world_capture") is not False or metadata.get("passthrough_api_used") is not False:
        raise ValueError("Only explicitly scene-only recordings are allowed")
    if metadata.get("state") != "recording":
        raise ValueError("Session is not currently recording; start a new Unity recording")
    return path, metadata


class LiveSession:
    def __init__(self, path, metadata, predictor, log_root, idle=25, cooldown=30, clock=time.monotonic):
        self.path, self.sid, self.predictor = path, metadata["session_id"], predictor
        self.clock = clock
        self.agent = Assistant(mode="graph_multimodal", style="companion",
                               idle_seconds=idle, cooldown=cooldown, min_observations=2)
        self.context_policy = ContextPolicy()
        self.offset = 0
        self.partial = b""
        self.pending = []
        self.latest_frame = None
        self.last_request = -1
        self.sequence = 0
        self.run_id = uuid.uuid4().hex
        self.log = Path(log_root) / self.sid
        self.log.mkdir(parents=True, exist_ok=True)
        provenance = json.dumps(
            dict(predictor.provenance, created_utc=time.strftime("%Y-%m-%dT%H:%M:%SZ", time.gmtime()),
                 session_id=self.sid, run_id=self.run_id, idle_seconds=idle, cooldown_seconds=cooldown,
                 minimum_observations=2, max_visual_age_seconds=3,
                 policy_version=POLICY_VERSION, context_source="explicit Unity engine telemetry; not visual recognition",
                 note="Proposed hints; actual display is separately logged by Unity."),
            indent=2)
        (self.log / ("provenance_" + self.run_id + ".json")).write_text(provenance, encoding="utf-8")
        (self.log / "provenance.json").write_text(provenance, encoding="utf-8")

    def ingest(self, now):
        journal = (self.path / "events.jsonl").resolve()
        if journal.parent != self.path:
            raise ValueError("Unsafe journal")
        with journal.open("rb") as stream:
            if journal.stat().st_size < self.offset:
                raise ValueError("Journal was truncated; start a new session")
            stream.seek(self.offset)
            raw = stream.read(2 * 1024 * 1024)
            self.offset += len(raw)
        lines = (self.partial + raw).split(b"\n")
        self.partial = lines.pop()
        if len(self.partial) > 256 * 1024:
            raise ValueError("Oversized event line")
        for line in lines:
            if not line.strip():
                continue
            event = json.loads(line.decode("utf-8-sig"))
            t = event["time_s"]
            if not isinstance(t, (int, float)) or not math.isfinite(t) or t < 0:
                raise ValueError("Invalid event timestamp")
            if event.get("session_id") != self.sid:
                raise ValueError("Mixed session events")
            self.pending.append(event)
        if len(self.pending) > 20000:
            raise ValueError("Event backlog too large")
        self.pending.sort(key=lambda event: event["time_s"])
        future = []
        for event in self.pending:
            if event["time_s"] > now:
                future.append(event)
                continue
            self.agent.event(event)
            # Live action-aware mode may bootstrap authoritative inventory when
            # recording starts mid-game. This does not alter the offline study.
            inventory = event.get("inventory") or {}
            before = (len(self.agent.fragments), len(self.agent.solved))
            if self.agent.uses_actions and not self.agent.context["terminal"]:
                self.agent.fragments.update(set(inventory.get("fragments") or []) & set(self.agent.graph["fragment_ids"]))
                if len(self.agent.fragments) == 10:
                    self.agent.solved.add("collect_fragments")
                if inventory.get("has_final_key") or inventory.get("exit_unlocked"):
                    self.agent.solved.update(("collect_fragments", "take_final_key"))
                if inventory.get("exit_unlocked"):
                    self.agent.solved.add("unlock_red_exit")
                if before != (len(self.agent.fragments), len(self.agent.solved)):
                    self.agent.last_progress = event["time_s"]
            if event["event_type"] == "frame_saved":
                frame = event["frame"]
                if frame["capture_time_s"] <= now:
                    if self.latest_frame is None or frame["capture_time_s"] > self.latest_frame["capture_time_s"]:
                        self.latest_frame = dict(frame, available_time_s=event["time_s"])
        self.pending = future
        # Do not infer or decide while an unread journal backlog exists.
        return self.offset == journal.stat().st_size and not self.partial

    def step(self, request_time, context=None):
        if not isinstance(request_time, (int, float)) or not math.isfinite(request_time) or request_time < 0:
            raise ValueError("Invalid session clock")
        if request_time < self.last_request:
            raise ValueError("Session clock moved backwards")
        self.last_request = request_time
        started = self.clock()
        caught_up = self.ingest(request_time)
        context_tip = self.context_policy.choose(context, self.agent, request_time) if caught_up else None
        accepted_context = clean_context(context, request_time)
        if accepted_context is not None:
            append_json(self.log / "context.jsonl", dict(accepted_context, policy_version=POLICY_VERSION))
        frame = self.latest_frame
        if context_tip is None and caught_up and frame and not any(self.agent.context.values()):
            if frame["frame_id"] not in self.agent.observed_frame_ids and 0 <= request_time - frame["capture_time_s"] <= 3:
                relative = Path(frame["relative_path"])
                path = (self.path / relative).resolve()
                if relative.is_absolute() or len(relative.parts) != 2 or relative.parts[0] != "frames" or path.parent != (self.path / "frames").resolve() or self.path not in path.parents:
                    raise ValueError("Unsafe frame path")
                before = self.clock()
                scores = self.predictor.predict(path)
                available = request_time + self.clock() - started
                observation = dict(frame_id=frame["frame_id"], capture_time_s=frame["capture_time_s"],
                                   available_time_s=available, relative_path=frame["relative_path"],
                                   sha256=hashlib.sha256(path.read_bytes()).hexdigest(), scores=scores,
                                   inference_seconds=self.clock() - before)
                self.agent.observe(observation, available)
                append_json(self.log / "vision.jsonl", observation)
        now = max(request_time + self.clock() - started, self.agent.last_tick)
        if context_tip is not None:
            result = {"time_s": now, "condition": "live_engine_augmented", "style": "companion",
                      "level": 0, "hint": "", "node": None, "frame_id": self.agent.last_frame,
                      "visual_evidence": self.agent.visual.copy(), "fragment_count": len(self.agent.fragments),
                      "reason": "chase_in_progress", "requires_visual": False}
            result.update({key: value for key, value in context_tip.items() if key != "suppress_puzzle"})
            if result["level"]:
                self.agent.last_hint = now
            self.agent.last_tick = now
        elif caught_up:
            result = self.agent.tick(now)
            result.update(hint_kind="puzzle", requires_visual=True, evidence_source="CLIP_and_confirmed_actions_and_graph")
            if result["level"] and result.get("node") == "collect_fragments":
                count = len(self.agent.fragments)
                result["hint"] = str(count) + "/10 fragments collected. " + result["hint"]
                if result["level"] == 3:
                    result["hint"] += " Aim at a fragment within reach and press E to collect it."
        else:
            result = {"time_s": now, "level": 0, "hint": "", "reason": "journal_backlog",
                      "frame_id": "", "fragment_count": len(self.agent.fragments)}
        self.sequence += 1
        result["base_policy_condition"] = result.get("condition", "graph_multimodal")
        result["condition"] = "live_engine_augmented"
        result.update(policy_version=POLICY_VERSION, session_id=self.sid, decision_id=self.sid + "_" + self.run_id + "_" + str(self.sequence), run_id=self.run_id,
                      capture_time_s=self.agent.last_visual if self.agent.last_visual >= 0 else -1,
                      model=self.predictor.provenance["model"],
                      confirmed_key=("take_final_key" in self.agent.solved and "unlock_red_exit" not in self.agent.solved),
                      confirmed_exit=("unlock_red_exit" in self.agent.solved))
        append_json(self.log / "decisions.jsonl", result)
        return result


class Service:
    def __init__(self, root, predictor, idle=25, cooldown=30):
        self.root = Path(root).resolve()
        self.predictor, self.idle, self.cooldown = predictor, idle, cooldown
        self.session = None

    def decide(self, payload):
        path, metadata = checked_session(self.root, payload["session_directory"])
        if self.session is None or self.session.path != path or self.session.sid != metadata["session_id"]:
            self.session = LiveSession(path, metadata, self.predictor, self.root / "LiveAgent",
                                       self.idle, self.cooldown)
        return self.session.step(payload["time_s"], payload.get("context"))


def make_handler(service):
    class Handler(BaseHTTPRequestHandler):
        def reply(self, status, payload):
            raw = json.dumps(payload, ensure_ascii=False, allow_nan=False).encode("utf-8")
            self.send_response(status)
            self.send_header("Content-Type", "application/json; charset=utf-8")
            self.send_header("Content-Length", str(len(raw)))
            self.send_header("Cache-Control", "no-store")
            self.end_headers()
            try:
                self.wfile.write(raw)
            except (BrokenPipeError, ConnectionResetError):
                pass

        def do_GET(self):
            if self.path == "/health":
                self.reply(200, {"status": "ready", "model": service.predictor.provenance["model"],
                                 "scope": "live desktop"})
            else:
                self.reply(404, {"error": "Not found"})

        def do_POST(self):
            if self.path != "/decision":
                self.reply(404, {"error": "Not found"})
                return
            # A local Unity client needs neither CORS nor browser access.
            if self.headers.get("Origin") is not None:
                self.reply(403, {"error": "Browser requests are not accepted"})
                return
            try:
                size = int(self.headers.get("Content-Length", "0"))
                if not 0 < size <= 16384:
                    raise ValueError("Invalid request size")
                self.connection.settimeout(10)
                payload = json.loads(self.rfile.read(size))
                self.reply(200, service.decide(payload))
            except (ValueError, KeyError, OSError, TypeError) as error:
                print("Live agent request rejected:", error, flush=True)
                self.reply(400, {"error": str(error), "level": 0})
            except Exception as error:
                print("Live inference failed:", repr(error), flush=True)
                self.reply(500, {"error": "Inference failed; inspect Python terminal", "level": 0})

        def log_message(self, *_):
            pass
    return Handler


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, required=True, help="Unity persistentDataPath/ResearchData")
    parser.add_argument("--port", type=int, default=8765)
    parser.add_argument("--idle-seconds", type=float, default=25)
    parser.add_argument("--cooldown", type=float, default=30)
    args = parser.parse_args()
    if not 1 <= args.port <= 65535 or not math.isfinite(args.idle_seconds) or args.idle_seconds <= 0 or not math.isfinite(args.cooldown) or args.cooldown < 0:
        parser.error("Invalid port or timing settings")
    print("Loading CLIP once. First run downloads pinned model weights; please wait.", flush=True)
    predictor = LiveClip()
    service = Service(args.root, predictor, args.idle_seconds, args.cooldown)
    with HTTPServer(("127.0.0.1", args.port), make_handler(service)) as server:
        server.timeout = 1
        print("LIVE AGENT READY: http://127.0.0.1:" + str(args.port) + "/health", flush=True)
        print("Root:", service.root, "| model:", predictor.provenance, flush=True)
        try:
            server.serve_forever()
        except KeyboardInterrupt:
            pass


if __name__ == "__main__":
    main()
