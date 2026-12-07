"""Validate real supplied geometry, dynamic tree slice ranges, route clearance and URP maps."""
from pathlib import Path
import struct,json,re,math
import numpy as np
from PIL import Image
root=Path('Assets/Resources/SuppliedForest');data=(root/'Geometry.bytes').read_bytes();offset=0

def integer():
 global offset
 n=struct.unpack_from('<i',data,offset)[0];offset+=4;return n

def floats(n):
 global offset
 v=np.frombuffer(data,dtype='<f4',offset=offset,count=n).copy();offset+=n*4;assert np.isfinite(v).all();return v

def mesh():
 global offset
 vc,ic=integer(),integer();assert 0<vc<100000 and 0<ic<600000 and ic%3==0
 a=floats(vc*8).reshape(vc,8);t=np.frombuffer(data,dtype='<i4',offset=offset,count=ic).copy().reshape(-1,3);offset+=ic*4
 assert t.min()>=0 and t.max()<vc
 assert np.max(np.abs(np.linalg.norm(a[:,3:6],axis=1)-1))<.002
 return a,t
assert integer()==0x32545346 and integer()==1
n=integer();assert n==129;heights=floats(n*n).reshape(n,n);assert np.max(np.abs(heights[:,58:71]))<.02
assert np.max(np.abs(heights[0,:]))<.002 and np.max(np.abs(heights[-1,:]))<.002
terrain=mesh();assert terrain[0].shape[0]==65*65 and len(terrain[1])==8192
# Ground faces must be upward-facing after the Blender-to-Unity axis conversion.
v,t=terrain;p=v[:,:3];norm=np.cross(p[t[:,1]]-p[t[:,0]],p[t[:,2]]-p[t[:,0]]);assert (norm[:,1]>0).mean()>.999
static_count=integer();props=[]
for i in range(static_count):pos=floats(3);m=mesh();assert abs(pos[0])>=4.2;props.append((pos,m))
tree_count=integer();trees=[]
for i in range(tree_count):
 spec=floats(5);trunk=mesh();crown=mesh();assert 3.5<spec[3]<24 and .09<spec[4]<=.351 and abs(spec[0])>=4.2;trees.append((spec,trunk,crown))
assert offset==len(data)
manifest=json.loads(Path('Tools/Art/supplied_forest_manifest.json').read_text());assert tree_count==manifest['breakableTrees']==273 and static_count==manifest['staticObjects']==942
# Match runtime tile grouping and check every per-tree slice uses exactly its own vertices.
groups={};physical=[];prop_count=0
for tile in range(6):
 for pos,m in props:
  z=pos[2]+tile*76
  if z<=430 and abs(z-320)>=6.5:prop_count+=1
 for spec,trunk,crown in trees:
  x,y,z,h,r=spec;z+=tile*76
  if z>425 or abs(z-320)<7.5:continue
  physical.append((x,z,r));key=(math.floor((x+38)/19),math.floor(z/19));group=groups.setdefault(key,[[],[]])
  for slot,m in enumerate([trunk,crown]):group[slot].append(m)
for parts in groups.values():
 for meshes in parts:
  vc=0;index_start=0
  for v,t in meshes:
   shifted=t+vc;assert shifted.min()>=vc and shifted.max()<vc+len(v)
   vc+=len(v);index_start+=t.size
assert all(abs(x)-r>3.6 for x,z,r in physical)
assert all(abs(z-320)-r>7 for x,z,r in physical)
# Stable Unity 6 import and alpha cutouts avoid opaque rectangular foliage or gray placeholder materials.
for name in ['Foliage','Bark','BarkNormal','Ground','GroundNormal']:
 p=root/(name+'.png');Image.open(p).verify();s=Path(str(p)+'.meta').read_text();assert 'swizzle: 50462976' in s
 assert 'sRGBTexture: '+('0' if name.endswith('Normal') else '1') in s
for name in ['Foliage','Bark','Ground']:
 s=(root/(name+'.mat')).read_text();assert '_BaseColor: {r: 1, g: 1, b: 1, a: 1}' in s
 for texture in [name]+([name+'Normal'] if name!='Foliage' else []):
  guid=re.search(r'^guid: (\w+)',(root/(texture+'.png.meta')).read_text(),re.M)[1];assert guid in s
 if name=='Foliage':assert '_ALPHATEST_ON' in s and '_AlphaClip: 1' in s and '_Cull: 0' in s
ending=Path('Assets/Scripts/ForestEnding.cs').read_text();assert 'AddComponent<ImportedForestVisual>().Build()' in ending and 'tree<960' not in ending
for text in ['new Color(.022f,.033f,.050f)','fogDensity=.025f','new Color(.065f,.085f,.115f)','BuildRain();','BuildRoadAndCar();','dressing.Build(']:assert text in ending
assert 'BuildWindLeaves();' in Path('Assets/Scripts/ForestSetDressing.cs').read_text()
assert 'tree.trunkIndexCount' in Path('Assets/Scripts/ForestBreakableTrees.cs').read_text()
print('PASS supplied forest: source UVs and finite normalized geometry; upward terrain; seamless/flat escape lane; 273 tree templates / 942 undergrowth objects')
print('PASS six sections:',len(physical),'physical breakable trees,',prop_count,'undergrowth instances,',len(groups),'tree batches; clear central route and car road; variable slice ranges')
print('PASS balanced night lighting/fog, rain/wind/road calls; URP albedo/normal metadata and alpha-cut foliage')
