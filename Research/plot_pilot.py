"""Plot actual visual-feature outputs; not accuracy or participant results."""
import argparse,base64,json
from pathlib import Path

def plot(source,output):
    import matplotlib
    matplotlib.use('Agg')
    import matplotlib.pyplot as plt
    rows=[json.loads(x) for x in Path(source).read_text().splitlines() if x.strip()]
    output=Path(output);output.mkdir(parents=True,exist_ok=True)
    if not any('cosine_similarity_to_prior' in x for x in rows):
        print('No recurrence fields: optional CLIP output does not have this chart');return
    times=[x['capture_time_s'] for x in rows];sim=[x.get('cosine_similarity_to_prior') for x in rows]
    fig,ax=plt.subplots(figsize=(10,4.2),layout='constrained')
    ax.plot(times,[float('nan') if x is None else x for x in sim],marker='o',markersize=3,label='Nearest earlier view (gap >= 3 s)')
    ax.axhline(.97,color='#bb4141',linestyle='--',label='Uncalibrated recurrence threshold = 0.97')
    ax.set(xlabel='Capture time (seconds)',ylabel='Cosine similarity of frozen image features',ylim=(0,1.03),title=f'Recorded {len(rows)}-frame pilot: visual recurrence\nNo annotated stuck episodes or accuracy claim')
    ax.grid(alpha=.2);ax.legend(loc='lower right',fontsize=8)
    fig.savefig(output/'visual_recurrence.png',dpi=150);fig.savefig(output/'visual_recurrence.svg');plt.close(fig)
    svg=output/'visual_recurrence.svg'
    svg.write_text('\n'.join(line.rstrip() for line in svg.read_text().splitlines())+'\n')
    report=output/'demo.html'
    if report.exists():
        text=report.read_text();tag='<!-- recurrence-chart -->'
        if tag not in text:
            img=base64.b64encode((output/'visual_recurrence.png').read_bytes()).decode()
            text=text.replace('<h2>Real visual outputs</h2>',tag+'<h2>Visual evidence over time</h2><img style="max-width:1000px" src="data:image/png;base64,'+img+'"><h2>Real visual outputs</h2>')
            report.write_text(text)

if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('vision',type=Path);p.add_argument('output',type=Path);a=p.parse_args();plot(a.vision,a.output)
