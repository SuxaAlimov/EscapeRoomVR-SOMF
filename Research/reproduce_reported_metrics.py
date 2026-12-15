"""Recompute saved pilot tables. No model calls or new experiment.
Six conditions use saved intervention times + original window judgements.
The seventh condition and visual rates are arithmetic checks of saved aggregates.
Raw image-hash validation and a complete model rerun are outside this script.
"""
from pathlib import Path
import json,math,argparse

ROOT=Path(__file__).resolve().parent
p=argparse.ArgumentParser(description=__doc__);p.add_argument('--inputs',type=Path,default=ROOT/'inputs');p.add_argument('--output',type=Path);args=p.parse_args()
read=lambda name:json.loads((args.inputs/name).read_text(encoding='utf-8-sig'))
protocol=read('protocol_and_status.json');expected=read('help_window_metrics.json');labels=read('hint_windows.json');visual=read('visual_metrics.json')
assert math.isclose(labels['duration_s'],protocol['inputs']['duration_s'],abs_tol=1e-6)
windows=[row for row in labels['windows'] if row['needs_help'] is not None]
assert len(windows)==13 and sum(row['needs_help'] for row in windows)==5
actual={}
for mode,sequence in protocol['hint_times_and_levels'].items():
    tp=fp=fn=tn=accepted=total=0
    for window in windows:
        selected=[level for stamp,level in sequence if window['start_s']<=stamp<window['end_s']]
        prediction=bool(selected);truth=window['needs_help']
        tp+=int(prediction and truth);fp+=int(prediction and not truth)
        fn+=int(not prediction and truth);tn+=int(not prediction and not truth)
        accepted+=sum(level in window['acceptable_levels'] for level in selected);total+=len(selected)
    f1=2*tp/(2*tp+fp+fn) if 2*tp+fp+fn else None
    row={'tp':tp,'fp':fp,'fn':fn,'tn':tn,'window_intervention_f1':f1,
         'accepted_emitted_hint_levels':accepted,'emitted_hints_in_assessed_windows':total}
    for key,value in row.items():assert value==expected['conditions'][mode][key],(mode,key,value,expected['conditions'][mode][key])
    actual[mode]=row
aggregate={}
for mode,row in expected['conditions'].items():
    denominator=2*row['tp']+row['fp']+row['fn'];f1=2*row['tp']/denominator if denominator else None
    assert f1==row['window_intervention_f1'];aggregate[mode]=f1
assert visual['clip_accepted_top_candidates']==14 and visual['labelled_frames']==20
constant=visual['descriptive_always_corridor_baseline']['accepted'];assert constant==13
result={'scope':'recalculation from saved interventions, supplied labels and frozen aggregates; no new visual inference',
 'assessed_windows':13,'excluded_windows':len(labels['windows'])-13,
 'six_conditions_recomputed_from_times_and_labels':actual,'seven_aggregate_f1_values_checked':aggregate,
 'visual_acceptability':{'clip':14/20,'constant_corridor':13/20},
 'raw_image_binding_verified_in_this_run':False,'held_out_evaluation':False,
 'missing_for_full_model_rerun':'Original 162 JPEGs and per-frame model caches are not included in this package.'}
raw=json.dumps(result,indent=2)
if args.output:
    if args.output.exists():raise ValueError('Choose a new output file')
    args.output.write_text(raw+'\n')
print(raw)
