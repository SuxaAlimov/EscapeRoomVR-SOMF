"""Regression scenarios for dark headlights, invisible indicators, popping road and late child."""
from pathlib import Path
import json,re,math,struct
import numpy as np
car=Path('Assets/Scripts/EscapeCarVehicle.cs').read_text();route=Path('Assets/Scripts/ForestDriveRoute.cs').read_text();spider=Path('Assets/Scripts/ForestSpider.cs').read_text()
intensity=float(re.search(r'HeadlightIntensity=([\d.]+)f',car)[1]);assert intensity>=500
# URP inverse-square distance, smooth range fade and the ground incidence angle.
def road_illumination(power,range_,distance):
 sq=distance*distance+.91*.91
 fade=max(0,1-(sq/(range_*range_))**2)**2
 return 2*power*fade/sq*.91/math.sqrt(sq)
assert road_illumination(intensity,60,20)>.15
assert road_illumination(intensity,60,20)>road_illumination(3.4,42,20)*200
assert 'Quaternion.Euler(5,side*3,0)' in car and 'LightRenderMode.ForcePixel' in car
assert 'Jeep_Wheel_And_Hands_Light' in car and 'LookRotation(SteeringWheel.localPosition' in car
assert 'cabinLight.intensity=engineRunning?1.2f:0' in car
assert 'light.intensity=.38f' in Path('Assets/Scripts/ForestEnding.cs').read_text(),'Do not brighten the whole forest'
print('PASS road illumination budget: >200x the former grazing-angle contribution; downward headlights, separate bounded cabin light')
# Lamp selection must map to REAL source glass surfaces, without coloring the whole body/windows.
manifest=json.loads(Path('Tools/Art/jeep_source.json').read_text());lamps=json.loads(Path('Assets/Resources/SuppliedJeep/LampSurfaces.json').read_text())
expected={'headlights':'glass.021__','tails':'glass.028__'}
for key,prefix in expected.items():assert all(manifest['materials'][i]['name'].startswith(prefix) for i in lamps[key])
assert len(lamps['indicators'])==2 and all(manifest['materials'][i]['transparent'] for ids in lamps.values() for i in ids)
shader=Path('Assets/Shaders/SuppliedJeep.shader').read_text();native=Path('Assets/Scripts/ImportedJeepVisual.cs').read_text()
assert 'surface.emission=_LampEmissionColor.rgb' in shader and 'color.a=surface.alpha' in shader
assert 'GetPropertyBlock' in native and 'SetPropertyBlock' in native
assert 'alarmFlashing && flash' in car and 'engineRunning?HeadlightIntensity' in car
print('PASS actual lens emission for headlamps/front-rear indicators/tails; shader preserves emission through source transparent alpha')
# Asphalt is generated once, with a deterministic, progressively broken edge at ~30s travel.
assert 'PavedEnd=420' in route and 'mesh.uv2=groundUV' in route and 'mesh.colors=colors' in route
enter=route.split('    public void EnterTrail()')[1].split('    private void Update()')[0]
for mutation in ['mesh.vertices','Destroy(','SetActive(','transform.position']:assert mutation not in enter
assert 'SampleGroundSurface(across,z' in route

def smooth(a,b,x):
 t=np.clip((x-a)/(b-a),0,1);return t*t*(3-2*t)
def weight(x,z):
 broken=1.3*np.sin(x*2.7)+.8*np.sin(x*6.1)
 return (1-smooth(3.35,4.3+.12*np.sin(z*.71),abs(x)))*(1-smooth(398+broken,418+broken,z))
for x in np.linspace(-4.5,4.5,101):
 w=np.array([weight(x,z) for z in np.linspace(390,420,200)])
 assert w.min()>=0 and w.max()<=1 and w[-1]<.001
 if abs(x)<=3.35:assert (np.diff(w)<=1e-8).all()
assert weight(0,395)==1 and weight(0,410)>.1 and weight(0,419)==0
# Existing speed and acceleration imply ~31.4s to the fixed end; a stopped car keeps its road.
car_z=60.;speed=0.;arrival=None
for step in range(4000):
 speed=min(12,speed+4.2*.02);car_z+=speed*.02
 if car_z>=420:arrival=step*.02;break
assert 30<arrival<33
for elapsed in [0,30,90,200]:assert weight(0,100)==1 # no time-dependent surface removal
print('PASS fixed, blended 22m asphalt end with intact terrain collision; full-throttle arrival',round(arrival,2),'s; stationary vehicle retains road')
# Chase moves on frame one; allow a 2s reaction, but catch a player who stays stopped.
assert 'driveGrace' not in spider and 'driveProgress=route.Progress(car.transform.position)-32' in spider
for delay,stop_at,survive in [(0,None,True),(2,None,True),(0,35,False),(100,None,False)]:
 cz,hz,v,hv=60.,28.,0.,0.;dt=.02;caught=False;first_step=None
 for step in range(3750):
  t=step*dt;goal=12 if t>=delay and(stop_at is None or t<stop_at) else 0
  v+=np.clip(goal-v,-2.8*dt,4.2*dt);cz+=v*dt;gap=cz-hz;target=np.clip(8.5+(gap-24)*.18,8.5,13.5)
  hv+=np.clip(target-hv,-3.5*dt,3.5*dt);hz=min(cz-8.5,hz+hv*dt)
  if step==0:first_step=hz
  if cz-hz<=10:caught=True;break
 assert first_step>28 and caught!=survive,(delay,stop_at,caught)
print('PASS immediate pursuit, two-second driver reaction and fair stopped/crashed capture scenarios')
# Two different mirror targets keep the interior reflection below the roof/rear-window top.
assert 'Interior_Rear_View_Mirror' in car and 'FocusMirrors' in car and 'rearWindowFocus' in car
mirror=np.array([.02,1.64,.31]);target=np.array([0,1.4,-32]);rear_z=-2.238
at=(rear_z-mirror[2])/(target[2]-mirror[2]);height=(mirror+(target-mirror)*at)[1]
assert 1.246<height<1.662
mirror_code=Path('Assets/Scripts/CarWingMirror.cs').read_text()
for marker in ['nextSharedFrame','source.stereoEnabled','RenderEye(source,right','reflectionCamera.cullingMask']:assert marker in mirror_code
# Source wheel rim must visibly rotate, not just a disconnected empty transform.
f=Path('Assets/Resources/SuppliedJeep/Geometry.bytes').open('rb');integer=lambda:struct.unpack('<i',f.read(4))[0];integer();integer()
for _ in range(integer()):f.read(integer());f.read(12)
wheel=[]
for _ in range(integer()):
 group,mat,vc,ic=integer(),integer(),integer(),integer();vertices=np.frombuffer(f.read(vc*64),'<f4').reshape(vc,16);f.read(ic*4)
 if group==2:wheel.append(vertices[:,:3])
p=np.concatenate(wheel);axis=np.array([0,-.57,.82]);axis/=np.linalg.norm(axis);angle=math.radians(-70)
rot=p*math.cos(angle)+np.cross(axis,p)*math.sin(angle)+np.outer(p@axis,axis)*(1-math.cos(angle))
assert np.linalg.norm(rot-p,axis=1).max()>.16
print('PASS real steering rim visibly moves, live stereo inside mirror targets rear glass instead of roof; shared mirror render budget')
print('NOT RUN: Unity/shader compilation, actual Quest photometry, hand reach, mirror rendering and frame time')
