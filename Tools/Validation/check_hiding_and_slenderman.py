"""Offline native model integrity, hiding sightlines, exits and upstairs furniture separation."""
from pathlib import Path
import re,struct,json,hashlib,math
import numpy as np
from PIL import Image,ImageStat
root=Path('Assets/Resources/Slenderman');manifest=json.loads(Path('Tools/Art/slenderman_source.json').read_text());data=(root/'Geometry.bytes').read_bytes();o=20
magic,version,count,frames,duration=struct.unpack_from('<4if',data);assert (magic,version,count)==(0x534C4E44,1,9) and frames==manifest['frames'] and 4<duration<5
parts=[]
for part in manifest['parts']:
 material,vc,ic=struct.unpack_from('<3i',data,o);o+=12;uv=np.frombuffer(data,dtype='<f4',count=vc*2,offset=o);o+=vc*8;indices=np.frombuffer(data,dtype='<i4',count=ic,offset=o);o+=ic*4
 assert (material,vc,ic)==(part['material'],part['vertices'],part['triangles']*3)
 assert indices.min()>=0 and indices.max()<vc and np.isfinite(uv).all();parts.append(vc)
first=[];animated=False
for f in range(frames):
 head=np.frombuffer(data,dtype='<f4',count=3,offset=o);o+=12;assert np.isfinite(head).all() and 2<head[1]<2.8
 points=[]
 for part,vc in enumerate(parts):
  packed=np.frombuffer(data,dtype='<i2',count=vc*6,offset=o).reshape(vc,6);o+=vc*12;p=packed[:,:3]/4095.875;n=packed[:,3:]/32767
  assert np.abs(p).max()<8 and np.all(np.abs(np.linalg.norm(n,axis=1)-1)<.001)
  points.append(p)
  if f==0:first.append(p.copy())
  else:animated|=np.max(np.abs(p-first[part]))>.005
 if f==0:
  joined=np.concatenate(points);assert abs(np.ptp(joined[:,1])-2.6)<.002 and abs(joined[:,1].min())<.002
assert o==len(data) and animated
for i in range(5):
 image=Image.open(root/f'Surface{i}.png');assert image.width>=64
 if i!=3:assert max(ImageStat.Stat(image).stddev)>5
 else:assert ImageStat.Stat(image).mean[0]<60  # Original dark shoes/tentacle atlas is uniform.
 guid=re.search(r'^guid: (\w+)',(root/f'Surface{i}.png.meta').read_text(),re.M)[1];mat=(root/f'Surface{i}.mat').read_text();assert mat.count(guid)==2 and 'm_ValidKeywords: []' in mat
 assert 'swizzle: 50462976' in (root/f'Surface{i}.png.meta').read_text()
assert 'TextScriptImporter:' in (root/'Geometry.bytes.meta').read_text()
assert hashlib.sha256((root/'Appearance.mp3').read_bytes()).hexdigest()=='cca2f60296956f0ebaafcf51646e33381e2c29b29c6ccef86ebb5cfe5519088e'
assert Path('Assets/EnvironmentDetails/ModelCredits.txt').read_bytes()==Path('Assets/StreamingAssets/ModelCredits.txt').read_bytes()
# Use actual authored hierarchical transforms, including non-uniform furniture scales.
exec(Path('Tools/Validation/check_upper_floor.py').read_text().split('obstacles=[]')[0])
def active(go):
 if 'm_IsActive: 0\n' in blocks[go][2]:return False
 parent=re.search(r'm_Father: \{fileID: (\d+)',blocks[tr(go)][2])[1]
 return parent=='0' or active(re.search(r'm_GameObject: \{fileID: (\d+)',blocks[parent][2])[1])
def belongs(go,ancestor):
 t=tr(go)
 while t!='0':
  if re.search(r'm_GameObject: \{fileID: (\d+)',blocks[t][2])[1]==ancestor:return True
  t=re.search(r'm_Father: \{fileID: (\d+)',blocks[t][2])[1]
 return False
