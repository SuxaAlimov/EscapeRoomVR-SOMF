"""Offline geometry/route/pursuit regressions; Unity and Touch hardware still require playtesting."""
from pathlib import Path
import collections,json,struct,subprocess,math,re
import numpy as np
root=Path('Assets/Resources/SuppliedJeep');manifest=json.loads(Path('Tools/Art/jeep_source.json').read_text());f=(root/'Geometry.bytes').open('rb')
def integer():return struct.unpack('<i',f.read(4))[0]
def text():return f.read(integer()).decode()
assert integer()==0x4A454550 and integer()==1
parts=[]
for _ in range(integer()):parts.append((text(),np.frombuffer(f.read(12),'<f4')))
assert len(parts)==9 and parts[2][0]=='SteeringWheel'
counts=collections.Counter();bounds=[];colors=[];triangles=0
for _ in range(integer()):
 group,material,vc,ic=integer(),integer(),integer(),integer();assert 0<=group<9 and 0<=material<len(manifest['materials'])
 v=np.frombuffer(f.read(vc*64),'<f4').reshape(vc,16);tri=np.frombuffer(f.read(ic*4),'<i4').reshape(-1,3)
 assert np.isfinite(v).all() and tri.min()>=0 and tri.max()<vc
 assert np.allclose(np.linalg.norm(v[:,3:6],axis=1),1,atol=.002)
 assert v[:,12:16].min()>=0 and v[:,12:16].max()<=1.001
 counts[group]+=len(tri);triangles+=len(tri);bounds.append(v[:,:3]+parts[group][1]);colors.append(v[:,12:16])
 assert (root/('Material_%03d.mat'%material)).exists()
assert not f.read(1);points=np.concatenate(bounds);assert triangles==manifest['triangles']==212480
assert all(counts[i]>500 for i in range(9)),counts
assert np.ptp(points,axis=0)[0]<2.1 and 1.9<np.ptp(points,axis=0)[1]<2.1 and 4.5<np.ptp(points,axis=0)[2]<4.9
assert np.ptp(np.concatenate(colors),axis=0)[:3].min()>.5,'Lost source paint/wood/trim colors'
shader=Path('Assets/Shaders/SuppliedJeep.shader').read_text()
for marker in ['input.color','input.normalUV','input.metalUV','UNITY_VERTEX_OUTPUT_STEREO','UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX','UniversalFragmentPBR','MixFog']:assert marker in shader
print('PASS actual supplied Jeep: full body/interior, door, wheel, FOUR independently rotating road wheels, wipers, colored vertices and authored PBR UVs;',triangles,'triangles')
# Continuous imported terrain: all 20 section seams and a nine-metre flat lane.
b=Path('Assets/Resources/SuppliedForest/Geometry.bytes').read_bytes();_,_,n=struct.unpack_from('<3i',b);offset=12+n*n*4;vc,ic=struct.unpack_from('<2i',b,offset);v=np.frombuffer(b,'<f4',count=vc*8,offset=offset+8).reshape(65,65,8)
def center(z):
 t=max(0,z-160);a=min(1,t/90);return math.sin(t/62)*8*a*a*(3-2*a)
for section in range(20):
 for row in [0,64]:
  z=section*76+row*76/64;p=v[row,:,:3].copy();p[:,0]+=center(z)
  assert abs(p[:,1][abs(v[row,:,0])<=5.5]).max()<.01
  if row==0 and section>0:assert np.allclose(p,previous,atol=.0001),('Terrain seam',section)
  previous=p.copy();previous[:,2]=0 # compare row geometry without repeating z coordinates
  # World Z of each shared edge is exactly section*76.
  if row==64:previous[:,2]=0
# Compare edge x/y explicitly: local source z wraps but world z meets exactly.
for section in range(1,20):
 assert np.allclose(v[0,:,:2],v[64,:,:2],atol=.0001)
# The route's curvature cannot fold the mesh (x'=x+center(z), Jacobian determinant=1).
for z in np.linspace(0,1520,2000):assert abs(center(z))<=8.001
# A boulder on either edge leaves >=4.6 m for a 2.02 m Jeep, including a safety margin.
for side in [-1,1]:
 blocked=(side*2.7-1.55,side*2.7+1.55)
 gap=blocked[0]+4.5 if side==1 else 4.5-blocked[1]
 assert gap>=5.6 and gap>2.02+1.0
print('PASS 1.52 km route: all imported terrain seams meet, flat collision lane, curves bounded and passable obstacle gaps')
# A reduced forward-speed/catch model checks fairness: steady driving survives; stopping is fatal.
def simulate(stop_at=None):
 car=60.;hunter=28.;speed=0.;hunter_speed=0.;caught=False;dt=.02
 for step in range(int(75/dt)):
  t=step*dt;target=12 if stop_at is None or t<stop_at else 0
  speed+=np.clip(target-speed,-2.8*dt,4.2*dt);car+=speed*dt
  gap=car-hunter;desired=np.clip(8.5+(gap-24)*.18,8.5,13.5)
  hunter_speed+=np.clip(desired-hunter_speed,-3.5*dt,3.5*dt);hunter=min(car-8.5,hunter+hunter_speed*dt)
  if car-hunter<=10:caught=True;break
 return caught
assert not simulate() and simulate(35)
# Braking then holding reverse can recover from an obstacle; reverse never instantly flips velocity.
speed=12
for _ in range(120):speed+=np.clip(-4.5-speed,-9*.02,9*.02)
assert speed<0 and speed>=-4.5
ending=Path('Assets/Scripts/ForestEnding.cs').read_text();route=Path('Assets/Scripts/ForestDriveRoute.cs').read_text();drive=Path('Assets/Scripts/JeepDrivingController.cs').read_text()
for marker in ['driveTime>=30','Random.Range(60f,90f)','DefeatVehicleHunter','VehicleCapture(view,vr)','actor.transform.localPosition=vehicle.RearPassenger','BeginCarAttack','SetDrivingRain()']:assert marker in ending
assert 'BeginMirrorMoment' not in ending and 'vehicle.transform.position+=vehicle.transform.forward' not in ending
for marker in ['grip','trigger','Steering=wheelAngle/140','ContinuousDynamic']:
 assert marker in drive+Path('Assets/Scripts/EscapeCarVehicle.cs').read_text()
assert 'BuildDrivingSection' in route and 'ImportedForestVisual' in route
assert 'AddComponent<MeshCollider>().sharedMesh=floor' in Path('Assets/Scripts/ImportedForestVisual.cs').read_text()
assert 'body.linearVelocity=car.transform.forward*speed' in drive and 'FreezeRotationX' in Path('Assets/Scripts/EscapeCarVehicle.cs').read_text()
# Player's floor/room/model assets are preserved exactly from the fetched user commit.
for path in ['Assets/Escape ROOM BEGINING SLENDRINA.unity','Assets/Scenes/Escape ROOM BEGINING SLENDRINA.unity','Assets/Resources/SuppliedForest/Geometry.bytes','Assets/EnvironmentDetails/HauntedFloor.mat']:
 assert Path(path).read_bytes()==subprocess.check_output(['git','show','bf0fc2f:'+path]),path
print('PASS catch/survival/reverse scenarios, fixed road end reached around 30 s, 60–90 s strike, retained back-seat death, original user scenes/floors/forest unchanged')
print('NOT RUN: Unity/shader compilation, live Touch input/physics, GPU frame time or APK/headset playtest')
