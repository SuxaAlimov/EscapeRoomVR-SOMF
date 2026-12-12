"""Evaluate human help-need labels on fixed time windows, not single frames.

This is a window-level pilot metric. It does not estimate help-onset timing,
prove stuck-state accuracy on unseen players, or measure benefit to players.
"""
import argparse
import hashlib
import json
import math
from pathlib import Path


def evaluate(decisions, annotations, summary, frames):
    if annotations.get('schema') != 'escape_hint_windows_v1':
        raise ValueError('Expected help-window annotations, not visual object labels')
    if annotations.get('session_id') != summary['session_id'] or not math.isclose(annotations.get('duration_s',-1),summary['duration_s'],abs_tol=1e-6):
        raise ValueError('Annotation/session mismatch')
    if annotations.get('frame_manifest') != [[f['frame_id'],f['sha256']] for f in frames]:
        raise ValueError('Annotation image identities/hashes differ')
    duration=summary['duration_s'];windows=annotations.get('windows',[])
    expected=[(float(start),min(float(start+15),duration)) for start in range(0,math.ceil(duration),15)]
    if len(windows)!=len(expected):raise ValueError('Missing/extra annotation windows')
    labels=[]
    for row,(start,end) in zip(windows,expected):
        if row.get('start_s')!=start or row.get('end_s')!=end:raise ValueError('Changed annotation window boundaries')
        truth=row.get('needs_help');levels=row.get('acceptable_levels',[])
        if truth is None:continue  # Unanswered/uncertain is not a negative label.
        if type(truth) is not bool:raise ValueError('needs_help must be boolean or null')
        if not levels or any(type(l) is not int or l not in range(4) for l in levels):raise ValueError('Choose acceptable hint levels')
        if truth and (0 in levels or not set(levels)<={1,2,3}):raise ValueError('Help-needed windows require levels 1..3')
        if not truth and levels!=[0]:raise ValueError('No-help windows require only level 0')
        labels.append(row)
    if not labels:raise ValueError('No assessed windows; metrics remain unavailable')
    times=[d['time_s'] for d in decisions]
    if times!=sorted(set(times)) or any(not math.isfinite(t) or t<0 or t>duration for t in times):raise ValueError('Invalid decision clocks')
    tp=fp=fn=tn=accepted_levels=hint_total=0
    details=[]
    for row in labels:
        start,end=row['start_s'],row['end_s']
        hints=[d for d in decisions if start<=d['time_s']<end and d['level']>0]
        predicted=bool(hints);truth=row['needs_help']
        tp+=predicted and truth;fp+=predicted and not truth;fn+=not predicted and truth;tn+=not predicted and not truth
        accepted_levels+=sum(d['level'] in row['acceptable_levels'] for d in hints);hint_total+=len(hints)
        details.append({'start_s':start,'end_s':end,'needs_help':truth,'hint_times_s':[d['time_s'] for d in hints],
                        'emitted_levels':[d['level'] for d in hints],'acceptable_levels':row['acceptable_levels']})
    denominator=2*tp+fp+fn
    return {'scope':'fixed 15-second window-level developer pilot; not onset timing or player benefit',
            'assessed_windows':len(labels),'excluded_uncertain_or_unanswered_windows':len(windows)-len(labels),
            'tp':tp,'fp':fp,'fn':fn,'tn':tn,'window_intervention_f1':2*tp/denominator if denominator else None,
            'emitted_hints_in_assessed_windows':hint_total,
            'accepted_emitted_hint_levels':accepted_levels,
            'emitted_level_acceptability':accepted_levels/hint_total if hint_total else None,
            'onset_timing_error':None,'usefulness_or_spoiler_score':None,'windows':details}


def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('--results',type=Path,required=True,help='Directory produced by run_agent.py')
    p.add_argument('--labels',type=Path,required=True,help='hint_windows.json from the local review page')
    p.add_argument('--output',type=Path,required=True)
    args=p.parse_args()
    if args.output.exists():raise ValueError('Choose a new output JSON file')
    root=args.results;summary=json.loads((root/'summary.json').read_text())
    frames=[json.loads(line) for line in (root/'vision.jsonl').read_text().splitlines() if line.strip()]
    annotations=json.loads(args.labels.read_text(encoding='utf-8-sig'))
    results={}
    for mode in summary['conditions']:
        ds=[json.loads(line) for line in (root/(mode+'.jsonl')).read_text().splitlines() if line.strip()]
        results[mode]=evaluate(ds,annotations,summary,frames)
    result={'labels_sha256':hashlib.sha256(args.labels.read_bytes()).hexdigest(),
            'data_kind':'developer-labelled fixed-window audit, one session; not held-out evaluation',
            'conditions':results,'note':'All conditions use the same assessed windows. Missing/uncertain windows are excluded, never treated as no-help.'}
    args.output.parent.mkdir(parents=True,exist_ok=True)
    args.output.write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))


if __name__=='__main__':main()
