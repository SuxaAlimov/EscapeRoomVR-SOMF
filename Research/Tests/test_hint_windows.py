"""Synthetic window scoring and matched-input policy tests, not study data."""
import copy
from pathlib import Path
import sys
import unittest
sys.path.insert(0,str(Path(__file__).parents[1]))
from assistant.core import Assistant
from evaluate_hint_windows import evaluate


class HintWindowTests(unittest.TestCase):
    def setUp(self):
        self.summary={'session_id':'synthetic','duration_s':30}
        self.frames=[{'frame_id':'f','sha256':'hash'}]
        self.annotations={'schema':'escape_hint_windows_v1','session_id':'synthetic','duration_s':30,
                          'frame_manifest':[['f','hash']], 'windows':[
                              {'start_s':0.0,'end_s':15.0,'needs_help':True,'acceptable_levels':[1,2]},
                              {'start_s':15.0,'end_s':30.0,'needs_help':False,'acceptable_levels':[0]}]}

    def test_half_open_window_boundary(self):
        result=evaluate([{'time_s':15,'level':1}],self.annotations,self.summary,self.frames)
        self.assertEqual((result['tp'],result['fp'],result['fn'],result['tn']),(0,1,1,0))
        self.assertEqual(result['window_intervention_f1'],0)

    def test_uncertain_window_excluded(self):
        self.annotations['windows'][1].update(needs_help=None,acceptable_levels=[])
        result=evaluate([{'time_s':2,'level':1},{'time_s':16,'level':3}],self.annotations,self.summary,self.frames)
        self.assertEqual(result['assessed_windows'],1)
        self.assertEqual(result['emitted_hints_in_assessed_windows'],1)
        self.assertEqual(result['emitted_level_acceptability'],1)

    def test_no_labels_means_no_metrics(self):
        for row in self.annotations['windows']:row.update(needs_help=None,acceptable_levels=[])
        with self.assertRaisesRegex(ValueError,'No assessed windows'):
            evaluate([],self.annotations,self.summary,self.frames)

    def test_hash_and_boundary_changes_rejected(self):
        for change in ('hash','boundary'):
            annotations=copy.deepcopy(self.annotations)
            if change=='hash':annotations['frame_manifest'][0][1]='changed'
            else:annotations['windows'][0]['end_s']=14
            with self.assertRaises(ValueError):evaluate([],annotations,self.summary,self.frames)

    def test_level_acceptance_is_not_usefulness(self):
        result=evaluate([{'time_s':1,'level':3}],self.annotations,self.summary,self.frames)
        self.assertEqual(result['tp'],1)
        self.assertEqual(result['emitted_level_acceptability'],0)
        self.assertIsNone(result['usefulness_or_spoiler_score'])


class MatchedPolicyTests(unittest.TestCase):
    def agents(self):
        agents=[Assistant(mode=mode,idle_seconds=1,min_observations=2) for mode in ('multimodal_generic','graph_multimodal')]
        for agent in agents:
            agent.event({'time_s':0,'event_type':'key_fragment_collection','item_id':'GoldenPart0','outcome':'success'})
            for t in (2,3):agent.observe({'frame_id':'f'+str(t),'capture_time_s':t,'scores':{'golden_key':1}},t)
        return agents

    def test_common_inputs_progress_and_visual_gates(self):
        generic,graph=self.agents()
        self.assertEqual(generic.fragments,graph.fragments)
        self.assertEqual(generic.visual,graph.visual)
        self.assertEqual(generic.last_progress,graph.last_progress)
        self.assertEqual(generic.tick(3)['level'],1)
        self.assertEqual(graph.tick(3)['reason'],'no_supported_graph_step')

    def test_generic_policy_does_not_reveal_graph_solution(self):
        generic,_=self.agents();decision=generic.tick(3)
        self.assertIsNone(decision['node'])
        self.assertNotIn('ten',decision['hint'])
        self.assertNotIn('red door',decision['hint'])


if __name__=='__main__':unittest.main()
