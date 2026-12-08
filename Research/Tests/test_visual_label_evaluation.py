"""Synthetic annotation-binding and metric tests; not human study data."""
import sys
import unittest
from pathlib import Path
sys.path.insert(0,str(Path(__file__).parents[1]))
from evaluate_visual_labels import evaluate


def frame(fid, top='painting'):
    return {'frame_id':fid,'capture_time_s':1,'sha256':'digest-'+fid,'scores':{top:0.8,'unclear':0.2}}


def label(fid, labels='painting'):
    return {'frame_id':fid,'capture_time_s':'1','image_sha256':'digest-'+fid,'acceptable_labels':labels,'notes':''}


class VisualLabelTests(unittest.TestCase):
    def test_multiple_acceptable_labels_and_missing_rows(self):
        result,rows=evaluate([frame('a'),frame('b'),frame('c')],
                             [label('a','painting;corridor'),label('b','corridor'),label('c','')])
        self.assertEqual(result['clip_top_candidate_acceptability'],0.5)
        self.assertEqual(result['labelled_frames'],2)
        self.assertEqual(result['unlabelled_rows_excluded'],1)
        self.assertIsNone(result['mobilenet_semantic_score'])
        self.assertEqual(result['descriptive_always_corridor_baseline']['accepted'],2)

    def test_changed_image_hash_rejected(self):
        row=label('a');row['image_sha256']='other'
        with self.assertRaisesRegex(ValueError,'hash mismatch'):evaluate([frame('a')],[row])

    def test_duplicate_or_unknown_annotation_rejected(self):
        for rows in ([label('a'),label('a')],[label('b')]):
            with self.assertRaisesRegex(ValueError,'Duplicate or unknown'):evaluate([frame('a')],rows)

    def test_nonfinite_clock_rejected(self):
        row=label('a');row['capture_time_s']='nan'
        with self.assertRaisesRegex(ValueError,'timestamp mismatch'):evaluate([frame('a')],[row])

    def test_empty_annotation_not_scored_as_failure(self):
        with self.assertRaisesRegex(ValueError,'No labelled frames'):evaluate([frame('a')],[label('a','')])

    def test_unclear_overlap_is_flagged_not_rewritten(self):
        result,rows=evaluate([frame('a')],[label('a','painting;unclear')])
        self.assertEqual(result['clip_accepted_top_candidates'],1)
        self.assertEqual(result['annotation_quality']['unclear_cooccurs_with_specific_labels'],1)
        self.assertIn('unclear',rows[0]['acceptable_labels'])


if __name__=='__main__':unittest.main()
