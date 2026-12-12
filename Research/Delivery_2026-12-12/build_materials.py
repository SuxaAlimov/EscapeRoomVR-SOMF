"""Build delivery artifacts from aggregate evidence and a verified cached replay.
No images/annotations are published. Requires matplotlib, reportlab, python-pptx.
"""
import argparse,datetime,hashlib,json,os,subprocess,textwrap
from pathlib import Path
os.environ.setdefault('MPLCONFIGDIR','/tmp/escape-mpl-cache')
import matplotlib
matplotlib.use('Agg')
import matplotlib.pyplot as plt
from reportlab.lib import colors
from reportlab.lib.pagesizes import A4
from reportlab.lib.styles import getSampleStyleSheet,ParagraphStyle
from reportlab.platypus import SimpleDocTemplate,Paragraph,Spacer,Table,TableStyle,PageBreak,Image
from reportlab.pdfgen import canvas
from pptx import Presentation
from pptx.util import Inches,Pt
from pptx.dml.color import RGBColor

ROOT=Path(__file__).resolve().parents[2]
OUT=Path(__file__).resolve().parent
MODES=['idle_timer','graph_events','vision_only','graph_vision','multimodal_generic','graph_multimodal']
NAMES=['Idle timer','Actions + graph','Vision only','Vision + graph','Same-input generic policy','Vision + actions + graph']


