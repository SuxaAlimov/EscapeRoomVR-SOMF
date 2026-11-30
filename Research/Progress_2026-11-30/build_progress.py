"""Rebuild the progress addendum, editable Word report and combined proposal.

Usage: python build_progress.py --proposal /path/to/VR_Escape_Room_Proposal_v0.5.pdf
Requires reportlab, python-docx and PyMuPDF. No participant recordings are embedded.
"""
from pathlib import Path
import argparse
from xml.sax.saxutils import escape
import fitz
from reportlab.pdfgen import canvas
from reportlab.platypus import SimpleDocTemplate, Paragraph, Table, TableStyle, Spacer, PageBreak
from reportlab.lib.styles import getSampleStyleSheet, ParagraphStyle
from reportlab.lib import colors
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from docx import Document
from docx.shared import Inches, Pt

OUT = Path(__file__).resolve().parent
BLUE = '#164766'

# All dates below distinguish evidence of completed work from proposed deadlines.
PAGES = [
('01  Current implementation and evidence', [
 ('p', 'Project Progress Update — 30 November 2026. Sukhrob, ID 220386. Prepared for the progress demonstration on 1 December 2026. This addendum updates implementation/access status in proposal v0.5; the original six pages remain unchanged. Planned research has not been relabelled as completed.'),
 ('h', 'What has been developed over the project'),
 ('table', ['Recorded date', 'Work represented in repository', 'Evidence'], [
  ['17 Oct 2026', 'Project creation and initial Unity repository.', '331a843 / 9676a35'],
  ['5 Nov 2026', 'Hiding/flashlight integration; standalone Quest controls and build validation.', 'b2c051f / 8a5fd94'],
  ['9–10 Nov 2026', 'Piano encounter, storm/menu/death controls and Quest HUD/comfort changes.', '4e1ce25 / b16a937 / 0ef0a83'],
  ['16–18 Nov 2026', 'Furnished second floor, ten-fragment quest, dream sequence, hiding and forward-input fixes.', 'c1ce87d / 4e56a50 / e2c8ae0 / 323d7e4'],
  ['23 Nov 2026', 'Floor repairs, imported Jeep/player-driven pursuit, vehicle lighting and XR lifecycle fixes.', '4b06cb8 / 99fb1fa / e8dbe1f / cd85050'],
  ['30 Nov 2026', 'Optional capture/logging; rule graph, frozen-vision offline pilot, causal hint prototype, Colab notebook and tests.', 'a0f7c10 plus subsequent pilot source; separate branch'],
 ]),
 ('p', 'Dates above are Git commit dates, not proof of feature start dates, work duration or complete device validation. Game development supplies the experimental environment; the AI assistant is a separate research component.'),
 ('h', 'First desktop acquisition smoke test — actual evidence'),
 ('table', ['Measure', 'Observed evidence from supplied export'], [
  ['Duration / environment', '39.071 seconds; WindowsEditor; Unity 6000.6.6f1.'],
  ['Frames', '39 frame_saved entries; 512 × 288; mean capture interval 1.007 s (range 0.996–1.171 s). Explorer screenshot also shows 39 image files.'],
  ['Journal', '110 valid JSONL events; matching metadata counts; consistent IDs, monotonic times and previous-frame references.'],
  ['Actions present', 'Flashlight pickup/power, one fragment and inventory update, doors (player/enemy), three completed hiding entries and two exits.'],
  ['Termination / integrity', 'player_death → session_end; state closed; 0 reported failed frames, 0 rejected writes, no writer error.'],
 ]),
 ('p', 'Evidence scope: the user later supplied the full ZIP; all 39 JPEGs were decoded and validated. Actual pretrained MobileNetV3 inference ran on CPU for all frames. No frame met the 0.97 recurrence threshold. Visual conditions abstained; action-only companion emitted one nudge at 33 s. This is a feasibility pilot, not an accuracy or user-benefit study. A hiding transition completed about 4 ms after death; this lifecycle edge case remains open.'),
]),
('02  Research architecture and dated delivery plan', [
 ('p', 'Research question: under equal inference budget, does a structured rule/scenario graph improve progress/stuck-state detection and hint-level appropriateness over a vision-only assistant, including unseen players and rooms?'),
 ('h', 'Implemented foundation → planned assistant'),
 ('table', ['Stage', 'Purpose and present status'], [
  ['Frames + action history', 'IMPLEMENTED: optional 1 Hz scene-camera JPEG capture, synchronized event/pose/inventory records; separate local session directories. Desktop smoke test observed; Quest acquisition pending.'],
  ['Visual evidence', 'PILOT IMPLEMENTED: pretrained MobileNetV3-Small produces frozen image embeddings and visual-recurrence evidence. CLIP is optional/unverified; no Qwen run is claimed.'],
  ['Rule/scenario graph', 'PILOT IMPLEMENTED: JSON nodes for puzzle steps/objects and prerequisite edges, grounded in actual game code. Ten fragments → final key → exit; car key is a separate item. Random clue positions must not be assumed fixed.'],
  ['Progress + memory', 'PILOT IMPLEMENTED: causal known/attempted/unknown progress from allowed events; visual recurrence as a conservative difficulty cue. Calibrated per-step probabilities remain planned.'],
  ['Intervention + hint', 'PILOT IMPLEMENTED: silence or curated levels 1–3, expert/companion timing and context gates. Separate artificial replay exercises escalation; human spoiler/usefulness validation remains planned.'],
 ]),
 ('h', 'Proposed short-term deadlines — owner: Sukhrob'),
 ('table', ['Target date', 'Part and reviewable deliverable', 'Status at 30 Nov'], [
  ['30 Nov', 'Capture/logging + graph + actual frozen-vision run + offline hint prototype and notebook.', 'Pilot completed; no accuracy claim.'],
  ['1 Dec', 'Professor checkpoint: game + capture demo, export evidence, architecture and this progress report.', 'Prepared; presentation pending.'],
  ['1–2 Dec', 'Quest acquisition, lifecycle edge-case check; review graph and annotation guide.', 'Planned.'],
  ['3 Dec', 'Review real frozen-encoder pilot; attempt semantic CLIP/VLM; gather labelled stuck examples.', 'Planned; model availability risk.'],
  ['4–5 Dec', 'Calibrate/refine the existing heuristic estimator and graded hint prototype on validation data.', 'Planned.'],
  ['By 6 Dec', 'Small approved/consented session set and independent progress/help-need labels.', 'Planned; access/approval dependent.'],
  ['7 Dec', 'Baseline comparison and graph/history ablations on available held-out data.', 'Planned; scope depends on data.'],
  ['8–9 Dec', 'Measured results, error analysis, report, demonstration video and buffer.', 'Planned; proposed readiness target.'],
 ]),
 ('p', 'These are proposed internal targets, not lecturer-confirmed submission dates. The 1 December checkpoint demonstrates progress, not a completed AI system. If resources are limited, restrict the pilot to a connected puzzle segment; do not claim unseen-room generalization without separate room tests. Real-time headset inference is outside the current target.'),
]),
('03  Evaluation, demonstration and remaining work', [
 ('h', 'What to demonstrate on 1 December (about 4 minutes)'),
 ('table', ['Time', 'Show and explain'], [
  ['0:00–0:40', 'Existing Unity environment: the game is the research testbed. State the question: when to help and how much to reveal.'],
  ['0:40–1:50', 'Enable Recording Enabled in research settings; Play → Start; pick up flashlight/fragment, interact with a door, hide/exit, stop with F9. Keep the tested export ready if live play fails.'],
  ['1:50–2:40', 'Open the session directory: frames/, events.jsonl, session_metadata.json. Show one image and its matching frame entry, then the inventory/fragment event.'],
  ['2:40–3:20', 'Show offline demo.html: real images/features and causal decisions. Distinguish actual session results from the labelled artificial hint-escalation test.'],
  ['3:20–4:00', 'Show p. 8 architecture and dated remaining parts; ask the lecturer to confirm pilot scope, participant approval and checkpoint expectations.'],
 ]),
 ('h', 'Planned comparison and success criteria'),
 ('p', 'Compare (A) vision-only VLM, (B) idle-timer heuristic and (C) rule-conditioned assistant. Control model, sampled windows, inference calls/tokens and available inputs; document any intentional differences. Keep acquisition logs separate from model-input exports: privileged game state must not silently reveal answers to one method. Use independently annotated help-need onset, progress states and acceptable hint levels.'),
 ('p', 'Metrics: progress/stuck-state F1; mean intervention timing error in seconds; spoiler rate; usefulness/level ratings and annotator agreement; processing time per decision. Ablations: no graph, incorrect-room graph and no action history. Split by participant and room, never random adjacent frames. Use at least three seeds for trained components when applicable; report uncertainty and small-sample limitations. No experimental scores are available yet.'),
 ('h', 'Known limitations and immediate checks'),
 ('p', '• Quest capture, image orientation and headset overhead are unverified. Images are center-cropped mono scene renders, without screen-space overlays; they are not headset-compositor screenshots. Known passthrough integrations block images.\n• Desktop export does not test failed puzzle actions, successful escape, all pause/restart paths or native APK compilation. Six writer tests and 23 Python tests passed; API-facade checks are not Unity compilation.\n• Fix/retest the death–hiding overlap; ensure successful-action snapshots describe committed state. Current random player IDs rotate every session: an approved pseudonymous participant/session mapping is needed for participant-wise splits.\n• A graph, frozen-encoder recurrence baseline and curated hint policy now work offline. A full VLM and calibrated progress/stuck estimator remain unimplemented. No accuracy, user benefit or generalization claim is made. Volunteer approvals, model/data licences and full-text literature verification remain pending.'),
 ('h', 'Reproducible evidence and ownership'),
 ('p', 'Individual project: Sukhrob owns integration, graph, models/policy and evaluation, with assistance disclosed below. Repository: github.com/SuxaAlimov/EscapeRoomVR-SOMF. Research branch: research/phase1-data-collection; implementation commit a0f7c10. Reproduction/configuration: Research/README.md; schema: Research/DATA_SCHEMA.md; dated history: Research/DEVELOPMENT_TIMELINE.md. See Research/PILOT_GUIDE.txt and the Colab notebook for the offline prototype. Raw recordings and the HTML with embedded frames remain local, outside Git.'),
 ('p', 'Assistance disclosure: ChatGPT/Codex assisted implementation, export inspection and preparation of this addendum. The student is responsible for reviewing the code, reproducing the results, verifying references and presenting the limitations. The original proposal contains its own earlier disclosure.'),
])]

