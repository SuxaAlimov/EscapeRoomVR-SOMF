"""XR startup remains enabled while unused manager assets cannot auto-teardown before initialization."""
from pathlib import Path
import re,json,subprocess
asset=Path('Assets/XR/XRGeneralSettingsPerBuildTarget.asset').read_text()
blocks={m[1]:m[2] for m in re.finditer(r'^--- !u!114 &(-?\d+)\n(.*?)(?=^---|\Z)',asset,re.M|re.S)}
for target in [1,7]:
 general_id=re.search(r'- buildTarget: '+str(target)+r'\n    settings: \{fileID: (-?\d+)',asset)[1]
 general=blocks[general_id];assert 'm_InitManagerOnStart: 1' in general,(target,'XR startup disabled')
 manager_id=re.search(r'm_Manager: \{fileID: (-?\d+)',general)[1];manager=blocks[manager_id]
 assert 'm_AutomaticLoading: 0' in manager and 'm_AutomaticRunning: 0' in manager,(target,'Duplicate teardown callbacks')
 assert re.search(r'm_Loaders:\n  - \{fileID: 11400000, guid: 43fd4d6ef02c7d24caadca0ee6638870',manager),(target,'OpenXR removed')
print('PASS desktop and Android: startup remains enabled, OpenXR loader retained, uninitialized manager callbacks disabled')
setup=Path('Assets/Editor/QuestBuildSetup.cs').read_text();validation=Path('Assets/Editor/QuestBuildValidation.cs').read_text()
assert 'FindProperty("m_InitManagerOnStart").boolValue = true' in setup
assert 'manager.automaticLoading = false' in setup and 'manager.automaticRunning = false' in setup
assert '!general.InitManagerOnStart || general.Manager.automaticLoading || general.Manager.automaticRunning' in validation
for p in Path('Assets/Scripts').glob('*.cs'):
 assert not re.search(r'\.(StopSubsystems|DeinitializeLoader|InitializeLoader|StartSubsystems)\s*\(',p.read_text()),p
print('PASS Configure Android preserves the lifecycle fix; build validation guards it; gameplay has no competing XR lifecycle calls')
# Keep the currently configured OpenXR features, package versions, player settings and scenes.
for name in ['Assets/XR/Settings/OpenXR Package Settings.asset','Assets/XR/Loaders/OpenXRLoader.asset','Packages/manifest.json','Packages/packages-lock.json','ProjectSettings/ProjectSettings.asset','Assets/Scripts/QuestPlayerRig.cs','Assets/Escape ROOM BEGINING SLENDRINA.unity']:
 assert Path(name).read_bytes()==subprocess.check_output(['git','show','8dc5534:'+name]),name
print('PASS OpenXR features, packages, player settings, locomotion and scene unchanged')
print('NOT RUN: Unity Play/Stop, PC OpenXR runtime or Quest startup/shutdown on hardware')
