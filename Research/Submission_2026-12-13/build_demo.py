"""Export five real intervention snapshots; no inference or live-game claim.
Selected rendered-game frames are embedded, not complete recordings or labels.
"""
import argparse,base64,hashlib,json
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2]
OUT=Path(__file__).resolve().parent


def build(replay,session):
 read=lambda p:[json.loads(line) for line in p.read_text().splitlines() if line.strip()]
 frames={f['frame_id']:f for f in read(replay/'vision.jsonl')}
 graph=read(replay/'graph_multimodal.jsonl');generic={d['time_s']:d for d in read(replay/'multimodal_generic.jsonl')}
 snapshots=[]
 for d in graph:
  if not d['level']:continue
  f=frames[d['frame_id']];relative=Path(f['relative_path'])
  if relative.is_absolute() or '..' in relative.parts or relative.parts[0]!='frames':raise ValueError('Unsafe frame path')
  raw=(session/relative).read_bytes()
  if hashlib.sha256(raw).hexdigest()!=f['sha256']:raise ValueError('Changed image')
  if max(f['capture_time_s'],f['available_time_s'])>d['time_s']:raise ValueError('Future image')
  assert generic[d['time_s']]['level']==d['level']
  keep=lambda row:{k:row[k] for k in ['time_s','level','hint','node','fragment_count','reason','frame_id','visual_evidence','progress']}
  snapshots.append({'graph':keep(d),'generic':keep(generic[d['time_s']]),'capture_time_s':f['capture_time_s'],
                    'available_time_s':f['available_time_s'],'image_sha256':f['sha256'],
                    'image':'data:image/jpeg;base64,'+base64.b64encode(raw).decode()})
 assert len(snapshots)==5
 payload=json.dumps({'snapshots':snapshots,'scope':'Five actual recorded intervention snapshots; not live Unity assistance or a full recording replay.'}).replace('<','\\u003c')
 page='''<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Smart hints in VR escape rooms — recorded demonstration</title>
<style>*{box-sizing:border-box}body{font:17px system-ui;background:#0c1723;color:#eaf2f8;margin:0}main{max-width:1200px;margin:auto;padding:25px}h1,h2{color:#8ce0d7}h1{margin-bottom:5px}p{line-height:1.5}.card{border:1px solid #3b5269;background:#192b3c;border-radius:12px;padding:20px;margin:18px 0}.notice{border-left:5px solid #dfb56f}.grid{display:grid;grid-template-columns:1.2fr 1fr;gap:20px}.grid>*{min-width:0}img{width:100%;display:block;border-radius:8px}button,select{font:inherit;color:#eaf2f8;background:#24445d;border:1px solid #6b8da9;border-radius:6px;padding:10px;cursor:pointer;max-width:100%}button.active{background:#287e6a}button:focus-visible,select:focus-visible{outline:3px solid #ffd28a}.steps{display:flex;gap:10px;flex-wrap:wrap}.hint{font-size:23px;color:#c6f1de}.muted{color:#b3c5d5}pre{white-space:pre-wrap;overflow-wrap:anywhere}.chain{display:flex;gap:8px;flex-wrap:wrap}.chain span{background:#29465e;padding:9px;border-radius:5px}details{margin:20px 0}@media(max-width:760px){.grid{grid-template-columns:1fr}main{padding:15px}}</style>
<main><h1>Smart hints in VR escape rooms</h1><p>Sukhrob (220386) · Sunnat Po’latov (220063)</p>
<div class="card notice"><b>Recorded assistant decisions — not live gameplay assistance</b><p>This demo shows five selected frames and their actual saved decisions from a 289-second session (162 processed frames, 535 events). The visual model ran before export. No model runs in this browser and no hints are sent to Unity.</p></div>
<div class="card"><label for="mode">Compare hint selection:</label> <select id="mode"><option value="graph">Rule-graph hint policy</option><option value="generic">Same-input generic hint policy</option></select><p class="muted">Both receive the same visual/action evidence, state extraction and timing gates. Only hint selection differs. This control does not remove every game fact.</p><div class="steps" id="steps"></div></div>
<div class="grid"><section class="card"><h2>Recorded player view</h2><img id="view" alt="Actual virtual game frame"><p id="frame" class="muted"></p><p id="cue"></p></section><section class="card"><h2 id="level"></h2><p id="hint" class="hint"></p><p id="progress"></p><p id="why"></p><p id="rule"></p></section></div>
<div class="card"><h2>House puzzle dependencies</h2><div class="chain"><span>10 fragments</span><span>→ Complete key</span><span>→ Red exit</span><span>→ Leave house</span></div><p>Visible objects are not automatically marked collected. Completion uses successful action events. This recording never completes the ten-fragment collection.</p></div>
<div class="card"><h2>What the pilot found</h2><p>Visual-label acceptability: <b>14/20</b> for CLIP versus <b>13/20</b> for a constant room/corridor answer. These are not overall agent-accuracy scores.</p><p>Designer help-window audit: <b>13 assessed windows, 7 excluded</b>. Graph policy and the matched-input generic control both have <b>F1 = 0.50</b>; their hint times and levels are identical. Content usefulness and a general graph benefit were not established.</p></div>
<details><summary>Actual saved decision and image checksum</summary><pre id="raw"></pre></details>
<p class="muted">Implementation: Unity recording + frozen CLIP/MobileNet + confirmed progress memory + optional rule-conditioned hint templates. Frozen-encoder/offline fallback follows submitted Proposal v0.6.1. New-player/room tests and independent content/spoiler evaluation remain future work.</p>
</main><script type="application/json" id="evidence">__PAYLOAD__</script><script>
const data=JSON.parse(document.getElementById('evidence').textContent),$=id=>document.getElementById(id);let selected=0;
for(const [i,s] of data.snapshots.entries()){const button=document.createElement('button');button.textContent=s.graph.time_s+'s · L'+s.graph.level;button.onclick=()=>{selected=i;render()};$('steps').appendChild(button)}
function render(){const s=data.snapshots[selected],mode=$('mode').value,d=s[mode];$('view').src=s.image;$('frame').textContent='Decision '+d.time_s.toFixed(0)+' s · captured '+s.capture_time_s.toFixed(2)+' s · available '+s.available_time_s.toFixed(2)+' s';$('level').textContent='Hint level '+d.level;$('hint').textContent=d.hint;$('progress').textContent='Confirmed fragments: '+d.fragment_count+' / 10';$('cue').textContent='Accepted visual cue: '+Object.keys(d.visual_evidence).join(', ')+' (relative CLIP match, not calibrated confidence)';$('why').textContent='No confirmed progress for the configured interval; two consistent recent visual observations passed the gates.';$('rule').textContent=mode==='graph'?'Eligible graph step: collect_fragments. Prerequisite-aware node text is selected.':'A generic interaction suggestion is selected without graph prerequisites or node text.';$('raw').textContent=JSON.stringify({decision:d,capture_time_s:s.capture_time_s,available_time_s:s.available_time_s,image_sha256:s.image_sha256},null,2);[...$('steps').children].forEach((b,i)=>b.classList.toggle('active',i===selected))}
$('mode').onchange=render;render();
</script></html>'''
 (OUT/'RECORDED_AGENT_DEMO.html').write_text(page.replace('__PAYLOAD__',payload),encoding='utf-8')
 manifest={'scope':'five selected recorded frame/decision excerpts; no full session or original human labels',
           'snapshots':[{k:v for k,v in s.items() if k!='image'} for s in snapshots]}
 (OUT/'demo_manifest.json').write_text(json.dumps(manifest,indent=2)+'\n')
 print('Exported five actual snapshots to',OUT/'RECORDED_AGENT_DEMO.html')


if __name__=='__main__':
 p=argparse.ArgumentParser(description=__doc__);p.add_argument('--replay',type=Path,required=True);p.add_argument('--session',type=Path,required=True);a=p.parse_args();build(a.replay,a.session)
