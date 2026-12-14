"""Update implementation status; preserve frozen offline measurements and submitted Proposal."""
from pathlib import Path
from copy import deepcopy
import json
from pptx import Presentation
from pptx.util import Inches,Pt
from pptx.dml.color import RGBColor
from pptx.enum.shapes import MSO_SHAPE
from reportlab.platypus import SimpleDocTemplate,Paragraph,Spacer
from reportlab.lib.styles import getSampleStyleSheet,ParagraphStyle
from reportlab.lib import colors
from reportlab.lib.pagesizes import A4

ROOT=Path(__file__).resolve().parents[2]
OUT=Path(__file__).resolve().parent
NAVY='0E2A49';TEAL='00858C';INK='17364D'

def replace_all_text(prs, replacements):
    for slide in prs.slides:
        for shape in slide.shapes:
            frames=[]
            if shape.has_text_frame:frames.append(shape.text_frame)
            if shape.has_table:
                frames.extend(cell.text_frame for row in shape.table.rows for cell in row.cells)
            for frame in frames:
                for paragraph in frame.paragraphs:
                    for old,new in replacements.items():
                        if old not in paragraph.text:continue
                        if any(old in run.text for run in paragraph.runs):
                            for run in paragraph.runs:run.text=run.text.replace(old,new)
                        elif paragraph.runs:
                            text=paragraph.text.replace(old,new)
                            paragraph.runs[0].text=text
                            for run in list(paragraph.runs)[1:]:run.text=''
                        else:paragraph.text=paragraph.text.replace(old,new)


