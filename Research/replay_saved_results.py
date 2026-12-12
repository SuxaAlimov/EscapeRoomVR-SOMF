"""Add the matched-input policy control using saved visual outputs: no model calls.

python Research/replay_saved_results.py --session SESSION.zip --results CLIP_RESULTS.zip --output NEW_DIR
"""
import argparse
import hashlib
import json
from pathlib import Path
import tempfile
import zipfile
from extract_session import extract
from run_agent import run


def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('--session',type=Path,required=True)
    p.add_argument('--results',type=Path,required=True)
    p.add_argument('--output',type=Path,required=True)
    args=p.parse_args()
    with tempfile.TemporaryDirectory(prefix='escape_saved_replay_') as tmp:
        temp=Path(tmp)
        session=extract(args.session,temp/'session') if args.session.is_file() else args.session
        cache=temp/'cache';cache.mkdir()
        with zipfile.ZipFile(args.results) as archive:
            if len(archive.infolist())>500 or sum(i.file_size for i in archive.infolist())>100_000_000:
                raise ValueError('Unexpected results archive size')
            if len(archive.namelist())!=len(set(archive.namelist())):raise ValueError('Duplicate ZIP members')
            saved=json.loads(archive.read('summary.json'))
            parameters=saved['parameters']
            if parameters['minimum_consecutive_visual_observations']!=2 or parameters['max_visual_age_seconds']!=3:
                raise ValueError('Saved gates differ from this policy version')
            metadata=json.loads((session/'session_metadata.json').read_text(encoding='utf-8-sig'))
            if metadata['session_id']!=saved['session_id']:raise ValueError('Results/session mismatch')
            for name in ('vision.jsonl','vision.provenance.json'):(cache/name).write_bytes(archive.read(name))
            old={mode:[json.loads(line) for line in archive.read(mode+'.jsonl').decode().splitlines() if line.strip()]
                 for mode in ('idle_timer','graph_events','vision_only','graph_vision','graph_multimodal')}
        run(session,args.output,evidence_path=cache/'vision.jsonl',idle_seconds=parameters['idle_seconds'],cooldown=parameters['cooldown_seconds'])
        checks={}
        for mode,decisions in old.items():
            new=[json.loads(line) for line in (args.output/(mode+'.jsonl')).read_text().splitlines() if line.strip()]
            checks[mode]=decisions==new
        (args.output/'replay_checks.json').write_text(json.dumps({'model_calls':0,'saved_result_archive_sha256':hashlib.sha256(args.results.read_bytes()).hexdigest(),
                'original_decisions_exactly_reproduced':checks,'added_control':'multimodal_generic; shared event-state extraction, no graph-based hint selection'},indent=2)+'\n')
        if not all(checks.values()):raise ValueError('An original decision journal changed; inspect replay_checks.json before comparing')
        print('PASS: all five original decision journals match exactly; zero model calls.')


if __name__=='__main__':main()
