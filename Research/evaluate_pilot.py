"""Score independently annotated decision times. No fabricated labels or metrics.
Usage: python Research/evaluate_pilot.py decisions.jsonl annotations.json output.json
Episode timing / progress / human-rated spoiler metrics require further annotation.
"""
import argparse,json
from pathlib import Path

def evaluate(predictions,annotations):
    if annotations.get('status')!='ANNOTATED' or not annotations.get('rows'):
        raise ValueError('Independent annotations required; no metrics for an empty template')
    index={x['time_s']:x for x in predictions}
    if len(index)!=len(predictions):raise ValueError('Duplicate prediction times')
    tp=fp=fn=tn=agree=0;seen=set()
    for row in annotations['rows']:
        if type(row.get('stuck')) is not bool:raise ValueError('stuck must be a boolean')
        t=row['time_s']
        if t in seen or t not in index:raise ValueError('Duplicate or unmatched annotation time')
        seen.add(t);p=index[t];pred=p['level']>0;truth=row['stuck']
        tp+=pred and truth;fp+=pred and not truth;fn+=not pred and truth;tn+=not pred and not truth
        levels=row['acceptable_levels']
        if not levels or any(type(x) is not int or x not in range(4) for x in levels):raise ValueError('Invalid acceptable levels')
        agree+=p['level'] in levels
    return {'annotated_decisions':len(seen),'tp':tp,'fp':fp,'fn':fn,'tn':tn,'intervention_decision_f1':2*tp/(2*tp+fp+fn) if 2*tp+fp+fn else None,'acceptable_level_rate':agree/len(seen),'scope':'decision-level intervention heuristic, not calibrated stuck probability; no episode timing/progress/spoiler score','unannotated_decisions_excluded':len(index)-len(seen)}

if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('predictions',type=Path);p.add_argument('annotations',type=Path);p.add_argument('output',type=Path);a=p.parse_args()
    ds=[json.loads(x) for x in a.predictions.read_text().splitlines() if x.strip()]
    result=evaluate(ds,json.loads(a.annotations.read_text()));a.output.write_text(json.dumps(result,indent=2));print(json.dumps(result,indent=2))