def write_presentation(source):
    prs=Presentation(source)
    replacements={
    'Proposal v0.6.1 (23 October 2026) · Defense, 13 December 2026':'Submitted Proposal: 23 October 2026 · Updated: 14 December 2026',
    'Real recorded game frame (138 s). Offline prototype and preliminary pilot.':'Frame used for the 138 s decision. Frozen offline pilot + desktop live extension.',
    'Target agent vs. current prototype':'Target agent and current implementation',
    'Offline prototype on a recorded session':'Offline pilot evaluated on one recording',
    'Record session → run models on frames → agent decides → review in browser':'Desktop live: Unity frames/events → local CLIP → hints in Game',
    'Real saved decisions, replayed from files':'Context tips added; new behavior checks pending',
    'Not implemented: hints inside Unity · a model inside the HTML demo · real-time Quest inference':'Desktop L1–L3 shown in author screenshots. New context scenarios need play tests. Quest untested.',
    'The policy decides whether to hint. Text is fixed per level.':'Rule-based text: graded puzzle hints plus new live context tips.',
    'Careful: a frame does not prove that the player noticed an object.':'Camera visibility does not prove notice. Engine context is labelled separately from CLIP.',
    'Data and reproducible protocol':'Offline evaluation data and protocol',
    'Baselines and matched-input control':'Offline baselines and matched-input control',
    'Visual audit and a recognition failure':'Offline visual audit and a recognition failure',
    'Help-window audit':'Offline help-window audit',
    'A recorded demo example':'A recorded offline demo example',
    'Working offline prototype':'Offline pilot + live desktop Unity bridge',
    'Help value, hint text quality, spoilers':'Hint usefulness, text quality and spoilers',
    'Live hints in the game or on Quest':'New context gameplay checks; Quest deployment',
    'On this record, the graph advantage is not confirmed.':'In this recording, the graph advantage is not confirmed.',
    '13 Dec':'14 Dec',
    'Final check, defense':'Desktop hints shown; context extension added',
    'Revise visual descriptions on development data':'Test new context tips; revise visual descriptions',
    'Offline; no live Quest inference':'Offline pilot + live desktop bridge; Quest untested',
    }
    replace_all_text(prs,replacements)
    notes={
      0:'[Sukhrob, 20 с] Это обновлённая версия от 14 декабря. В исследовании остался исходный офлайн-пилот, а теперь мы также подключили помощника к текущей игре Unity на ПК.',
      2:'[Sukhrob, 35 с] Раньше подсказки только воспроизводились в HTML. Сейчас Python с CLIP получает кадры текущей сессии, а Unity показывает подсказки. Автор прислал скриншоты L1–L3. Мы добавили контекстные советы, но их игровые сценарии нужно проверить отдельно. Quest не проверяли.',
      3:'[Sukhrob, 35 с] CLIP сопоставляет изображения с описаниями; события подтверждают прогресс. Новые кнопки взаимодействия, геометрическая видимость и погоня приходят отдельно из движка. Мы не выдаём эти данные за распознавание нейросети и не включаем новую политику в старые метрики.',
      9:'[Sukhrob, 35 с] Эти три момента относятся к старой записанной сессии и использованы в офлайн-оценке. Для живого показа переключаемся в Unity. Новые советы не следует сравнивать с этими числами без новой разметки.',
      10:'[Sukhrob и Sunnat, 35 с] Есть воспроизводимый офлайн-пилот и подключение к Unity на компьютере, базовые L1–L3 показаны автором. Новые контекстные сценарии требуют игрового теста. Польза подсказок и преимущество графа ещё не доказаны.',
      11:'[Оба, 30 с] 30 ноября — запись; 7 декабря — агент; 8 декабря — CLIP и визуальная оценка; 12 декабря — сравнение и отчёт; 13 декабря — подготовка материалов; 14 декабря — живой desktop-запуск и контекстное расширение. Дата сдачи не подменяет фактическую дату реализации.'}
    for index,text in notes.items():prs.slides[index].notes_slide.notes_text_frame.text=text
    # A new live-status slide; no invented screenshot or experimental score.
    live=prs.slides.add_slide(prs.slide_layouts[0])
    def box(x,y,w,h,fill):
        sh=live.shapes.add_shape(MSO_SHAPE.ROUNDED_RECTANGLE,Inches(x),Inches(y),Inches(w),Inches(h));sh.fill.solid();sh.fill.fore_color.rgb=RGBColor.from_string(fill);sh.line.fill.background();return sh
    def txt(x,y,w,h,text,size=16,color=INK,bold=False):
        sh=live.shapes.add_textbox(Inches(x),Inches(y),Inches(w),Inches(h));tf=sh.text_frame;tf.word_wrap=True
        tf.margin_left=tf.margin_right=Inches(.04)
        for index,line in enumerate(text.split('\n')):
            p=tf.paragraphs[0] if index==0 else tf.add_paragraph();p.text=line;p.font.name='Arial';p.font.size=Pt(size);p.font.bold=bold;p.font.color.rgb=RGBColor.from_string(color);p.space_after=Pt(9)
        return sh
    txt(.5,.28,9,.7,'Live desktop extension — 14 December',28,NAVY,True)
    cards=[('CONTROLS','Aim at an observed item. Move into range and press its actual interaction key.','Source: camera ray + game controls'),
           ('CHASE SAFETY','During an actual chase: break line of sight; find a barrel or wardrobe and press E nearby.','Source: enemy state; not a CLIP detection'),
           ('PAINTING MEMORY','Recheck an observed fallen painting. A specific fragment is recalled only if previously observed and still uncollected.','Source: observed geometry + inventory')]
    for i,(title,body,source) in enumerate(cards):
        x=.5+i*3.05;box(x,1.25,2.9,2.75,'EDF4F6');txt(x+.14,1.42,2.6,.4,title,15,TEAL,True);txt(x+.14,1.95,2.6,1.35,body,16);txt(x+.14,3.35,2.6,.55,source,11)
    box(.5,4.23,9,.78,'FFF0DB');txt(.65,4.29,8.7,.65,'Baseline live L1–L3: shown in author Unity screenshots. New context behavior: added; gameplay tests pending. Old pilot metrics stay unchanged.',13)
    live.notes_slide.notes_text_frame.text='[Sukhrob, 40 с] Эти новые советы отвечают на практические вопросы игрока. Кнопка берётся из скрипта, погоня — из GhostChase. Для картины различаем условный совет и память о конкретном ранее видимом фрагменте. Источники отдельно записаны в журнале. Программные тесты не заменяют игровую проверку. Если новые сценарии не проверены, так и говорим.'
    ids=prs.slides._sldIdLst;new_id=ids[-1];ids.remove(new_id);ids.insert(10,new_id)
    for index,slide in enumerate(prs.slides,1):
        for shape in slide.shapes:
            if shape.has_text_frame and shape.text.strip().isdigit() and shape.top>Inches(5):
                shape.text_frame.paragraphs[0].text=str(index)
    prs.save(OUT/'Smart_Hints_Defense_Updated_2026-12-14.pptx')


