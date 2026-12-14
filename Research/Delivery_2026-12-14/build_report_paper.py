"""Final research report: frozen offline evidence + separately bounded live extension."""
from pathlib import Path
import json
from reportlab.platypus import SimpleDocTemplate,Paragraph,Spacer,Table,TableStyle,PageBreak
from reportlab.lib.styles import getSampleStyleSheet,ParagraphStyle
from reportlab.lib.pagesizes import A4
from reportlab.lib import colors

ROOT=Path(__file__).resolve().parents[2];OUT=Path(__file__).resolve().parent
styles=getSampleStyleSheet();styles.add(ParagraphStyle('BodyReport',parent=styles['BodyText'],fontSize=10,leading=13,spaceAfter=7))
body=styles['BodyReport'];story=[];markdown=[]

def para(text):story.append(Paragraph(text,body));markdown.append(text.replace('<b>','**').replace('</b>','**'))
def head(text):story.append(Paragraph(text,styles['Heading2']));markdown.append('\n## '+text)
def title(text):story.append(Paragraph(text,styles['Title']));markdown.append('# '+text)
def page():story.append(PageBreak());markdown.append('\n---\n')
def table(rows,widths):
    flow=Table([[Paragraph(str(c),body) for c in row] for row in rows],colWidths=widths,repeatRows=1)
    flow.setStyle(TableStyle([('BACKGROUND',(0,0),(-1,0),colors.HexColor('#dce8ef')),('GRID',(0,0),(-1,-1),.3,colors.HexColor('#9aadb9')),('VALIGN',(0,0),(-1,-1),'TOP'),('LEFTPADDING',(0,0),(-1,-1),6),('RIGHTPADDING',(0,0),(-1,-1),6),('TOPPADDING',(0,0),(-1,-1),5),('BOTTOMPADDING',(0,0),(-1,-1),4)]))
    story.extend([flow,Spacer(1,9)])
    markdown.extend(['| '+' | '.join(str(x) for x in rows[0])+' |','| '+' | '.join('---' for _ in rows[0])+' |']+['| '+' | '.join(str(x) for x in row)+' |' for row in rows[1:]])