def build_pdf(path, offset):
    pdfmetrics.registerFont(TTFont('DejaVu', '/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'))
    pdfmetrics.registerFont(TTFont('DejaVuBold', '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'))
    styles = getSampleStyleSheet()
    styles.add(ParagraphStyle(name='BodyCustom', fontName='DejaVu', fontSize=8.4, leading=11.5, spaceAfter=7))
    styles.add(ParagraphStyle(name='CellCustom', fontName='DejaVu', fontSize=7.6, leading=10))
    styles.add(ParagraphStyle(name='TitleCustom', fontName='DejaVuBold', fontSize=15, leading=19, textColor=colors.HexColor(BLUE), spaceAfter=12))
    styles.add(ParagraphStyle(name='SubCustom', fontName='DejaVuBold', fontSize=10, leading=14, spaceBefore=4, spaceAfter=6, textColor=colors.HexColor(BLUE)))
    def para(s, style='BodyCustom'):
        return Paragraph(escape(s).replace('\n', '<br/>'), styles[style])
    flow = []
    for n,(title,items) in enumerate(PAGES):
        if n: flow.append(PageBreak())
        flow.append(para(title, 'TitleCustom'))
        for item in items:
            if item[0]=='p': flow.append(para(item[1]))
            elif item[0]=='h': flow.append(para(item[1], 'SubCustom'))
            else:
                heads,rows=item[1:]
                widths=([78,300,133] if len(heads)==3 else [123,388])
                if heads[0]=='Target date': widths=[65,324,122]
                t=Table([[para(c,'CellCustom') for c in row] for row in [heads]+rows], colWidths=widths, repeatRows=1, hAlign='LEFT')
                t.setStyle(TableStyle([('BACKGROUND',(0,0),(-1,0),colors.HexColor('#dce8ef')),('VALIGN',(0,0),(-1,-1),'TOP'),('ROWBACKGROUNDS',(0,1),(-1,-1),[colors.HexColor('#f3f6f8'),colors.white]),('LINEBELOW',(0,0),(-1,0),.6,colors.HexColor(BLUE)),('LEFTPADDING',(0,0),(-1,-1),6),('RIGHTPADDING',(0,0),(-1,-1),6),('TOPPADDING',(0,0),(-1,-1),5),('BOTTOMPADDING',(0,0),(-1,-1),5)]))
                flow.extend([t, Spacer(1,8)])
    def page(c,doc):
        c.setFont('DejaVu',8);c.setFillColor(colors.HexColor(BLUE))
        c.drawString(42,813,'COMPUTER VISION  /  ESCAPEVRROOM  /  PROGRESS ADDENDUM')
        c.setStrokeColor(colors.HexColor('#c1ced6'));c.line(42,802,553,802)
        c.setFont('DejaVu',7);c.drawString(42,25,'30 November 2026 • Evidence and plans are reported separately')
        c.drawRightString(553,25,f'Computer Vision Research Projects | {doc.page+offset}')
    SimpleDocTemplate(str(path),pagesize=(595.304,841.89),leftMargin=42,rightMargin=42,topMargin=53,bottomMargin=42,title='EscapeVrRoom — Project Progress Update — 30 November 2026',author='Sukhrob (with disclosed ChatGPT/Codex assistance)').build(flow,onFirstPage=page,onLaterPages=page)

