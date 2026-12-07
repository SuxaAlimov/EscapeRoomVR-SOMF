"""Blender: FOREST_GLB=/path/to/upload.glb blender -b -t 2 --python Tools/Art/import_supplied_forest.py.
Preserve supplied UVs/geometry, adapt the ground to a clear route, and bake native static meshes.
"""
import bpy,os,math,struct,json,io
from PIL import Image
from pathlib import Path
from mathutils import Vector
from collections import defaultdict
import numpy as np
from scipy.interpolate import LinearNDInterpolator
root=Path.cwd();out=root/'Assets/Resources/SuppliedForest';out.mkdir(parents=True,exist_ok=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
bpy.ops.import_scene.gltf(filepath=os.environ['FOREST_GLB'])
objects=[o for o in bpy.context.scene.objects if o.type=='MESH']
ground=next(o for o in objects if o.data.materials[0].name=='Material.003')
# glTF import material naming can vary if Blender's default Material exists.
trunks=[o for o in objects if o.data.materials[0].name=='Material.004']
fol=[o for o in objects if o!=ground and o not in trunks]
pts=np.array([tuple(ground.matrix_world@v.co) for v in ground.data.vertices]);minimum=pts.min(axis=0);maximum=pts.max(axis=0);cx,cy=(minimum[:2]+maximum[:2])*.5
sx=76/(maximum[0]-minimum[0]);sz=76/(maximum[1]-minimum[1]);scale=8.0
terrain=LinearNDInterpolator(pts[:,:2],pts[:,2],fill_value=0)
def smooth(t):t=max(0,min(1,t));return t*t*(3-2*t)
def local(x,y):return ((x-cx)*sx,(y-cy)*sz+38)
def terrain_y(x,z,h):return h*scale*smooth((abs(x)-4)/4)*smooth(min(z,76-z)/5)*smooth((38-abs(x))/3)
def sample_source(x,y):return float(terrain(x,y))
def base_of(o):
 ps=[o.matrix_world@Vector(p) for p in o.bound_box];x=(min(p.x for p in ps)+max(p.x for p in ps))*.5;y=(min(p.y for p in ps)+max(p.y for p in ps))*.5
 px,pz=local(x,y);h=sample_source(x,y);return Vector((px,terrain_y(px,pz,h),pz)),h

def record(o,origin=None):
 mesh=o.data;mesh.calc_loop_triangles();uv=mesh.uv_layers.active;mapping={};v=[];n=[];tex=[];indices=[];normal=o.matrix_world.to_3x3().inverted().transposed()
 base,h=base_of(o)
 for tri in mesh.loop_triangles:
  for li in tri.loops:
   ix=mesh.loops[li].vertex_index;u=tuple(uv.data[li].uv);key=(ix,round(u[0],7),round(u[1],7))
   if key not in mapping:
    p=o.matrix_world@mesh.vertices[ix].co;px,pz=local(p.x,p.y)
    py=terrain_y(px,pz,p.z) if o==ground else (p.z-h)*scale+base.y
    q=Vector((px,py,pz));nn=normal@mesh.vertices[ix].normal;nn=Vector((nn.x/sx,nn.z/scale,-nn.y/sz)).normalized()
    # Blender XY ground becomes Unity XZ; reflect Z and winding to keep source normals outward.
    # Local Z is positive Blender Y: normal uses the same sign, triangle order flips below.
    nn.z=-nn.z
    mapping[key]=len(v);v.append(tuple(q));n.append(tuple(nn));tex.append(u)
   indices.append(mapping[key])
 for i in range(0,len(indices),3):indices[i+1],indices[i+2]=indices[i+2],indices[i+1]
 return {'v':v,'n':n,'uv':tex,'i':indices}

def generated_trunk(p,height,radius):
 v=[];n=[];uv=[];indices=[]
 for j in range(12):
  a=j*math.tau/12;r=Vector((math.cos(a),0,math.sin(a)))
  for y,s in [(0,1),(height,.3)]:v.append(tuple(p+r*radius*s+Vector((0,y,0))));n.append(tuple(r));uv.append((j/12,y/2))
 for j in range(12):a=j*2;b=((j+1)%12)*2;indices.extend([a,a+1,b,b,a+1,b+1])
 return {'v':v,'n':n,'uv':uv,'i':indices}

# Each actual 174-vertex pine crown has a matching 94-vertex trunk in the source.
paired={};used=set()
for crown in fol:
 if len(crown.data.vertices)!=174:continue
 b,_=base_of(crown);nearest=min(trunks,key=lambda t:(base_of(t)[0]-b).length_squared)
 assert (base_of(nearest)[0]-b).length<.1
 paired[crown]=nearest;used.add(nearest)
assert len(paired)==len(trunks)==85
statics=[];trees=[];counts=defaultdict(int)
for o in objects:
 if o in used or o==ground:continue
 base,h=base_of(o)
 if not (-38<base.x<38 and 0<base.z<76):continue
 ps=[o.matrix_world@Vector(p) for p in o.bound_box];height=(max(p.z for p in ps)-min(p.z for p in ps))*scale
 # Retain a 8 m clear central path for cinematic, sprint and AI. Small grass remains ground detail.
 if abs(base.x)<4.2:continue
 mesh=record(o)
 if o in paired or (len(o.data.vertices)==112 and height>3.5):
  if o in paired:
   trunk=paired[o];p,_=base_of(trunk);bmesh=record(trunk);radius=max(trunk.dimensions.x,trunk.dimensions.y)*scale*.5
   # Bounding dimensions include local transforms; use its actual world box instead.
   bb=[trunk.matrix_world@Vector(q) for q in trunk.bound_box];radius=max(max(q.x for q in bb)-min(q.x for q in bb),max(q.y for q in bb)-min(q.y for q in bb))*4
  else:p=base;radius=.11+height*.008;bmesh=generated_trunk(p,height*.75,radius)
  trees.append({'position':tuple(p),'height':height,'radius':max(.10,min(.35,radius)),'trunk':bmesh,'crown':mesh})
 else:statics.append({'position':tuple(base),'mesh':mesh})
 counts[len(o.data.vertices)]+=1
# Runtime ground queries use this same native height field. Ground itself retains original UVs.
heightmap=[]
for j in range(129):
 for i in range(129):
  x=-38+i*76/128;z=j*76/128;h=sample_source(cx+x/sx,cy+(z-38)/sz);heightmap.append(terrain_y(x,z,h))
with (out/'Geometry.bytes').open('wb') as f:
 def integer(n):f.write(struct.pack('<i',n))
 def floats(*x):f.write(struct.pack('<'+'f'*len(x),*x))
 def mesh(m):
  integer(len(m['v']));integer(len(m['i']))
  for p,n,u in zip(m['v'],m['n'],m['uv']):floats(*p,*n,*u)
  for i in m['i']:integer(i)
 integer(0x32545346);integer(1);integer(129)
 for h in heightmap:floats(h)
 mesh(record(ground));integer(len(statics))
 for o in statics:floats(*o['position']);mesh(o['mesh'])
 integer(len(trees))
 for t in trees:floats(*t['position'],t['height'],t['radius']);mesh(t['trunk']);mesh(t['crown'])
# Extract embedded images without altering PBR color data.
raw=Path(os.environ['FOREST_GLB']).read_bytes();json_size=struct.unpack_from('<I',raw,12)[0];document=json.loads(raw[20:20+json_size]);binary_start=20+json_size+8
for index,name in enumerate(['Foliage','Bark','BarkNormal','Ground','GroundNormal']):
 view=document['bufferViews'][document['images'][index]['bufferView']];start=binary_start+view.get('byteOffset',0)
 Image.open(io.BytesIO(raw[start:start+view['byteLength']])).save(out/(name+'.png'),optimize=True)
report={'title':'a forest (3) with a road at night for game','author':'dasy444','source':'https://sketchfab.com/3d-models/a-forest-3-with-a-road-at-night-for-game-61f8c7817fe6457fb26e4814cfc48a3f','license':'CC-BY-4.0','tileSize':76,'heightmap':129,'staticObjects':len(statics),'breakableTrees':len(trees),'topologyCounts':dict(counts),'sourceObjects':len(objects)}
Path('Tools/Art/supplied_forest_manifest.json').write_text(json.dumps(report,indent=2));print('FOREST_EXPORTED',report,'bytes',(out/'Geometry.bytes').stat().st_size,flush=True)

# Source terrain has an irregular outline: seal its edges before tiling in the game.
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
from repair_forest_terrain import repair_cache
repair_cache(out/'Geometry.bytes',Path('Tools/Art/supplied_forest_manifest.json'))
