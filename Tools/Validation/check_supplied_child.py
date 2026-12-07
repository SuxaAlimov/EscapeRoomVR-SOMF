"""Validate the actual cached source poses and their material/texture import settings."""
from pathlib import Path
import struct, re, hashlib
import numpy as np
root=Path('Assets/Resources');data=(root/'SlendrinaChildOfficial.bytes').read_bytes();offset=0
def ints(n=1):
 global offset
 result=struct.unpack_from('<'+'i'*n,data,offset);offset+=4*n;return result if n>1 else result[0]
def floats(n=1):
 global offset
 result=struct.unpack_from('<'+'f'*n,data,offset);offset+=4*n;return result if n>1 else result[0]
assert ints(2)==(0x32434353,1)
vc,ic=ints(2);assert vc==5615 and ic==5559*3
uv=np.frombuffer(data,dtype='<f4',count=vc*2,offset=offset).reshape(-1,2);offset+=vc*8
assert np.isfinite(uv).all() and np.ptp(uv[:,0])>.9 and np.ptp(uv[:,1])>.9
indices=np.frombuffer(data,dtype='<i4',count=ic,offset=offset);offset+=ic*4;assert indices.min()==0 and indices.max()<vc
weights=np.frombuffer(data,dtype='u1',count=vc,offset=offset);offset+=vc;assert (weights>100).sum()>300
clips={};frame_data={};anchor_data={};count=ints();assert count==5
for clip in range(count):
 length=ints();name=data[offset:offset+length].decode();offset+=length;duration=floats();frames=ints();assert .5<duration<8 and frames>20
 sampled=[];anchor_frames=[]
 for frame in range(frames):
  anchors=np.array(floats(18)).reshape(6,3);assert np.isfinite(anchors).all() and np.abs(anchors).max()<8
  packed=np.frombuffer(data,dtype='<i2',count=vc*6,offset=offset).reshape(vc,6);offset+=vc*12
  p=packed[:,:3]/4095.875;n=packed[:,3:]/32767
  assert np.isfinite(p).all() and np.abs(p).max()<8
  assert np.all(np.abs(np.linalg.norm(n,axis=1)-1)<.001)
  assert abs(p[:,1].min())<.002
  sampled.append(p.copy());anchor_frames.append(anchors)
 clips[name]=(duration,frames);frame_data[name]=sampled;anchor_data[name]=np.array(anchor_frames)
assert offset==len(data) and set(clips)=={'idle','walk','attack','eat','deadelec'}
assert abs(np.ptp(frame_data['idle'][0][:,1])-1.4)<.002
for name in ['walk','attack','eat','deadelec']:
 poses=frame_data[name];assert max(np.abs(p-poses[0]).max() for p in poses)>.02,('Animation is static',name)
# Giant scale magnifies source look-around into a multi-metre sideways wag.
# Keep the head aligned, retain a real moving gait, and ensure the loop has no pop.
for name in ['idle','walk']:
 head=anchor_data[name][:,0,:]
 assert np.ptp(head[:,0])<.005 and np.ptp(head[:,2])<.005,('Lateral body wag',name)
 assert np.ptp(head[:,1])<.08,('Excessive body bounce',name)
 assert np.max(np.abs(frame_data[name][0]-frame_data[name][-1]))<.003,('Loop seam',name)
assert np.ptp(anchor_data['walk'][:,2:,:],axis=0).max()>.05,'Feet no longer move'
folder=root/'OfficialChild';material=(folder/'Body.mat').read_text()
for name in ['Atlas','Normal','Glow']:
 p=folder/(name+'.png');s=Path(str(p)+'.meta').read_text();guid=re.search(r'^guid: (\w+)',s,re.M)[1]
 assert guid in material and 'swizzle: 50462976' in s
 assert 'sRGBTexture: '+('0' if name=='Normal' else '1') in s
 assert p.stat().st_size>(1000 if name=='Glow' else 10000)
print('PASS supplied child: 5615 UV vertices / 5559 triangles; restrained locomotion and moving action clips',clips)
print('PASS unit normals, feet grounded, 1.4m idle, original atlas/normal/glow material and RGBA import')
print('Cache SHA256:',hashlib.sha256(data).hexdigest())
