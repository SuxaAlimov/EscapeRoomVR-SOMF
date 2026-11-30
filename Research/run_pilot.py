"""Run: python Research/run_pilot.py --session /path/to/session --output /path/to/results.

Without --vision this is explicitly an event-only replay. --vision runs a real
pretrained encoder (requires requirements-vision.txt and internet/cache).
"""
import argparse
import base64
import html
import json
from pathlib import Path
from assistant.core import read_events,frame_manifest,replay

def write_report(root,output,events,evidence,results):
    def esc(x):return html.escape(str(x))
    rows=[]
    for mode,decisions in results.items():
        hints=[d for d in decisions if d['level']]
        rows.append(f'<tr><td>{esc(mode)}</td><td>{len(decisions)}</td><td>{len(hints)}</td><td>{esc(", ".join(str(round(d["time_s"],1))+"s L"+str(d["level"]) for d in hints) or "No hint")}</td></tr>')
    cards=[]
    for e in evidence:
        scores=e['scores'];rank=sorted(scores,key=scores.get,reverse=True)[:3]
        p=root/e['relative_path'];uri='data:image/jpeg;base64,'+base64.b64encode(p.read_bytes()).decode()
        cards.append(f'<article><img src="{uri}" alt="Actual game frame"><b>{e["capture_time_s"]:.2f}s</b><p>'+ '<br>'.join(esc(x)+f': {scores[x]:.3f}' for x in rank)+'</p></article>')
    hint_rows=[]
    for mode,ds in results.items():
        for d in ds:
            if d['level']:hint_rows.append('<tr>'+''.join('<td>'+esc(x)+'</td>' for x in [mode,round(d['time_s'],2),d['level'],d['node'],d['hint']])+'</tr>')
    content='''<!doctype html><html lang="en"><meta charset="utf-8"><title>Escape Room — actual offline pilot</title>
<style>body{font:16px system-ui;max-width:1150px;margin:30px auto;padding:20px;background:#101820;color:#e6eff5}h1,h2{color:#84d9e3}table{border-collapse:collapse;width:100%;margin:18px 0}td,th{padding:10px;border:1px solid #476071;text-align:left}section{display:flex;flex-wrap:wrap;gap:12px}article{width:260px;padding:12px;background:#213342}img{width:100%;display:block;margin-bottom:10px}.note{padding:16px;background:#42351d}a{color:#84d9e3}</style>
<h1>From recorded view to a proactive hint</h1><p>Recorded game session • Offline prototype</p>
<div class="note">This is a software/model feasibility demonstration, not an accuracy benchmark or proof that hints help players. Model details are recorded in vision.provenance.json. The default MobileNetV3 encoder measures visual recurrence, not semantic object recognition. Optional CLIP performs closed-set image/text matching. Neither establishes what a player noticed. Action-aware and visual-only conditions have different inputs and are labelled separately.</div>'''
    content+=f'<h2>Recorded evidence</h2><p>{len(events)} events; {len(frame_manifest(events))} recorded images; {len(evidence)} actually processed by the vision model.</p>'
    if evidence:
        import math
        replay_data={'evidence':[dict(capture_time_s=e['capture_time_s'],available_time_s=e.get('available_time_s',e['capture_time_s']),scores=e['scores'],cosine=e.get('cosine_similarity_to_prior'),image='data:image/jpeg;base64,'+base64.b64encode((root/e['relative_path']).read_bytes()).decode()) for e in evidence],'conditions':results}
        payload=json.dumps(replay_data).replace('<','\\u003c')
        options=''.join('<option>'+esc(x)+'</option>' for x in results)
        content+='<h2>Interactive causal replay</h2><p>Move through the recording and compare conditions. This replays recorded availability; it is not live headset inference.</p><select id="condition">'+options+'</select><br><input style="width:90%" id="clock" type="range" min="0" max="'+str(events[-1]['time_s'])+'" step="0.1" value="0"><span id="time"></span><div style="display:flex;gap:20px;flex-wrap:wrap"><img id="view" style="max-width:600px"><pre style="white-space:pre-wrap;max-width:440px" id="decision"></pre></div>'
        content+='<script type="application/json" id="replay-data">'+payload+'</script>'+'''<script>
const data=JSON.parse(document.getElementById('replay-data').textContent);
const clock=document.getElementById('clock'), condition=document.getElementById('condition');
function update(){let t=Number(clock.value);document.getElementById('time').textContent=t.toFixed(1)+' s';
let frames=data.evidence.filter(e=>e.capture_time_s<=t && e.available_time_s<=t), f=frames.at(-1);
let view=document.getElementById('view');view.style.display=f?'block':'none';if(f)view.src=f.image;
let ds=data.conditions[condition.value].filter(d=>d.time_s<=t), d=ds.at(-1);
document.getElementById('decision').textContent=JSON.stringify({condition:condition.value,visual:f?{scores:f.scores,cosine:f.cosine}:null,decision:d?{level:d.level,hint:d.hint||'NO HINT',reason:d.reason,known_progress:d.progress,fragment_count:d.fragment_count}:null},null,2);}
clock.oninput=update;condition.onchange=update;condition.value='graph_multimodal_companion';update();
</script>'''
    content+='<h2>Prototype conditions</h2><p>Expert threshold 45s; companion threshold 25s; cooldown 30s. Heuristic defaults chosen before this model run, not calibrated thresholds. Vision-only and graph-vision reuse exactly the same cached model outputs. No model call is made by the hint policy.</p><table><tr><th>Condition</th><th>Decisions</th><th>Hints</th><th>Triggers</th></tr>'+''.join(rows)+'</table>'
    content+='<p>graph_events uses allowed action events without images. graph_multimodal adds those events to visual evidence: it is an integration demonstration, not evidence of the graph alone improving vision-only performance. All conditions share only the non-puzzle lifecycle gate. No hints during menus, hiding, death or the unmodelled forest.</p>'
    content+='<h2>Hint output</h2><table><tr><th>Condition</th><th>Time (s)</th><th>Level</th><th>Step</th><th>Text</th></tr>'+(''.join(hint_rows) or '<tr><td colspan="5">No supported intervention. Silence is a valid result.</td></tr>')+'</table>'
    content+='<h2>Real visual outputs</h2><p>MobileNet scores encode binary recurrence/visibility decisions; CLIP scores are relative similarities. Neither is a calibrated probability of difficulty. These images are embedded for this local report only. Do not publish participant recordings without authorization.</p><section>'+''.join(cards)+'</section>'
    content+='<h2>Evaluation status</h2><p>Stuck-state F1, timing accuracy, hint usefulness and spoiler rate: <b>NOT MEASURED</b>. They require independent annotations and additional held-out players/rooms. See annotation_template.json and Research/evaluate_pilot.py. No labels are inferred from the policy being evaluated.</p></html>'
    (output/'demo.html').write_text(content,encoding='utf-8')

