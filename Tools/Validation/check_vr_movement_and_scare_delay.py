"""Offline movement-basis/clock scenarios and source wiring; Quest input needs hardware testing."""
from pathlib import Path
import math,re
import numpy as np
rig=Path('Assets/Scripts/QuestPlayerRig.cs').read_text();input_code=Path('Assets/Scripts/PlayerInteraction.cs').read_text();menu=Path('Assets/Scripts/GameMenu.cs').read_text();scare=Path('Assets/Scripts/SlendermanScare.cs').read_text()
# Binding and handedness: the legacy input and Input System must feed the same complete stick vector.
assert 'CreateStickAction("Quest Move","LeftHand")' in input_code and 'CreateStickAction("Quest Turn","RightHand")' in input_code
assert 'Move = ReadStick(left,moveAction)' in input_code and 'Turn = ReadStick(right,turnAction)' in input_code
for binding in ['/primary2DAxis','/thumbstick']:assert binding in input_code
assert 'modern.sqrMagnitude>legacy.sqrMagnitude?modern:legacy' in input_code
assert 'using CommonUsages = UnityEngine.XR.CommonUsages;' in input_code and 'using InputDevice = UnityEngine.XR.InputDevice;' in input_code
assert 'moveAction?.Dispose();turnAction?.Dispose()' in input_code
assert 'PlayerPrefs.SetInt("Slendrina.ControllerMovement",0)' in rig and 'Slendrina.MovementHeadingVersion' in rig
assert 'PlayerPrefs.GetInt("Slendrina.ControllerMovement",0)' in rig and '"Slendrina.ControllerMovement",0,"MOVE DIRECTION"' in menu
assert 'PlanarHeading(view.forward,lastMoveForward,.1f)' in rig and 'PlanarHeading(input.LeftHand.forward,headForward,.35f)' in rig
assert 'forward * stick.y + right * stick.x' in rig
# Math scenarios: forward follows level/head yaw, keeps full horizontal speed when looking down,
# and a controller aimed vertically uses the head heading instead of a near-zero/noisy projection.
def planar(desired,fallback,minimum):
 flat=np.array(desired,dtype=float);flat[1]=0
 if np.dot(flat,flat)<minimum*minimum:flat=np.array(fallback,dtype=float);flat[1]=0
 return flat/np.linalg.norm(flat) if np.dot(flat,flat)>.0001 else np.array([0.,0.,1.])
for yaw in [0,45,90,180,-90]:
 a=math.radians(yaw);wanted=np.array([math.sin(a),0,math.cos(a)])
 for pitch in [0,30,75,89,90]:
  p=math.radians(pitch);view=wanted*math.cos(p)+np.array([0,-math.sin(p),0]);forward=planar(view,wanted,.1)
  assert np.allclose(forward,wanted) and abs(np.linalg.norm(forward)-1)<1e-8
  right=np.cross([0,1,0],forward);assert abs(np.dot(right,forward))<1e-8
 assert np.allclose(planar([0,-1,.01],wanted,.35),wanted)
# Startup gate dominates both appearance paths. Only eligible gameplay advances the clock.
assert 'private const float FirstAppearanceDelay=60f' in scare
update=scare[scare.index('    private void Update()'):scare.index('    private bool TryPlace(')]
assert update.index('if(GameMenu.IsVisible || input.InputSuspended || !Application.isFocused)return')<update.index('playSeconds+=Time.deltaTime')
guard=update.index('if(playSeconds<FirstAppearanceDelay)')
assert guard<update.index('if(wasHidden && !hidden')<update.index('if((exitAt>=0')
assert 'wasHidden=hidden;exitAt=-1;return;' in update
assert 'nextAppearance=FirstAppearanceDelay+Random.Range(0f,15f)' in scare
assert 'nextAppearance=playSeconds+Random.Range' in scare and 'lastAppearance=playSeconds' in scare
active=0
for delta,menu_visible,suspended,focused in [(600,True,False,True),(30,False,False,True),(180,False,True,True),(100,False,False,False),(29.9,False,False,True)]:
 if not(menu_visible or suspended or not focused):active+=delta
 assert active<60,'First-minute exit/spawn gate must stay closed'
active+=.1;assert active>=60
print('PASS offline movement scenarios: horizontal forward at all tested yaw/pitch angles, vertical-hand fallback, complete-vector OpenXR/Input System bindings')
print('PASS first-minute gate covers periodic and hiding-exit scares; menus, cutscenes and lost focus do not advance the gameplay clock')
print('NOT RUN: Unity compilation, live Touch input, headset locomotion and APK install')
