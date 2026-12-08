"""Score a developer's multi-label visual audit against saved CLIP outputs.

This is top-candidate acceptability on labelled frames, not detection recall,
stuck-state accuracy or hint usefulness. MobileNet recurrence labels are not
semantic classes and must not be scored against these annotations.
"""
import argparse
from collections import Counter
import csv
import hashlib
import json
import math
from pathlib import Path
from compare_agent_results import load_result

LABELS = {'corridor','flashlight','flashlight_beam','key_fragment','golden_key',
          'red_door','painting','wardrobe','forest','car_key','unclear','piano','door','other'}


def evaluate(frames, annotations):
    index = {f['frame_id']: f for f in frames}
    if len(index) != len(frames):
        raise ValueError('Duplicate inference frame IDs')
    seen = set()
    reviewed = []
    support = Counter()
    unclear_overlap = 0
    for row in annotations:
        fid = row['frame_id']
        if fid in seen or fid not in index:
            raise ValueError('Duplicate or unknown annotation frame')
        seen.add(fid)
        frame = index[fid]
        time_s = float(row['capture_time_s'])
        if not math.isfinite(time_s) or abs(time_s-frame['capture_time_s']) > 1e-6:
            raise ValueError('Annotation timestamp mismatch')
        if row['image_sha256'] != frame['sha256']:
            raise ValueError('Annotation image hash mismatch')
        labels = set(x.strip() for x in row['acceptable_labels'].split(';') if x.strip())
        if not labels <= LABELS:
            raise ValueError('Unknown human annotation label')
        if not labels:
            continue  # Missing labels are not negative examples.
        support.update(labels)
        unclear_overlap += 'unclear' in labels and len(labels) > 1
        scores = frame['scores']
        if not scores or any(not math.isfinite(s) or not 0 <= s <= 1 for s in scores.values()):
            raise ValueError('Invalid model scores')
        top = max(scores, key=scores.get)
        reviewed.append({'frame_id': fid, 'capture_time_s': time_s,
                         'acceptable_labels': ';'.join(sorted(labels)), 'top_candidate': top,
                         'relative_score': scores[top], 'top_candidate_accepted': top in labels,
                         'always_corridor_accepted': 'corridor' in labels,
                         'notes': row.get('notes', '')})
    if not reviewed:
        raise ValueError('No labelled frames; no metric can be calculated')
    count = len(reviewed)
    matches = sum(r['top_candidate_accepted'] for r in reviewed)
    baseline = sum(r['always_corridor_accepted'] for r in reviewed)
    summary = {
        'evaluation_date': '2026-12-08',
        'metric': 'top-1 candidate is included in developer-provided acceptable-label set',
        'scope': 'preliminary developer visual audit of one recorded session; not an independent study',
        'annotation_rows': len(annotations), 'labelled_frames': count,
        'unlabelled_rows_excluded': len(annotations)-count,
        'clip_accepted_top_candidates': matches, 'clip_top_candidate_acceptability': matches/count,
        'descriptive_always_corridor_baseline': {'accepted': baseline, 'frames': count, 'rate': baseline/count,
                                               'status': 'post-hoc descriptive reference, not a preregistered experiment'},
        'accepted_count_difference_from_baseline': matches-baseline,
        'human_label_support': dict(support),
        'top_candidate_counts': dict(Counter(r['top_candidate'] for r in reviewed)),
        'accepted_top_candidate_counts': dict(Counter(r['top_candidate'] for r in reviewed if r['top_candidate_accepted'])),
        'annotation_quality': {'unclear_cooccurs_with_specific_labels': unclear_overlap,
                               'labels_altered_or_automatically_completed': False},
        'mobilenet_semantic_score': None,
        'mobilenet_semantic_score_reason': 'Recurrence/new-view labels do not describe object classes.',
        'stuck_state_metrics': None, 'hint_usefulness_metrics': None,
        'limitations': ['20 frame indices were selected uniformly from one session, not a balanced or held-out test set.',
                        'One developer supplied multi-label descriptions after previously viewing the demonstration.',
                        'Omitted but actually visible context can count a broad prediction as a mismatch.',
                        'Labels are used exactly as supplied; an unclear/specific-label overlap is flagged, not silently removed.',
                        'This measures agreement with acceptable descriptions, not detection recall, calibrated confidence or causal graph benefit.']}
    return summary, reviewed


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--results', required=True, type=Path, help='CLIP agent result ZIP')
    parser.add_argument('--labels', required=True, type=Path, help='visual_labels_20.csv')
    parser.add_argument('--output', required=True, type=Path, help='New empty directory')
    args = parser.parse_args()
    if args.output.exists() and any(args.output.iterdir()):
        raise ValueError('Choose a new empty output directory')
    result = load_result(args.results)
    if result['summary']['vision_model'] != 'openai/clip-vit-base-patch32':
        raise ValueError('This visual-label evaluator requires semantic CLIP outputs, not recurrence features')
    with args.labels.open(encoding='utf-8-sig', newline='') as stream:
        annotations = list(csv.DictReader(stream))
    summary, reviewed = evaluate(result['frames'], annotations)
    frames = result['frames']
    n = min(20, len(frames))
    expected = [frames[round(i*(len(frames)-1)/(n-1)) if n > 1 else 0]['frame_id'] for i in range(n)]
    summary.update({'matches_review_tool_uniform_selection': [r['frame_id'] for r in annotations] == expected,
                    'labels_sha256': hashlib.sha256(args.labels.read_bytes()).hexdigest(),
                    'result_archive_sha256': result['archive_sha256'],
                    'source_commit': result['source_commit'], 'model': result['summary']['vision_model']})
    args.output.mkdir(parents=True, exist_ok=True)
    (args.output/'visual_metrics.json').write_text(json.dumps(summary, indent=2)+'\n')
    with (args.output/'frame_review.csv').open('w', encoding='utf-8-sig', newline='') as stream:
        writer = csv.DictWriter(stream, fieldnames=list(reviewed[0]))
        writer.writeheader()
        writer.writerows(reviewed)
    print(json.dumps(summary, indent=2))


if __name__ == '__main__':
    main()
