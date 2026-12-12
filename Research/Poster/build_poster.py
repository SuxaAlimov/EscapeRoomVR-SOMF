"""Typeset a one-page A1 scientific poster and an editable single-slide PPTX.
Content is grounded in the submitted Proposal v0.6.1 and saved pilot metrics.
Selected rendered-game images are embedded; no model inference is performed.
"""
import argparse,hashlib,html,json,re
from html.parser import HTMLParser
from pathlib import Path
from reportlab.pdfgen import canvas
from reportlab.lib import colors
from reportlab.lib.styles import ParagraphStyle
from reportlab.platypus import Paragraph
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from pptx import Presentation
from pptx.enum.shapes import MSO_SHAPE
from pptx.util import Inches,Pt
from pptx.dml.color import RGBColor
import fitz

ROOT=Path(__file__).resolve().parents[2];OUT=Path(__file__).resolve().parent
W,H=1683.78,2383.94
NAVY='#203d50';GREEN='#257e66';ORANGE='#ce623d';PANEL='#f0f3f6';INK='#172c3b';MUTED='#536574';WHITE='#ffffff'
FONTDIR=Path('/usr/share/fonts/truetype/liberation')
for name,file in [('Poster','LiberationSans-Regular.ttf'),('Poster-Bold','LiberationSans-Bold.ttf'),('Poster-Italic','LiberationSans-Italic.ttf'),('Poster-BoldItalic','LiberationSans-BoldItalic.ttf')]:
 pdfmetrics.registerFont(TTFont(name,str(FONTDIR/file)))
pdfmetrics.registerFontFamily('Poster',normal='Poster',bold='Poster-Bold',italic='Poster-Italic',boldItalic='Poster-BoldItalic')


class RichRuns(HTMLParser):
 def __init__(self):super().__init__();self.bold=0;self.italic=0;self.runs=[]
 def handle_starttag(self,tag,attrs):
  if tag=='b':self.bold+=1
  if tag=='i':self.italic+=1
  if tag=='br':self.runs.append(('\n',False,False))
 def handle_startendtag(self,tag,attrs):self.handle_starttag(tag,attrs)
 def handle_endtag(self,tag):
  if tag=='b':self.bold-=1
  if tag=='i':self.italic-=1
 def handle_data(self,data):self.runs.append((data,bool(self.bold),bool(self.italic)))


