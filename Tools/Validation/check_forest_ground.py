"""Regression: full terrain coverage at the doorway, all tile seams, lateral walls and escape road."""
from pathlib import Path
import struct,subprocess,re
import numpy as np
raw=Path('Assets/Resources/SuppliedForest/Geometry.bytes').read_bytes();magic,version,n=struct.unpack_from('<iii',raw);assert (magic,version)==(0x32545346,1)
offset=12+n*n*4;vc,ic=struct.unpack_from('<ii',raw,offset)
vertices=np.frombuffer(raw,dtype='<f4',count=vc*8,offset=offset+8).reshape(vc,8);triangles=np.frombuffer(raw,dtype='<i4',count=ic,offset=offset+8+vc*32).reshape(-1,3)
assert vc==65*65 and ic==64*64*6
# Verify every grid face, rather than treating an irregular mesh's bounding box as solid ground.
expected=[]
for row in range(64):
 for col in range(64):
  a=row*65+col;expected.extend([(a,a+65,a+1),(a+1,a+65,a+66)])
assert np.array_equal(triangles,expected)
grid=vertices.reshape(65,65,8)
assert np.allclose(grid[:,:,0],np.linspace(-40,40,65)[None,:])
assert np.allclose(grid[:,:,2],np.linspace(0,76,65)[:,None])
assert np.abs(grid[[0,-1],:,1]).max()<.001
assert np.abs(grid[:,[0,-1],1]).max()<.001
route=vertices[np.abs(vertices[:,0])<=3.75];assert np.abs(route[:,1]).max()<.01

world=[]
for tile in range(6):
 p=vertices[:,:3].copy()
 if tile==0:p[p[:,2]<.001,2]=-1
 p[:,2]+=tile*76;fade=np.clip((np.abs(p[:,2]-320)-6)/3,0,1);p[:,1]*=fade*fade*(3-2*fade)
 world.append(p)

def hits(x,z):
 heights=[]
 for p in world:
  a,b,c=p[triangles[:,0]],p[triangles[:,1]],p[triangles[:,2]]
  den=(b[:,0]-a[:,0])*(c[:,2]-a[:,2])-(b[:,2]-a[:,2])*(c[:,0]-a[:,0])
  u=((x-a[:,0])*(c[:,2]-a[:,2])-(z-a[:,2])*(c[:,0]-a[:,0]))/den
  v=((b[:,0]-a[:,0])*(z-a[:,2])-(b[:,2]-a[:,2])*(x-a[:,0]))/den
  inside=(u>=-1e-5)&(v>=-1e-5)&(u+v<=1+1e-5)
  heights.extend((a[:,1]+u*(b[:,1]-a[:,1])+v*(c[:,1]-a[:,1]))[inside])
 return heights

samples=0
for z in [-.8,-.1,0,.1,1,4.5,16.75,319,320,321,360,429.5]+[76*i+d for i in range(1,6) for d in [-1,-.5,-.1,-.01,0,.01,.1,.5,1]]:
 for x in [-38.49,-25,-3,0,3,25,38.49]:
  h=hits(x,z);assert h,('Gap',x,z);samples+=1
  if abs(x)<=3 or abs(z-320)<6:assert max(abs(v) for v in h)<.01,('Route height mismatch',x,z,h)
# Check no vegetation or other cache bytes were inadvertently changed by repairing the terrain.
old=subprocess.check_output(['git','show','HEAD:Assets/Resources/SuppliedForest/Geometry.bytes'])
old_vc,old_ic=struct.unpack_from('<ii',old,offset);assert old[offset+8+old_vc*32+old_ic*4:]==raw[offset+8+vc*32+ic*4:]
ending=Path('Assets/Scripts/ForestEnding.cs').read_text()
assert 'light.intensity=.38f' in ending and 'new Color(.065f,.085f,.115f)' in ending and 'reflectionIntensity=.1f' in ending
assert 'BuildRain();' in ending and 'dressing.Build(' in ending
assert 'if(terrain && offset==0 && p.z<.001f)p.z=-1f' in Path('Assets/Scripts/ImportedForestVisual.cs').read_text()
print('PASS closed 80m-wide rectangular terrain, all 8192 triangles; '+str(samples)+' surface probes at threshold, five seams, lateral walls, car road and foot exit')
print('PASS central walking surface level, doorway apron, vegetation cache unchanged, darker moon/ambient with flashlight/weather preserved')
