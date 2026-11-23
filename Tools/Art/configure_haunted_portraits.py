"""Unity import metadata and materials for two in-canvas haunts and the menu soundtrack."""
from pathlib import Path
import re,uuid,json,hashlib,sys
root=Path('Assets/Resources/HauntedPortraits')
manifest_path=Path('Tools/Art/haunted_portraits_manifest.json')
old_manifest=json.loads(manifest_path.read_text()) if manifest_path.exists() else {}
source_hashes=old_manifest.get('sourceAudioSHA256',{})
if '--audio-dir' in sys.argv:
 audio_dir=Path(sys.argv[sys.argv.index('--audio-dir')+1])
 for name in ['muzyka-iz-filma-uzhasov-1.mp3','penniwais-padaet-effekt.mp3','floraphonic-bone-break-6-218517.mp3']:
  source_hashes[name]=hashlib.sha256((audio_dir/name).read_bytes()).hexdigest()
def meta(p,kind,folder=False):
 target=Path(str(p)+'.meta')
 if target.exists():return re.search(r'^guid: (\w+)',target.read_text(),re.M)[1]
 g=uuid.uuid5(uuid.NAMESPACE_URL,'somf/haunted-portraits/v1/'+str(p)).hex
 target.write_text(f'fileFormatVersion: 2\nguid: {g}\n'+('folderAsset: yes\n' if folder else '')+kind+':\n  externalObjects: {}\n');return g
meta(root,'DefaultImporter',True);meta(Path('Assets/Scripts/HauntedPortrait.cs'),'MonoImporter')
shader=meta(Path('Assets/Shaders/HauntedPortrait.shader'),'ShaderImporter')
for name in ['SlendrinaMouth','FamilyTurned']:
 p=root/(name+'.png');g=meta(p,'TextureImporter');s=Path('Assets/Resources/OfficialChild/Atlas.png.meta').read_text();s=re.sub(r'^guid: \w+','guid: '+g,s,flags=re.M);s=re.sub(r'maxTextureSize: \d+','maxTextureSize: 1024',s)
 for axis in 'UVW':s=re.sub(r'wrap'+axis+r': \d+','wrap'+axis+': 1',s)
 Path(str(p)+'.meta').write_text(s)
for name,original,changed,family in [('Slendrina','Portrait1','SlendrinaMouth',0),('Family','Portrait4','FamilyTurned',1)]:
 original_guid=re.search(r'^guid: (\w+)',Path('Assets/Resources/HorrorPaintings/'+original+'.png.meta').read_text(),re.M)[1]
 changed_guid=re.search(r'^guid: (\w+)',Path(str(root/(changed+'.png'))+'.meta').read_text(),re.M)[1]
 s=f'''%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!21 &2100000
Material:
  serializedVersion: 8
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: Haunted_{name}_Canvas
  m_Shader: {{fileID: 4800000, guid: {shader}, type: 3}}
  m_Parent: {{fileID: 0}}
  m_ModifiedSerializedProperties: 0
  m_ValidKeywords: []
  m_InvalidKeywords: []
  m_LightmapFlags: 4
  m_EnableInstancingVariants: 1
  m_DoubleSidedGI: 1
  m_CustomRenderQueue: -1
  stringTagMap: {{}}
  disabledShaderPasses: []
  m_SavedProperties:
    serializedVersion: 3
    m_TexEnvs:
    - _BaseMap:
        m_Texture: {{fileID: 2800000, guid: {original_guid}, type: 3}}
        m_Scale: {{x: 1, y: 1}}
        m_Offset: {{x: 0, y: 0}}
    - _ScareMap:
        m_Texture: {{fileID: 2800000, guid: {changed_guid}, type: 3}}
        m_Scale: {{x: 1, y: 1}}
        m_Offset: {{x: 0, y: 0}}
    m_Ints: []
    m_Floats:
    - _Family: {family}
    - _Blood: 0
    - _Turn: 0
    - _EffectAge: 0
    - _BloodAge: 0
    m_Colors: []
  m_BuildTextureStacks: []
'''
 p=root/(name+'.mat');p.write_text(s);meta(p,'NativeFormatImporter')
for name,ext,mono,load in [('IntroMusic','wav',0,1),('PortraitMouth','mp3',1,0),('FamilyTurn','mp3',1,0)]:
 p=root/(name+'.'+ext);g=meta(p,'AudioImporter');s=Path('Assets/Resources/Dream/DreamMusic.wav.meta').read_text();s=re.sub(r'^guid: \w+','guid: '+g,s,flags=re.M);s=s.replace('forceToMono: 0','forceToMono: '+str(mono));s=s.replace('loadType: 1','loadType: '+str(load));Path(str(p)+'.meta').write_text(s)
manifest={
 'selection':'Only the first actually encountered Slendrina canvas and first family canvas per level session; other copies stay idle.',
 'paintings':{'SlendrinaMouth':{'reference':'HorrorPaintings/Portrait1','generated':'imagegen registered mouth/face edit; source picture retained outside the animated face mask'},'FamilyTurned':{'reference':'HorrorPaintings/Portrait4','generated':'imagegen twisted family head/neck poses; head-region animation only'}},
 'audio':{'IntroMusic':{'source':'muzyka-iz-filma-uzhasov-1.mp3','gainDb':9,'format':'stereo PCM44.1kHz; all original content, loop in menu'},'PortraitMouth':{'source':'penniwais-padaet-effekt.mp3','gainDb':0,'format':'original MP3, imported mono for source placement'},'FamilyTurn':{'source':'floraphonic-bone-break-6-218517.mp3','gainDb':0,'format':'original MP3, imported mono for source placement'}},
 'sourceAudioSHA256':source_hashes,
 'resourceSHA256':{p.name:hashlib.sha256(p.read_bytes()).hexdigest() for p in root.iterdir() if p.suffix in ['.png','.mp3','.wav']}}
Path('Tools/Art/haunted_portraits_manifest.json').write_text(json.dumps(manifest,indent=2)+'\n')
print('Configured two portrait materials, registered face edits and three audio resources')