class Poster:
 def __init__(self):
  self.pdf=canvas.Canvas(str(OUT/'EscapeRoom_Research_Poster_A1.pdf'),pagesize=(W,H))
  self.pdf.setTitle('Smart hints in VR escape rooms — research poster')
  self.pdf.setAuthor("Sukhrob (220386); Po'latov Sunnat (220063)")
  self.prs=Presentation();self.prs.slide_width=Inches(W/72);self.prs.slide_height=Inches(H/72)
  self.slide=self.prs.slides.add_slide(self.prs.slide_layouts[6]);self.bounds=[]
 def rect(self,x,y,w,h,fill,r=0):
  self.pdf.setFillColor(colors.HexColor(fill));self.pdf.setStrokeColor(colors.HexColor(fill))
  if r:self.pdf.roundRect(x,H-y-h,w,h,r,fill=1,stroke=0)
  else:self.pdf.rect(x,H-y-h,w,h,fill=1,stroke=0)
  shape=self.slide.shapes.add_shape(MSO_SHAPE.ROUNDED_RECTANGLE if r else MSO_SHAPE.RECTANGLE,Inches(x/72),Inches(y/72),Inches(w/72),Inches(h/72));shape.fill.solid();shape.fill.fore_color.rgb=RGBColor.from_string(fill[1:]);shape.line.fill.background()
  if r:
   try:shape.adjustments[0]=.06
   except (IndexError,ValueError):pass
 def text(self,s,x,y,w,size=24,leading=None,color=INK,bold=False,maxh=None):
  leading=leading or size*1.22
  if bold:s='<b>'+s+'</b>'
  style=ParagraphStyle('poster',fontName='Poster',fontSize=size,leading=leading,textColor=colors.HexColor(color),spaceAfter=0)
  p=Paragraph(s,style);_,h=p.wrap(w,10000)
  if maxh is not None and h>maxh+.1:raise ValueError(f'Text overflow: {h:.1f}>{maxh:.1f}: {s[:90]}')
  assert x>=0 and y>=0 and x+w<=W+1 and y+h<=H+1,(s,x,y,w,h)
  p.drawOn(self.pdf,x,H-y-h)
  box=self.slide.shapes.add_textbox(Inches(x/72),Inches(y/72),Inches(w/72),Inches((h+5)/72));tf=box.text_frame;tf.word_wrap=True
  tf.margin_left=tf.margin_right=tf.margin_top=tf.margin_bottom=0
  q=tf.paragraphs[0];q.line_spacing=Pt(leading);q.space_before=Pt(0);q.space_after=Pt(0)
  runs=RichRuns();runs.feed(s)
  for text,b,i in runs.runs:
   if text=='\n':q.add_line_break();continue
   run=q.add_run();run.text=text;run.font.name='Arial';run.font.size=Pt(size);run.font.bold=b;run.font.italic=i;run.font.color.rgb=RGBColor.from_string(color[1:])
  self.bounds.append((x,y,w,h,s));return y+h
 def panel(self,x,y,w,h,title,color=GREEN):
  self.rect(x,y,w,h,PANEL,14);self.rect(x,y,w,56,color,14);self.rect(x,y+30,w,26,color)
  self.text(title,x+22,y+11,w-44,size=29,color=WHITE,bold=True,maxh=38)
  return y+78
 def paras(self,items,x,y,w,size=24,gap=12,bottom=None):
  for item in items:y=self.text(item,x,y,w,size=size)+(gap if item!=items[-1] else 0)
  if bottom and y>bottom:raise ValueError('Panel overflow: '+str(y)+' > '+str(bottom))
  return y
 def picture(self,path,x,y,w,h):
  self.pdf.drawImage(str(path),x,H-y-h,width=w,height=h,preserveAspectRatio=True,anchor='c',mask='auto')
  self.slide.shapes.add_picture(str(path),Inches(x/72),Inches(y/72),width=Inches(w/72),height=Inches(h/72))
 def table(self,rows,x,y,widths,rowh=46,size=22,highlight=None):
  for i,row in enumerate(rows):
   fill=NAVY if i==0 else '#d9ece4' if highlight==i else '#e6ecf0' if i%2==0 else PANEL
   self.rect(x,y+i*rowh,sum(widths),rowh,fill)
   xx=x
   for cell,width in zip(row,widths):
    self.text(str(cell),xx+10,y+i*rowh+8,width-20,size=size,leading=size*1.16,color=WHITE if i==0 else INK,bold=i==0,maxh=rowh-12)
    xx+=width
  return y+len(rows)*rowh
 def arrow(self,x,y,w=22):
  self.text('>',x+2,y-15,w,size=27,color=GREEN,bold=True)
 def finish(self):
  self.pdf.showPage();self.pdf.save();self.prs.save(OUT/'EscapeRoom_Research_Poster_Editable.pptx')
  with fitz.open(OUT/'EscapeRoom_Research_Poster_A1.pdf') as doc:
   assert len(doc)==1;doc[0].get_pixmap(matrix=fitz.Matrix(.8,.8)).save(OUT/'EscapeRoom_Research_Poster_Preview.png')
   scaled=fitz.open();page=scaled.new_page(width=841.89,height=1190.55);page.show_pdf_page(page.rect,doc,0);scaled.save(OUT/'EscapeRoom_Research_Poster_A3.pdf');scaled.close()
  (OUT/'layout_boxes.json').write_text(json.dumps([{'x':x,'y':y,'w':w,'h':h,'text':re.sub('<[^>]+>','',s)} for x,y,w,h,s in self.bounds],indent=2)+'\n')


