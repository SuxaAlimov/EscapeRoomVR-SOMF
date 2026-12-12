"""Offline visual hint agent. No API key, Unity changes, or headset inference.

python Research/run_agent.py --session SESSION.zip --output ResearchData/agent
Default features uses verified MobileNet recurrence; it does not recognize
objects. Explicit --engine clip requires public model download/cache.
"""
import argparse
import hashlib
import json
import tempfile
from pathlib import Path

from assistant.core import frame_manifest, load_graph, read_events, replay
from assistant.report import write_agent_report
from extract_session import extract
from validate_session import validate


def load_evidence(path, session, events):
    """Bind cached observations to this recording; reject altered/future clocks."""
    rows = [json.loads(line) for line in Path(path).read_text().splitlines() if line.strip()]
    frames = {f['frame_id']: f for f in frame_manifest(events)}
    seen = set()
    for row in rows:
        frame = frames[row['frame_id']]
        if row['frame_id'] in seen:
            raise ValueError('Duplicate cached frame')
        seen.add(row['frame_id'])
        if row['relative_path'] != frame['relative_path'] or row['capture_time_s'] != frame['capture_time_s']:
            raise ValueError('Evidence belongs to a different frame')
        if row['sha256'] != hashlib.sha256((session / frame['relative_path']).read_bytes()).hexdigest():
            raise ValueError('Evidence image hash mismatch')
        row['available_time_s'] = max(row.get('available_time_s', 0), frame['available_time_s'])
    if not rows:
        raise ValueError('Empty visual evidence')
    return rows


def run(session, output, engine='features', evidence_path=None, idle_seconds=25, cooldown=30):
    session, output = Path(session).resolve(), Path(output).resolve()
    if session == output or session in output.parents:
        raise ValueError('Output must be outside the source recording')
    # Refuse a mixed/stale result directory from a previous model/session.
    if output.exists() and any(output.iterdir()):
        raise ValueError('Choose a new empty output directory')
    if idle_seconds <= 0 or cooldown < 0:
        raise ValueError('Invalid timing configuration')
    metadata, _ = validate(session)
    validation = {'state': metadata['state'], 'timestamps_and_frame_references': 'checked',
                  'frames_failed': metadata['frames_failed'], 'writes_rejected': metadata['writes_rejected']}
    events = read_events(session / 'events.jsonl')
    output.mkdir(parents=True, exist_ok=True)
    if evidence_path:
        evidence = load_evidence(evidence_path, session, events)
        provenance_path = Path(evidence_path).with_suffix('.provenance.json')
        provenance = json.loads(provenance_path.read_text()) if provenance_path.exists() else {'engine': 'external_cache', 'model': 'unverified cache; inspect evidence origin'}
        provenance['cache_verified_against_session_images'] = True
    else:
        if engine == 'clip':
            from assistant.vision import infer
        elif engine == 'features':
            from assistant.features import infer
        else:
            raise ValueError('Unknown visual engine')
        evidence = infer(session, events, output / 'vision.jsonl')
        provenance = json.loads((output / 'vision.provenance.json').read_text())
    (output / 'vision.jsonl').write_text(''.join(json.dumps(e) + '\n' for e in evidence))
    (output / 'vision.provenance.json').write_text(json.dumps(provenance, indent=2))
    graph = load_graph()
    results = {}
    warnings = {}
    for mode in ('idle_timer', 'graph_events', 'vision_only', 'graph_vision', 'multimodal_generic', 'graph_multimodal'):
        decisions, notes = replay(events, evidence, mode=mode, style='companion',
                                  idle_seconds=idle_seconds, cooldown=cooldown, min_observations=2)
        results[mode] = decisions
        warnings[mode] = sorted(set(notes))
        (output / (mode + '.jsonl')).write_text(''.join(json.dumps(d) + '\n' for d in decisions))
    hints = [d for d in results['graph_multimodal'] if d['level']]
    (output / 'hints.jsonl').write_text(''.join(json.dumps(d) + '\n' for d in hints))
    summary = {
        'implementation_date': '2026-12-07', 'scope': 'offline replay on the recording clock; not a live VR agent',
        'session_id': json.loads((session / 'session_metadata.json').read_text(encoding='utf-8-sig'))['session_id'],
        'duration_s': events[-1]['time_s'], 'events': len(events),
        'recorded_frames': len(frame_manifest(events)), 'processed_frames': len(evidence),
        'vision_model': provenance.get('model', provenance.get('engine')),
        'parameters': {'idle_seconds': idle_seconds, 'cooldown_seconds': cooldown, 'minimum_consecutive_visual_observations': 2, 'max_visual_age_seconds': 3},
        'conditions': {mode: {'hints': sum(d['level'] > 0 for d in ds),
                              'levels': {str(level): sum(d['level'] == level for d in ds) for level in (1, 2, 3)},
                              'warnings': warnings[mode]} for mode, ds in results.items()},
        'validation': validation, 'accuracy_metrics': None,
        'limitations': ['CLIP similarities are closed-set matches, not calibrated probabilities or object localization.',
                        'MobileNet features, when selected, measure recurrence only.',
                        'Completion uses explicit successful action events in action-aware conditions; image visibility does not prove collection or notice.',
                        'Timing and visual gates are uncalibrated engineering defaults.',
                        'No independent stuck-state labels, hint-usefulness study or headset latency measurements.',
                        'Forest/vehicle ending is outside this house-puzzle graph; hints are suppressed there.']}
    (output / 'summary.json').write_text(json.dumps(summary, indent=2))
    (output / 'puzzle_graph.json').write_text(json.dumps(graph, indent=2))
    (output / 'annotation_template.json').write_text(json.dumps({
        'status': 'UNANNOTATED', 'instructions': 'Label decision times independently of predictions. Each row: time_s, stuck (boolean), acceptable_levels (list of integers 0..3). Use evaluate_pilot.py.', 'rows': []}, indent=2))
    write_agent_report(session, output, events, evidence, results, graph, summary)
    print(json.dumps(summary, indent=2))
    print('OPEN IN A BROWSER:', output / 'agent.html')
    return summary


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--session', type=Path, required=True, help='Session directory or ZIP')
    parser.add_argument('--output', type=Path, required=True, help='New empty results directory')
    parser.add_argument('--engine', choices=['clip', 'features'], default='features')
    parser.add_argument('--evidence', type=Path, help='Explicit cached evidence; image hashes checked')
    parser.add_argument('--idle-seconds', type=float, default=25)
    parser.add_argument('--cooldown', type=float, default=30)
    args = parser.parse_args()
    with tempfile.TemporaryDirectory(prefix='escape-agent-') as temp:
        session = extract(args.session, temp) if args.session.is_file() else args.session
        run(session, args.output, args.engine, args.evidence, args.idle_seconds, args.cooldown)


if __name__ == '__main__':
    main()