title('Smart hints in VR escape rooms')
para('<b>When to help and how much: a rule-conditioned visual-assistance pilot and live desktop extension</b>')
para("Sukhrob Alimov (220386) and Po'latov Sunnat (220063)<br/>Computer Vision research project | Lecturer: Ibragim Atadjanov<br/>Report updated 14 December 2026 | Submitted Proposal v0.6.1: 23 October 2026")
head('Abstract')
para('We investigate proactive assistance for a human player in an existing VR escape room. A frozen visual encoder processes egocentric rendered-game frames, successful events maintain confirmed progress, and a puzzle dependency graph constrains graded hints. An offline pilot compares several policies on one 289.159-second session containing 162 frames and 535 events. CLIP top-description acceptability is 14/20 in a developer audit, compared with 13/20 for a post-hoc constant room/corridor reference. In 13 assessed help-opportunity windows, the graph policy and a matched-input generic control both achieve window F1=0.50. Thus this pilot does not establish a graph advantage or benefit to players.')
para('A later desktop bridge connects the current Unity recording to a local CLIP service and displays hints in Game. Author screenshots supplied on 14 December show baseline L1-L3. A new engine-augmented context policy adds control instructions, chase advice and memory of observed painting clues; its gameplay scenarios and usefulness remain untested. This implementation extension is reported separately from the frozen offline evaluation.')
head('1. Problem and research question')
para('The assistant should help the player without solving the game for them. Early or overly explicit advice can reveal a puzzle; late help may frustrate. Our question is whether rule/scenario conditioning improves intervention timing and level over comparable visual assistance under an equal inference budget. Outputs are no hint or level 1 (nudge), 2 (direction), or 3 (explicit action). The system is a constrained perception-memory-policy assistant, not a generative language model or an autonomous game player.')
head('2. Role of Computer Vision')
para('Rules describe possible next steps but do not show the current view. Frozen MobileNetV3-Small measures view recurrence; frozen CLIP ViT-B/32 matches a frame to a closed set of candidate descriptions [1-4]. These are actual model outputs, but neither establishes player attention, possession or puzzle completion. The implementation uses no Qwen inference, foundation-model training, gaze tracking or real-world passthrough. Frozen features and offline processing follow the fallback described in the submitted Proposal.')
page()
title('Method and evidence boundaries')
head('3. Offline architecture')
table([['Stage','Implementation'],['Capture and timebase','Optional scene-only Unity camera capture; frame IDs and monotonic timestamps synchronized with interaction/event journals. Separate anonymous session directories.'],['Perception','MobileNetV3 recurrence or pinned CLIP image/text similarities over fixed candidates. Similarities are not calibrated probabilities or object localization.'],['Progress and graph','Successful actions confirm distinct fragments and completed steps: ten fragments -> full golden key -> red exit -> leave house. Six fragments downstairs, four upstairs; one behind a movable painting. Exact placements vary.'],['Hint policy','Companion setting: 25 s without confirmed progress, two consistent observations, image age <=3 s, 30 s cooldown; menu, hiding, locks, terminal and forest suppression. Graded text is constrained by graph prerequisites.'],['Evidence review','Saved JSONL decisions and offline HTML replay; human visual-description audit and separate help-window labels. No model executes inside the HTML.']], [105,398])
head('4. Live desktop extension: a separate condition')
para('The local Python service loads CLIP once and reads the actively written Unity session journal. Unity asynchronously requests decisions over loopback HTTP and draws accepted hints. Responses are checked against session identity, evidence age, current inventory and gameplay state. Service availability is optional and failure does not control movement, collect items or open doors. Android/standalone Quest deployment is not provided by this desktop bridge.')
table([['Live advice','Actual source / boundary'],['Ordinary puzzle hint','CLIP + confirmed actions + graph. It remains a rule-based heuristic.'],['Interaction control','Nearby camera-ray geometry and the target script\'s real key/range; e.g. approach, aim and press E. This is engine telemetry, not a CLIP localization result.'],['Chase safety','GhostChase state. Advice prioritizes breaking sight and finding a barrel/wardrobe; a visible hiding type may be named. Safe navigation is not guaranteed.'],['Painting memory','Previously camera-observed geometry and inventory. A specific fragment is recalled only after observation and while uncollected; otherwise a suggestion to recheck a fallen painting is conditional.']], [105,398])
para('Live logs explicitly label hint_kind, evidence_source, requires_visual and policy_version. Context snapshots are stored separately, and Unity logs accepted display decisions and their evidence source. These additional engine inputs create a new live_engine_augmented condition. It has not been evaluated with the old labels or included in old comparison tables.')
page()
title('Data, baselines and pilot results')
head('5. Data and protocol')
para('The main comparison uses one supplied recording: 289.159 seconds, 162 rendered images at 512 x 288 and 535 events. The returned MobileNet and CLIP archives match frame IDs, image SHA-256 hashes, paths, timestamps, graph and settings. A cached replay on 12 December made no new model calls and exactly reproduced five original decision journals. A generic control then received the same visual cache, actions, shared progress extraction, thresholds and lifecycle gates. Only graph-based hint selection/node text was omitted. This is a policy control, not removal of all game knowledge.')
head('6. Offline comparisons')
metrics=json.loads((ROOT/'Research/Delivery_2026-12-12/help_window_metrics.json').read_text())
names={'idle_timer':'Idle timer','vision_only':'CLIP vision only','graph_vision':'CLIP + graph, no actions','graph_events':'Actions + graph','multimodal_generic':'CLIP + actions + generic','graph_multimodal':'CLIP + actions + graph','mobilenet_graph_multimodal':'MobileNet + actions + graph'}
rows=[['Condition','TP/FP/FN/TN','Window F1','Accepted levels']]
for key,result in metrics['conditions'].items():
    rows.append([names[key],'/'.join(str(result[k]) for k in ['tp','fp','fn','tn']),f"{result['window_intervention_f1']:.3f}",f"{result['accepted_emitted_hint_levels']}/{result['emitted_hints_in_assessed_windows']}" if result['emitted_level_acceptability'] is not None else 'N/A'])
