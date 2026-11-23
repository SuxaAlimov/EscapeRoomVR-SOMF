"""Build aligned PBR maps and UV-correct floor cube imports from the existing oak.
Video reference: part 2 02:00: Specular workflow, smoothness .761, normal strength 2.
"""
from pathlib import Path
import re,json,uuid,copy
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter
root=Path('Assets/EnvironmentDetails/InteriorFloors');root.mkdir(exist_ok=True);(root/'Meshes').mkdir(exist_ok=True);(root/'Reflections').mkdir(exist_ok=True)
def guid(path):return uuid.uuid5(uuid.NAMESPACE_URL,'somf/interior-floor/v1/'+str(path)).hex
def simple_meta(path,importer='DefaultImporter'):
 p=Path(str(path)+'.meta')
 if not p.exists():p.write_text(f'fileFormatVersion: 2\nguid: {guid(path)}\n'+('folderAsset: yes\n' if path.is_dir() else '')+f'{importer}:\n  externalObjects: {{}}\n')
 return re.search(r'guid: (\w+)',p.read_text())[1]
for p in [root,root/'Meshes',root/'Reflections']:simple_meta(p)
color=Image.open('Assets/EnvironmentDetails/WeatheredOak.png').convert('RGB');rgb=np.array(color,dtype=float)/255;luma=rgb@np.array([.2126,.7152,.0722]);height=gaussian_filter(luma,1.2,mode='wrap')
# A periodic height derivative preserves real board joints and avoids a seam at texture repeats.
dx=(np.roll(height,-1,1)-np.roll(height,1,1))*.5;dy=(np.roll(height,-1,0)-np.roll(height,1,0))*.5
normal=np.stack([-dx*8,dy*8,np.ones_like(dx)],axis=-1);normal/=np.linalg.norm(normal,axis=-1,keepdims=True)
Image.fromarray(np.uint8(np.clip(normal*.5+.5,0,1)*255)).save(root/'OakNormal.png')
lo,hi=np.quantile(luma,[.02,.98]);grain=np.clip((luma-lo)/(hi-lo),0,1)
# RGB is a restrained dielectric reflectance, not metallic wood. Alpha is the gloss mask.
spec=np.empty((*luma.shape,4),dtype=np.uint8);spec[:,:,:3]=np.uint8((.10+.13*grain)[...,None]*255);spec[:,:,3]=np.uint8((.48+.49*grain)*255);Image.fromarray(spec).save(root/'OakSpecular.png')
Image.fromarray(np.uint8(grain*255)).save(root/'OakHeight.png')
normal_template=Path('Assets/Resources/OfficialChild/Normal.png.meta').read_text();color_template=Path('Assets/Resources/OfficialChild/Atlas.png.meta').read_text()
for path,normal_map,linear in [(root/'OakNormal.png',True,True),(root/'OakSpecular.png',False,False),(root/'OakHeight.png',False,True),(Path('Assets/EnvironmentDetails/WeatheredOak.png'),False,False)]:
 meta=Path(str(path)+'.meta');g=re.search(r'guid: (\w+)',meta.read_text())[1] if meta.exists() else guid(path)
 s=normal_template if normal_map else color_template;s=re.sub(r'^guid: \w+','guid: '+g,s,flags=re.M);s=s.replace('sRGBTexture: 1','sRGBTexture: 0') if linear else s.replace('sRGBTexture: 0','sRGBTexture: 1');s=re.sub(r'aniso: \d+','aniso: 4',s);s=re.sub(r'maxTextureSize: \d+','maxTextureSize: 2048',s);meta.write_text(s)
# Keep the existing floor material GUID so all old and generated scene users get the same surface.
mat=Path('Assets/EnvironmentDetails/HauntedFloor.mat');s=mat.read_text();s=s.replace('  m_ValidKeywords: []','  m_ValidKeywords:\n  - _NORMALMAP\n  - _SPECGLOSSMAP\n  - _SPECULAR_SETUP\n  - _PARALLAXMAP')
if '  - _PARALLAXMAP' not in s:s=s.replace('  - _SPECULAR_SETUP','  - _SPECULAR_SETUP\n  - _PARALLAXMAP')
for key,path in [('_BumpMap',root/'OakNormal.png'),('_SpecGlossMap',root/'OakSpecular.png'),('_ParallaxMap',root/'OakHeight.png')]:
 g=re.search(r'guid: (\w+)',Path(str(path)+'.meta').read_text())[1];s=re.sub(r'(- '+key+r':\n        m_Texture: )\{[^}]+}',r'\g<1>{fileID: 2800000, guid: '+g+', type: 3}',s)
