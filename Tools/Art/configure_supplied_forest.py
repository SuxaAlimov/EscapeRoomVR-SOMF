"""Create stable Unity 6 texture/material metadata for the supplied forest."""
from pathlib import Path
import re,uuid
root=Path('Assets/Resources/SuppliedForest')
def meta(p,kind,folder=False):
 side=Path(str(p)+'.meta')
 if side.exists():return re.search(r'^guid: (\w+)',side.read_text(),re.M)[1]
 ident=uuid.uuid4().hex;side.write_text('fileFormatVersion: 2\nguid: '+ident+'\n'+('folderAsset: yes\n' if folder else '')+kind+':\n  externalObjects: {}\n');return ident
meta(root,'DefaultImporter',True);meta(root/'Geometry.bytes','TextScriptImporter')
for n in ['Foliage','Bark','BarkNormal','Ground','GroundNormal']:
 p=root/(n+'.png');ident=meta(p,'TextureImporter');normal=n.endswith('Normal');s=Path('Assets/Resources/OfficialChild/'+('Normal' if normal else 'Atlas')+'.png.meta').read_text()
 s=re.sub(r'^guid: \w+', 'guid: '+ident,s,flags=re.M)
 if n=='Foliage':s=s.replace('alphaIsTransparency: 0','alphaIsTransparency: 1').replace('mipMapsPreserveCoverage: 0','mipMapsPreserveCoverage: 1').replace('alphaTestReferenceValue: 0.5','alphaTestReferenceValue: 0.35')
 s=s.replace('aniso: 1','aniso: 4');Path(str(p)+'.meta').write_text(s)
base=Path('Assets/Resources/OfficialChild/Body.mat').read_text()
for name in ['Foliage','Bark','Ground']:
 diffuse=meta(root/(name+'.png'),'TextureImporter');normal=meta(root/(name+'Normal.png'),'TextureImporter') if name!='Foliage' else None
 s=base.replace('m_Name: Body','m_Name: '+name).replace('  - _EMISSION\n','').replace('m_EnableInstancingVariants: 0','m_EnableInstancingVariants: 1')
 for prop,guid in [('_BaseMap',diffuse),('_MainTex',diffuse),('_BumpMap',normal),('_EmissionMap',None)]:
  s=re.sub(r'(- '+re.escape(prop)+r':\n        m_Texture: )\{[^}]+}',lambda m:m[1]+('{fileID: 2800000, guid: '+guid+', type: 3}' if guid else '{fileID: 0}'),s)
 s=re.sub(r'(- _EmissionColor: )\{[^}]+}',r'\1{r: 0, g: 0, b: 0, a: 1}',s).replace('_Cull: 0','_Cull: '+('0' if name=='Foliage' else '2'))
 if name=='Foliage':s=s.replace('  - _NORMALMAP\n','  - _ALPHATEST_ON\n').replace('m_CustomRenderQueue: -1','m_CustomRenderQueue: 2450').replace('RenderType: Opaque','RenderType: TransparentCutout').replace('_AlphaClip: 0','_AlphaClip: 1').replace('_Cutoff: 0.5','_Cutoff: 0.35')
 s=s.replace('_Smoothness: 0.25','_Smoothness: 0.16').replace('_BumpScale: 0.75','_BumpScale: 0.65')
 p=root/(name+'.mat');p.write_text(s);meta(p,'NativeFormatImporter')
meta(Path('Assets/Scripts/ImportedForestVisual.cs'),'MonoImporter')
