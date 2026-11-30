"""Artificial repeated-image input to exercise hint escalation.
NOT an observed human session or an experiment. Uses a real image embedding
from the supplied session; repetition and event times are deliberately synthetic.
"""
import argparse,json
from pathlib import Path
from assistant.core import replay

def build(source,output):
    rows=[json.loads(x) for x in Path(source).read_text().splitlines() if x.strip()]
    original=next(x for x in rows if x.get('embedding') and x['mean_luma']>=4)
    v=original['embedding'];self_similarity=sum(x*x for x in v)
    if abs(self_similarity-1)>.001:raise ValueError('Expected normalized real embedding')
    evidence=[]
    for t in range(101):
        evidence.append({'frame_id':'CONTROLLED_'+str(t),'capture_time_s':t,'available_time_s':t,'scores':{'repeated_view' if t>=3 else 'new_view':1.0},'synthetic_timing':True,'self_similarity':self_similarity})
    events=[{'time_s':0,'event_type':'session_start'},{'time_s':100,'event_type':'session_end'}]
    output=Path(output);output.mkdir(parents=True,exist_ok=True)
    records={}
    for mode in ['vision_only','graph_vision','graph_multimodal']:
        ds,_=replay(events,evidence,mode,'companion');records[mode]=ds
    summary={'data_kind':'CONTROLLED SOFTWARE DEMONSTRATION — NOT HUMAN DATA','construction':'Same actually inferred image embedding repeated at artificial one-second times; no gameplay progress; companion threshold25s/cooldown30s. Source image provenance stays in the local vision export.','self_cosine':self_similarity,'hints':{k:[{'time_s':d['time_s'],'level':d['level'],'hint':d['hint']} for d in ds if d['level']] for k,ds in records.items()}}
    (output/'controlled_demonstration.json').write_text(json.dumps(summary,indent=2))
    report=output/'demo.html'
    if report.exists():
        import html
        text=report.read_text();tag='<!-- controlled-demo -->'
        if tag not in text:
            block=tag+'<h2>Controlled interface demonstration — NOT HUMAN DATA</h2><p>The same actual image embedding is repeated at artificial times. This exercises graded hint logic; it is excluded from real-session results and is not a quality evaluation.</p>'
            for d in summary['hints']['graph_multimodal']:
                block+='<p><b>'+str(d['time_s'])+'s · Level '+str(d['level'])+'</b>: '+html.escape(d['hint'])+'</p>'
            report.write_text(text.replace('</html>',block+'</html>'))
    return summary

if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('vision',type=Path);p.add_argument('output',type=Path);a=p.parse_args();print(json.dumps(build(a.vision,a.output),indent=2))
