"""Three requested deliverables. Code snapshot is for review; full Unity assets stay in GitHub."""
from pathlib import Path
import hashlib,json,shutil,subprocess,zipfile,tempfile

ROOT=Path(__file__).resolve().parents[2];OUT=Path(__file__).resolve().parent
DEST=Path(tempfile.mkdtemp(prefix='escaperoom-final-'))
DEST.mkdir(parents=True,exist_ok=True)
poster=DEST/'01_Poster';report=DEST/'02_Report';code=DEST/'03_Code_and_Demo'
for folder in [poster,report,code]:folder.mkdir(exist_ok=True)
for source,target in [
('EscapeRoom_Poster_Updated_2026-12-14_Editable.pptx',poster/'Poster_One_Page.pptx'),
('EscapeRoom_Poster_Updated_2026-12-14_A1.pdf',poster/'Poster_One_Page_A1.pdf'),
('EscapeRoom_Poster_Updated_2026-12-14_A3.pdf',poster/'Poster_One_Page_A3.pdf'),
('Poster_Preview.png',poster/'Poster_Preview.png'),
('Research_Report_Paper_2026-12-14.pdf',report/'Research_Report_Paper.pdf'),
('Research_Report_Paper_2026-12-14.md',report/'Research_Report_Paper.md'),
('Submitted_Proposal_v0.6.1_UNCHANGED.pdf',report/'Submitted_Proposal_REFERENCE_UNCHANGED.pdf'),
('Proposal_Implementation_Addendum_2026-12-14.pdf',report/'Proposal_Implementation_Addendum.pdf'),
('CONTEXT_TEST_CHECKLIST_RU.md',code/'02_Gameplay_Checklist_RU.md')]:shutil.copyfile(OUT/source,target)
shutil.copyfile(ROOT/'Research/LIVE_AGENT_SETUP_RU.md',code/'01_START_LIVE_RU.md')
shutil.copyfile(ROOT/'Research/Submission_2026-12-13/RECORDED_AGENT_DEMO.html',code/'03_RECORDED_DEMO_BACKUP.html')
tracked=subprocess.check_output(['git','ls-files','-z'],cwd=ROOT).decode().split('\0')
files=[]
for name in tracked:
    if not name:continue
    path=Path(name)
    research=name.startswith('Research/') and path.suffix in ('.py','.json','.txt','.ipynb')
    unity=name.startswith(('Assets/Research/','Assets/Scripts/','Assets/Editor/')) and (name.endswith('.cs') or name.endswith('.cs.meta'))
    config=name in ('.gitignore','Packages/manifest.json','Packages/packages-lock.json','ProjectSettings/ProjectVersion.txt')
    if not (research or unity or config):continue
    source=ROOT/path
    if not source.is_file():continue
    target=code/'Code'/path;target.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(source,target);files.append(name)
