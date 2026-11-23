"""Export authored static house geometry for portable low-resolution reflection captures."""
from pathlib import Path
import re,json,numpy as np
exec(Path('Tools/Validation/check_upper_floor.py').read_text().split('obstacles=[]')[0])
metas={re.search(r'^guid: (\w+)',p.read_text(errors='ignore'),re.M)[1]:p for p in Path('Assets').rglob('*.meta') if re.search(r'^guid: (\w+)',p.read_text(errors='ignore'),re.M)}
def active(go):
 if 'm_IsActive: 0\n' in blocks[go][2]:return False
 parent=re.search(r'm_Father: \{fileID: (\d+)',blocks[tr(go)][2])[1]
 return parent=='0' or active(re.search(r'm_GameObject: \{fileID: (\d+)',blocks[parent][2])[1])
def ancestor(go,labels):
 t=tr(go)
 while t!='0':
  g=re.search(r'm_GameObject: \{fileID: (\d+)',blocks[t][2])[1]
  if name(g) in labels:return True
  t=re.search(r'm_Father: \{fileID: (\d+)',blocks[t][2])[1]
 return False
floor_ids={f['go'] for f in json.loads(Path('Tools/Level/floor_surface_layout.json').read_text())['floors']}
materials={};objects=[];lights=[]
for ident,(kind,_,body) in blocks.items():
 if kind not in ['23','108'] or 'm_Enabled: 0\n' in body:continue
 go=re.search(r'm_GameObject: \{fileID: (\d+)',body)[1]
 if not active(go) or ancestor(go,{'Player','Ghost','Main Camera','XR Origin (VR)'}):continue
 m=np.array(matrix(tr(go)));p=m[:3,3]
 if not(-25<p[0]<35 and -70<p[2]<7 and -6<p[1]<10):continue
 if kind=='108':
  typ=int(re.search(r'm_Type: (\d+)',body)[1]);intensity=float(re.search(r'm_Intensity: (.*)',body)[1]);color=vec(body,'m_Color','rgb');range_=float(re.search(r'm_Range: (.*)',body)[1]);spot=re.search(r'm_SpotAngle: (.*)',body)
  lights.append(dict(name=name(go),matrix=m.tolist(),type=typ,intensity=intensity,color=color,range=range_,spot=float(spot[1]) if spot else 90));continue
 components=re.findall(r'component: \{fileID: (\d+)',blocks[go][2]);mf=next((i for i in components if blocks[i][0]=='33'),None)
 if not mf:continue
 mesh=re.search(r'm_Mesh: \{fileID: (\d+), guid: (\w+)',blocks[mf][2]);g=re.search(r'm_Materials:\n  - \{fileID: \d+, guid: (\w+)',body)
 if not g or not mesh:continue
 if go in floor_ids:primitive=10202
 elif mesh[2]=='0000000000000000e000000000000000' and mesh[1] in ['10202','10206','10207','10208','10210']:primitive=int(mesh[1])
 else:continue
 material=g[1]
 if material not in materials:
  path=metas.get(material)
  if not path:continue
  source=path.with_suffix('').read_text();texture=re.search(r'- _BaseMap:\n        m_Texture: \{fileID: \d+, guid: (\w+)',source);tpath=metas[texture[1]].with_suffix('') if texture and texture[1] in metas else None
  color_match=re.search(r'- _BaseColor: (\{[^}]+})',source);color=[float(v) for v in re.findall(r'[rgba]: ([^,}]+)',color_match[1])] if color_match else [.3,.3,.3,1]
  smooth=re.search(r'- _Smoothness: (.*)',source);tiling=re.search(r'- _BaseMap:.*?m_Scale: \{x: ([^,]+), y: ([^}]+)',source,re.S)
  materials[material]=dict(name=path.stem,color=color,texture=str(tpath) if tpath else None,smoothness=float(smooth[1]) if smooth else .2,tiling=[float(tiling[1]),float(tiling[2])] if tiling else [1,1],floor=path.stem=='HauntedFloor.mat')
 if materials[material]['color'][3]<.4:continue
 objects.append(dict(name=name(go),go=go,matrix=m.tolist(),primitive=primitive,material=material))
Path('/tmp/interior_floor_capture.json').write_text(json.dumps(dict(objects=objects,materials=materials,lights=lights)));print('CAPTURE',len(objects),'primitives',len(materials),'materials',len(lights),'lights')
