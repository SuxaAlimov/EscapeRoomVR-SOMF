"""Apply video floor surfaces to both authored scenes, without changing physical geometry."""
from pathlib import Path
import json,re,uuid
exec(Path(__file__).with_name('scene_utils.py').read_text())
next_id=9400000000000;layout=json.loads(Path('Tools/Level/floor_surface_layout.json').read_text());assets=Path('Assets/EnvironmentDetails/InteriorFloors')
def stable_guid(path):return uuid.uuid5(uuid.NAMESPACE_URL,'somf/interior-floor/v1/'+str(path)).hex
for floor in layout['floors']:
 field(floor['meshFilter'],'m_Mesh','{fileID: 10202, guid: 0000000000000000e000000000000000, type: 0}')
 go=floor['go'];flags=int(re.search(r'm_StaticEditorFlags: (\d+)',body(go))[1]);field(go,'m_StaticEditorFlags',str(flags|1))
 field(floor['renderer'],'m_ReflectionProbeUsage','1')
# Cubemap importers use LDR, specular-prefiltered mipmaps, 128px faces (as in the reference).
template=Path('Assets/Resources/OfficialChild/Atlas.png.meta').read_text()
for probe in layout['probes']:
 path=assets/'Reflections'/(probe['name']+'.png');s=re.sub(r'^guid: \w+','guid: '+stable_guid(path),template,flags=re.M);s=s.replace('textureShape: 1','textureShape: 2').replace('cubemapConvolution: 0','cubemapConvolution: 1').replace('seamlessCubemap: 0','seamlessCubemap: 1');s=re.sub(r'maxTextureSize: \d+','maxTextureSize: 128',s)
 for axis in 'UVW':s=re.sub(r'wrap'+axis+r': \d+','wrap'+axis+': 1',s)
 Path(str(path)+'.meta').write_text(s)
assert not any('m_Name: Interior_Floor_Reflections\n' in b for _,_,b in blocks.values()),'Floor probes already applied'
def empty(name,p,parent='0'):
 go,t=alloc(),alloc();blocks[go]=['1','',f'''GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  serializedVersion: 6
  m_Component:
  - component: {{fileID: {t}}}
  m_Layer: 0
  m_Name: {name}
  m_TagString: Untagged
  m_Icon: {{fileID: 0}}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
'''];blocks[t]=['4','',f'''Transform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go}}}
  serializedVersion: 2
  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}
  m_LocalPosition: {v(p)}
  m_LocalScale: {{x: 1, y: 1, z: 1}}
  m_ConstrainProportionsScale: 0
  m_Children: []
  m_Father: {{fileID: {parent}}}
  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}
''']
 if parent!='0':
  b=body(parent)
  if 'm_Children: []' in b:b=b.replace('m_Children: []',f'm_Children:\n  - {{fileID: {t}}}')
  else:b=b.replace('  m_Father:',f'  - {{fileID: {t}}}\n  m_Father:')
  setbody(parent,b)
 return go,t
root_go,root=empty('Interior_Floor_Reflections',(0,0,0))
add_script(root_go,'InteriorFloorGeometry','  floors:\n'+''.join('  - {fileID: '+f['meshFilter']+'}\n' for f in layout['floors']))
for probe in layout['probes']:
 go,t=empty(probe['name'],probe['position'],root);ident=alloc();b=body(go).replace('  m_Layer:',f'  - component: {{fileID: {ident}}}\n  m_Layer:');setbody(go,b)
 path=assets/'Reflections'/(probe['name']+'.png');blocks[ident]=['215','',f'''ReflectionProbe:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go}}}
  m_Enabled: 1
  serializedVersion: 2
  m_Type: 0
  m_Mode: 2
  m_RefreshMode: 2
  m_TimeSlicingMode: 2
  m_Resolution: 128
  m_UpdateFrequency: 0
  m_BoxSize: {v(probe['size'])}
  m_BoxOffset: {{x: 0, y: 0, z: 0}}
  m_NearClip: 0.1
  m_FarClip: 60
  m_ShadowDistance: 0
  m_ClearFlags: 2
  m_BackGroundColor: {{r: 0.007, g: 0.01, b: 0.015, a: 1}}
  m_CullingMask:
    serializedVersion: 2
    m_Bits: 4294967295
  m_Intensity: 1
  m_BlendDistance: 0.4
  m_HDR: 0
  m_BoxProjection: 1
  m_RenderDynamicObjects: 0
  m_UseOcclusionCulling: 1
  m_Importance: 1
  m_BakedTexture: {{fileID: 0}}
  m_CustomBakedTexture: {{fileID: 8900000, guid: {stable_guid(path)}, type: 3}}
''']
scene_roots=next(i for i,(kind,_,b) in blocks.items() if kind=='1660057539');setbody(scene_roots,body(scene_roots)+f'  - {{fileID: {root}}}\n')
scene.write_text(source[:parts[0].start()]+''.join(f'--- !u!{kind} &{i}{suffix}\n{b}' for i,(kind,suffix,b) in blocks.items()));Path('Assets/Scenes/Escape ROOM BEGINING SLENDRINA.unity').write_bytes(scene.read_bytes());print('APPLIED',len(layout['floors']),'floor meshes,',len(layout['probes']),'static reflection volumes; transforms/colliders retained')
