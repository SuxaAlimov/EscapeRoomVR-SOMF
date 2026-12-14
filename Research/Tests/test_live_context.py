"""Synthetic context-policy regressions; not player studies or CV accuracy."""
import sys
import unittest
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from assistant.core import Assistant
from assistant.live_context import ContextPolicy, clean_context


def context(t, **extra):
    return dict(time_s=t, token='view', target_id='', target_kind='', interact_key='',
                visible_fragment_id='', fragment_picture_id='', visible_fallen_picture_id='',
                hiding_kind='', hiding_key='', chase_active=False, in_reach=False, **extra)


class ContextTests(unittest.TestCase):
    def setUp(self):
        self.policy=ContextPolicy()
        self.agent=Assistant(mode='graph_multimodal',style='companion')

    def test_first_chase_interrupts_without_visual_claim(self):
        c=context(1);c.update(chase_active=True,hiding_kind='barrel',hiding_key='E')
        tip=self.policy.choose(c,self.agent,1)
        self.assertEqual(tip['hint_kind'],'safety')
        self.assertIn('barrel in view',tip['hint'])
        self.assertIn('press E',tip['hint'])
        self.assertFalse(tip['requires_visual'])
        self.assertEqual(tip['evidence_source'],'engine_chase_state')

    def test_no_invented_nearby_hiding_place(self):
        c=context(1);c['chase_active']=True
        tip=self.policy.choose(c,self.agent,1)
        self.assertIn('Look for a barrel or wardrobe',tip['hint'])
        self.assertNotIn('in view',tip['hint'])

    def test_chase_is_not_spammed_and_suppresses_puzzle(self):
        c=context(1);c['chase_active']=True
        self.policy.choose(c,self.agent,1)
        c['time_s']=2
        self.assertTrue(self.policy.choose(c,self.agent,2)['suppress_puzzle'])

    def test_no_hint_in_terminal_menu_hiding_or_forest(self):
        for flag in self.agent.context:
            with self.subTest(flag=flag):
                self.agent.context[flag]=True
                c=context(1);c['chase_active']=True
                self.assertIsNone(self.policy.choose(c,self.agent,1))
                self.agent.context[flag]=False

    def test_interaction_dwell_uses_actual_control_and_range(self):
        c=context(1);c.update(target_id='object1',target_kind='flashlight',interact_key='Q')
        self.assertIsNone(self.policy.choose(c,self.agent,1))
        c['time_s']=3
        tip=self.policy.choose(c,self.agent,3)
        self.assertIn('Move closer',tip['hint'])
        self.assertIn('Press Q',tip['hint'])
        self.assertNotIn('Press E',tip['hint'])

    def test_one_tip_per_target_range_state(self):
        c=context(1);c.update(target_id='object1',target_kind='fragment',interact_key='E')
        self.policy.choose(c,self.agent,1);c['time_s']=3
        self.policy.choose(c,self.agent,3);c['time_s']=20
        self.assertIsNone(self.policy.choose(c,self.agent,20))
        c.update(time_s=21,in_reach=True)
        tip=self.policy.choose(c,self.agent,21)
        self.assertNotIn('Move closer',tip['hint'])

    def test_never_claim_unobserved_hidden_fragment(self):
        c=context(1);c['visible_fallen_picture_id']='picture1'
        self.policy.choose(c,self.agent,1)
        tip=self.policy.choose(context(10),self.agent,10)
        self.assertIn('If you have not checked',tip['hint'])
        self.assertIn('does not guarantee',tip['hint'])
        self.assertNotIn('not in your inventory yet',tip['hint'])

    def test_specific_memory_requires_seen_fragment(self):
        c=context(1);c.update(visible_fragment_id='GoldenPart2',fragment_picture_id='picture1')
        self.policy.choose(c,self.agent,1)
        tip=self.policy.choose(context(10),self.agent,10)
        self.assertEqual(tip['hint_item_id'],'GoldenPart2')
        self.assertEqual(tip['evidence_source'],'remembered_camera_visibility_and_inventory')
        self.assertIn('not in your inventory yet',tip['hint'])

    def test_collected_fragment_and_its_picture_are_not_suggested(self):
        c=context(1);c.update(visible_fragment_id='GoldenPart2',fragment_picture_id='picture1',visible_fallen_picture_id='picture1')
        self.policy.choose(c,self.agent,1)
        self.agent.fragments.add('GoldenPart2')
        self.assertIsNone(self.policy.choose(context(10),self.agent,10))

    def test_ten_fragments_end_collection_memory(self):
        c=context(1);c['visible_fallen_picture_id']='picture1'
        self.policy.choose(c,self.agent,1)
        self.agent.solved.add('collect_fragments')
        self.assertIsNone(self.policy.choose(context(10),self.agent,10))

    def test_no_context_no_omniscient_hint(self):
        self.assertIsNone(self.policy.choose(None,self.agent,100))
        self.assertIsNone(self.policy.choose(context(100),self.agent,100))

    def test_stale_future_and_nonfinite_context_ignored(self):
        for stamp in (0,11,float('nan'),float('inf')):
            c=context(stamp);c['chase_active']=True
            self.assertIsNone(clean_context(c,10))

    def test_memory_expires(self):
        c=context(1);c.update(visible_fragment_id='GoldenPart2',fragment_picture_id='picture1')
        self.policy.choose(c,self.agent,1)
        self.assertIsNone(self.policy.choose(context(130),self.agent,130))

    def test_focus_changes_restart_dwell(self):
        c=context(1);c.update(target_id='a',target_kind='door',interact_key='E')
        self.policy.choose(c,self.agent,1)
        c.update(time_s=4,target_id='b')
        self.assertIsNone(self.policy.choose(c,self.agent,4))

    def test_context_is_cleared_for_new_session(self):
        c=context(1);c.update(visible_fragment_id='GoldenPart2',fragment_picture_id='picture1')
        self.policy.choose(c,self.agent,1)
        self.assertIsNone(ContextPolicy().choose(context(20),self.agent,20))

if __name__=='__main__':unittest.main()