commit=subprocess.check_output(['git','rev-parse','HEAD'],cwd=ROOT,text=True).strip()
(code/'SOURCE_SNAPSHOT.json').write_text(json.dumps({'date':'2026-12-14','source_commit':commit,'repository':'https://github.com/SuxaAlimov/EscapeRoomVR-SOMF','branch':'research/phase1-data-collection','scope':'Source review snapshot; not a standalone Unity project. Full scenes, models and project assets are in GitHub.','model_weights_included':False,'raw_recordings_included':False,'files':files},indent=2)+'\n')
(code/'README_RU.md').write_text('''# Code base + demo

Полный проект Unity (со сценами и моделями):
https://github.com/SuxaAlimov/EscapeRoomVR-SOMF/tree/research/phase1-data-collection

Code/ — снимок Python и C# для проверки кода, не отдельный готовый Unity-проект.
Открывайте существующий полный проект после Pull, а не папку Code как новый проект.

01_START_LIVE_RU.md — установка/запуск настоящего desktop-демо.
02_Gameplay_Checklist_RU.md — проверка новых контекстных сценариев.
03_RECORDED_DEMO_BACKUP.html — автономный резервный показ старых сохранённых
решений; в браузере модель не запускается. Это не живой запуск.

Для живого показа обновите research-ветку, остановите и перезапустите Python,
затем начните новую игру. Новые сценарии проверяются отдельно; старые скриншоты
L1–L3 и программные тесты не доказывают работу всех игровых ситуаций.
''')
(DEST/'START_HERE_RU.md').write_text('''# Три части сдачи Research EscapeRoom

Авторы: Sukhrob Alimov (220386), Po'latov Sunnat (220063).
Обновлено 14 декабря 2026.

1. 01_Poster/Poster_One_Page.pptx — презентация на ОДНОМ слайде.
   PDF A1 — для показа/печати; PDF A3 — уменьшенная печать.
2. 02_Report/Research_Report_Paper.pdf — актуальный отчёт, 6 страниц:
   вопрос, роль CV, метод, реальные данные, сравнение, ошибки, ограничения,
   живое desktop-подключение и фактические даты. MD — редактируемый текст.
   Исходный Proposal сохранён как справочный документ; он не переписан задним числом.
3. 03_Code_and_Demo/ — код для проверки, ссылка на полный Unity-проект,
   инструкция живого запуска и резервное офлайн-демо.

Откройте OPEN_FIRST.html для перехода к файлам. Полностью распакуйте ZIP.
Большая презентация на 15 слайдов не нужна для обязательного одностраничного показа.

Порядок демонстрации: объяснить постер, открыть Unity, показать текущий кадр,
подсказку и подтверждённое действие; затем ответить по методике/результатам отчёта.
Для непроверенных ситуаций скажите «не проверено», не показывайте старый HTML
как живую модель. Новые контекстные советы не входят в старые цифры F1 и 14/20.
''')
(DEST/'OPEN_FIRST.html').write_text('''<!doctype html><html lang="ru"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>EscapeRoom Research — сдача</title><style>body{font:18px/1.55 system-ui;background:#0e2135;color:#edf5fa;margin:0}main{max-width:900px;margin:auto;padding:30px}h1,h2{color:#8ce0d7}.card{background:#19354d;border:1px solid #42657e;border-radius:12px;padding:22px;margin:20px 0}a{color:#ffda94}small{color:#bdd0df}</style><main><h1>Research EscapeRoom: три части сдачи</h1><p>Sukhrob Alimov · 220386 | Po’latov Sunnat · 220063<br><small>Обновлено 14 декабря 2026</small></p><section class="card"><h2>1. Poster = Presentation 1 page</h2><p><a href="01_Poster/Poster_One_Page_A1.pdf">Открыть одностраничный постер PDF</a><br><a href="01_Poster/Poster_One_Page.pptx">PowerPoint: один слайд</a> · <a href="01_Poster/Poster_One_Page_A3.pdf">PDF A3</a></p></section><section class="card"><h2>2. Report Paper</h2><p><a href="02_Report/Research_Report_Paper.pdf">Открыть актуальный отчёт — 6 страниц</a></p></section><section class="card"><h2>3. Code base + demo</h2><p><a href="https://github.com/SuxaAlimov/EscapeRoomVR-SOMF/tree/research/phase1-data-collection">Полный Unity-проект в GitHub</a><br><a href="03_Code_and_Demo/01_START_LIVE_RU.md">Инструкция запуска живого desktop-демо</a><br><a href="03_Code_and_Demo/03_RECORDED_DEMO_BACKUP.html">Резервное офлайн-демо сохранённых решений</a></p><p><small>Code/ в архиве — снимок кода для проверки. Для запуска игры нужен полный существующий Unity-проект. HTML-демо не выполняет модель.</small></p></section><p>Живые базовые L1–L3 показаны автором. Новые контекстные сценарии требуют игровой проверки. Польза для игроков и преимущество графа пока не доказаны.</p></main></html>''',encoding='utf-8')
manifest={str(p.relative_to(DEST)):hashlib.sha256(p.read_bytes()).hexdigest() for p in DEST.rglob('*') if p.is_file() and p.name!='SHA256SUMS.json'}
(DEST/'SHA256SUMS.json').write_text(json.dumps(manifest,indent=2)+'\n')
archive=OUT/'FINAL_SUBMISSION_3_PARTS_2026-12-14.zip'
with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED) as z:
    for p in sorted(DEST.rglob('*')):
        if p.is_file():z.write(p,str(p.relative_to(DEST)))
with zipfile.ZipFile(archive) as z:
    assert z.testzip() is None
    for name,sha in manifest.items():assert hashlib.sha256(z.read(name)).hexdigest()==sha
print('Created',archive,'files',len(manifest)+1,'bytes',archive.stat().st_size)

shutil.rmtree(DEST)
