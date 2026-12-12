"""Create aggregate-only help-window metrics from actual developer annotations.

Individual labels/notes and image manifests are not copied into the output.
"""
import argparse
from collections import Counter
import hashlib
import json
from pathlib import Path
from evaluate_hint_windows import evaluate
from compare_agent_results import load_result


def summarize(root, labels_path, mobile=None):
    summary=json.loads((root/'summary.json').read_text())
    frames=[json.loads(line) for line in (root/'vision.jsonl').read_text().splitlines() if line.strip()]
    annotations=json.loads(labels_path.read_text(encoding='utf-8-sig'))
    conditions={}
    for mode in summary['conditions']:
        ds=[json.loads(line) for line in (root/(mode+'.jsonl')).read_text().splitlines() if line.strip()]
        result=evaluate(ds,annotations,summary,frames)
        result.pop('windows')
        result['precision']=result['tp']/(result['tp']+result['fp']) if result['tp']+result['fp'] else None
        result['recall']=result['tp']/(result['tp']+result['fn']) if result['tp']+result['fn'] else None
        conditions[mode]=result
    if mobile:
        baseline=load_result(mobile)
        result=evaluate(baseline['decisions']['graph_multimodal'],annotations,baseline['summary'],baseline['frames'])
        result.pop('windows')
        result['precision']=result['tp']/(result['tp']+result['fp']) if result['tp']+result['fp'] else None
        result['recall']=result['tp']/(result['tp']+result['fn']) if result['tp']+result['fn'] else None
        conditions['mobilenet_graph_multimodal']=result
    assessed=[r for r in annotations['windows'] if type(r.get('needs_help')) is bool]
    no_frames=[]
    for row in assessed:
        if not any(max(row['start_s'],f['capture_time_s'],f.get('available_time_s',f['capture_time_s']))<min(row['end_s'],f['capture_time_s']+3) for f in frames):
            no_frames.append(row)
    return {'evaluation_date':'2026-12-12',
            'scope':'single-developer fixed-window help-opportunity judgement; not actual-player stuck ground truth or a user-benefit study',
            'labels_sha256':hashlib.sha256(labels_path.read_bytes()).hexdigest(),
            'replay_summary_sha256':hashlib.sha256((root/'summary.json').read_bytes()).hexdigest(),
            'annotation_summary':{'total_windows':len(annotations['windows']), 'assessed_windows':len(assessed),
                'help_needed_windows':sum(r['needs_help'] for r in assessed),
                'no_help_windows':sum(not r['needs_help'] for r in assessed),
                'excluded_uncertain_or_unanswered':len(annotations['windows'])-len(assessed),
                'acceptable_level_sets_in_help_windows':dict(Counter(','.join(map(str,sorted(r['acceptable_levels']))) for r in assessed if r['needs_help'])),
                'assessed_windows_without_any_fresh_frame':len(no_frames),
                'no_fresh_frame_label_counts':dict(Counter('help' if r['needs_help'] else 'no_help' for r in no_frames))},
            'conditions':conditions,
            'label_changes':False,
            'limitations':['Help-opportunity judgements alone do not establish actual recorded-player struggle; interpret the annotator notes separately.',
                'One developer had previously seen the demo; hiding predictions during annotation does not create an independent study.',
                'Primary metrics retain labels as supplied, including assessed windows without fresh images; review these labels before a stronger claim.',
                'Inspect the help-positive acceptable-level distribution; narrow level choices do not establish graded-level calibration.',
                'Level scoring uses only emitted hints in assessed windows; excluded windows are not treated as no-help.',
                'No onset timing error, content usefulness, spoiler rate or held-out player/room benefit is measured.']}


def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('--results',type=Path,required=True)
    p.add_argument('--labels',type=Path,required=True)
    p.add_argument('--mobilenet',type=Path)
    p.add_argument('--output',type=Path,required=True)
    a=p.parse_args()
    if a.output.exists():raise ValueError('Choose a new output JSON file')
    result=summarize(a.results,a.labels,a.mobilenet)
    a.output.parent.mkdir(parents=True,exist_ok=True);a.output.write_text(json.dumps(result,indent=2)+'\n')
    print(json.dumps(result,indent=2))


if __name__=='__main__':main()
