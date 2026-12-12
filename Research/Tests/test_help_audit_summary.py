"""Synthetic summary/coverage/privacy tests; not participant annotations."""
import json
from pathlib import Path
import sys
import tempfile
import unittest
sys.path.insert(0,str(Path(__file__).parents[1]))
from summarize_help_audit import summarize


class HelpSummaryTests(unittest.TestCase):
    def test_aggregates_preserve_counts_but_omit_private_annotations(self):
        with tempfile.TemporaryDirectory() as tmp:
            root=Path(tmp)
            summary={'session_id':'synthetic','duration_s':30,'conditions':{'graph_multimodal':{}}}
            frames=[{'frame_id':'f','sha256':'synthetic-hash','capture_time_s':1,'available_time_s':1.1}]
            labels={'schema':'escape_hint_windows_v1','session_id':'synthetic','duration_s':30,'frame_manifest':[['f','synthetic-hash']],
                    'windows':[{'start_s':0,'end_s':15,'needs_help':True,'acceptable_levels':[1],'notes':'PRIVATE_NOTE'},
                               {'start_s':15,'end_s':30,'needs_help':False,'acceptable_levels':[0],'notes':''}]}
            (root/'summary.json').write_text(json.dumps(summary))
            (root/'vision.jsonl').write_text(json.dumps(frames[0])+'\n')
            (root/'graph_multimodal.jsonl').write_text(json.dumps({'time_s':2,'level':1})+'\n'+json.dumps({'time_s':16,'level':3})+'\n')
            path=root/'labels.json';path.write_text(json.dumps(labels))
            result=summarize(root,path)
            metrics=result['conditions']['graph_multimodal']
            self.assertEqual((metrics['tp'],metrics['fp'],metrics['fn'],metrics['tn']),(1,1,0,0))
            self.assertEqual(result['annotation_summary']['assessed_windows_without_any_fresh_frame'],1)
            self.assertEqual(result['annotation_summary']['no_fresh_frame_label_counts'],{'no_help':1})
            text=json.dumps(result)
            self.assertNotIn('PRIVATE_NOTE',text)
            self.assertNotIn('synthetic-hash',text)
            self.assertNotIn('windows',metrics)


if __name__=='__main__':unittest.main()