def write_poster():
    prs=Presentation(ROOT/'Research/Poster/EscapeRoom_Research_Poster_Editable.pptx')
    replacements={
      'Sukhrob (ID 220386)': 'Sukhrob Alimov (ID 220386)',
      'This pilot: build an offline helper for a human player, then compare its behaviour and review its errors. New-player/room benefit remains untested.':'Offline pilot evaluated. Live desktop hints shown in Unity (14 Dec). New context tips added; their gameplay checks and user benefit remain pending.',
      '3  Methods and agent':'3  Methods: frozen offline pilot',
      'Working offline pipeline: frames and events become traceable, graded hint decisions.':'Live engine context: controls, chase safety, painting memory. Gameplay checks pending.',
      'Roles per Proposal v0.6.1: Sukhrob - core method; Sunnat - data, baselines and evaluation.':'Roles per Proposal v0.6.1: Sukhrob Alimov - core method; Sunnat - data and evaluation.',
      'Actual pilot evidence through 12 December 2026  |  Offline frozen-encoder fallback permitted by Proposal v0.6.1  |  Hypothesis not established':'Offline pilot through 12 Dec | Live desktop L1–L3 shown 14 Dec; context checks pending | Graph benefit unconfirmed',
    }
    replace_all_text(prs,replacements)
    prs.slides[0].notes_slide.notes_text_frame.text='Updated 14 December 2026. Old one-session measurements are unchanged. Author screenshots show desktop L1–L3. New live context tips use explicit engine telemetry and require gameplay tests. No Quest validation or user-benefit claim.'
    prs.save(OUT/'EscapeRoom_Poster_Updated_2026-12-14_Editable.pptx')


def addendum():
    styles=getSampleStyleSheet()
    styles.add(ParagraphStyle('SmallBody',parent=styles['BodyText'],fontSize=10,leading=14,spaceAfter=9))
    styles.add(ParagraphStyle('Head',parent=styles['Heading2'],textColor=colors.HexColor('#0e2a49'),spaceBefore=9,spaceAfter=6))
    doc=SimpleDocTemplate(str(OUT/'Proposal_Implementation_Addendum_2026-12-14.pdf'),pagesize=A4,rightMargin=42,leftMargin=42,topMargin=35,bottomMargin=35)
    story=[Paragraph('Implementation status addendum',styles['Title']),Paragraph('14 December 2026 | Submitted Proposal v0.6.1 remains unchanged',styles['SmallBody']),
           Paragraph("<b>Smart hints in VR escape rooms: when to help and how much</b><br/>Sukhrob Alimov (220386) and Po'latov Sunnat (220063)",styles['SmallBody'])]
    parts=[
    ('Research scope','The original question concerns whether task rules improve hint timing and level for a human player. This addendum reports implementation progress; it does not revise the submitted plan or claim that the hypothesis is established.'),
    ('What is now connected','A local Python service loads frozen CLIP ViT-B/32 and reads the current Unity recording. The desktop Unity client receives decisions and displays hints during gameplay. Author-supplied screenshots on 14 December show baseline Level 1, 2 and 3 hints at 0/10 and 2/10 fragment states. This is a feasibility observation, not a controlled user test.'),
    ('New contextual extension','Operational tips identify the actual interaction key for an observed target. Chase advice uses GhostChase state. Painting reminders use previously camera-observed geometry and confirmed inventory. A specific hidden fragment is not asserted unless it was observed and remains uncollected; otherwise the advice is conditional. These new gameplay scenarios still require local checks.'),
    ('Role of Computer Vision','CLIP supplies closed-set visual context for ordinary graph-conditioned hints. Camera-ray geometry, control bindings, enemy state and inventory are separate engine telemetry. They are labelled in context.jsonl and decisions.jsonl; Unity logs accepted hints and their evidence source. The new condition is live_engine_augmented, not vision-only.'),
    ('Frozen results and remaining limits','The offline evaluation remains one recording, 162 frames and 535 events: CLIP description acceptability 14/20; constant room/corridor reference 13/20. On 13 assessed help windows, graph and matched generic policies both have F1=0.50. The new live policy has not been evaluated with those labels. Held-out players/rooms, hint usefulness, spoiler reduction and standalone Quest deployment remain untested.'),
    ('Validation boundary','Synthetic Python/HTTP tests, C# compilation with API facades and a real CLIP HTTP smoke test check software behavior. They do not validate Unity rendering, all gameplay scenarios, headset performance or human benefit. Actual local gameplay outcomes should be recorded separately with dates and logs.')]
    for heading,body in parts:story.extend([Paragraph(heading,styles['Head']),Paragraph(body,styles['SmallBody'])])
    doc.build(story)


if __name__=='__main__':
    import argparse
    parser=argparse.ArgumentParser();parser.add_argument('--presentation',type=Path,required=True);args=parser.parse_args()
    write_presentation(args.presentation);write_poster();addendum()
