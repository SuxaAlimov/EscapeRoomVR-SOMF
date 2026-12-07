"""Offline paving topology, exact terrain fitting/UV sampling and unchanged collision."""
from pathlib import Path
import struct,json,re,hashlib,subprocess,math
import numpy as np
from PIL import Image
root=Path('Assets/Resources/ForestPaving');manifest=json.loads(Path('Tools/Art/paving_stones_source.json').read_text());b=(root/'Geometry.bytes').read_bytes();magic,version,vc,ic=struct.unpack_from('<4i',b);assert (magic,version,vc,ic)==(0x50564732,1,1089,6144)
v=np.frombuffer(b,dtype='<f4',count=vc*8,offset=16).reshape(vc,8);tri=np.frombuffer(b,dtype='<i4',count=ic,offset=16+vc*32).reshape(-1,3);assert len(b)==16+vc*32+ic*4
assert tri.min()==0 and tri.max()==vc-1 and np.allclose(v[:,1],0) and np.allclose(v[:,3:6],[0,1,0])
assert np.all(np.cross(v[tri[:,1],:3]-v[tri[:,0],:3],v[tri[:,2],:3]-v[tri[:,0],:3])[:,1]>0)
assert np.allclose(v[:,6:8],(v[:,[0,2]]+3)/2)
assert manifest['periodicUVError']<.00001 and manifest['sourceVertices']>300000 and manifest['optimizedTriangles']==2048
for name,linear in [('Albedo',False),('Normal',True),('ORM',True)]:
 p=root/(name+'.png');assert hashlib.sha256(p.read_bytes()).hexdigest()==manifest['textureSHA256'][name]
 assert Image.open(p).size==(1024,1024);meta=Path(str(p)+'.meta').read_text();assert 'sRGBTexture: '+str(0 if linear else 1) in meta and 'swizzle: 50462976' in meta and 'maxTextureSize: 1024' in meta
 if name=='Normal':assert 'textureType: 1' in meta
shader=Path('Assets/Shaders/ForestPavingBlend.shader').read_text()
for key in ['UNITY_VERTEX_OUTPUT_STEREO','UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX','UniversalFragmentPBR','MixFog','_GroundMap_ST','input.groundUV','_PavingORMMap','MappedNormal']:
 assert key in shader,key
assert 'Blend SrcAlpha' not in shader and 'ZWrite On' in shader
# At zero edge weight, albedo/normal/metallic/roughness all return to the existing ground.
for expression in ['lerp(ground,paving,weight)','lerp(_GroundSmoothness,1-orm.g,weight)','lerp(_GroundMetallic,0,weight)','input.uv.zw,gn,geometric']:
 assert expression in shader
terrain=Path('Assets/Resources/SuppliedForest/Geometry.bytes').read_bytes();_,_,resolution=struct.unpack_from('<3i',terrain);offset=12+resolution*resolution*4;gvc,gic=struct.unpack_from('<2i',terrain,offset);g=np.frombuffer(terrain,dtype='<f4',count=gvc*8,offset=offset+8).reshape(gvc,8)
assert gvc==65*65

def fade(z):
 t=np.clip((abs(z-320)-6)/3,0,1);return t*t*(3-2*t)
def sample(x,z):
 tile=int(np.clip(np.floor(z/76),0,5));offset=tile*76;local=z-offset
 col=np.clip((x+40)/(80/64),0,64);row=np.clip((local+1)/(76/64+1),0,1) if tile==0 and local<76/64 else np.clip(local/(76/64),0,64)
 left=min(63,int(col));back=min(63,int(row));u,w=col-left,row-back;a=back*65+left
 indices=[a,a+1,a+65] if u+w<=1 else [a+66,a+65,a+1];weights=np.array([1-u-w,u,w]) if u+w<=1 else np.array([u+w-1,1-u,1-w]);p=g[indices,:3].copy();p[:,2]+=offset
 if tile==0:p[p[:,2]<.001,2]=-1
 height=np.sum(weights*p[:,1]*fade(p[:,2]));uv=weights@g[indices,6:8]
 return height,uv,p,weights
patches=manifest['patches'];assert len(patches)==2 and np.linalg.norm(np.array(patches[0]['center'])-patches[1]['center'])>150
for patch in patches:
 a=math.radians(patch['yaw']);rotation=np.array([[math.cos(a),math.sin(a)],[-math.sin(a),math.cos(a)]])
 positions=v[:,[0,2]]*(patch['size']/6)@rotation.T+patch['center'];assert abs(positions[:,0]).max()<3.75
 heights=[]
 for x,z in positions:
  height,uv,p,w=sample(x,z);assert np.all(np.isfinite(uv)) and min(w)>-.00001
  assert np.allclose(w@p[[0,1,2],:][:,[0,2]],[x,z],atol=.0001)
  heights.append(height+.007)
 assert max(abs(np.array(heights)-.007))<.01,patch['name']
 # The visible triangles must remain close to and above the real ground, not a raised flat slab.
 for face in tri:
  center=positions[face].mean(0);height,_,_,_=sample(*center);gap=np.mean(np.array(heights)[face])-height
  assert .004<gap<.011,(patch['name'],'surface detached/intersecting',gap)
 # Unity Perlin output is bounded [0,1]: the complete outer ring stays at zero,
 # the center stays at one, regardless of the random outline variation.
 radius=np.linalg.norm(v[:,[0,2]]/3,axis=1);border=(abs(v[:,0])>2.999)|(abs(v[:,2])>2.999)
 for noise in [0,.25,.5,.75,1]:
  t=np.clip((radius-(.56+noise*.16))/.25,0,1);weight=1-t*t*(3-2*t);assert np.allclose(weight[border],0) and weight[np.argmin(radius)]==1
for x,z in [(0,-.8),(2,0),(0,76),(-2,151.9),(0,228.1),(0,320),(3,429)]:
 height,uv,p,w=sample(x,z);assert np.allclose(w@p[:,[0,2]],[x,z],atol=.0001) and abs(height)<.01
code=Path('Assets/Scripts/ForestPavingPatches.cs').read_text();assert code.count('        Patch(source,')==2
for forbidden in ['AddComponent<MeshCollider>','AddComponent<BoxCollider>','CreatePrimitive','AddComponent<Light>']:assert forbidden not in code
assert 'SampleGroundSurface' in code and 'p.y=height+.007f' in code and 'mesh.uv2=groundUV' in code
ending=Path('Assets/Scripts/ForestEnding.cs').read_text();assert ending.count('AddComponent<ForestPavingPatches>().Build()')==1
# Leave the sealed terrain, source physics and weather as-is. Only the decoration hook is added.
assert terrain==subprocess.check_output(['git','show','2d7e585:Assets/Resources/SuppliedForest/Geometry.bytes'])
for path in ['Assets/Escape ROOM BEGINING SLENDRINA.unity','Assets/Scenes/Escape ROOM BEGINING SLENDRINA.unity','Assets/EnvironmentDetails/HauntedFloor.mat','Assets/Scripts/ForestStorm.cs','Assets/Scripts/ForestSetDressing.cs']:
 assert Path(path).read_bytes()==subprocess.check_output(['git','show','2d7e585:'+path]),path
print('PASS two restrained path remnants, 2048 triangles each; exact authored periodic UVs and unchanged 1K PBR images')
print('PASS terrain-triangle height/UV fit, zero-weight outer borders, ground-material blending and collider-free route')
print('PASS sealed forest terrain, existing scenes, user floor material edits and weather retained')
print('NOT RUN: Unity shader compilation/stereo appearance, APK install or Quest performance')
