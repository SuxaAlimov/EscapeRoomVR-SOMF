"""Synthetic bridge tests, not a CLIP accuracy or Unity play test."""
import json
from pathlib import Path
import sys
import tempfile
import threading
import unittest
from http.server import HTTPServer
from urllib.request import Request, urlopen
from urllib.error import HTTPError
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from live_agent_server import LiveSession, Service, checked_session, make_handler


class FakeClock:
    def __init__(self):
        self.value = 0
    def __call__(self):
        return self.value


class StubVision:
    provenance = {"model": "SYNTHETIC_TEST_DOUBLE"}
    def __init__(self, clock):
        self.clock, self.calls, self.latency = clock, 0, 0
    def predict(self, path):
        self.calls += 1
        self.clock.value += self.latency
        return {"corridor": .95, "unclear": .05}


class LiveTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.path = self.root / "session_test_abcdef"
        (self.path / "frames").mkdir(parents=True)
        self.meta = {"session_id": "abcdef", "state": "recording",
                     "real_world_capture": False, "passthrough_api_used": False}
        (self.path / "session_metadata.json").write_text(json.dumps(self.meta))
        (self.path / "events.jsonl").write_text("")
        self.clock = FakeClock()
        self.model = StubVision(self.clock)
        self.live = LiveSession(self.path, self.meta, self.model, self.root / "logs", clock=self.clock)

    def event(self, t, kind, **kwargs):
        event = dict(session_id="abcdef", time_s=t, event_type=kind, **kwargs)
        with (self.path / "events.jsonl").open("a") as stream:
            stream.write(json.dumps(event) + "\n")

    def frame(self, t, fid=None):
        fid = fid or "f" + str(t)
        relative = "frames/" + fid + ".jpg"
        (self.path / relative).write_bytes(b"synthetic image; stub only")
        self.event(t, "frame_saved", frame=dict(frame_id=fid, capture_time_s=t,
                   relative_path=relative, width=512, height=288))

    def ready(self):
        self.frame(26)
        self.assertEqual(self.live.step(26)["level"], 0)
        self.frame(27)
        return self.live.step(27)

    def test_two_new_frames_then_real_policy_l1(self):
        result = self.ready()
        self.assertEqual(result["level"], 1)
        self.assertEqual(result["node"], "collect_fragments")
        self.assertEqual(self.model.calls, 2)
        self.assertEqual(result["model"], "SYNTHETIC_TEST_DOUBLE")
        self.assertTrue((self.live.log / "vision.jsonl").exists())

    def test_repeated_poll_is_not_new_visual_observation(self):
        self.frame(26)
        self.live.step(26)
        self.assertEqual(self.live.step(27)["level"], 0)
        self.assertEqual(self.model.calls, 1)

    def test_progress_and_duplicates(self):
        self.event(25, "inventory_changed", action="add_fragment",
                   item_id="GoldenPart0", outcome="success")
        self.event(26, "key_fragment_collection", item_id="GoldenPart0", outcome="success")
        result = self.ready()
        self.assertEqual(result["fragment_count"], 1)
        self.assertEqual(result["level"], 0)
        self.assertEqual(self.live.agent.last_progress, 25)

    def test_menu_is_silent(self):
        self.event(0, "state_sample", pose={"menu_visible": True})
        self.frame(26)
        result = self.live.step(26)
        self.assertEqual(result["reason"], "context_suppressed")
        self.assertEqual(self.model.calls, 0)

    def test_terminal_and_forest_suppression(self):
        for kind in ("player_death", "maze_exit"):
            with self.subTest(kind=kind):
                agent = LiveSession(self.path, self.meta, self.model,
                                    self.root / ("logs_" + kind), clock=self.clock)
                self.event(0, kind)
                self.assertEqual(agent.step(100)["reason"], "context_suppressed")

    def test_slow_inference_cannot_emit_stale_hint(self):
        self.frame(26)
        self.live.step(26)
        self.frame(27)
        self.model.latency = 4
        result = self.live.step(27)
        self.assertEqual(result["level"], 0)
        self.assertEqual(result["reason"], "uncertain_or_missing_visual_evidence")

    def test_future_events_wait_for_session_clock(self):
        self.event(40, "player_death")
        self.assertFalse(self.live.step(20)["reason"] == "context_suppressed")
        self.assertEqual(self.live.step(40)["reason"], "context_suppressed")

    def test_backwards_and_nonfinite_clock_rejected(self):
        self.live.step(10)
        for t in (9, float("nan"), float("inf"), -1):
            with self.assertRaises(ValueError):
                self.live.step(t)

    def test_partial_json_line_is_retained_without_decision(self):
        self.frame(26)
        with (self.path / "events.jsonl").open("ab") as stream:
            stream.write(b'{"session_id":')
        self.assertEqual(self.live.step(26)["reason"], "journal_backlog")
        with (self.path / "events.jsonl").open("ab") as stream:
            stream.write(b'"abcdef","time_s":27,"event_type":"state_sample"}\n')
        self.assertNotEqual(self.live.step(27)["reason"], "journal_backlog")

    def test_root_and_passthrough_rejected(self):
        with self.assertRaises(ValueError):
            checked_session(self.root / "other", self.path)
        self.meta["real_world_capture"] = True
        (self.path / "session_metadata.json").write_text(json.dumps(self.meta))
        with self.assertRaises(ValueError):
            checked_session(self.root, self.path)

    def test_bootstrap_live_inventory_without_replaying_old_actions(self):
        self.event(0, "session_start", inventory={"fragments": ["GoldenPart2", "GoldenPart4"],
                   "has_final_key": False, "exit_unlocked": False})
        result = self.live.step(0)
        self.assertEqual(result["fragment_count"], 2)
        self.assertFalse(result["confirmed_key"])

    def test_closed_recording_rejected(self):
        self.meta["state"] = "closed"
        (self.path / "session_metadata.json").write_text(json.dumps(self.meta))
        with self.assertRaises(ValueError):
            checked_session(self.root, self.path)

    def test_frame_traversal_rejected(self):
        self.event(26, "frame_saved", frame=dict(frame_id="bad", capture_time_s=26,
                   relative_path="../outside.jpg"))
        with self.assertRaises(ValueError):
            self.live.step(26)

    def test_server_restart_has_unique_decision_ids_and_preserves_provenance(self):
        first = self.live.step(0)
        restarted = LiveSession(self.path, self.meta, self.model, self.root / "logs", clock=self.clock)
        second = restarted.step(0)
        self.assertNotEqual(first["decision_id"], second["decision_id"])
        self.assertEqual(len(list(self.live.log.glob("provenance_*.json"))), 2)

    def test_session_switch_clears_progress(self):
        service = Service(self.root, self.model)
        self.event(1, "inventory_changed", action="add_fragment",
                   item_id="GoldenPart0", outcome="success")
        service.decide({"session_directory": str(self.path), "time_s": 2})
        other = self.root / "session_other_abc123"
        other.mkdir()
        (other / "session_metadata.json").write_text(json.dumps(dict(self.meta, session_id="abc123")))
        (other / "events.jsonl").write_text("")
        result = service.decide({"session_directory": str(other), "time_s": 0})
        self.assertEqual(result["fragment_count"], 0)
        self.assertEqual(result["session_id"], "abc123")

    def test_live_chase_safety_is_labelled_engine_telemetry(self):
        context = {"time_s": 0, "token": "chase", "chase_active": True}
        result = self.live.step(0, context)
        self.assertEqual(result["hint_kind"], "safety")
        self.assertFalse(result["requires_visual"])
        self.assertEqual(self.model.calls, 0)
        self.assertEqual(result["evidence_source"], "engine_chase_state")
        self.assertTrue((self.live.log / "context.jsonl").exists())

    def test_live_interaction_tip_without_fake_clip_frame(self):
        context = {"time_s": 0, "token": "fragment", "target_id": "a",
                   "target_kind": "fragment", "interact_key": "E", "in_reach": True}
        self.live.step(0, context)
        context["time_s"] = 2
        result = self.live.step(2, context)
        self.assertEqual(result["hint_kind"], "interaction")
        self.assertIn("Press E", result["hint"])
        self.assertEqual(result["frame_id"], "")
        self.assertFalse(result["requires_visual"])

    def test_server_chase_blocks_puzzle_until_chase_ends(self):
        c = {"time_s": 26, "token": "chase", "chase_active": True}
        self.frame(26)
        self.live.step(26, c)
        c["time_s"] = 27
        self.frame(27)
        result = self.live.step(27, c)
        self.assertEqual(result["level"], 0)
        self.assertEqual(result["reason"], "chase_in_progress")
        self.assertEqual(self.model.calls, 0)

    def test_http_health_decision_and_origin_rejection(self):
        service = Service(self.root, self.model)
        server = HTTPServer(("127.0.0.1", 0), make_handler(service))
        thread = threading.Thread(target=server.serve_forever, daemon=True)
        thread.start()
        try:
            base = "http://127.0.0.1:" + str(server.server_port)
            with urlopen(base + "/health", timeout=5) as response:
                self.assertEqual(json.load(response)["status"], "ready")
            body = json.dumps({"session_directory": str(self.path), "time_s": 0}).encode()
            with urlopen(Request(base + "/decision", body, {"Content-Type": "application/json"}), timeout=5) as response:
                self.assertEqual(json.load(response)["level"], 0)
            with self.assertRaises(HTTPError) as caught:
                urlopen(Request(base + "/decision", body, {"Origin": "https://example.org"}), timeout=5)
            self.assertEqual(caught.exception.code, 403)
        finally:
            server.shutdown()
            server.server_close()
            thread.join(timeout=5)


if __name__ == "__main__":
    unittest.main()
