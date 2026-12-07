"""Synthetic policy/cache tests, not participant or model-accuracy results."""
import hashlib
import json
from pathlib import Path
import sys
import tempfile
import unittest

sys.path.insert(0, str(Path(__file__).parents[1]))
from assistant.core import Assistant, replay
from run_agent import load_evidence


def observation(t, cue='red_door', frame_id=None, available=None):
    return {'frame_id': frame_id or 'f' + str(t), 'capture_time_s': t,
            'available_time_s': t if available is None else available, 'scores': {cue: 1.0}}


class AgentPipelineTests(unittest.TestCase):
    def test_two_distinct_recent_observations_required(self):
        agent = Assistant(mode='graph_multimodal', idle_seconds=1, min_observations=2)
        agent.observe(observation(10), 10)
        self.assertEqual(agent.tick(10)['reason'], 'awaiting_visual_confirmation')
        agent.observe(observation(11), 11)
        decision = agent.tick(11)
        self.assertEqual(decision['node'], 'collect_fragments')
        self.assertEqual(decision['level'], 1)
        self.assertEqual(agent.solved, set())

    def test_duplicate_frame_cannot_confirm_visibility(self):
        agent = Assistant(min_observations=2)
        agent.observe(observation(1), 1)
        with self.assertRaisesRegex(ValueError, 'Duplicate'):
            agent.observe(observation(1), 2)

    def test_long_gap_resets_confirmation(self):
        agent = Assistant(mode='graph_multimodal', idle_seconds=1, min_observations=2)
        agent.observe(observation(1), 1)
        agent.observe(observation(10), 10)
        self.assertEqual(agent.tick(10)['reason'], 'awaiting_visual_confirmation')

    def test_stale_and_unclear_frames_cannot_hint(self):
        agent = Assistant(mode='graph_multimodal', idle_seconds=1, min_observations=2)
        agent.observe(observation(1), 1)
        agent.observe(observation(2), 2)
        self.assertEqual(agent.tick(6)['level'], 0)
        agent.observe(observation(7, 'unclear'), 7)
        self.assertEqual(agent.tick(7)['level'], 0)

    def test_visible_exit_after_collection_still_requires_key(self):
        agent = Assistant(mode='graph_multimodal', idle_seconds=1, min_observations=2)
        for i in range(10):
            agent.event({'time_s': i, 'event_type': 'key_fragment_collection',
                         'item_id': 'GoldenPart' + str(i), 'outcome': 'success'})
        agent.observe(observation(11), 11)
        agent.observe(observation(12), 12)
        self.assertEqual(agent.tick(12)['node'], 'take_final_key')
        self.assertNotIn('unlock_red_exit', agent.solved)

    def test_future_image_availability_not_leaked(self):
        events = [{'time_s': 0, 'event_type': 'session_start'},
                  {'time_s': 30, 'event_type': 'session_end'}]
        decisions, _ = replay(events, [observation(1, available=20)],
                              mode='graph_multimodal', idle_seconds=1)
        self.assertTrue(all(not d['frame_id'] for d in decisions[:20]))
        self.assertTrue(all(d['level'] == 0 for d in decisions))

    def test_terminal_suppresses_even_clear_confirmed_view(self):
        agent = Assistant(mode='graph_multimodal', idle_seconds=1, min_observations=2)
        agent.observe(observation(1), 1)
        agent.observe(observation(2), 2)
        agent.event({'time_s': 2, 'event_type': 'player_death'})
        self.assertEqual(agent.tick(3)['reason'], 'context_suppressed')

    def test_cache_is_bound_to_image_and_availability(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            (root / 'frames').mkdir()
            image = root / 'frames/f.jpg'
            image.write_bytes(b'synthetic image payload; not a JPEG/model test')
            row = observation(1) | {'relative_path': 'frames/f.jpg',
                                   'sha256': hashlib.sha256(image.read_bytes()).hexdigest()}
            events = [{'time_s': 3, 'event_type': 'frame_saved',
                       'frame': {'frame_id': 'f1', 'capture_time_s': 1, 'relative_path': 'frames/f.jpg'}}]
            cache = root / 'cache.jsonl'
            cache.write_text(json.dumps(row) + '\n')
            self.assertEqual(load_evidence(cache, root, events)[0]['available_time_s'], 3)
            image.write_bytes(b'changed')
            with self.assertRaisesRegex(ValueError, 'hash mismatch'):
                load_evidence(cache, root, events)


if __name__ == '__main__':
    unittest.main()
