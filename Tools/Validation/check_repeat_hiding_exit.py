"""Regression: actual wardrobe doors block a repeat exit until opened; walls stay solid.
Offline geometry check; run the enter/exit loop in Unity and Quest as well.
"""
from pathlib import Path
import runpy,re,math
import numpy as np
from scipy.optimize import minimize_scalar
ctx=runpy.run_path('Tools/Validation/check_hiding_and_slenderman.py')
blocks=ctx['blocks'];matrix=ctx['matrix'];tr=ctx['tr'];name=ctx['name'];vec=ctx['vec'];belongs=ctx['belongs'];active=ctx['active'];ref=ctx['ref'];matrices=ctx['matrices']
controller=blocks['981598671'][2];radius=float(re.search(r'm_Radius: (.*)',controller)[1]);height=float(re.search(r'm_Height: (.*)',controller)[1]);skin=float(re.search(r'm_SkinWidth: (.*)',controller)[1]);query_radius=radius-max(.02,skin+.005)
def intersects_capsule(position,collider,clearance_radius=query_radius):
 b=blocks[collider][2];go=ref(b,'m_GameObject');m=np.array(matrix(tr(go)));center=np.array(vec(b,'m_Center'));half=np.array(vec(b,'m_Size'))*.5
 axes=m[:3,:3];scales=np.linalg.norm(axes,axis=0);rotation=axes/scales;box_center=(m@np.r_[center,1])[:3];extents=half*scales
 def distance(t):
  point=position+np.array([0,t*(height/2-radius),0]);local=rotation.T@(point-box_center);delta=np.maximum(np.abs(local)-extents,0);return float(delta@delta)
 result=minimize_scalar(distance,bounds=(-1,1),method='bounded');return min(result.fun,distance(-1),distance(1))<clearance_radius**2-1e-8
wardrobes=[];blocked_before=[]
for component,(kind,_,b) in list(blocks.items()):
 if kind!='114' or 'guid: '+ctx['hide_guid'] not in b:continue
 go=ref(b,'m_GameObject')
 if not name(go).startswith('Wardrobe'):continue
 exit_point=np.array(matrix(ref(b,'exitPoint')))[:3,3]
 own=[i for i,(k,_,bb) in blocks.items() if k=='65' and 'm_Enabled: 1\n' in bb and 'm_IsTrigger: 0\n' in bb and active(ref(bb,'m_GameObject')) and belongs(ref(bb,'m_GameObject'),go)]
 before=[name(ref(blocks[i][2],'m_GameObject')) for i in own if intersects_capsule(exit_point,i,radius-.02)]
 if before:blocked_before.append((name(go),before))
 presentation=next(bb for k,_,bb in blocks.values() if k=='114' and 'guid: '+ctx['presentation_guid'] in bb and ref(bb,'m_GameObject')==go)
 for key,angle in [('leftDoor',105),('rightDoor',-105)]:
  t=ref(presentation,key)
  if t=='0':continue
  radians=math.radians(angle);q=[0,math.sin(radians/2),0,math.cos(radians/2)];k,suffix,bb=blocks[t];bb=re.sub(r'^  m_LocalRotation: .*','  m_LocalRotation: {'+', '.join(f'{axis}: {value}' for axis,value in zip('xyzw',q))+'}',bb,flags=re.M);blocks[t]=(k,suffix,bb)
 matrices.clear()
 after=[name(ref(blocks[i][2],'m_GameObject')) for i in own if intersects_capsule(exit_point,i)]
 assert not after,(name(go),'open exit blocked',after)
 # Repeat entry saves the previous exit. Reusing that point must still work.
 # Keep real enclosure collisions: the cabinet center must not pass as an exit.
 inside=np.array(matrix(tr(go)))[:3,3];assert any(intersects_capsule(inside,i) for i in own),(name(go),'lost solid cabinet collision')
 wardrobes.append(name(go))
assert blocked_before,'Regression fixture did not reproduce the peeking-door overlap'
# Grounded controllers can rest within their skin width; the exit query must accept it.
resting_y=height/2-skin
assert resting_y-(height/2-radius)-(radius-.02)<0
assert resting_y-(height/2-radius)-query_radius>=0
source=Path('Assets/Scripts/PlayerHiding.cs').read_text();public_exit=source[source.index('    public void Exit()'):source.index('    private IEnumerator ExitRoutine()')];routine=source[source.index('    private IEnumerator ExitRoutine()'):source.index('    private bool TryExit(')]
assert 'TryExit(' not in public_exit
assert routine.index('yield return doors.Animate(true)')<routine.index('TryExit(')<routine.index('transform.SetPositionAndRotation(')<routine.index('controller.enabled = controllerWasEnabled')
assert 'yield return doors.AnimateHidden()' in routine and 'controller.skinWidth' in source
print('PASS reproduced old peeking-door blockers:',blocked_before)
print('PASS',len(wardrobes),'wardrobes: repeat exit clears open doors; solid cabinet collision retained; controller ground skin accepted')
