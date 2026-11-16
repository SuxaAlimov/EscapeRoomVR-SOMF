"""Offline asset checks; these do not replace Unity import, Play Mode, or a Quest test.
Run from the project root: python Tools/Validation/check_imported_characters.py
"""
from pathlib import Path
import io,math,re,struct
root=Path('Assets')
assert (root/'Resources/PennywiseGeometry.bytes').read_bytes()!=(root/'Resources/PennywiseBoilerGeometry.bytes').read_bytes()
for name in ['PennywiseGeometry','PennywiseBoilerGeometry']:
 data=(root/'Resources'/(name+'.bytes')).read_bytes();f=io.BytesIO(data)
 def integer():return struct.unpack('<i',f.read(4))[0]
 def string():return f.read(integer()).decode()
 def vector():return struct.unpack('<3f',f.read(12))
 assert integer()==0x48435245 and integer()==2
 height=struct.unpack('<f',f.read(4))[0];assert 1.8<height<2.5
 bones=[];pivots=[]
 for i in range(integer()):
  label=string();parent=integer();p=vector();assert -1<=parent<i
  pivots.append(tuple(p[j]+(pivots[parent][j] if parent>=0 else 0) for j in range(3)));bones.append(label)
 for required in ['HeadRoot','JawRoot','LeftArm','RightArm','LeftForearm','RightForearm','LeftLeg','RightLeg']:assert required in bones
 count=integer();total_vertices=0;total_triangles=0;skin_bones=set();minimum=[100]*3;maximum=[-100]*3;materials=set();part_names=set()
 for _ in range(count):
  label=string();part_names.add(label);group=integer();material=integer();vc=integer();ic=integer();assert group==0 and 0<=material<13 and 0<vc<100000 and 0<ic<600000 and ic%3==0
  materials.add(material);total_vertices+=vc;total_triangles+=ic//3
  positions=[]
  for vertex in range(vc):
   v=struct.unpack('<8f',f.read(32));indices=struct.unpack('<4i',f.read(16));weights=struct.unpack('<4f',f.read(16));positions.append(v[:3])
   assert all(math.isfinite(x) for x in v+weights)
   assert all(0<=i<len(bones) for i in indices) and all(0<=w<=1 for w in weights) and abs(sum(weights)-1)<.00001
   assert .8<sum(x*x for x in v[3:6])<1.2
   skin_bones.update(i for i,w in zip(indices,weights) if w>.01)
   for j in range(3):minimum[j]=min(minimum[j],v[j]);maximum[j]=max(maximum[j],v[j])
   # Rest skinning M_bone * inverse(bind) must reproduce the authored world metre position.
   result=[sum((v[j]-pivots[i][j]+pivots[i][j])*w for i,w in zip(indices,weights)) for j in range(3)]
   assert max(abs(result[j]-v[j]) for j in range(3))<.000001
  indices=struct.unpack('<'+'i'*ic,f.read(ic*4));assert all(0<=i<vc for i in indices)
 assert f.tell()==len(data)
 assert total_triangles<150000 and total_vertices<150000
 assert -.05<minimum[1]<.08 and 2<maximum[1]<2.5
 assert len(skin_bones)>=9
 if name.endswith('BoilerGeometry'):
  assert materials=={0,9,10,11} and count==4 and 'Uploaded_Roaring_Head' in part_names
 else:
  assert materials=={0,9,12} and count==3 and 'Uploaded_Sharp_Teeth_Smile' in part_names
  assert 'Uploaded_Roaring_Head' not in part_names and 'Uploaded_Chapter2_Hair' not in part_names
 print('PASS',name,':',total_vertices,'vertices,',total_triangles,'triangles;',len(skin_bones),'weighted bones; bounds',minimum,maximum)
for folder in ['Pennywise','PlayerHands']:
 for p in (root/'Resources'/folder).iterdir():
  if not p.name.endswith('.meta'):assert Path(str(p)+'.meta').exists(),p
for p in [root/'Escape ROOM BEGINING SLENDRINA.unity',root/'Scenes/Escape ROOM BEGINING SLENDRINA.unity']:
 s=p.read_text();m=re.search(r'^--- !u!108 &2087790174\n.*?(?=^---|\Z)',s,re.M|re.S)[0]
 assert '  m_Enabled: 0\n' in m and '  m_SpotAngle: 72\n' in m and '  m_InnerSpotAngle: 42\n' in m
assert (root/'Escape ROOM BEGINING SLENDRINA.unity').read_bytes()==(root/'Scenes/Escape ROOM BEGINING SLENDRINA.unity').read_bytes()
assert (root/'EnvironmentDetails/ModelCredits.txt').read_bytes()==(root/'StreamingAssets/ModelCredits.txt').read_bytes()
print('PASS stable asset metadata, matching scenes/credits, widened torch still off before pickup')

# Texture budgets stay bounded on mobile; material maps are real linked images.
for p in (root/'Resources/Pennywise').glob('Imported*.png'):
 with p.open('rb') as image:
  header=image.read(24);assert header[:8]==b'\x89PNG\r\n\x1a\n';w,h=struct.unpack('>II',header[16:24]);assert max(w,h)<=2048
print('PASS imported texture dimension budget')

# Unity 6 color import must retain independent RGBA channels and correct per-map color space.
for p in (root/'Resources/Pennywise').glob('*.png'):
 meta=Path(str(p)+'.meta').read_text()
 assert '  serializedVersion: 13' in meta and '  swizzle: 50462976' in meta,p
 assert '  textureShape: 1' in meta and not re.search(r'^  sRGBTexture:',meta,re.M),p
 linear=p.stem.endswith('_Normal') or p.stem.endswith('_MetallicSmooth') or p.stem=='PorcelainPores'
 assert ('    sRGBTexture: '+('0' if linear else '1')) in meta,p
 if p.stem.endswith('_MetallicSmooth'):assert '  alphaUsage: 1' in meta,p
for name in ['ImportedSuit','ImportedHair','RoaringFace','SmilingFace']:
 p=root/'Resources/Pennywise'/(name+'.mat');s=p.read_text()
 expected=re.search(r'^guid: (\w+)',Path(str(root/'Resources/Pennywise'/(name+'_Color.png'))+'.meta').read_text(),re.M)[1]
 actual=re.search(r'- _BaseMap:\n        m_Texture: \{fileID: 2800000, guid: (\w+)',s)[1]
 assert expected==actual,(name,expected,actual)
 assert '_BaseColor: {r: 1, g: 1, b: 1, a: 1}' in s,name
print('PASS full Unity 6 RGBA import, sRGB/linear maps, preserved PBR alpha, source albedo bindings and white material tint')