def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('--session',required=True,type=Path);p.add_argument('--output',required=True,type=Path)
    p.add_argument('--vision',action='store_true');p.add_argument('--evidence',type=Path);p.add_argument('--limit',type=int)
    p.add_argument('--vision-engine',choices=['features','clip'],default='features')
    a=p.parse_args();root=a.session.resolve();output=a.output.resolve()
    if root==output or root in output.parents:raise ValueError('Put derived output outside the recording directory')
    output.mkdir(parents=True,exist_ok=True)
    events=read_events(root/'events.jsonl');frames=frame_manifest(events)
    if a.vision and a.evidence:p.error('Choose --vision or --evidence')
    evidence=[]
    if a.vision:
        if a.vision_engine=='features':from assistant.features import infer
        else:from assistant.vision import infer
        evidence=infer(root,events,output/'vision.jsonl',a.limit)
    elif a.evidence:
        evidence=[json.loads(x) for x in a.evidence.read_text().splitlines() if x.strip()]
        import hashlib
        manifest={f['frame_id']:f for f in frames}
        for e in evidence:
            f=manifest[e['frame_id']]
            if e['relative_path']!=f['relative_path'] or e['capture_time_s']!=f['capture_time_s']:raise ValueError('Evidence/session mismatch')
            if e['sha256']!=hashlib.sha256((root/f['relative_path']).read_bytes()).hexdigest():raise ValueError('Changed image')
            e['available_time_s']=max(e.get('available_time_s',0),f['available_time_s'])
    results={};summary={}
    modes=['idle_timer','graph_events']+(['vision_only','graph_vision','graph_multimodal'] if evidence else [])
    for style in ['expert','companion']:
        for mode in modes:
            ds,warnings=replay(events,evidence,mode,style)
            name=mode+'_'+style;results[name]=ds
            (output/(name+'.jsonl')).write_text(''.join(json.dumps(x)+'\n' for x in ds))
            summary[name]={'decisions':len(ds),'hints':sum(x['level']>0 for x in ds),'warnings':sorted(set(warnings))}
    (output/'summary.json').write_text(json.dumps({'data_kind':'recording replay; not independently labelled evaluation','vision_frames':len(evidence),'events':len(events),'conditions':summary,'research_metrics':None,'note':'No independent labels; no accuracy or benefit claim'},indent=2))
    (output/'annotation_template.json').write_text(json.dumps({'status':'UNANNOTATED','instructions':'Annotate independently of predictions; rows need time_s, stuck (boolean), acceptable_levels (list 0..3). Do not fill by copying model outputs. Missing times are not negative labels.','rows':[]},indent=2))
    write_report(root,output,events,evidence,results)
    print(json.dumps(summary,indent=2));print('Open',output/'demo.html')

if __name__=='__main__':main()