def ref(b,key):return re.search(r'^  '+key+r': \{fileID: (\d+)',b,re.M)[1]
def intersects(eye,end,t):
 inverse=np.linalg.inv(np.array(matrix(t)));a=(inverse@np.r_[eye,1])[:3];b=(inverse@np.r_[end,1])[:3];delta=b-a;near,far=0,1
 for axis in range(3):
  if abs(delta[axis])<1e-8:
   if abs(a[axis])>.5:return False
  else:
   u,v=sorted(((-.5-a[axis])/delta[axis],(.5-a[axis])/delta[axis]));near=max(near,u);far=min(far,v)
   if near>far:return False
 return far>.001 and near<.999
hide_guid=re.search(r'guid: (\w+)',Path('Assets/Scripts/HidingSpot.cs.meta').read_text())[1];presentation_guid=re.search(r'guid: (\w+)',Path('Assets/Scripts/HidingSpotPresentation.cs.meta').read_text())[1];hiding=[]
for component,(kind,_,b) in list(blocks.items()):
 if kind!='114' or 'guid: '+hide_guid not in b:continue
 go=ref(b,'m_GameObject');hp=ref(b,'hidePoint');ep=ref(b,'exitPoint');hide=np.array(matrix(hp))[:3,3];exit=np.array(matrix(ep))[:3,3]
 assert abs(exit[1]-(5.2 if 'Upper' in name(go) else 1))<.002,(name(go),'bad exit floor height',exit)
 presentation=next(bb for k,_,bb in blocks.values() if k=='114' and 'guid: '+presentation_guid in bb and ref(bb,'m_GameObject')==go)
 lid=ref(presentation,'lid');eye=hide+np.array([0,.65,0])
 if lid!='0':eye[1]=np.array(matrix(lid))[1,3]+.26
 for key in ['leftDoor','rightDoor','lid']:
  t=ref(presentation,key)
  if t=='0':continue
  angle=math.radians(100 if key=='lid' else 105*.28*(1 if key=='leftDoor' else -1));q=[math.sin(angle/2),0,0,math.cos(angle/2)] if key=='lid' else [0,math.sin(angle/2),0,math.cos(angle/2)]
  kind,suffix,bb=blocks[t];bb=re.sub(r'^  m_LocalRotation: .*', '  m_LocalRotation: {'+', '.join(f'{axis}: {value}' for axis,value in zip('xyzw',q))+'}',bb,flags=re.M);blocks[t]=(kind,suffix,bb)
 matrices.clear();end=exit.copy();end[1]=eye[1]
 for candidate,(k,_,bb) in blocks.items():
  if k!='1' or not belongs(candidate,go) or not active(candidate):continue
  refs=re.findall(r'component: \{fileID: (\d+)',bb)
  rendered=any(blocks[c][0]=='23' and 'm_Enabled: 1\n' in blocks[c][2] for c in refs)
  cube=any(blocks[c][0]=='33' and 'fileID: 10202,' in blocks[c][2] for c in refs)
  if rendered and cube:assert not intersects(eye,end,tr(candidate)),(name(go),'view blocked by',name(candidate))
 hiding.append((go,name(go),eye))
# Nursery wardrobe is clear of every bed, with a usable gap rather than standing on the mattress.
wardrobe=next(go for go,n,eye in hiding if n=='Wardrobe_UpperNursery');pos=np.array(matrix(tr(wardrobe)))[:3,3]
for go,(kind,_,bb) in blocks.items():
 if kind=='1' and 'm_Name: Old_Bed_Frame\n' in bb:
  bed=np.array(matrix(tr(go)))[:3,3];assert abs(pos[0]-bed[0])>1.6 or abs(pos[2]-bed[2])>2.0
scare_guid=re.search(r'guid: (\w+)',Path('Assets/Scripts/SlendermanScare.cs.meta').read_text())[1];components=[bb for k,_,bb in blocks.values() if k=='114' and 'guid: '+scare_guid in bb];assert len(components)==1
audio_guid=re.search(r'guid: (\w+)',Path('Assets/Resources/Slenderman/Appearance.mp3.meta').read_text())[1];assert 'guid: '+audio_guid in components[0]
assert 'minimumInterval: 65' in components[0] and 'maximumInterval: 110' in components[0] and name(ref(components[0],'m_GameObject'))=='Player'
print('PASS real Slenderman: nine source surfaces, five textured materials, original animated pose, valid native geometry and sound')
print('PASS',len(hiding),'hiding spots: eyes clear of own visible furniture, outward-facing peek, floor-height exits; upstairs wardrobe clear of beds')
