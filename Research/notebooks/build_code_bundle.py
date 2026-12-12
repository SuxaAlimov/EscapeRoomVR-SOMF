"""Make a small, recording-free Colab source bundle for private repositories.
Usage: python Research/notebooks/build_code_bundle.py /workspace/escape_research_code.zip
"""
from pathlib import Path
import hashlib,json,subprocess,sys,zipfile

ROOT=Path(__file__).resolve().parents[2]

def build(output):
    relative=[Path('Research')/n for n in ['run_agent.py','run_pilot.py','replay_saved_results.py','evaluate_hint_windows.py','summarize_help_audit.py','compare_agent_results.py','evaluate_visual_labels.py','validate_session.py','extract_session.py','plot_pilot.py','controlled_replay.py','evaluate_pilot.py','puzzle_graph.json','requirements-vision.txt','PILOT_GUIDE.txt','AGENT_GUIDE_RU.md']]
    relative+=list(Path('Research/assistant').joinpath(p.name) for p in (ROOT/'Research/assistant').glob('*.py'))
    relative+=[Path('Research/Pilot_2026-11-30')/n for n in ['system_architecture.svg','puzzle_graph.svg']]
    manifest={'source_commit':subprocess.check_output(['git','rev-parse','HEAD'],cwd=ROOT,text=True).strip(),'sha256':{str(p):hashlib.sha256((ROOT/p).read_bytes()).hexdigest() for p in relative},'contents':'research Python code and engineering diagrams only; no recordings or weights'}
    output=Path(output);output.parent.mkdir(parents=True,exist_ok=True)
    with zipfile.ZipFile(output,'w',zipfile.ZIP_DEFLATED) as z:
        for p in relative:z.write(ROOT/p,str(p))
        z.writestr('source_manifest.json',json.dumps(manifest,indent=2))
    output.chmod(0o644)
    print(output,output.stat().st_size,'bytes')
    return output

if __name__=='__main__':build(sys.argv[1])
