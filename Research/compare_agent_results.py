"""Audit two saved agent result ZIPs; never execute uploaded HTML/code.

python Research/compare_agent_results.py --mobilenet MOBILE.zip --clip CLIP.zip --output NEW_DIR
Counts describe policy behaviour, not recognition accuracy or hint usefulness.
"""
import argparse
from collections import Counter
import csv
import hashlib
import json
from pathlib import Path
import zipfile

MODES = ('idle_timer', 'graph_events', 'vision_only', 'graph_vision', 'graph_multimodal')


def load_result(path):
    with zipfile.ZipFile(path) as archive:
        if len(archive.infolist()) > 500 or sum(i.file_size for i in archive.infolist()) > 100_000_000:
            raise ValueError('Unexpected archive size')
        if len(set(archive.namelist())) != len(archive.namelist()):
            raise ValueError('Duplicate ZIP members')
        def read(name):
            return archive.read(name).decode('utf-8-sig')
        def lines(name):
            return [json.loads(line) for line in read(name).splitlines() if line.strip()]
        result = {'summary': json.loads(read('summary.json')),
                  'provenance': json.loads(read('vision.provenance.json')),
                  'graph': json.loads(read('puzzle_graph.json')),
                  'frames': lines('vision.jsonl'),
                  'decisions': {mode: lines(mode + '.jsonl') for mode in MODES},
                  'source_commit': read('source_commit.txt').strip(),
                  'archive_sha256': hashlib.sha256(Path(path).read_bytes()).hexdigest()}
    frames = result['frames']
    if len({r['frame_id'] for r in frames}) != len(frames):
        raise ValueError('Duplicate frame IDs')
    if len(frames) != result['summary']['processed_frames']:
        raise ValueError('Processed-frame count mismatch')
    for mode, decisions in result['decisions'].items():
        times = [d['time_s'] for d in decisions]
        if times != sorted(set(times)):
            raise ValueError('Invalid decision clocks')
        if sum(d['level'] > 0 for d in decisions) != result['summary']['conditions'][mode]['hints']:
            raise ValueError('Hint count mismatch')
    return result


def compare(first, second):
    if first['summary']['vision_model']!='mobilenet_v3_small_recurrence' or second['summary']['vision_model']!='openai/clip-vit-base-patch32':
        raise ValueError('Expected MobileNet recurrence first and CLIP second')
    for key in ('session_id', 'duration_s', 'events', 'recorded_frames', 'parameters'):
        if first['summary'][key] != second['summary'][key]:
            raise ValueError('Incomparable session/configuration: ' + key)
    fields = ('frame_id', 'capture_time_s', 'available_time_s', 'relative_path', 'sha256')
    manifest = lambda r: [{k: f[k] for k in fields} for f in r['frames']]
    if manifest(first) != manifest(second):
        raise ValueError('Visual frame identities, clocks or image hashes differ')
    if first['graph'] != second['graph']:
        raise ValueError('Puzzle graphs differ')
    for mode in ('idle_timer', 'graph_events'):
        if first['decisions'][mode] != second['decisions'][mode]:
            raise ValueError('Non-visual baseline changed: ' + mode)
    rows = []
    for name, result in (('MobileNetV3', first), ('CLIP', second)):
        for mode in MODES:
            ds = result['decisions'][mode]
            hints = [d for d in ds if d['level']]
            rows.append({'model': name, 'condition': mode, 'hints': len(hints),
                         **{'level_' + str(level): sum(d['level'] == level for d in hints) for level in (1, 2, 3)},
                         'times_s': [d['time_s'] for d in hints]})
    models = {}
    for name, result in (('MobileNetV3', first), ('CLIP', second)):
        top = Counter(max(f['scores'], key=f['scores'].get) for f in result['frames'])
        hints = [d for d in result['decisions']['graph_multimodal'] if d['level']]
        models[name] = {'model': result['summary']['vision_model'], 'source_commit': result['source_commit'],
                        'archive_sha256': result['archive_sha256'], 'top_candidate_counts': dict(top),
                        'multimodal_hint_cues': dict(Counter(c for d in hints for c in d['visual_evidence'])),
                        'multimodal_hints': [{k: d[k] for k in ('time_s', 'level', 'node', 'fragment_count', 'visual_evidence')} for d in hints]}
    return {'comparison_date': '2026-12-08', 'scope': 'one-session offline feasibility comparison; not an accuracy/benefit study',
            'checks': {'same_session_and_parameters': True, 'same_frame_manifest_and_sha256': True,
                       'same_graph': True, 'identical_nonvisual_baselines': True},
            'duration_s': first['summary']['duration_s'], 'events': first['summary']['events'],
            'processed_frames_per_model': len(first['frames']), 'conditions': rows, 'models': models,
            'independent_labels': False, 'accuracy_metrics': None,
            'interpretation': 'More hints is not evidence of better recognition or assistance. Inspect multimodal_hint_cues and independently annotate the visual observations.'}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--mobilenet', type=Path, required=True)
    parser.add_argument('--clip', type=Path, required=True)
    parser.add_argument('--output', type=Path, required=True)
    args = parser.parse_args()
    output = args.output
    if output.exists() and any(output.iterdir()):
        raise ValueError('Choose a new empty output directory')
    data = compare(load_result(args.mobilenet), load_result(args.clip))
    output.mkdir(parents=True, exist_ok=True)
    (output / 'comparison.json').write_text(json.dumps(data, indent=2) + '\n')
    with (output / 'hint_counts.csv').open('w', newline='') as stream:
        writer = csv.DictWriter(stream, fieldnames=list(data['conditions'][0]))
        writer.writeheader()
        writer.writerows(data['conditions'])
    print(json.dumps(data, indent=2))


if __name__ == '__main__':
    main()