for key,value in [('_WorkflowMode',0),('_BumpScale',2),('_Smoothness',.761),('_GlossMapScale',.761),('_Glossiness',.761),('_GlossyReflections',1),('_Metallic',0),('_EnvironmentReflections',1),('_SpecularHighlights',1)]:s=re.sub(r'(- '+key+r': )[^\n]+',r'\g<1>'+str(value),s)
for key in ['_BaseColor','_Color']:s=re.sub(r'(- '+key+r': )\{[^}]+}',r'\g<1>{r: 1, g: 1, b: 1, a: 1}',s)
mat.write_text('\n'.join(line.rstrip() for line in s.splitlines())+'\n')
# Evaluate every original scene transform before changing anything.
floor_root=root
exec(Path('Tools/Validation/check_upper_floor.py').read_text().split('obstacles=[]')[0])
root=floor_root
floor_guid=re.search(r'guid: (\w+)',Path('Assets/EnvironmentDetails/HauntedFloor.mat.meta').read_text())[1];floors=[]
# Each OBJ is the original unit cube, with source-board UVs measured in world metres.
faces=[((0,1,0),[(-.5,.5,-.5),(-.5,.5,.5),(.5,.5,.5),(.5,.5,-.5)]),((0,-1,0),[(-.5,-.5,.5),(-.5,-.5,-.5),(.5,-.5,-.5),(.5,-.5,.5)]),((1,0,0),[(.5,-.5,-.5),(.5,.5,-.5),(.5,.5,.5),(.5,-.5,.5)]),((-1,0,0),[(-.5,-.5,.5),(-.5,.5,.5),(-.5,.5,-.5),(-.5,-.5,-.5)]),((0,0,1),[(.5,-.5,.5),(.5,.5,.5),(-.5,.5,.5),(-.5,-.5,.5)]),((0,0,-1),[(-.5,-.5,-.5),(-.5,.5,-.5),(.5,.5,-.5),(.5,-.5,-.5)])]
for renderer,(kind,_,body) in blocks.items():
 if kind!='23' or 'guid: '+floor_guid not in body:continue
 go=re.search(r'm_GameObject: \{fileID: (\d+)',body)[1];label=name(go)
 if label=='Escape_Finish':continue
 components=re.findall(r'component: \{fileID: (\d+)',blocks[go][2]);mesh=next(i for i in components if blocks[i][0]=='33');assert 'fileID: 10202,' in blocks[mesh][2] or 'fileID: 4300000,' in blocks[mesh][2],label
 t=tr(go);m=np.array(matrix(t));p=m[:3,3];scale=np.linalg.norm(m[:3,:3],axis=0);path=root/'Meshes'/('Floor_'+go+'.obj');lines=['# Unit cube: original bounds/colliders retained. World-aligned oak UVs; UV2 generated by ModelImporter.','o InteriorFloorCube']
 for normal,points in faces:
  for vertex in points:lines.append('v '+' '.join(map(str,(-vertex[0],vertex[1],vertex[2]))))
 for normal,points in faces:
  for vertex in points:
   wp=(m@np.r_[vertex,1])[:3]
   if normal[1]:u,v=wp[0]/6,wp[2]/6
   elif normal[0]:u,v=wp[2]/6,wp[1]/6
   else:u,v=wp[0]/6,wp[1]/6
   lines.append(f'vt {u:.9f} {v:.9f}')
 for normal,_ in faces:lines.append('vn '+' '.join(map(str,(-normal[0],normal[1],normal[2]))))
 for face in range(6):
  a=face*4+1;lines.append(f'f {a}/{a}/{face+1} {a+2}/{a+2}/{face+1} {a+1}/{a+1}/{face+1}');lines.append(f'f {a}/{a}/{face+1} {a+3}/{a+3}/{face+1} {a+2}/{a+2}/{face+1}')
 path.write_text('\n'.join(lines)+'\n');Path(str(path)+'.meta').write_text(f'''fileFormatVersion: 2
guid: {guid(path)}
ModelImporter:
  serializedVersion: 22200
  internalIDToNameTable:
  - first:
      43: 4300000
    second: InteriorFloorCube
  externalObjects: {{}}
  materials:
    materialImportMode: 0
  meshes:
    globalScale: 1
    meshCompression: 0
    addColliders: 0
    useFileScale: 0
    isReadable: 1
    weldVertices: 0
    importBlendShapes: 0
    generateSecondaryUV: 1
    secondaryUVAngleDistortion: 8
    secondaryUVAreaDistortion: 15.000001
    secondaryUVHardAngle: 88
    secondaryUVMarginMethod: 0
    secondaryUVPackMargin: 4
  tangentSpace:
    normalSmoothAngle: 60
    normalImportMode: 0
    tangentImportMode: 3
    normalCalculationMode: 4
    normalSmoothingSource: 0
  importAnimation: 0
  userData:
  assetBundleName:
  assetBundleVariant:
''')
 floors.append(dict(go=go,name=label,renderer=renderer,meshFilter=mesh,transform=t,matrix=m.tolist(),center=p.tolist(),size=scale.tolist(),mesh=str(path),guid=guid(path)))
rooms=[]
for f in floors:
 n=f['name'];center=f['center'];size=f['size']
 if n.startswith('Floor_Room') or n=='Floor_Junction_Room' or n=='Upper_Room_Floor' or n in ['Floor_Basement_Entry','Floor_Basement_Cellar','Floor_Basement_Boiler','Floor_Basement_Crypt'] or n.startswith('Floor_Corridor') or n in ['Floor_Long_Corridor_Left','Floor_Corridor_Turn2']:
  rooms.append(dict(name='FloorProbe_'+f['go'],position=[center[0],center[1]+size[1]/2+1.25,center[2]],size=[size[0]+.12,2.8,size[2]+.12]))
layout=json.loads(Path('Tools/Level/upper_floor_layout.json').read_text())
for i,path in enumerate(layout['corridors']):
 for j,(a,b) in enumerate(zip(path,path[1:])):
  rooms.append(dict(name=f'FloorProbe_UpperHall_{i}_{j}',position=[(a[0]+b[0])/2,5.45,(a[1]+b[1])/2],size=[abs(a[0]-b[0])+2.4,2.8,abs(a[1]-b[1])+2.4]))
rooms.append(dict(name='FloorProbe_Stairs',position=[12,2.7,-61],size=[12.5,7.4,2.5]))
manifest=dict(floors=floors,probes=rooms,material=floor_guid,normalStrength=2,smoothness=.761,tiling=[5,3],source='Uploaded video part 2, 02:00 (full recording 12:00)')
Path('Tools/Level/floor_surface_layout.json').write_text(json.dumps(manifest,indent=2)+'\n');print('BUILT',len(floors),'floor surfaces and',len(rooms),'probe volumes')
