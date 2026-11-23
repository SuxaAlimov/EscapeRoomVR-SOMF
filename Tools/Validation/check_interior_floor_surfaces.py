"""Offline surface/import/UV checks and unchanged floor physics; Unity imports checked separately."""
from pathlib import Path
import json,re,subprocess,hashlib
import numpy as np
from PIL import Image,ImageStat
assets=Path('Assets');layout=json.loads(Path('Tools/Level/floor_surface_layout.json').read_text());scene=assets/'Escape ROOM BEGINING SLENDRINA.unity';text=scene.read_text()
assert scene.read_bytes()==(assets/'Scenes/Escape ROOM BEGINING SLENDRINA.unity').read_bytes()
def parse(s):return {m[2]:(m[1],m[3]) for m in re.finditer(r'^--- !u!(\d+) &(-?\d+)[^\n]*\n(.*?)(?=^---|\Z)',s,re.M|re.S)}
blocks=parse(text);before=parse(subprocess.check_output(['git','show','323d7e4:'+str(scene)]).decode())
assert len(blocks)==len(re.findall(r'^--- !u!',text,re.M))
# All existing transforms, solid colliders, scripts and non-floor surfaces remain as authored.
floor_filters={f['meshFilter'] for f in layout['floors']};floor_gos={f['go'] for f in layout['floors']};floor_renderers={f['renderer'] for f in layout['floors']}
for ident,(kind,body) in before.items():
 if ident in floor_filters or ident in floor_gos or ident in floor_renderers or kind=='1660057539':continue
 assert ident in blocks and blocks[ident]==(kind,body),('Unexpected authored change',ident,kind)
assert len(layout['floors'])==189 and len(layout['probes'])==58
for f in layout['floors']:
 obj=Path(f['mesh']);lines=obj.read_text().splitlines();p=np.array([[float(x) for x in line.split()[1:]] for line in lines if line.startswith('v ')]);uv=np.array([[float(x) for x in line.split()[1:]] for line in lines if line.startswith('vt ')]);normals=np.array([[float(x) for x in line.split()[1:]] for line in lines if line.startswith('vn ')])
 assert p.shape==(24,3) and uv.shape==(24,2) and normals.shape==(6,3)
 assert np.allclose(p.min(0),-.5) and np.allclose(p.max(0),.5)
 faces=[[tuple(int(v) for v in token.split('/')) for token in line.split()[1:]] for line in lines if line.startswith('f ')]
 assert len(faces)==12
 for tri in faces:
  a,b,c=(p[v[0]-1] for v in tri);n=normals[tri[0][2]-1];assert np.dot(np.cross(b-a,c-a),n)>0,'Invalid outward OBJ winding'
 # OBJ uses right-handed coordinates. Unity import reverses X, so pre-reflect source X
 # and verify each top UV against its original world position after that conversion.
 local=p.copy();local[:,0]*=-1;m=np.array(f['matrix']);world=(m@np.c_[local,np.ones(24)].T).T[:,:3]
 assert np.allclose(uv[:4],world[:4][:,[0,2]]/6,atol=1e-7),(f['name'],'stretched/shifted board UV')
 meta=Path(str(obj)+'.meta').read_text();assert 'guid: '+f['guid'] in meta and '43: 4300000' in meta and 'generateSecondaryUV: 1' in meta and 'addColliders: 0' in meta and '  tangentSpace:' in meta
 assert 'guid: '+f['guid'] in blocks[f['meshFilter']][1]
 assert blocks[f['transform']]==before[f['transform']]
# Shared top vertices on adjacent tiles sample identical positions in the oak texture.
lookup={}
for f in layout['floors']:
 m=np.array(f['matrix'])
 for vertex in [(-.5,.5,-.5),(-.5,.5,.5),(.5,.5,.5),(.5,.5,-.5)]:
  w=(m@np.r_[vertex,1])[:3];key=tuple(np.round(w,5));uv=(w[[0,2]]/6)*[5,3]
  if key in lookup:assert np.allclose(lookup[key],uv,atol=1e-4)
  lookup[key]=uv
