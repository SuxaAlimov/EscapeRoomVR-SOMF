"""Offline integration/opt-in/provenance checks; does not claim Unity or Quest execution."""
from pathlib import Path
import re,subprocess,ast
root=Path(__file__).resolve().parents[1]
config=(root/'Assets/Resources/ResearchRecordingSettings.asset').read_text()
assert re.search(r'^  recordingEnabled: [01]$',config,re.M),'Invalid recording switch'
if re.search(r'^  recordingEnabled: 1$',config,re.M):
 print('NOTE: recording is enabled in the user-configured asset; gameplay will auto-record. Disable it in Inspector for a no-recording run.')
for field,value in [('framesPerSecond','1'),('imageWidth','512'),('imageHeight','288'),('allowSynchronousReadback','0')]:
 assert re.search(r'^  '+field+': '+value+r'$',config,re.M),field
settings=(root/'Assets/Research/ResearchRecordingSettings.cs').read_text();recorder=(root/'Assets/Research/ResearchRecorder.cs').read_text()
assert 'public bool recordingEnabled=false;' in settings,'New settings objects must default to off'
assert 'if(config==null || !config.recordingEnabled' in recorder and 'ResearchRecorder.Attach(this)' in (root/'Assets/Scripts/PlayerInteraction.cs').read_text()
assert 'Stopwatch.StartNew' in recorder and 'capture_time_s=clock.Elapsed.TotalSeconds' in recorder and 'startUtc.AddSeconds(time)' in recorder
assert 'SingleCameraRequest' in recorder and 'allowXRRendering=false' in recorder and 'CameraClearFlags.SolidColor' in recorder
assert 'AsyncGPUReadback.Request' in recorder and 'writer.PendingFrames>0' in recorder and 'ImageConversion.EncodeArrayToJPG' in recorder
for forbidden in ['ScreenCapture.','WebCamTexture','deviceUniqueIdentifier','SystemInfo.deviceName','UnityWebRequest','HttpClient','Camera.Render(']:
 assert forbidden not in recorder,forbidden
assert 'RESEARCH: QUEUED / CANCEL' in (root/'Assets/Scripts/GameMenu.cs').read_text()
hooks={
 'DoorInteract.cs':['door_interaction','player_blocks_door','byEnemy'],
 'RedEscapeDoor.cs':['door_interaction'],
 'FragmentInventory.cs':['inventory_changed','inventory_change_rejected','GetFragmentsSnapshot'],
 'PaperFragment.cs':['key_fragment_collection'],
 'PlayerInventory.cs':['inventory_changed','remove_key','GetKeysSnapshot'],
 'FlashlightPickup.cs':['flashlight_pickup','flashlight_toggle','flashlight_drop'],
 'PlayerHiding.cs':['hiding_entered','hiding_exited','hiding_exit_failed'],
 'QuestKeyFlow.cs':['unlock_red_exit','take_final_key'],
 'GhostChase.cs':['Outcome(this,false,"slendrina_capture")'],
 'ForestEnding.cs':['Outcome(this,words=="YOU WIN"','not_at_driver_door','missing_car_key'],
 'EscapeFinish.cs':['maze_exit','legacy_maze_exit'],
 'FallingPicture.cs':['picture_fell']}
for name,markers in hooks.items():
 code=(root/'Assets/Scripts'/name).read_text()
 for marker in markers:assert marker in code,(name,marker)
for path in ['Assets/Escape ROOM BEGINING SLENDRINA.unity','Assets/Scenes/Escape ROOM BEGINING SLENDRINA.unity','Packages/manifest.json','Packages/packages-lock.json','ProjectSettings/ProjectSettings.asset','Assets/XR/XRGeneralSettingsPerBuildTarget.asset','Assets/Scripts/QuestPlayerRig.cs','Assets/Scripts/FirstPersonController.cs']:
 assert (root/path).read_bytes()==subprocess.check_output(['git','show','cd85050:'+path],cwd=root),path
for path in (root/'Assets/Research').iterdir():
 if path.suffix!='.meta':assert Path(str(path)+'.meta').exists(),path
for name in ['README.md','DATA_SCHEMA.md','DEVELOPMENT_TIMELINE.md']:assert (root/'Research'/name).is_file(),name
for path in (root/'Research').glob('*.py'):ast.parse(path.read_text())
assert 'ResearchData' in (root/'.gitignore').read_text()
print('PASS opt-in guard/type default, actual action/outcome hooks, shared clock, scene-only bounded capture, metadata, docs and unchanged scene/XR/game settings')
print('NOT RUN: Unity/URP compilation, GPU readback, JPEG native encoder, live XR input or headset performance')