table(rows,[204,117,81,101])
para('A window is positive when the developer judged that some help could be appropriate, and a predicted intervention is any emitted hint in its half-open 15-second interval. F1=2TP/(2TP+FP+FN); it is not accuracy, help-onset timing error, or a measure of usefulness. N/A means no emitted hint was available for level acceptance.')
head('7. Visual-description audit')
table([['Top-description source','Accepted / reviewed','Rate'],['CLIP best candidate','14 / 20','70%'],['Constant room/corridor, post-hoc','13 / 20','65%']],[245,155,103])
para('Acceptance means the top description belongs to the developer\'s acceptable-label set. The audit has one annotator and one session, selected by uniformly spaced frame indices after reviewing the demonstration. It is not overall agent accuracy or detector recall. MobileNet recurrence does not have a semantic-class acceptability score.')
page()
title('Interpretation and failure analysis')
head('8. Timing, level and content')
para('The graph and matched-input generic policies emit at the same five moments: 138, 182, 219, 250 and 280 seconds, at levels 1, 2, 3, 3 and 3. All five graph hints target fragment collection and use the broad corridor cue. The policies differ in text, but text usefulness and spoiler effects were not measured. The later contextual extension was motivated by these broad repeated templates; it is an implementation change, not an evaluated improvement.')
head('9. Limits of the help-window audit')
para('Twenty fixed windows were supplied; thirteen are assessed (five help-positive and eight no-help), and seven uncertain or unanswered windows are excluded identically across methods. The graph policy hits two of five positives and emits in one negative: TP=2, FP=1, FN=3, TN=7. Two of its three hints emitted in assessed windows have an accepted level (2/3, 66.7%). The matched generic control has the same results. The earlier L1 and L2 decisions occur in excluded windows.')
para('All five positive windows accept only level 3. Five assessed negative windows lack a fresh image, a limitation retained and flagged rather than silently relabelled. Notes describe possible support for novices, not verified struggle of the recorded player. Two team authors are not two independent annotators. These labels cannot establish real-user stuck detection, intervention onset error or help benefit.')
head('10. Visual failure example')
para('At 38.093 s the visible content is a piano keyboard, while CLIP selects golden_key with relative score 0.9873. The candidate vocabulary has no piano description. This high closed-set similarity is not calibrated correctness. The exploratory example is outside the 20-frame audit. In three reviewed images labelled with a fragment, key_fragment was never the top candidate; this is not an estimate of detector recall.')
head('11. Why engine context is not a CV result')
para('The live extension can obtain exact control bindings, enemy chase state and geometrically visible target identities from Unity. They are useful operational signals, but they are privileged simulator telemetry. We do not claim that CLIP detected Slendrina, localized a tiny key fragment, inferred an unseen cache or proved what the user noticed. Any future evaluation must compare controls with the same additional inputs and record actual delivered advice, not combine the new policy with frozen pilot scores.')
head('12. Current conclusion')
para('We have a reproducible offline prototype, bounded pilot measurements and a desktop Unity connection with author-provided baseline screenshots. The current study does not confirm that graph conditioning improves hint timing/level, content quality or player outcomes. Context-specific advice is a testable extension; no positive result is invented for it.')
page()
title('Implementation, validation and actual dates')
head('13. Development evidence')
table([['Actual date','Completed work / evidence'],['23 October 2026','Submitted team Proposal v0.6.1; remains an unchanged planning document.'],['30 November 2026','Recording instrumentation, session schema, graph and initial visual pilot.'],['7 December 2026','Unified offline agent, Colab runner and browser decisions.'],['8 December 2026','CLIP checkpoint fix, archive comparison and developer visual audit.'],['12 December 2026','Matched-input control, cached reproduction, help-window audit and report.'],['13 December 2026','Preparation/review of defense materials; not a claimed experimental session.'],['14 December 2026','Desktop CLIP/HTTP bridge, baseline L1-L3 shown in author Unity screenshots, live contextual extension and updated materials. New context gameplay scenarios still need checking.']], [105,398])
head('14. Validation levels')
para('The current synthetic Python suite has 87 passing tests, including streaming journals, HTTP, freshness, duplicate evidence, session reset and new context policy regressions. C# checks use API facades and actual background-writer logic. A separate smoke test loads the real pinned CLIP model and passes two packets containing a previously published game frame through HTTP; it reaches a level-1 decision. This is a software check, not a new gameplay recording or accuracy benchmark. Current runs and exact commits are available in repository GitHub Actions.')
para('Author screenshots show baseline live L1-L3 at 0/10 and 2/10 states. They do not establish all safeguards, measured latency, control/chase/painting behavior, human benefit or headset comfort. These new scenarios require local Unity play tests and retained journals. No full native Unity or Meta Quest test has been run in the cloud environment.')
head('15. Reproduction and demonstration')
para('Repository: github.com/SuxaAlimov/EscapeRoomVR-SOMF; branch research/phase1-data-collection. Python 3.11, matched CPU torch 2.7.1/torchvision 0.22.1 and pinned visual requirements are documented in Research/LIVE_AGENT_SETUP_RU.md. Stop Play and the previous Python service before updating. Copy the launch command from Escape Room / Research / Live Agent, wait for LIVE AGENT READY, then start Unity gameplay. The application records proposed and accepted hints separately. The code archive is a review snapshot; the complete Unity project and assets remain in the repository.')
page()
title('Limitations, next work and references')
head('16. Limitations and next steps')
para('The quantitative evaluation has one main session and one developer annotator. There are no held-out players/rooms, independent hint-content ratings, calibrated progress probabilities, measured spoiler reduction or user-benefit outcomes. CLIP is a closed-set description matcher and the new engine-assisted policy has different inputs. Standalone Quest deployment and measured VR comfort/latency remain untested.')
para('Immediate work is to run and document actual Unity scenarios: an observed target and its interaction key, a genuine chase with a visible hiding spot, an observed painting/fragment reminder, collection removing that reminder, and menu/death/new-session suppression. Each case must be marked tested, failed or not observed. Further research should freeze updated policies, collect approved new sessions, create independent labels and compare equivalent-input controls. We give no fabricated completion date for these studies.')
head('17. Data and attribution')
para('Record only rendered virtual-game views and anonymous session/player identifiers; no passthrough footage or model weights are distributed. Raw recordings and individual annotations remain local unless explicitly approved for sharing. The submitted Proposal assigns core graph/policy work to Sukhrob and data/baseline/evaluation work to Sunnat; planned roles are not an independently audited contribution record. Claude assisted Proposal preparation; ChatGPT/Codex assisted code, debugging and materials. Authors are responsible for checking code, claims, sources and actual test outcomes.')
head('References and source artifacts')
for text in [
'[1] A. Radford et al. Learning Transferable Visual Models From Natural Language Supervision. ICML, 2021. arXiv:2103.00020. CLIP architecture reference; no reproduction of its training is claimed.',
'[2] A. Howard et al. Searching for MobileNetV3. ICCV, 2019. arXiv:1905.02244. Frozen encoder architecture reference.',
'[3] openai/clip-vit-base-patch32 model card. https://huggingface.co/openai/clip-vit-base-patch32. Implemented snapshot: 3d74acf9a28c67741b2f4f2ea7635f0aaf6f0268.',
'[4] torchvision MobileNetV3-Small ImageNet weights and model documentation. https://docs.pytorch.org/vision/stable/models/mobilenetv3.html.',
'[5] Team submitted Proposal v0.6.1, 23 October 2026; offline-fallback plan and original research scope. Its broader literature review is not claimed as newly verified full-text analysis.',
'[6] Repository artifacts: Research/Delivery_2026-12-12/help_window_metrics.json, Research/Comparison_2026-12-08/visual_metrics.json, Research/DEVELOPMENT_TIMELINE.md and Research/LIVE_AGENT_SETUP_RU.md. Frozen offline data and new live implementation are reported separately.'
]:para(text)

def footer(c,doc):
    c.setFont('Helvetica',8);c.setFillColor(colors.HexColor('#536574'));c.drawString(46,24,'EscapeRoom Research | Offline pilot + separate live extension | 14 December 2026');c.drawRightString(A4[0]-46,24,str(doc.page))
SimpleDocTemplate(str(OUT/'Research_Report_Paper_2026-12-14.pdf'),pagesize=A4,leftMargin=46,rightMargin=46,topMargin=35,bottomMargin=40,title='Smart hints in VR escape rooms — research report',author="Sukhrob Alimov; Po'latov Sunnat").build(story,onFirstPage=footer,onLaterPages=footer)
(OUT/'Research_Report_Paper_2026-12-14.md').write_text('\n\n'.join(markdown)+'\n',encoding='utf-8')
