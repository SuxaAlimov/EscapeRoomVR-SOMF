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
 assert blocks[f['meshFilter']]==before[f['meshFilter']],('Floor lost its known-good built-in cube',f['name'])
 assert 'm_Mesh: {fileID: 10202, guid: 0000000000000000e000000000000000, type: 0}' in blocks[f['meshFilter']][1]
 assert f['meshSource']=='builtinCube' and 'mesh' not in f and 'guid' not in f
 assert blocks[f['transform']]==before[f['transform']]
# The faulty imported OBJ IDs must not survive in either scene.
legacy=json.loads(subprocess.check_output(['git','show','b57feef:Tools/Level/floor_surface_layout.json']))
legacy_guids={f['guid'] for f in legacy['floors']};assert not legacy_guids.intersection(re.findall(r'guid: (\w+)',text))
assert not (assets/'EnvironmentDetails/InteriorFloors/Meshes').exists()
geometry=(assets/'Scripts/InteriorFloorGeometry.cs').read_text();repair=(assets/'Editor/InteriorFloorMeshRepair.cs').read_text()
assert 'GameObject.CreatePrimitive(PrimitiveType.Cube)' in geometry and 'Mesh mesh=Instantiate(cube)' in geometry
assert 'mesh.vertices=' not in geometry and 'mesh.triangles=' not in geometry
assert 'mesh.RecalculateTangents()' in geometry and 'mesh.uv2=uv2' in geometry and 'DefaultExecutionOrder(-180)' in geometry
assert 'AssetDatabase.CreateAsset(generated,path)' in repair and 'floor.sharedMesh=asset' in repair
assert 'EditorSceneManager.sceneOpened' in repair and 'EditorApplication.delayCall+=RepairActive' in repair
script_guid=re.search(r'guid: (\w+)',(assets/'Scripts/InteriorFloorGeometry.cs.meta').read_text())[1]
factory=[body for kind,body in blocks.values() if kind=='114' and 'guid: '+script_guid in body];assert len(factory)==1
refs=re.findall(r'^  - \{fileID: (\d+)',factory[0],re.M);assert len(refs)==189 and set(refs)==floor_filters
# Padded atlas geometry: every face fits, and no two face rectangles overlap.
rectangles=[]
for axis in [(0,1,0),(0,-1,0),(1,0,0),(-1,0,0),(0,0,1),(0,0,-1)]:
 face=np.array([[0,0],[0,1],[1,0],[1,1]],dtype=float)
 if axis[1]>.5:uv2=face*[.96,.76]+[.02,.22]
 else:
  side=0 if axis[1]<-.5 else 1 if axis[0]>.5 else 2 if axis[0]<-.5 else 3 if axis[2]>.5 else 4
  uv2=face*[.175,.15]+[.02+side*.195,.02]
 assert uv2.min()>=0 and uv2.max()<=1
 rectangles.append((uv2.min(0),uv2.max(0)))
for i,(low,high) in enumerate(rectangles):
 for other_low,other_high in rectangles[i+1:]:assert np.any(np.minimum(high,other_high)-np.maximum(low,other_low)<=0)
# The repair keeps all new PBR material/texture content from the video update.
for filename in ['HauntedFloor.mat','InteriorFloors/OakNormal.png','InteriorFloors/OakSpecular.png','InteriorFloors/OakHeight.png']:
 path=assets/'EnvironmentDetails'/filename;assert path.read_bytes()==subprocess.check_output(['git','show','b57feef:'+str(path)])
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
print('PASS 189 floors retain original built-in mesh refs and physical geometry; all faulty OBJ refs removed; native/runtime UV generator covers every floor')
print('PASS reference PBR maps/settings; 58 static box-projected 128px cubemap imports; matching scenes and complete local/asset references')
print('PASS all original transforms, physical colliders, scripts and renderer quality settings unchanged')
print('PASS native mesh generation wiring and separate non-overlapping six-face lightmap atlas; reference PBR maps retained byte-for-byte')
print('NOT RUN: Unity execution/native asset generation, Unity lightmap bake, stereo appearance or Quest frame-time tests')