def build_docx(path):
    d=Document();sec=d.sections[0];sec.top_margin=Inches(.55);sec.bottom_margin=Inches(.55)
    sec.left_margin=sec.right_margin=Inches(.6)
    normal=d.styles['Normal'];normal.font.name='Calibri';normal.font.size=Pt(9)
    normal.paragraph_format.space_after=Pt(5)
    for n,(title,items) in enumerate(PAGES):
        if n:d.add_page_break()
        d.add_heading(title,level=1)
        for item in items:
            if item[0]=='p':d.add_paragraph(item[1])
            elif item[0]=='h':d.add_heading(item[1],level=2)
            else:
                heads,rows=item[1:];t=d.add_table(rows=1,cols=len(heads));t.style='Light Shading Accent 1'
                for c,v in zip(t.rows[0].cells,heads):c.text=v
                for row in rows:
                    for c,v in zip(t.add_row().cells,row):c.text=v
    d.core_properties.title='EscapeVrRoom — Progress Update — 30 November 2026'
    d.core_properties.author='Sukhrob'
    d.save(path)

def main():
    ap=argparse.ArgumentParser();ap.add_argument('--proposal',type=Path,required=True);a=ap.parse_args()
    add=OUT/'Project_Progress_Update_2026-11-30.pdf';build_pdf(add,6)
    build_docx(OUT/'Project_Progress_Update_2026-11-30.docx')
    with fitz.open(a.proposal) as original, fitz.open(add) as extra:
        assert len(original)==6, 'Expected supplied six-page v0.5 proposal'
        assert len(extra)==3, f'Addendum overflowed: {len(extra)} pages'
        combined=fitz.open();combined.insert_pdf(original);combined.insert_pdf(extra)
        combined.set_metadata({'title':'VR Escape Room Proposal v0.5 + Progress Update (30 November 2026)','author':'Sukhrob'})
        combined.save(OUT/'VR_Escape_Room_Proposal_with_Progress_2026-11-30.pdf')
    print('Created three-page addendum, editable Word and nine-page combined proposal.')

if __name__=='__main__':main()
