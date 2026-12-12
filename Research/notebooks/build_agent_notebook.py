"""Build the agent notebook without credentials or recorded participant data."""
import json
from pathlib import Path

HERE = Path(__file__).resolve().parent


def build():
    pilot = json.loads((HERE / 'EscapeRoom_Research_Pilot.ipynb').read_text())
    cells = []

    def add(kind, text):
        cell = {'cell_type': kind, 'metadata': {}, 'source': text.splitlines(keepends=True)}
        if kind == 'code':
            cell.update(execution_count=None, outputs=[])
        cell['id'] = 'agent-' + str(len(cells))
        cells.append(cell)

    add('markdown', '''# EscapeRoom — Visual Hint Agent
**Implementation: 7 December 2026.** Offline analysis supported by the proposal.

This agent observes recorded game images, tracks confirmed actions, checks puzzle
prerequisites and decides whether to give a level 1–3 hint. It never marks a
puzzle solved merely because its object appears in an image.

**Start here:** run cells from top to bottom. First upload the updated
`escape_research_code.zip`, then your complete session ZIP.
No GitHub login, API key or paid inference service is needed.
Model/dependency downloads require internet. Uploaded recordings are processed
in Google's runtime. GPU is optional for these small models.
''')
    add('markdown', '## 1. Upload the CODE ZIP\nSelect the new `escape_research_code.zip` downloaded alongside this notebook.\n')
    # Reuse the audited size/path/hash checks rather than duplicating an extractor.
    add('code', ''.join(pilot['cells'][2]['source']) + "\nassert (REPO / 'Research/run_agent.py').exists(), 'Old code ZIP: download the updated bundle'\n")
    add('markdown', '## 2. Upload the SESSION ZIP\nUse your longer session, containing frames/, events.jsonl and session_metadata.json.\n')
    add('code', '''from extract_session import extract
from validate_session import validate
uploaded = files.upload()
if len(uploaded) != 1:
    raise ValueError('Select exactly one session ZIP')
SESSION = extract(Path(next(iter(uploaded))), Path(tempfile.mkdtemp(prefix='escape_session_')))
metadata, events = validate(SESSION)
print('Recording:', metadata['session_id'])
''')
    add('markdown', '''## 3. Run the agent
`features` is the verified MobileNetV3 recurrence baseline. It compares views;
it does **not** recognize objects. The longer supplied recording was tested with
this engine. Select `clip` below for image/text matching over game descriptions
(doors, paintings, keys etc.). CLIP is implemented but was **not executed in the
managed development environment**, whose network blocks Hugging Face downloads.
No Qwen or full VLM run is claimed.

The selected engine is always recorded in provenance. A model/download failure
stops execution; the code never silently switches models or creates fake results.
Thresholds are engineering defaults, not learned or validated difficulty scores.
''')
    add('code', '''ENGINE = 'features' # @param ['features', 'clip']
IDLE_SECONDS = 25 # @param {type:"number"}
COOLDOWN_SECONDS = 30 # @param {type:"number"}
OUTPUT = Path(tempfile.mkdtemp(prefix='escape_agent_results_'))
subprocess.run([sys.executable, str(REPO / 'Research/run_agent.py'),
                '--session', str(SESSION), '--output', str(OUTPUT),
                '--engine', ENGINE, '--idle-seconds', str(IDLE_SECONDS),
                '--cooldown', str(COOLDOWN_SECONDS)], check=True)
(OUTPUT / 'source_commit.txt').write_text(SOURCE_COMMIT)
print(json.dumps(json.loads((OUTPUT / 'summary.json').read_text()), indent=2))
''')
    add('markdown', '''## 4. Open the agent demonstration
Download and extract the results ZIP in the next cell, then open `agent.html`
with Chrome or Edge. Press **Next hint** or **Play**. The page contains the
actual images, visual output, known progress, graph rule and hint decision.
Choose a comparison condition from the dropdown. It works offline after download.
Do not publish the embedded game recording without the appropriate permission.
''')
    add('code', '''import shutil
archive = shutil.make_archive('/content/escape_agent_results', 'zip', OUTPUT)
files.download(archive)
print('Extract the ZIP and open agent.html in your browser.')
''')
    add('markdown', '''## 5. Evaluation (requires your own independent labels)
Outputs include `annotation_template.json` and six decision journals. The
`multimodal_generic` control shares visual/action evidence and state extraction,
but does not select hints using graph prerequisites; it is not removal of all
game facts. For fixed-window human help-need labels use the separate
`hint_review.html` page and `evaluate_hint_windows.py` evaluator.
Do not fill labels by copying agent predictions. Once annotated, use
`evaluate_pilot.py` to calculate decision-level scores. One session and software
tests do not establish accuracy, usefulness, reduced completion time or a
benefit from graph conditioning. Quest performance/live delivery are not tested.
''')
    notebook = {'nbformat': 4, 'nbformat_minor': 5,
                'metadata': {'colab': {'name': 'EscapeRoom_Visual_Agent.ipynb', 'provenance': []},
                             'kernelspec': {'display_name': 'Python 3', 'language': 'python', 'name': 'python3'}},
                'cells': cells}
    target = HERE / 'EscapeRoom_Visual_Agent.ipynb'
    target.write_text(json.dumps(notebook, indent=2, ensure_ascii=False) + '\n')
    for cell in cells:
        if cell['cell_type'] == 'code':
            compile(''.join(cell['source']), str(target), 'exec')
    print(target)


if __name__ == '__main__':
    build()
