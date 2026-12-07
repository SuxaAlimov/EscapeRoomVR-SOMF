"""Create stable Unity-native materials from the Jeep's authored glTF PBR channels."""
from pathlib import Path
import uuid,re,json
from PIL import Image
import numpy as np
root=Path('Assets/Resources/SuppliedJeep');doc=json.loads(Path('Tools/Art/jeep_source.json').read_text())
def meta(path,kind,folder=False):
 p=Path(str(path)+'.meta');g=uuid.uuid5(uuid.NAMESPACE_URL,'somf/jeep/v1/'+str(path)).hex
 if p.exists():return re.search(r'^guid: (\w+)',p.read_text(),re.M)[1]
 p.write_text(f'fileFormatVersion: 2\nguid: {g}\n'+('folderAsset: yes\n' if folder else '')+kind+':\n  externalObjects: {}\n');return g
meta(root,'DefaultImporter',True);meta(root/'Geometry.bytes','TextScriptImporter');shader=meta(Path('Assets/Shaders/SuppliedJeep.shader'),'ShaderImporter')
normal_names={m['normal'] for m in doc['materials'] if m['normal']};used=set()
def texture(name,normal=False,linear=False):
 if not name:return None
 p=root/(name+'.png');g=meta(p,'TextureImporter');s=Path('Assets/Resources/OfficialChild/'+('Normal' if normal else 'Atlas')+'.png.meta').read_text();s=re.sub(r'^guid: \w+','guid: '+g,s,flags=re.M)
 if linear:s=s.replace('sRGBTexture: 1','sRGBTexture: 0')
 s=re.sub(r'maxTextureSize: \d+','maxTextureSize: 1024',s);Path(str(p)+'.meta').write_text(s);used.add(name);return g
for i,m in enumerate(doc['materials']):
 textures=[]
 for prop,key in [('_BaseMap','albedo'),('_BumpMap','normal')]:
  g=texture(m[key],key=='normal')
  if g:textures.append((prop,g))
 # glTF stores roughness G, metallic B. Convert only channel layout, retain authored values.
 mn=m['metallicMap'];rn=m['roughnessMap'];size=(64,64)
 if mn:size=Image.open(root/(mn+'.png')).size
 elif rn:size=Image.open(root/(rn+'.png')).size
 packed=np.full((size[1],size[0],4),255,np.uint8)
 if mn:packed[:,:,0]=np.array(Image.open(root/(mn+'.png')).convert('RGB').resize(size))[:,:,2]
 if rn:packed[:,:,3]=255-np.array(Image.open(root/(rn+'.png')).convert('RGB').resize(size))[:,:,1]
 else:packed[:,:,3]=round(255*(1-m['roughness']))
 name='MetalSmooth_%03d'%i;Image.fromarray(packed).save(root/(name+'.png'));textures.append(('_MetallicGlossMap',texture(name,linear=True)))
 # Color factors are linear in glTF and multiplied by the preserved source vertex colors.
 c=m['color'];alpha=m['alpha'];transparent=m['transparent'];floats={'_Metallic':m['metallic'],'_Smoothness':1,'_BumpScale':m.get('normalScale',1),'_Cutoff':.5 if m['cutoff'] else 0,'_SrcBlend':5 if transparent else 1,'_DstBlend':10 if transparent else 0,'_ZWrite':0 if transparent else 1,'_Cull':0}
 s='''%%YAML 1.1
%%TAG !u! tag:unity3d.com,2011:
--- !u!21 &2100000
Material:
  serializedVersion: 8
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_Name: Supplied_Jeep_%03d
  m_Shader: {fileID: 4800000, guid: %s, type: 3}
  m_Parent: {fileID: 0}
  m_ModifiedSerializedProperties: 0
  m_ValidKeywords: []
  m_InvalidKeywords: []
  m_LightmapFlags: 4
  m_EnableInstancingVariants: 1
  m_DoubleSidedGI: 1
  m_CustomRenderQueue: %d
  stringTagMap: {}
  disabledShaderPasses: []
  m_SavedProperties:
    serializedVersion: 3
    m_TexEnvs:
'''%(i,shader,3000 if transparent else -1)
 for prop,g in textures:s+=f'    - {prop}:\n        m_Texture: {{fileID: 2800000, guid: {g}, type: 3}}\n        m_Scale: {{x: 1, y: 1}}\n        m_Offset: {{x: 0, y: 0}}\n'
 s+='    m_Ints: []\n    m_Floats:\n'+''.join(f'    - {k}: {v}\n' for k,v in floats.items());s+=f'    m_Colors:\n    - _BaseColor: {{r: {c[0]}, g: {c[1]}, b: {c[2]}, a: {alpha}}}\n  m_BuildTextureStacks: []\n'
 p=root/('Material_%03d.mat'%i);p.write_text(s);meta(p,'NativeFormatImporter')
for p in root.glob('Texture_*.png'):
 if p.stem not in used:p.unlink();Path(str(p)+'.meta').unlink(missing_ok=True)
from configure_jeep_details import configure_lamps,configure_road
configure_lamps(doc);configure_road()
for path in ['ImportedJeepVisual','ForestDriveRoute','JeepDrivingController']:meta(Path('Assets/Scripts/'+path+'.cs'),'MonoImporter')
for p in [Path('Assets/EnvironmentDetails/ModelCredits.txt'),Path('Assets/StreamingAssets/ModelCredits.txt')]:
 s=p.read_text();s+=('' if 'Jeep Grand Wagoneer (1991), by geyges.' in s else '\nJeep Grand Wagoneer (1991), by geyges.\nhttps://sketchfab.com/3d-models/jeep-grand-wagoneer-1991-8efea05e4eec410c97ee17a02786af92\nLicense in supplied file: Sketchfab Standard. Uploaded by project owner.\nNative meshes retain the supplied body, interior, rig-part geometry, UVs and vertex colors; PBR metallic/roughness channels repacked for Unity.\n');p.write_text(s)
print('Jeep:',len(doc['materials']),'materials;',len(used),'textures')