def build(replay):
 s=json.loads((replay/'summary.json').read_text());checks=json.loads((replay/'replay_checks.json').read_text())
 visual=json.loads((ROOT/'Research/Comparison_2026-12-08/visual_metrics.json').read_text())
 help_audit=json.loads((OUT/'help_window_metrics.json').read_text())
 help_main=help_audit['conditions']['graph_multimodal']
 assert checks['model_calls']==0 and all(checks['original_decisions_exactly_reproduced'].values())
 assert s['processed_frames']==162 and s['events']==535
 source=subprocess.check_output(['git','rev-parse','HEAD'],cwd=ROOT,text=True).strip()
 hint_sequences={}
 for mode in MODES:
  ds=[json.loads(line) for line in (replay/(mode+'.jsonl')).read_text().splitlines()]
  hint_sequences[mode]=[[d['time_s'],d['level']] for d in ds if d['level']]
 protocol={'team':[{'name':'Sukhrob','student_id':'220386'},{'name':'Sunnat Po’latov','student_id':'220063'}],'submitted_proposal':'v0.6.1, 23 October 2026','prepared_date':'2026-12-12','requested_delivery_date':'2026-12-13','software_source_commit':source,
  'scope':'completed offline prototype and preliminary pilot; not a completed unseen-player/room study',
  'inputs':{'duration_s':s['duration_s'],'events':s['events'],'frames':s['processed_frames'],'main_recordings_in_comparison':1},
  'model':s['vision_model'],'model_calls_in_control_replay':0,'frozen_journals_exact_match':checks['original_decisions_exactly_reproduced'],
  'hint_times_and_levels':hint_sequences,'matched_policy_control_scope':'same visual/actions and state extraction, gates and timing; generic policy omits graph-based hint selection, not every game fact',
  'same_generic_and_graph_timing_levels':hint_sequences['multimodal_generic']==hint_sequences['graph_multimodal'],
  'visual_developer_audit':{'accepted':visual['clip_accepted_top_candidates'],'labelled':visual['labelled_frames'],'constant_room_reference_accepted':visual['descriptive_always_corridor_baseline']['accepted'],'scope':'single-session top-description acceptability, not agent accuracy'},
  'help_need_annotations_received':True,'help_annotation_scope':help_audit['scope'],'window_intervention_f1':help_main['window_intervention_f1'],'emitted_level_acceptability':help_main['emitted_level_acceptability'],'help_annotation_summary':help_audit['annotation_summary'],'hint_usefulness':None,'onset_timing_error':None,
  'held_out_player_or_room_test':False,'calibrated_probabilistic_progress_estimator':False,'live_quest_assistance_tested':False,
  'completed':['recording instrumentation','code-grounded graph','frozen vision inference','event-grounded progress','graded offline hint policy','matched-input policy control','visual developer audit','developer help-window audit','reproduction checks','report and demonstration'],
  'pending':['independent content/spoiler assessment','new-player/room evaluation','review of developer labels assigned where no fresh images exist'],
  'claim':'Feasibility and preliminary evidence; graph benefit not established.'}
 (OUT/'protocol_and_status.json').write_text(json.dumps(protocol,indent=2)+'\n')
 counts=[s['conditions'][mode]['hints'] for mode in MODES]
 fig,ax=plt.subplots(figsize=(9,4.5));bars=ax.barh(NAMES,counts,color=['#8293a2']*4+['#d19b50','#3980a8']);ax.invert_yaxis();ax.bar_label(bars,padding=4);ax.set_xlim(0,6.3);ax.set_xticks(range(7));ax.set_xlabel('Generated hints on one recording');ax.set_title('Cached CLIP replay: same model outputs, no new inference\nCounts are not accuracy or usefulness');ax.spines[['top','right']].set_visible(False);fig.tight_layout();fig.savefig(OUT/'policy_counts.png',dpi=180);plt.close(fig)
 styles=getSampleStyleSheet();styles.add(ParagraphStyle(name='BodySmall',fontName='Helvetica',fontSize=10,leading=13,spaceAfter=7));body=styles['BodySmall']
 story=[]
 def para(text,style=None):story.append(Paragraph(text,style or body))
 def heading(text):para(text,styles['Heading2'])
 def table(rows,widths):
  rows=[[Paragraph(str(c),body) for c in row] for row in rows]
  t=Table(rows,colWidths=widths,repeatRows=1);t.setStyle(TableStyle([('BACKGROUND',(0,0),(-1,0),colors.HexColor('#dce8ef')),('GRID',(0,0),(-1,-1),.3,colors.HexColor('#a2b1bd')),('VALIGN',(0,0),(-1,-1),'TOP'),('LEFTPADDING',(0,0),(-1,-1),7),('RIGHTPADDING',(0,0),(-1,-1),7),('TOPPADDING',(0,0),(-1,-1),6),('BOTTOMPADDING',(0,0),(-1,-1),4)]));story.append(t);story.append(Spacer(1,9))
 para('Smart hints in VR escape rooms',styles['Title']);para('An offline EscapeRoom pilot from egocentric rendered-game streams',styles['Heading2']);para('Sukhrob (220386) | Sunnat Po’latov (220063) | Team research | Prepared 12 December 2026')
 heading('Abstract and research question')
 para('We implemented an optional Unity recorder and an offline assistant that combines rendered player-view frames, successful interaction events and a puzzle dependency graph. It estimates confirmed task progress and emits no hint or a graded hint (levels 1-3). The research question is whether rule conditioning improves intervention timing and hint level over comparable visual assistance. The original Proposal explicitly permits frozen encoders and offline processing.')
 para('The main pilot uses one 289.159-second recording with 162 frames and 535 events. Returned Colab outputs support actual MobileNetV3 recurrence and CLIP description-matching runs. A developer audit accepts 14/20 CLIP top descriptions; a constant room/corridor reference accepts 13/20. A matched-input generic policy and graph policy have identical intervention times and levels on this recording. Thirteen designer-judged help-opportunity windows give graph-policy F1=0.50, equal to the matched-input generic control. These results demonstrate feasibility but do not establish graph benefit or user benefit.')
 heading('Implemented architecture')
 table([['Stage','Implementation / boundary'],['Capture','Optional Unity rendered-scene camera capture and synchronized local events. No passthrough imagery.'],['Perception','MobileNetV3 frozen view recurrence, or pinned CLIP image/text matching. Neither proves that a player noticed an object.'],['Memory and rules','Confirmed successful actions update fragment/progress memory. Ten fragments -> complete key -> red exit -> leave house. Images alone do not confirm completion.'],['Hint policy','No hint or fixed level-1/2/3 graph-node templates. Freshness, repeated-observation, cooldown and lifecycle gates. No generative LLM or calibrated progress probabilities.'],['Review','Offline HTML replay, JSON journals, visual-label audit and separate help-window annotation tools.']], [85,418])
 para('Scope: the house key/exit puzzle. Forest/vehicle assistance and live headset inference are outside this pilot. The game and research branch remain separate from performance/poster work.')
 story.append(PageBreak())
 para('Data, controls and actual results',styles['Title'])
 heading('Comparable evidence')
 para('Both supplied model archives match all 162 frame IDs, capture/availability times, paths and SHA-256 hashes, plus the graph and policy settings. Non-visual baseline journals match exactly. On 12 December, cached CLIP outputs were replayed with zero model calls; all five original journals reproduced exactly. The extra generic control receives the same visual/action inputs, state extractor and gates, but omits graph-based hint selection. It is a policy-level control, not removal of all game facts.')
 table([['Condition','Hint count','Levels 1 / 2 / 3']]+[[NAMES[i],str(s['conditions'][m]['hints']),' / '.join(str(s['conditions'][m]['levels'][str(l)]) for l in (1,2,3))] for i,m in enumerate(MODES)],[280,85,138])
 para('Generic and graph multimodal policies both intervene at 138, 182, 219, 250 and 280 seconds, at levels 1, 2, 3, 3, 3. All graph-policy hints target collection of fragments and use the broad corridor cue. Different text content is not a measured quality improvement.')
 heading('Human visual audit')
 table([['Description source','Accepted / labelled','Rate'],['CLIP best candidate','14 / 20','70%'],['Always room/corridor (post-hoc reference)','13 / 20','65%']],[280,135,88])
 para('This metric asks whether the top CLIP label belongs to the developer\'s acceptable-description set. It is not detection recall, overall agent accuracy, stuck-state F1 or hint usefulness. One annotator labelled uniformly spaced frame indices from one session after seeing the demo. One unclear/specific-label overlap was retained and flagged. MobileNet recurrence has no applicable semantic-class score.')
 heading('Observed failures')
 para('A piano image at 38.093 seconds was matched to golden_key with relative score 0.9873. A high closed-set similarity is not calibrated correctness. On three reviewed images labelled with key fragments, key_fragment was never the best prediction. The vocabulary lacks explicit piano/generic-door/enemy alternatives. Existing prompts are frozen; proposed revisions are not reported as evaluated improvements.')
 story.append(PageBreak())
 para('Designer help-opportunity audit',styles['Title'])
 para('The developer returned 20 fixed-window judgements. Thirteen windows are assessed: five help-positive and eight no-help; seven uncertain/unanswered windows are excluded identically for every method. Session identity, clock boundaries and all 162 frame hashes match. Notes describe possible support for novice players; this is not verified struggle of the recorded player.')
 help_names={**dict(zip(MODES,NAMES)),'mobilenet_graph_multimodal':'MobileNet + actions + graph'}
 rows=[['Policy / visual method','TP / FP / FN / TN','Window F1','Accepted levels']]
 for mode,result in help_audit['conditions'].items():
  f1=result['window_intervention_f1'];accept=result['emitted_level_acceptability']
  rows.append([help_names[mode],'/'.join(str(result[k]) for k in ('tp','fp','fn','tn')),f'{f1:.2f}' if f1 is not None else 'N/A',f"{result['accepted_emitted_hint_levels']}/{result['emitted_hints_in_assessed_windows']}" if accept is not None else 'N/A'])
 table(rows,[215,128,65,95])
 heading('Definition and interpretation')
 para('A true-positive window contains at least one emitted hint and was marked help-needed by the developer. A false positive is a hinted window marked no-help. Interventions use half-open 15-second windows. F1 is 2TP/(2TP+FP+FN); it is not accuracy or help-onset timing. Level acceptance is calculated only for hints emitted in assessed windows.')
 para('The graph policy hits two of five positive windows, misses three, and emits in one negative window: TP=2, FP=1, FN=3, TN=7; F1=0.50. Two of three assessed emitted levels match the developer\'s accepted levels (66.7%). Generic matched-input and action/graph controls have the same scores. Graph benefit remains unestablished.')
 heading('Annotation limitations')
 para('All five positive windows accept only level 3. The graph policy\'s earlier level-1/2 outputs occur in excluded windows, so graded-level calibration is not demonstrated. Five assessed negative windows contain no fresh captured image under the three-second review rule. These judgements were retained unchanged and flagged; no missing labels were guessed. Original notes and labels remain private.')
 para('This is a one-developer, one-session design audit after prior exposure to the demo, not an independent blinded participant study. It measures agreement with the supplied support-opportunity judgements, not actual-player stuck state, content usefulness, spoiler rate or general benefit. The replay remains frozen and was not tuned to these labels.')
 story.append(PageBreak())
 para('Validation, limitations and conclusion',styles['Title'])
 heading('What the evidence establishes')
 para('The prototype can record, validate, analyse and replay a game session; it preserves confirmed progress, enforces prerequisite order in graph-selected hints, and exports traceable decisions. Unit tests include synthetic prerequisite, timestamp, stale-evidence, duplicate-frame, cached-image binding and annotation-boundary cases. These software tests are distinct from human experiments. Chromium checked recorded-image display, navigation, model-free review tools and export paths. No native Unity or Quest build was run in this environment.')
 heading('Limits of the current claims')
 table([['Proposed claim or measure','Current status'],['Generalization to unseen players/rooms','Not tested; main comparison is one supplied session.'],['Probabilistic or calibrated progress','Not implemented; progress is discrete and event-grounded.'],['Designer help-opportunity window F1','Measured: 0.50 for graph and matched-input control; actual-player stuck detection remains unmeasured.'],['Emitted level acceptance','2/3 assessed graph-policy levels accepted; no independent content/usefulness rating.'],['Onset timing error, spoiler rate and usefulness','Not measured. A window audit does not establish these.'],['Live VR response time / comfort','Not measured. Offline processing is the selected scope.']], [245,258])
 heading('Temporal audit boundary')
 para('The prediction-hidden help review divides the original clock into 15-second windows. A developer judges help need and acceptable levels, or marks insufficient evidence. Missing/uncertain windows are excluded; model outcomes never fill labels. The returned annotations now support the bounded window-level results on the preceding page. These are not onset timing or an independent user study. No Colab/model rerun was needed.')
 heading('Conclusion')
 para('The implemented offline agent and pilot are reproducible. Current evidence does not demonstrate that graph conditioning improves timing/levels or benefits players. Reporting that limitation is the conclusion of this pilot, not a fabricated positive result. Further work should preserve these baselines, revise perception on development data, and assess new sessions plus independent hint content/appropriateness.')
 story.append(PageBreak())
 para('Actual dates, reproducibility and demonstration',styles['Title'])
 table([['Actual date','Completed evidence'],['30 November 2026','Recorder/log schema, puzzle graph and initial offline vision pilot; commits a0f7c10 and 1e60296.'],['7 December 2026','Unified agent runner, browser report and Colab bundle; commit 0b335c7.'],['8 December 2026','CLIP loading fix, returned-archive comparison and 20-frame developer audit; commits c2d8263, 2788be5 and bd825da.'],['12 December 2026','Matched-input policy control, exact cached replay, help-window review/evaluator and delivery report/slides.']], [120,383])
 para('Completed on 12 December: the developer returned help-window annotations and the bounded metrics were calculated without altering the frozen replay. The requested 13 December demonstration can use the report, slides and existing local HTML. New-player/room studies and independent usefulness assessment remain future work without a fabricated completion date.')
 heading('Reproduction commands')
 for text in ['python Research/validate_session.py SESSION_DIR','python Research/replay_saved_results.py --session SESSION.zip --results CLIP_RESULTS.zip --output NEW_DIR','python Research/evaluate_visual_labels.py --results CLIP_RESULTS.zip --labels visual_labels_20.csv --output NEW_DIR','python Research/evaluate_hint_windows.py --results REPLAY_DIR --labels hint_windows.json --output NEW_FILE.json','python -m unittest discover -s Research/Tests -p test_*.py']:
  para(text,styles['Code'])
 para('Raw session archives, individual annotations and HTML embedding game images remain private/local. Public delivery files contain code and aggregate evidence only. Source snapshot: '+source+'. Exact replay checks and aggregate status are included in protocol_and_status.json.')
 heading('Demonstration and attribution')
 para('Use the existing local CLIP agent.html: show 138s L1, 182s L2 and 219s L3, then explain the graph prerequisites and the acceptance-rate limitation. Model execution in Colab precedes HTML replay; no model runs in the browser. The submitted Proposal v0.6.1 identifies two authors: Sukhrob (220386) and Sunnat Po’latov (220063). Its role allocation assigns core method to Sukhrob and data/evaluation to Sunnat; completed per-person contribution was not independently audited. AI coding/document assistance is disclosed. No foundation model was trained. Submitted Proposal v0.6.1 and model/source licence terms remain reference documents; no new literature reproduction is claimed.')
 para('References for implementation: submitted project Proposal v0.6.1 (23 October 2026); torchvision MobileNetV3-Small ImageNet weights; openai/clip-vit-base-patch32 model card and pinned revision 3d74acf9a28c67741b2f4f2ea7635f0aaf6f0268; repository Research/DEVELOPMENT_TIMELINE.md. The Proposal\'s broader literature review is not presented as newly verified full-text analysis.')
 def footer(c,doc):
  c.setFont('Helvetica',8);c.setFillColor(colors.HexColor('#4c5966'));c.drawString(46,24,'EscapeRoom research | Offline prototype and preliminary pilot | 12 December 2026');c.drawRightString(A4[0]-46,24,str(doc.page))
 SimpleDocTemplate(str(OUT/'RESEARCH_PILOT_REPORT.pdf'),pagesize=A4,leftMargin=46,rightMargin=46,topMargin=35,bottomMargin=40,title='EscapeRoom offline research pilot',author="Sukhrob (220386); Sunnat Po’latov (220063)").build(story,onFirstPage=footer,onLaterPages=footer)
 slides=[
 ('Smart hints in VR escape rooms',['Offline EscapeRoom prototype and preliminary pilot','Sukhrob (220386) | Sunnat Po’latov (220063) | Team research','Prepared 12 December 2026; requested demonstration 13 December'],None),
 ('Research question and Computer Vision',['Question: can task rules improve when and how much to help?','Inputs: player-view frames + actions + puzzle graph','Vision: frozen MobileNet view features or CLIP image/text matching','Output: confirmed progress, no hint or levels 1-3','Offline processing is explicitly permitted by the Proposal'],None),
 ('Implemented agent',['Unity recorder -> synchronized frames/events -> frozen visual evidence','Shared progress memory -> rule prerequisites -> constrained hint text','10 fragments -> complete golden key -> red exit -> leave house','Two consistent visual observations, 3-second freshness, 30-second cooldown','Images do not establish object collection or player notice'],None),
 ('Actual data and reproducibility',['Main recording: 289.159 seconds, 535 events, 162 frames','Both model archives have identical frame IDs, times and SHA-256 hashes','CLIP really ran in the developer\'s Colab; no Qwen result is claimed','12 December: zero model calls; all five old journals reproduced exactly','One main session: no held-out-player/room result'],None),
 ('First human visual audit',['20 developer-labelled images; top-description acceptability','CLIP: 14/20 (70%); constant room/corridor: 13/20 (65%)','Difference: one frame; not overall agent accuracy','Failure example: piano matched to golden key at relative score 0.9873'],ROOT/'Research/Comparison_2026-12-08/visual_acceptability.png'),
 ('Matched-input policy control',['Generic control: same evidence, events, state and gates','Only hint selection omits graph prerequisites/node hint templates','Generic and graph policies: identical five times and levels','Content differs; a content-quality benefit has not been measured'],OUT/'policy_counts.png'),
 ('What the pilot does not prove',['No measured graph advantage for timing/levels on this recording','No independent stuck-state F1, usefulness or spoiler result','Progress is discrete/event-grounded, not a calibrated probability','No unseen-player/room test and no live Quest-assistance measurement','Frozen encoder fallback implemented; no generative VLM reasoning'],None),
 ('Designer help-opportunity audit',['20 windows: 13 assessed, 7 excluded; five marked help-needed','Graph policy: TP=2, FP=1, FN=3, TN=7; window F1=0.50','Same-input generic control: identical F1 and level acceptance','Graph levels accepted: 2 of 3 assessed emitted hints (66.7%)','Novice-oriented developer judgements, not verified player struggle'],None),
 ('Demonstration and conclusion',['Open the existing local CLIP agent.html; no internet required','Show 138s L1 -> 182s L2 -> 219s L3 and confirmed progress','Returned help-window labels now included; no model rerun needed','Discuss failures and limits; content usefulness remains unmeasured','Conclusion: working prototype and evidence, hypothesis not established'],None)]
 prs=Presentation();prs.slide_width=Inches(13.333);prs.slide_height=Inches(7.5)
 slide_pdf=canvas.Canvas(str(OUT/'DEFENSE_SLIDES.pdf'),pagesize=(960,540))
 for number,(title,bullets,image) in enumerate(slides,1):
  slide=prs.slides.add_slide(prs.slide_layouts[6]);slide.background.fill.solid();slide.background.fill.fore_color.rgb=RGBColor(13,24,37)
  titlebox=slide.shapes.add_textbox(Inches(.55),Inches(.35),Inches(12.2),Inches(.8));p=titlebox.text_frame.paragraphs[0];p.text=title;p.font.size=Pt(29);p.font.bold=True;p.font.color.rgb=RGBColor(139,225,217)
  text=slide.shapes.add_textbox(Inches(.6),Inches(1.45),Inches(6 if image else 12),Inches(5.4));tf=text.text_frame;tf.word_wrap=True
  for i,line in enumerate(bullets):
   p=tf.paragraphs[0] if i==0 else tf.add_paragraph();p.text='• '+line;p.font.size=Pt(20 if image else 24);p.font.color.rgb=RGBColor(235,241,248);p.space_after=Pt(19)
  if image:slide.shapes.add_picture(str(image),Inches(6.9),Inches(1.9),width=Inches(5.8))
  footerbox=slide.shapes.add_textbox(Inches(.6),Inches(7.0),Inches(12),Inches(.3));fp=footerbox.text_frame.paragraphs[0];fp.text=f'Offline research pilot | 12 December 2026 | {number}/{len(slides)}';fp.font.size=Pt(11);fp.font.color.rgb=RGBColor(170,188,205)
  slide_pdf.setFillColor(colors.HexColor('#0d1825'));slide_pdf.rect(0,0,960,540,fill=1,stroke=0);slide_pdf.setFillColor(colors.HexColor('#8be1d9'));slide_pdf.setFont('Helvetica-Bold',26);slide_pdf.drawString(40,487,title)
  slide_pdf.setFillColor(colors.HexColor('#ebf1f8'));slide_pdf.setFont('Helvetica',17 if image else 20);y=425
  for line in bullets:
   for part in textwrap.wrap('- '+line,width=49 if image else 91):slide_pdf.drawString(43,y,part);y-=25 if image else 28
   y-=13
  if image:slide_pdf.drawImage(str(image),505,165,width=415,height=255,preserveAspectRatio=True,anchor='c',mask='auto')
  slide_pdf.setFont('Helvetica',10);slide_pdf.setFillColor(colors.HexColor('#aabcd0'));slide_pdf.drawString(43,22,f'Offline research pilot | 12 December 2026 | {number}/{len(slides)}');slide_pdf.showPage()
 prs.save(OUT/'DEFENSE_SLIDES.pptx');slide_pdf.save()
 print('Built report, 9-slide PPTX/PDF, policy count chart and machine-readable status at',OUT)


if __name__=='__main__':
 p=argparse.ArgumentParser(description=__doc__);p.add_argument('--replay',type=Path,required=True);build(p.parse_args().replay)
