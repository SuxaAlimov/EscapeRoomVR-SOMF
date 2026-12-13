"""Assemble the deadline package from verified files; no model calls.
Includes selected virtual-game snapshots, not raw sessions/annotations.
"""
import hashlib,json,subprocess,zipfile
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2];OUT=Path(__file__).resolve().parent


def build():
 delivery=ROOT/'Research/Delivery_2026-12-12';poster=ROOT/'Research/Poster'
 entries={}
 def add(src,name):entries[name]=Path(src).read_bytes()
 for name in ['EscapeRoom_Research_Poster_A1.pdf','EscapeRoom_Research_Poster_A3.pdf','EscapeRoom_Research_Poster_Editable.pptx','EscapeRoom_Research_Poster_Preview.png']:
  add(poster/name,'Poster/'+name)
 add(delivery/'RESEARCH_PILOT_REPORT.pdf','Report/RESEARCH_PILOT_REPORT.pdf')
 for name in ['DEFENSE_SLIDES.pdf','DEFENSE_SLIDES.pptx']:add(delivery/name,'Slides/'+name)
 add(OUT/'RECORDED_AGENT_DEMO.html','Demo/RECORDED_AGENT_DEMO.html')
 add(OUT/'demo_manifest.json','Demo/demo_manifest.json')
 for name in ['START_HERE_RU.md','QUESTIONS_RU.md','PROPOSAL_TO_EVIDENCE.md']:
  add(OUT/name,'Notes/'+name)
  if name!='PROPOSAL_TO_EVIDENCE.md':entries['Notes/'+name.replace('.md','.txt')]=(OUT/name).read_text().encode('utf-8-sig')
 add(delivery/'DEMO_AND_SPEECH_RU.md','Notes/DEMO_AND_SPEECH_RU.txt')
 for name in ['protocol_and_status.json','help_window_metrics.json']:add(delivery/name,'Evidence/'+name)
 for name in ['comparison.json','visual_metrics.json']:
  add(ROOT/'Research/Comparison_2026-12-08'/name,'Evidence/'+name)
 codefiles=[]
 for p in sorted((ROOT/'Research').rglob('*')):
  rel=p.relative_to(ROOT)
  if not p.is_file() or {'__pycache__','bin','obj'}&set(rel.parts):continue
  if p.suffix not in {'.py','.md','.txt','.json','.ipynb','.cs','.csproj'}:continue
  if 'Submission_2026-12-13' in rel.parts and p.suffix not in {'.py','.md'}:continue
  if p.name=='layout_boxes.json':continue
  name='Code/'+rel.as_posix();add(p,name);codefiles.append(name)
 for p in sorted((ROOT/'Assets/Research').glob('*')):
  if p.is_file():add(p,'Code/'+p.relative_to(ROOT).as_posix())
 for name in ['ResearchRecordingSettings.asset','ResearchRecordingSettings.asset.meta']:
  p=ROOT/'Assets/Resources'/name;add(p,'Code/'+p.relative_to(ROOT).as_posix())
 for p in (ROOT/'Assets/Editor').glob('ResearchRecordingEditor*'):
  if p.is_file():add(p,'Code/'+p.relative_to(ROOT).as_posix())
 for name in ['PlayerInteraction','PlayerInventory','FragmentInventory','PaperFragment','DoorInteract','RedEscapeDoor','QuestKeyFlow','FlashlightPickup','PlayerHiding','FallingPicture','EscapeFinish','GhostChase','ForestEnding','GameMenu']:
  for suffix in ['.cs','.cs.meta']:
   p=ROOT/'Assets/Scripts'/(name+suffix)
   if p.is_file():add(p,'Code/'+p.relative_to(ROOT).as_posix())
 add(ROOT/'Research/notebooks/escape_research_code.zip','ResearchCode/escape_research_code.zip')
 add(ROOT/'Research/notebooks/EscapeRoom_Visual_Agent.ipynb','ResearchCode/EscapeRoom_Visual_Agent.ipynb')
 entries['Code/README_OFFLINE.txt']='''This is a research-code snapshot, not a complete Unity scene/asset checkout.\nFull repository: https://github.com/SuxaAlimov/EscapeRoomVR-SOMF\nBranch: research/phase1-data-collection\nPython checks: python -m unittest discover -s Research/Tests -p "test_*.py"\nRun from this Code directory; install documented dependencies first if needed.\nThe integration audit compares historical Git assets and needs the full Git checkout.\nRecorded sessions, full frame streams, original human labels and model weights are not included.\nThe demo contains five actual recorded virtual-game snapshots and saved decisions only.\n'''.encode()
 source=subprocess.check_output(['git','rev-parse','HEAD'],cwd=ROOT,text=True).strip()
 entries['PACKAGE_INFO.json']=json.dumps({'prepared_date':'2026-12-12','requested_demonstration_date':'2026-12-13','source_commit':source,
   'team':[{'name':'Sukhrob','id':'220386'},{'name':"Po'latov Sunnat",'id':'220063'}],
   'scope':'offline research prototype and preliminary pilot, not live Unity assistance or a completed held-out study',
   'demo':'five recorded intervention snapshots; no inference in the browser',
   'raw_sessions_included':False,'original_annotations_included':False,'model_weights_included':False},indent=2).encode()
 index='''<!doctype html><html lang="ru"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Research EscapeRoom — готовый комплект</title>
<style>body{font:18px system-ui;background:#102031;color:#edf4fa;max-width:1050px;margin:auto;padding:25px}h1{color:#8bdfd7}p{line-height:1.5}.grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(270px,1fr));gap:16px}a{display:block;padding:20px;background:#203c52;border:1px solid #54758d;border-radius:10px;color:#e7fbf7;text-decoration:none}a:hover{background:#28634f}small{display:block;margin-top:8px;color:#bfcedc}.note{padding:18px;border-left:5px solid #e3b777;background:#1d3448}</style>
<h1>Smart hints in VR escape rooms</h1><p>Sukhrob (220386) · Po’latov Sunnat (220063)</p>
<p class="note"><b>Назначение агента — помогать игроку.</b> Текущая реализация исследует решения по сохранённой сессии. Подсказки не появляются в Unity во время игры. Офлайн-режим разрешён Proposal v0.6.1; не представляйте демо как живой AI в шлеме.</p>
<div class="grid">
<a href="Demo/RECORDED_AGENT_DEMO.html">1. Демонстрация помощника<small>Пять настоящих моментов: кадр → прогресс → подсказка. Переключение графовой и общей стратегий.</small></a>
<a href="Poster/EscapeRoom_Research_Poster_A1.pdf">2. Одностраничный постер A1<small>Как в образце. Для меньшей печати используйте A3.</small></a>
<a href="Poster/EscapeRoom_Research_Poster_A3.pdf">Постер A3<small>Тот же макет на одном уменьшенном листе.</small></a>
<a href="Report/RESEARCH_PILOT_REPORT.pdf">3. Отчёт — 5 страниц<small>Метод, реальные результаты, ограничения и даты.</small></a>
<a href="Slides/DEFENSE_SLIDES.pdf">4. Презентация PDF — 9 слайдов<small>Готова к показу без PowerPoint.</small></a>
<a href="Slides/DEFENSE_SLIDES.pptx">Редактируемая презентация<small>PowerPoint, 9 слайдов.</small></a>
<a href="Poster/EscapeRoom_Research_Poster_Editable.pptx">Редактируемый постер<small>Один слайд PowerPoint.</small></a>
<a href="Notes/QUESTIONS_RU.txt">5. Ответы на вопросы профессора<small>Роль CV, что такое агент, что измерено и чего не доказано.</small></a>
<a href="Notes/DEMO_AND_SPEECH_RU.txt">6. Текст выступления<small>Порядок демонстрации и короткое объяснение работы.</small></a>
<a href="Notes/START_HERE_RU.txt">Инструкция и распределение показа<small>Что открыть и как подготовиться двум участникам.</small></a>
</div><p>Код: папка <b>Code</b> в распакованном архиве. Полный репозиторий: github.com/SuxaAlimov/EscapeRoomVR-SOMF, ветка research/phase1-data-collection.</p>
<p>Пилот: 162 кадра, 535 событий; CLIP 14/20 допустимых описаний. F1 по проектировочным окнам — 0,50 и у графа, и у общего контроля. Это не общая точность или доказанная польза помощи.</p><p>Интернет, Colab и модель для просмотра готовых материалов не нужны. Открывайте файлы после полного извлечения ZIP. Полные записи и исходные разметки не включены.</p></html>'''
 entries['OPEN_ME.html']=index.encode()
 final_check=OUT/'FINAL_CHECK_2026-12-13_RU.md'
 if final_check.is_file():entries['00_FINAL_CHECK_RU.txt']=('\ufeff'+final_check.read_text(encoding='utf-8')).encode('utf-8')
 entries['FILES_SHA256.json']=json.dumps({n:hashlib.sha256(b).hexdigest() for n,b in entries.items()},indent=2).encode()
 target=OUT/'RESEARCH_SUBMISSION.zip'
 with zipfile.ZipFile(target,'w',zipfile.ZIP_DEFLATED) as z:
  for n,b in entries.items():z.writestr(n,b)
 with zipfile.ZipFile(target) as z:
  assert z.testzip() is None
  for n,h in json.loads(z.read('FILES_SHA256.json')).items():assert hashlib.sha256(z.read(n)).hexdigest()==h
 (OUT/'OPEN_ME.html').write_text(index,encoding='utf-8')
 print('Built',target,len(entries),'files',target.stat().st_size,'bytes')
 return target


if __name__=='__main__':build()
