"""Generate the Colab notebook with only standard-library JSON tooling."""
import json
from pathlib import Path

cells=[]
def md(text):cells.append({'cell_type':'markdown','metadata':{},'source':text.splitlines(keepends=True)})
def code(text):cells.append({'cell_type':'code','metadata':{},'source':text.splitlines(keepends=True),'execution_count':None,'outputs':[]})
md('''# EscapeRoom: actual visual evidence → rule graph → hint prototype
Sukhrob • 30 November 2026 • Offline pilot, not a completed accuracy study.

**Research question:** does rule/scenario conditioning improve progress and help decisions compared with vision alone?

Default: pretrained MobileNetV3-Small features measure visual recurrence. This is actual Computer Vision inference, not an event-only simulation or a full VLM. Optional CLIP text/image matching is available but was not verified in the managed cloud environment. No Qwen run is claimed.

Run cells in order. CPU is sufficient; Colab GPU is optional. No API key or paid API is needed. Upload only approved rendered-game sessions: Colab processes uploads in Google's runtime. Raw recordings are not pushed to GitHub. Free runtime/internet availability is not guaranteed.
''')
md("""## Load the research code ZIP (no GitHub login)
Download `escape_research_code.zip` supplied with this notebook. Run the next
cell and select that CODE ZIP. Later a separate cell asks for your SESSION ZIP.
Do not upload a token or change repository visibility. The code bundle contains
no recordings or model weights; normal dependency/model downloads still need internet.
""")
code('''from pathlib import Path
import subprocess, sys, json, tempfile, zipfile, stat, hashlib
from google.colab import files
uploaded_code = files.upload()
if len(uploaded_code) != 1:
    raise ValueError('Select only escape_research_code.zip here')
code_archive = Path(next(iter(uploaded_code)))
REPO = Path(tempfile.mkdtemp(prefix='escape_code_'))
with zipfile.ZipFile(code_archive) as archive:
    entries = archive.infolist()
    if len(entries) > 200 or sum(x.file_size for x in entries) > 10_000_000:
        raise ValueError('Unexpected code archive size')
    paths = set()
    for item in entries:
        path = Path(item.filename)
        target = (REPO / path).resolve()
        if path.is_absolute() or '..' in path.parts or ':' in item.filename or chr(92) in item.filename or stat.S_ISLNK(item.external_attr >> 16):
            raise ValueError('Unsafe code ZIP member')
        if REPO not in target.parents or target in paths:
            raise ValueError('Unsafe or duplicate ZIP member')
        paths.add(target)
    archive.extractall(REPO)
manifest = json.loads((REPO / 'source_manifest.json').read_text())
for name, expected in manifest['sha256'].items():
    file = (REPO / name).resolve()
    if REPO not in file.parents or hashlib.sha256(file.read_bytes()).hexdigest() != expected:
        raise ValueError('Code bundle integrity mismatch')
SOURCE_COMMIT = manifest['source_commit']
print('Code source commit:', SOURCE_COMMIT)
subprocess.run([sys.executable, '-m', 'pip', 'install', '-q', '-r',
                str(REPO / 'Research/requirements-vision.txt')], check=True)
import torch, torchvision
print('Torch:', torch.__version__, 'Torchvision:', torchvision.__version__,
      'GPU:', torch.cuda.is_available())
sys.path.insert(0, str(REPO / 'Research'))
''')
md('''## Upload the complete session ZIP
It must contain `frames/`, `events.jsonl`, `session_metadata.json`. The next cell checks paths and size, unpacks locally, and validates all frame references and JPEG dimensions. Do not upload an executable or passthrough recording.
''')
code('''from google.colab import files
from extract_session import extract
from validate_session import validate
import tempfile
uploaded=files.upload()
if len(uploaded)!=1: raise ValueError('Upload exactly one session ZIP')
archive_name=next(iter(uploaded))
if not archive_name.lower().endswith('.zip'): raise ValueError('ZIP required')
SESSION=extract(Path(archive_name),Path(tempfile.mkdtemp(prefix='escape_input_')))
metadata,events=validate(SESSION)
OUTPUT=Path(tempfile.mkdtemp(prefix='escape_results_'))
OUTPUT.joinpath('source_commit.txt').write_text(SOURCE_COMMIT)
print('Session:',SESSION,'Results:',OUTPUT)
''')
md('''## Inspect the actual rule graph
Ten fragments (six downstairs/four upstairs) → collect the complete key → unlock red exit → leave maze. Flashlight and car key are optional branches. Locations are randomized; there is no claimed fixed fragment location.
''')
code('''from assistant.core import load_graph
graph=load_graph()
for node in graph['nodes']:
    print(node['id'], '<-',node['prerequisites'] or '(no mandatory prerequisite)', 'scope:',node['scope'])
from IPython.display import display, SVG
diagram=REPO/'Research/Pilot_2026-11-30/system_architecture.svg'
if diagram.exists():display(SVG(filename=str(diagram)))
''')
md('''## Run real inference and causal replay
`features` is the tested frozen-encoder route. Change ENGINE to `clip` only to attempt optional semantic matching; model download may take time and can fail. A failure raises an error: there is no fake-result fallback.

Model outputs are reused across visual-only and graph+vision conditions to keep the model-inference budget equal. Richer action-aware conditions are separately labelled. Expert/companion thresholds are engineering defaults, not learned or validated timings.
''')
code('''ENGINE='features'  # tested: features; optional/unverified here: clip
subprocess.run([sys.executable,str(REPO/'Research/run_pilot.py'),'--session',str(SESSION),
                '--output',str(OUTPUT),'--vision','--vision-engine',ENGINE],check=True)
subprocess.run([sys.executable,str(REPO/'Research/plot_pilot.py'),str(OUTPUT/'vision.jsonl'),str(OUTPUT)],check=True)
print(json.dumps(json.loads((OUTPUT/'vision.provenance.json').read_text()),indent=2))
''')
md('''## View real outputs
No positive hint is forced. Silence is valid when the evidence is insufficient. In the supplied 39-second smoke test the tested visual conditions abstained. The action-only companion offered one nudge; this does not establish superiority.
''')
code('''from IPython.display import HTML, display
display(HTML((OUTPUT/'demo.html').read_text()))
print(json.dumps(json.loads((OUTPUT/'summary.json').read_text()),indent=2))
''')
md('''## Separate controlled demonstration: graded hints
**Artificial repeated-image replay — NOT HUMAN DATA.** Repeats an actually inferred image embedding at artificial one-second times to exercise the interface and levels 1–3. This is a software check, not a participant result. Only the feature encoder provides the required embeddings.
''')
code('''if ENGINE=='features':
    subprocess.run([sys.executable,str(REPO/'Research/controlled_replay.py'),str(OUTPUT/'vision.jsonl'),str(OUTPUT)],check=True)
else:
    print('Controlled feature replay skipped for optional CLIP mode')
''')
md('''## Evaluation requires independent annotations
An empty `annotation_template.json` is produced. There are no stuck-state accuracy, timing, usefulness or spoiler results yet. Label decision times independently before reading model output; then set `status: ANNOTATED` and run `evaluate_pilot.py`. Do not copy predictions into ground truth. Held-out players/rooms and episode-level metrics remain future work.
''')
code('''import shutil
bundle=shutil.make_archive('/content/escape_research_results','zip',OUTPUT)
files.download(bundle)
print('Keep this downloaded bundle for an offline presentation. It contains embedded game images; treat it as research data.')
''')
doc={'nbformat':4,'nbformat_minor':5,'metadata':{'colab':{'name':'EscapeRoom_Research_Pilot.ipynb','provenance':[]},'kernelspec':{'display_name':'Python 3','language':'python','name':'python3'},'language_info':{'name':'python','version':'3.12'}},'cells':cells}
for i,c in enumerate(doc['cells']):c['id']='escape-cell-'+str(i)
Path(__file__).with_name('EscapeRoom_Research_Pilot.ipynb').write_text(json.dumps(doc,indent=2,ensure_ascii=False)+'\n')
for cell in cells:
    if cell['cell_type']=='code':compile(''.join(cell['source']),'<notebook>','exec')
print('Notebook generated; every Python cell syntax-checked. Colab runtime itself not executed here.')
