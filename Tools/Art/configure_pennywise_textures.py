"""Write complete Unity 6 texture settings while preserving the asset GUIDs.
Run after extracting/importing Pennywise artwork, before opening Unity.
"""
from pathlib import Path
import re,struct
folder=Path('Assets/Resources/Pennywise')
# A Unity-authored Default Texture importer supplies all current serialized defaults.
template=Path('Assets/Models/Slendrina/Textures/GrudgeFace6.png.meta').read_text()
assert 'serializedVersion: 13' in template and 'swizzle: 50462976' in template
for path in sorted(folder.glob('*.png')):
 meta=Path(str(path)+'.meta');text=meta.read_text();guid=re.search(r'^guid: (\w+)',text,re.M)[1]
 normal=path.stem.endswith('_Normal') or path.stem=='PorcelainPores'
 linear=normal or path.stem.endswith('_MetallicSmooth')
 with path.open('rb') as f:
  header=f.read(24);assert header[:8]==b'\x89PNG\r\n\x1a\n';width,height=struct.unpack('>II',header[16:24])
 size=2048 if max(width,height)>1024 else 1024
 text=re.sub(r'^guid: \w+', 'guid: '+guid,template,flags=re.M)
 text=re.sub(r'(    sRGBTexture: )\d+',lambda m:m[1]+('0' if linear else '1'),text)
 text=re.sub(r'(    linearTexture: )\d+',lambda m:m[1]+('1' if linear else '0'),text)
 text=re.sub(r'(^  textureType: )\d+',lambda m:m[1]+('1' if normal else '0'),text,flags=re.M)
 text=re.sub(r'(    externalNormalMap: )\d+',lambda m:m[1]+('1' if normal else '0'),text)
 text=re.sub(r'(maxTextureSize: )\d+',lambda m:m[1]+str(size),text)
 text=re.sub(r'(^  alphaUsage: )\d+',lambda m:m[1]+('1' if path.stem.endswith('_MetallicSmooth') else '0'),text,flags=re.M)
 # Identity swizzle: R<-R, G<-G, B<-B, A<-A (0x03020100). Do not replicate R into RGB.
 text=re.sub(r'(^  swizzle: )\d+',r'\g<1>50462976',text,flags=re.M)
 meta.write_text('\n'.join(line.rstrip() for line in text.splitlines())+'\n')
 print(path.name, 'normal' if normal else 'linear PBR' if linear else 'sRGB color',size,'RGBA')
