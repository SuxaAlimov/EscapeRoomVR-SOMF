"""Engineering diagrams from the actual pilot; no experimental data invented."""
import json
from pathlib import Path
import matplotlib
matplotlib.use('Agg')
import matplotlib.pyplot as plt
from matplotlib.patches import FancyBboxPatch

OUT=Path(__file__).resolve().parent
def box(ax,x,y,w,h,title,body,color='#e2f1f4'):
    ax.add_patch(FancyBboxPatch((x-w/2,y-h/2),w,h,boxstyle='round,pad=0.12',facecolor=color,edgecolor='#286277',linewidth=1.3))
    ax.text(x,y+.14,title,ha='center',va='center',fontsize=10,fontweight='bold',color='#17394b')
    ax.text(x,y-.24,body,ha='center',va='center',fontsize=8,color='#17394b')
def arrow(ax,a,b):ax.annotate('',xy=b,xytext=a,arrowprops={'arrowstyle':'->','color':'#286277','lw':1.6})

fig,ax=plt.subplots(figsize=(13,6));ax.set(xlim=(0,13),ylim=(0,6));ax.axis('off')
ax.text(.2,5.7,'Implemented offline pilot: where Computer Vision contributes',fontsize=16,fontweight='bold',color='#17394b')
box(ax,1.3,3.4,1.9,1,'Existing Unity game','Rendered view + actions')
box(ax,4,4.6,2,1,'Frames / timestamps','Optional 1 Hz capture')
box(ax,4,2.6,2,1,'Action journal','Whitelist; no hidden state')
box(ax,7,4.6,2.2,1,'Frozen vision encoder','576-D view embeddings\nVisual recurrence; uncertainty')
box(ax,7,1.2,2.2,1,'Puzzle graph','Known rules + prerequisites')
box(ax,10,3.4,2.1,1.3,'Progress + policy','Causal history; context gates\nExpert / companion')
box(ax,10,1.2,2.1,1,'Hint output','No hint / levels 1–3')
arrow(ax,(2.4,3.8),(2.9,4.5));arrow(ax,(2.4,3.1),(2.9,2.7))
arrow(ax,(5.1,4.6),(5.75,4.6));arrow(ax,(8.2,4.3),(8.85,3.85))
arrow(ax,(5.1,2.6),(8.85,3.15));arrow(ax,(8.2,1.6),(8.9,2.7));arrow(ax,(10,2.65),(10,1.85))
ax.text(.2,.35,'Vision-only vs graph+vision reuse the same visual outputs. Action-aware conditions are separate.\nHuman-labelled accuracy, usefulness and generalization evaluation: pending.',fontsize=9,color='#395766')
fig.tight_layout();fig.savefig(OUT/'system_architecture.svg');fig.savefig(OUT/'system_architecture.png',dpi=150);plt.close(fig)

g=json.loads((OUT.parent/'puzzle_graph.json').read_text());fig,ax=plt.subplots(figsize=(12,6));ax.set(xlim=(0,12),ylim=(0,6));ax.axis('off')
ax.text(.2,5.6,'Code-grounded house-exit puzzle graph',fontsize=16,fontweight='bold',color='#17394b')
labels=[('collect_fragments','10 fragments','6 downstairs + 4 upstairs'),('take_final_key','Complete key','Spawns after all fragments'),('unlock_red_exit','Red exit','Consumes complete key'),('leave_maze','Leave house','Forest begins; not final win')]
for i,(_,title,body) in enumerate(labels):
 x=1.6+i*2.9;box(ax,x,3.8,2.3,1.15,title,body)
 if i:arrow(ax,(x-1.65,3.8),(x-1.3,3.8))
box(ax,2,1.7,2.7,1,'Flashlight','Optional for key logic',color='#f1ebdd')
box(ax,5.6,1.7,2.7,1,'Movable painting','Optional reveal / random clue',color='#f1ebdd')
box(ax,9.3,1.7,2.7,1,'Separate car key','Optional vehicle route',color='#f1ebdd')
ax.text(.2,.4,'Solid arrows = mandatory prerequisites. Bottom row = optional supporting/side interactions.\nExact clue locations vary; no fabricated fixed location. Source: QuestKeyFlow, FragmentInventory, GoldenKeyPickup, RedEscapeDoor.',fontsize=9,color='#395766')
fig.tight_layout();fig.savefig(OUT/'puzzle_graph.svg');fig.savefig(OUT/'puzzle_graph.png',dpi=150);plt.close(fig)
print('Created architecture and puzzle-graph SVG/PNG diagrams.')

for path in OUT.glob("*.svg"):
    path.write_text("\n".join(line.rstrip() for line in path.read_text().splitlines())+"\n")