def build(session,vision_path):
 helpm=json.loads((ROOT/'Research/Delivery_2026-12-12/help_window_metrics.json').read_text())
 visual=json.loads((ROOT/'Research/Comparison_2026-12-08/visual_metrics.json').read_text())
 assert visual['clip_accepted_top_candidates']==14 and visual['labelled_frames']==20
 assert helpm['conditions']['graph_multimodal']['window_intervention_f1']==.5
 records=[json.loads(l) for l in vision_path.read_text().splitlines()]
 def frame(t):
  record=min(records,key=lambda f:abs(f['capture_time_s']-t));relative=Path(record['relative_path'])
  if relative.is_absolute() or '..' in relative.parts or not relative.parts or relative.parts[0]!='frames':raise ValueError('Unsafe frame path')
  path=session/relative
  if hashlib.sha256(path.read_bytes()).hexdigest()!=record['sha256']:raise ValueError('Poster image differs from recorded frame')
  return path
 p=Poster();p.rect(0,0,W,H,WHITE)
 p.rect(0,0,W,226,NAVY)
 p.text('Smart hints in VR escape rooms',42,30,W-84,size=61,color=WHITE,bold=True,maxh=78)
 p.text('When to help and how much: a rule-conditioned visual-assistance pilot',44,112,W-88,size=32,color=WHITE,bold=True,maxh=45)
 p.text("Sukhrob (ID 220386)   |   Po'latov Sunnat (ID 220063)",44,163,W-88,size=28,color=WHITE,maxh=36)
 p.text('Computer Vision research  |  EscapeVrRoom  |  Proposal v0.6.1  |  December 2026',44,199,W-88,size=20,color='#d8e5ec',maxh=25)
 x1=42;gap=28;cw=(W-84-gap)/2;x2=x1+cw+gap;pad=24;iw=cw-48
 # Left column.
 y=p.panel(x1,254,cw,340,'1  Research question')
 p.paras(['<b>When should an assistant intervene, and how much should it reveal?</b>',
  'Does a rule/scenario graph improve hint timing and level over visual assistance, under equal inference budget?',
  '<b>This pilot:</b> build an offline helper for a human player, then compare its behaviour and review its errors. New-player/room benefit remains untested.'],x1+pad,y,iw,size=25,gap=13,bottom=578)
 y=p.panel(x1,616,cw,620,'2  Data and protocol')
 bw=(iw-30)/4
 for j,(n,label) in enumerate([('1','main session'),('162','game frames'),('535','events'),('289 s','duration')]):
  bx=x1+pad+j*(bw+10);p.rect(bx,y,bw,67,'#dbe9ed',8);p.text(n,bx+10,y+4,bw-20,size=31,bold=True);p.text(label,bx+10,y+40,bw-20,size=19)
 y+=86
 y=p.paras(['<b>512 x 288 rendered views</b> + synchronized action logs. Same frame IDs, hashes, clock and settings across runs.',
  '<b>Human audits:</b> 20 visual frames; 20 fixed time windows, 13 assessed (5 help / 8 no-help), 7 excluded. One developer annotator.'],x1+pad,y,iw,size=23,gap=12)
 y+=19
 imgw=(iw-24)/2;imgh=imgw*288/512
 p.picture(frame(258.5),x1+pad,y,imgw,imgh);p.picture(frame(276.54),x1+pad+imgw+24,y,imgw,imgh)
 p.text('Actual recorded game views; no passthrough or live model inference in the browser.',x1+pad,y+imgh+12,iw,size=20,maxh=56)
 assert y+imgh+68<1236
 y=p.panel(x1,1258,cw,690,'3  Methods and agent')
 boxw=(iw-52)/3
 for j,(title,sub) in enumerate([('Frames + events','Player-view input'),('Frozen vision','CLIP / MobileNet'),('Memory + rules','Progress and policy')]):
  bx=x1+pad+j*(boxw+26);p.rect(bx,y,boxw,84,'#dce9ef',8);p.text(title,bx+10,y+12,boxw-20,size=23,bold=True,maxh=32);p.text(sub,bx+10,y+49,boxw-20,size=19,maxh=26)
  if j<2:p.arrow(bx+boxw+2,y+42,22)
 y+=104;p.rect(x1+pad,y,iw,49,'#d4e9df',7);p.text('No hint   |   L1: nudge   |   L2: direction   |   L3: explicit',x1+pad+14,y+10,iw-28,size=23,bold=True,maxh=32);y+=71
 y=p.paras(['<b>Vision:</b> frozen MobileNetV3 measures repeated views; CLIP ViT-B/32 matches frames to candidate descriptions. No model is trained.',
  '<b>Progress:</b> successful events confirm collection/steps. Seeing an object does not prove collection or player notice.',
  '<b>Policy:</b> 25 s without confirmed progress; two consistent observations; images at most 3 s old; 30 s cooldown; lifecycle suppression.',
  '<b>Matched-input control:</b> same visual cache, actions, state and gates, but generic hints omit graph-based selection. This is a policy control, not removal of all game facts.',
  '<b>Setting:</b> companion (25 s); expert (45 s) not rated here.'],x1+pad,y,iw,size=23,gap=13)
 y+=24
 nodes=[('10 fragments',.2),('Full key',.2),('Red exit',.2),('Leave house',.2)]
 nw=(iw-60)/4
 for j,(title,_) in enumerate(nodes):
  bx=x1+pad+j*(nw+20);p.rect(bx,y,nw,50,'#e0e7ee',6);p.text(title,bx+8,y+12,nw-16,size=21,bold=True,maxh=28)
  if j<3:p.arrow(bx+nw+1,y+25,18)
 assert y+64<1948
 # Right column.
 y=p.panel(x2,254,cw,940,'4  Results: one-session pilot')
 y=p.text('<b>13 assessed help-opportunity windows</b>; seven excluded. F1 is agreement with designer judgements, not actual-player stuck-state accuracy.',x2+pad,y,iw,size=24)+18
 rows=[['Policy / visual method','TP/FP/FN','F1'],['Idle timer','1 / 0 / 4','0.33'],['CLIP vision only','0 / 0 / 5','0.00'],['CLIP + graph (no actions)','0 / 0 / 5','0.00'],['Actions + graph','2 / 1 / 3','0.50'],['CLIP + actions + generic','2 / 1 / 3','0.50'],['CLIP + actions + graph','2 / 1 / 3','0.50'],['MobileNet + actions + graph','0 / 1 / 5','0.00']]
 y=p.table(rows,x2+pad,y,[iw*.61,iw*.25,iw*.14],rowh=37,size=21,highlight=6)+15
 y=p.text('<b>Same-input generic and graph policies have equal timing/levels.</b> Graph-policy levels accepted: 2/3 assessed emitted hints (66.7%).',x2+pad,y,iw,size=23)+20
 # Vector bar chart.
 chart_y=y;labelw=260;chartw=iw-labelw-55;barh=20;bar_gap=10
 values=[('Idle timer',1/3,MUTED),('Same-input generic',.5,GREEN),('CLIP + actions + graph',.5,NAVY)]
 p.text('Window-level F1 (0-1)',x2+pad,chart_y,iw,size=21,bold=True);chart_y+=31
 for j,(label,value,color) in enumerate(values):
  yy=chart_y+j*(barh+bar_gap);p.text(label,x2+pad,yy,labelw-15,size=21);p.rect(x2+pad+labelw,yy,chartw,barh,'#dfe5ea',4);p.rect(x2+pad+labelw,yy,chartw*value,barh,color,4);p.text(f'{value:.2f}',x2+pad+labelw+chartw+10,yy-1,55,size=21,bold=True)
 y=chart_y+len(values)*(barh+bar_gap)+12
 y=p.text('<b>Separate visual-label audit (20 frames)</b>',x2+pad,y,iw,size=24)+11
 y=p.table([['Top-description source','Accepted','Rate'],['CLIP best candidate','14 / 20','70%'],['Always room/corridor','13 / 20','65%']],x2+pad,y,[iw*.61,iw*.25,iw*.14],rowh=37,size=21)+12
 p.text('Acceptance means the top label is in the supplied set. This is not overall agent accuracy. The constant answer is a post-hoc reference.',x2+pad,y,iw,size=21,maxh=1194-y-16)
 y=p.panel(x2,1216,cw,732,'5  Failure analysis and interpretation',ORANGE)
 # Actual piano failure with explanatory callout.
 imgw=iw*.51;imgh=imgw*288/512
 p.picture(frame(38.09),x2+pad,y,imgw,imgh)
 tx=x2+pad+imgw+22;tw=iw-imgw-22
 p.paras(['<b>Visible:</b> piano keyboard.', '<b>CLIP top match:</b> golden_key, relative score <b>0.9873</b>.','The candidate list has no piano description. A high similarity is not calibrated correctness.'],tx,y,tw,size=23,gap=12,bottom=y+imgh+24)
 y+=imgh+19
 y=p.text('Exploratory failure example at 38.093 s, outside the 20-frame visual audit.',x2+pad,y,iw,size=20)+22
 y=p.paras(['<b>Graph policy:</b> hits 2 of 5 help-positive windows, misses 3, and emits in 1 no-help window. The generic control has the same result.',
  '<b>Visual weakness:</b> key_fragment was never the top prediction on the 3 reviewed frames labelled with a fragment. This is not detector recall.',
  '<b>Annotation boundary:</b> notes discuss possible help for novices. Five negative windows have no fresh image; all positives accept only level 3.',
  '<b>No demonstrated graph gain:</b> fixed templates enforce valid prerequisites, but this record does not establish better timing, content usefulness or fewer spoilers.'],x2+pad,y,iw,size=23,gap=13,bottom=1930)
 # Footer triptych.
 fy=1972;fh=358;fw=(W-84-44)/3
 y=p.panel(42,fy,fw,fh,'Conclusions')
 p.paras(['<b>Working offline pipeline:</b> frames and events become traceable, graded hint decisions.',
  '<b>Pilot finding:</b> graph and generic controls have equal window F1.',
  '<b>Next:</b> revise prompts on development data; test new sessions and independent hint ratings.'],64,y,fw-44,size=22,gap=12,bottom=2320)
 lx=42+fw+22;y=p.panel(lx,fy,fw,fh,'Limitations',ORANGE)
 p.paras(['One main session; one developer annotator; no held-out players/rooms.',
  'Five assessed negative windows lack fresh frames; seven windows excluded.',
  'Only level 3 accepted in positive windows. No usefulness/spoiler study or live headset assistance.'],lx+22,y,fw-44,size=22,gap=12,bottom=2320)
 tx=lx+fw+22;y=p.panel(tx,fy,fw,fh,'Team, code and AI use',NAVY)
 p.paras(['<b>Roles per Proposal v0.6.1:</b> Sukhrob - core method; Sunnat - data, baselines and evaluation.',
  '<b>Code:</b> github.com/SuxaAlimov/<br/>EscapeRoomVR-SOMF',
  '<b>Reused:</b> Unity, PyTorch, CLIP, torchvision.<br/><b>AI assistance:</b> Claude for Proposal; ChatGPT/Codex for code, debugging and drafting.'],tx+22,y,fw-44,size=21,gap=10,bottom=2320)
 p.pdf.linkURL('https://github.com/SuxaAlimov/EscapeRoomVR-SOMF/tree/research/phase1-data-collection',(tx+20,H-fy-fh,tx+fw-20,H-fy-56),relative=0,thickness=0)
 p.text('Actual pilot evidence through 12 December 2026  |  Offline frozen-encoder fallback permitted by Proposal v0.6.1  |  Hypothesis not established',42,2349,W-84,size=18,color=MUTED,maxh=28)
 p.finish()
 print('Built single-page A1 PDF, A3 PDF, editable one-slide PPTX and PNG preview.')


if __name__=='__main__':
 a=argparse.ArgumentParser(description=__doc__);a.add_argument('--session',type=Path,required=True);a.add_argument('--vision',type=Path,required=True);args=a.parse_args();build(args.session,args.vision)
