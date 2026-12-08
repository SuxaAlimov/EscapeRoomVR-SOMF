"""Synthetic comparability guards, not model-accuracy tests."""
import copy
import sys
import unittest
from pathlib import Path

sys.path.insert(0,str(Path(__file__).parents[1]))
from compare_agent_results import compare, MODES


def fixture(model):
    return {'summary': {'vision_model': model,'session_id':'synthetic','duration_s':2,
                        'events':3,'recorded_frames':1,'parameters':{'idle_seconds':25}},
            'frames':[{'frame_id':'synthetic-frame','capture_time_s':1,'available_time_s':1.1,
                       'relative_path':'frames/synthetic.jpg','sha256':'synthetic-digest','scores':{'unclear':1}}],
            'graph':{'nodes':[]}, 'decisions':{mode:[{'time_s':0,'level':0}] for mode in MODES},
            'source_commit':'synthetic','archive_sha256':'synthetic'}


class ResultComparisonTests(unittest.TestCase):
    def setUp(self):
        self.a=fixture('mobilenet_v3_small_recurrence')
        self.b=fixture('openai/clip-vit-base-patch32')

    def test_matching_pair_reports_counts_without_accuracy(self):
        result=compare(self.a,self.b)
        self.assertEqual(len(result['conditions']),10)
        self.assertIsNone(result['accuracy_metrics'])
        self.assertFalse(result['independent_labels'])

    def test_changed_image_is_not_same_input(self):
        self.b['frames'][0]['sha256']='changed'
        with self.assertRaisesRegex(ValueError,'hashes differ'):compare(self.a,self.b)

    def test_changed_policy_is_not_fair_comparison(self):
        self.b['summary']['parameters']['idle_seconds']=5
        with self.assertRaisesRegex(ValueError,'configuration'):compare(self.a,self.b)

    def test_changed_baseline_rejected(self):
        self.b['decisions']['graph_events'][0]['level']=1
        with self.assertRaisesRegex(ValueError,'baseline'):compare(self.a,self.b)

    def test_changed_graph_rejected(self):
        self.b['graph']['nodes']=['changed']
        with self.assertRaisesRegex(ValueError,'graphs differ'):compare(self.a,self.b)


if __name__=='__main__':unittest.main()
