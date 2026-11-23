"""Stable Unity importers and material for the supplied PBR paving and terrain blend."""
from pathlib import Path
import re,uuid
root=Path('Assets/Resources/ForestPaving')
def meta(p,kind,folder=False):
 path=Path(str(p)+'.meta')
 if path.exists():return re.search(r'^guid: (\w+)',path.read_text(),re.M)[1]
 g=uuid.uuid5(uuid.NAMESPACE_URL,'somf/forest-paving/v1/'+str(p)).hex;path.write_text(f'fileFormatVersion: 2\nguid: {g}\n'+('folderAsset: yes\n' if folder else '')+kind+':\n  externalObjects: {}\n');return g
meta(root,'DefaultImporter',True);meta(root/'Geometry.bytes','TextScriptImporter');shader=meta(Path('Assets/Shaders/ForestPavingBlend.shader'),'ShaderImporter');meta(Path('Assets/Scripts/ForestPavingPatches.cs'),'MonoImporter')
guids={}
for name in ['Albedo','Normal','ORM']:
 p=root/(name+'.png');g=meta(p,'TextureImporter');guids[name]=g;s=Path('Assets/Resources/OfficialChild/'+('Normal' if name=='Normal' else 'Atlas')+'.png.meta').read_text();s=re.sub(r'^guid: \w+','guid: '+g,s,flags=re.M)
 if name=='ORM':s=s.replace('sRGBTexture: 1','sRGBTexture: 0')
 s=re.sub(r'maxTextureSize: \d+','maxTextureSize: 1024',s);s=re.sub(r'aniso: \d+','aniso: 4',s);Path(str(p)+'.meta').write_text(s)
ground_base=re.search(r'guid: (\w+)',Path('Assets/Resources/SuppliedForest/Ground.png.meta').read_text())[1];ground_normal=re.search(r'guid: (\w+)',Path('Assets/Resources/SuppliedForest/GroundNormal.png.meta').read_text())[1]
p=root/'Surface.mat';s='''%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!21 &2100000
Material:
  serializedVersion: 8
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_Name: Supplied_Forest_Paving
  m_Shader: {fileID: 4800000, guid: SHADER_GUID, type: 3}
  m_Parent: {fileID: 0}
  m_ModifiedSerializedProperties: 0
  m_ValidKeywords: []
  m_InvalidKeywords: []
  m_LightmapFlags: 4
  m_EnableInstancingVariants: 1
  m_DoubleSidedGI: 0
  m_CustomRenderQueue: -1
  stringTagMap: {}
  disabledShaderPasses: []
  m_SavedProperties:
    serializedVersion: 3
    m_TexEnvs:
'''.replace('SHADER_GUID',shader)
for key,g in [('_PavingBaseMap',guids['Albedo']),('_PavingNormalMap',guids['Normal']),('_PavingORMMap',guids['ORM']),('_GroundMap',ground_base),('_GroundNormalMap',ground_normal)]:
 s+=f'    - {key}:\n        m_Texture: {{fileID: 2800000, guid: {g}, type: 3}}\n        m_Scale: {{x: 1, y: 1}}\n        m_Offset: {{x: 0, y: 0}}\n'
s+='''    m_Ints: []
    m_Floats:
    - _PavingNormalScale: 1
    - _GroundNormalScale: 0.65
    - _GroundSmoothness: 0.16
    - _GroundMetallic: 0
    - _Cutoff: 0.5
    - _Cull: 2
    m_Colors:
    - _GroundColor: {r: 1, g: 1, b: 1, a: 1}
    - _BaseColor: {r: 1, g: 1, b: 1, a: 1}
  m_BuildTextureStacks: []
'''
p.write_text(s);meta(p,'NativeFormatImporter')
