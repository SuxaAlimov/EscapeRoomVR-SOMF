"""Synthetic software tests, not model accuracy or participant experiments."""
import sys,unittest,copy
from pathlib import Path
sys.path.insert(0,str(Path(__file__).parents[1]))
from assistant.core import Assistant,load_graph,replay
from evaluate_pilot import evaluate

def event(t,kind,**kw):return dict(time_s=t,event_type=kind,**kw)

class AssistantTests(unittest.TestCase):
 def test_graph_grounded_counts(self):
  g=load_graph();self.assertEqual(len(g['fragment_ids']),10);self.assertFalse(g['grounded_rules']['flashlight_required_for_exit'])
 def test_cannot_skip_key_prerequisite(self):
  a=Assistant(mode='graph_events',idle_seconds=1);self.assertEqual(a.tick(2)['node'],'collect_fragments')
 def test_duplicate_fragment_does_not_reset_progress(self):
  a=Assistant(mode='graph_events');e=event(1,'key_fragment_collection',actor='player',item_id='GoldenPart1',outcome='success')
  a.event(e);a.event(dict(e,time_s=10));self.assertEqual(a.last_progress,1);self.assertEqual(len(a.fragments),1)
 def test_all_fragments_then_final_key(self):
  a=Assistant(mode='graph_events',idle_seconds=1)
  for i in range(10):a.event(event(i,'key_fragment_collection',item_id='GoldenPart'+str(i),outcome='success'))
  self.assertEqual(a.tick(11)['node'],'take_final_key')
 def test_no_inventory_snapshot_or_target_path_leak(self):
  a=Assistant(mode='graph_vision');a.event(event(0,'state_sample',inventory={'fragment_count':10,'has_final_key':True},target_path='GoldenFragment_Hidden'))
  self.assertFalse(a.solved)
 def test_vision_only_does_not_use_actions(self):
  a=Assistant(mode='vision_only');a.event(event(1,'puzzle_interaction',action='unlock_red_exit',outcome='success'));self.assertFalse(a.solved)
 def test_ignores_late_hiding_after_death(self):
  a=Assistant(mode='graph_events',idle_seconds=1);a.event(event(1,'player_death'));a.event(event(1.001,'hiding_entered'))
  self.assertEqual(a.tick(100)['level'],0);self.assertFalse(a.context['hiding']);self.assertTrue(a.warnings)
 def test_menu_suppression(self):
  a=Assistant(mode='graph_events',idle_seconds=1);a.event(event(0,'state_sample',pose={'menu_visible':True}));self.assertEqual(a.tick(100)['level'],0)
 def test_enemy_action_does_not_reset_idle(self):
  a=Assistant(mode='idle_timer',idle_seconds=2);a.event(event(10,'door_interaction',actor='enemy'));self.assertEqual(a.tick(11)['level'],1)
 def test_levels_escalate_with_cooldown(self):
  a=Assistant(mode='graph_events',idle_seconds=1,cooldown=10)
  self.assertEqual(a.tick(2)['level'],1);self.assertEqual(a.tick(3)['level'],0)
  self.assertEqual(a.tick(12)['level'],2);self.assertEqual(a.tick(22)['level'],3)
 def test_no_future_visual(self):
  a=Assistant()
  with self.assertRaises(ValueError):a.observe({'capture_time_s':10,'scores':{'painting':1}},9)
 def test_replay_causal_completion(self):
  ds,_=replay([event(0,'session_start'),event(30,'puzzle_interaction',action='unlock_red_exit',outcome='success'),event(31,'session_end')],mode='graph_events',style='companion')
  self.assertEqual(ds[25]['progress']['unlock_red_exit'],'unknown')
  self.assertEqual(ds[30]['progress']['unlock_red_exit'],'solved')
 def test_reject_empty_annotations(self):
  with self.assertRaises(ValueError):evaluate([],{'status':'UNANNOTATED','rows':[]})
 def test_metrics_only_labelled_rows(self):
  r=evaluate([{'time_s':0,'level':0},{'time_s':1,'level':1}],{'status':'ANNOTATED','rows':[{'time_s':1,'stuck':True,'acceptable_levels':[1]}]})
  self.assertEqual(r['intervention_decision_f1'],1);self.assertEqual(r['unannotated_decisions_excluded'],1)
 def test_fresh_or_unclear_images_do_not_trigger(self):
  a=Assistant(mode='graph_vision',idle_seconds=1)
  a.observe({'frame_id':'f','capture_time_s':10,'scores':{'new_view':1}},10)
  self.assertEqual(a.tick(10)['level'],0)

if __name__=='__main__':unittest.main()