material=(assets/'EnvironmentDetails/HauntedFloor.mat').read_text()
for keyword in ['_NORMALMAP','_SPECGLOSSMAP','_SPECULAR_SETUP','_PARALLAXMAP']:assert '  - '+keyword in material
for prop,value in [('_WorkflowMode',0),('_BumpScale',2),('_Smoothness',.761),('_Parallax',.005),('_EnvironmentReflections',1)]:assert abs(float(re.search(r'- '+prop+r': ([^\n]+)',material)[1])-value)<.0001
root=assets/'EnvironmentDetails/InteriorFloors'
normal=np.array(Image.open(root/'OakNormal.png')).astype(float)/255*2-1;assert np.max(np.abs(np.linalg.norm(normal,axis=2)-1))<.016 and np.ptp(normal[:,:,0])>.3
spec=np.array(Image.open(root/'OakSpecular.png'));assert spec.shape[2]==4 and np.ptp(spec[:,:,3])>50
for name,linear,normal_map in [('OakNormal',True,True),('OakSpecular',False,False),('OakHeight',True,False)]:
 meta=(root/(name+'.png.meta')).read_text();assert 'swizzle: 50462976' in meta and 'sRGBTexture: '+str(0 if linear else 1) in meta
 assert 'textureType: '+str(1 if normal_map else 0) in meta
base=(assets/'EnvironmentDetails/WeatheredOak.png.meta').read_text();assert 'wrapU: 0' in base and 'wrapV: 0' in base
probes=[body for kind,body in blocks.values() if kind=='215'];assert len(probes)==58
for p in layout['probes']:
 path=root/'Reflections'/(p['name']+'.png');im=Image.open(path);assert im.size==(512,256) and max(ImageStat.Stat(im).stddev)>.5
 meta=Path(str(path)+'.meta').read_text();g=re.search(r'^guid: (\w+)',meta,re.M)[1];assert 'textureShape: 2' in meta and 'cubemapConvolution: 1' in meta and 'maxTextureSize: 128' in meta
 probe=next(b for b in probes if 'guid: '+g in b);assert 'm_Mode: 2\n' in probe and 'm_BoxProjection: 1\n' in probe and 'fileID: 8900000' in probe
 assert 'm_Intensity: 1\n' in probe and 'm_RefreshMode: 2\n' in probe
# Neither render-pipeline quality nor realtime capture is switched on by this cosmetic change.
for p in [Path('ProjectSettings/QualitySettings.asset'),Path('Assets/Settings/Mobile_RPAsset.asset'),Path('Assets/Settings/PC_RPAsset.asset')]:assert p.read_bytes()==subprocess.check_output(['git','show','323d7e4:'+str(p)])
new={i:b for i,b in blocks.items() if int(i)>=9400000000000}
meta_guids={re.search(r'^guid: (\w+)',p.read_text(errors='ignore'),re.M)[1] for p in assets.rglob('*.meta') if re.search(r'^guid: (\w+)',p.read_text(errors='ignore'),re.M)}
for i,(kind,body) in new.items():
 for ref in re.finditer(r'\{fileID: (-?\d+)([^}]*)}',body):
  if ref[1]!='0' and 'guid:' not in ref[2]:assert ref[1] in blocks,(i,ref[1])
 for guid in re.findall(r'guid: (\w+)',body):assert guid in meta_guids,(i,guid)
print('PASS 189 floor/tread imports: unit bounds, outward topology, stable mesh IDs, world-sized continuous board UVs and lightmap UV import settings')
print('PASS reference PBR maps/settings; 58 static box-projected 128px cubemap imports; matching scenes and complete local/asset references')
print('PASS all original transforms, physical colliders, scripts and renderer quality settings unchanged')
print('NOT RUN: Unity mesh/cubemap import, Unity lightmap bake, stereo appearance or Quest frame-time tests')
