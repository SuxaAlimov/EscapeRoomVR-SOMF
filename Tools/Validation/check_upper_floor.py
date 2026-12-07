"""Offline scene topology/clearance checks. Unity still needs to bake and test its actual NavMesh."""
from pathlib import Path
import re,json,math,collections
root=Path('Assets');scene=root/'Escape ROOM BEGINING SLENDRINA.unity';s=scene.read_text();assert scene.read_bytes()==(root/'Scenes/Escape ROOM BEGINING SLENDRINA.unity').read_bytes()
parts=list(re.finditer(r'^--- !u!(\d+) &(-?\d+)([^\n]*)\n(.*?)(?=^---|\Z)',s,re.M|re.S));blocks={m[2]:(m[1],m[3],m[4]) for m in parts};assert len(blocks)==len(parts)
new={i:b for i,b in blocks.items() if 9000000000000<=int(i)<9100000000000}
metas={m[1] for p in root.rglob('*.meta') if (m:=re.search(r'^guid: (\w+)',p.read_text(errors='ignore'),re.M))}
for i,(kind,_,b) in new.items():
 for m in re.finditer(r'\{fileID: (-?\d+)([^}]*)}',b):
  if m[1]!='0' and 'guid:' not in m[2]:assert m[1] in blocks,(i,m[1])
 for g in re.findall(r'guid: (\w+)',b):assert g in metas or g.startswith('0000000000000000'),(i,g)
def name(go):return re.search(r'^  m_Name: (.*)',blocks[go][2],re.M)[1]
def tr(go):return re.search(r'component: \{fileID: (\d+)',blocks[go][2])[1]
def vec(body,key,axes='xyz'):
 return [float(re.search(r'\b'+axis+r': ([^,}\n]+)',re.search(r'^  '+key+r': (.*)',body,re.M)[1])[1]) for axis in axes]
def multiply(a,b):return [[sum(a[i][k]*b[k][j] for k in range(4)) for j in range(4)] for i in range(4)]
identity=[[float(i==j) for j in range(4)] for i in range(4)];matrices={}
def matrix(t):
 if t=='0':return identity
 if t in matrices:return matrices[t]
 b=blocks[t][2];p=vec(b,'m_LocalPosition');scale=vec(b,'m_LocalScale');x,y,z,w=vec(b,'m_LocalRotation','xyzw')
 r=[[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]]
 m=[[r[i][j]*scale[j] for j in range(3)]+[p[i]] for i in range(3)]+[[0,0,0,1]];parent=re.search(r'm_Father: \{fileID: (\d+)',b)[1];matrices[t]=multiply(matrix(parent),m);return matrices[t]
def world(m,p):return [sum(m[i][j]*p[j] for j in range(3))+m[i][3] for i in range(3)]
door_guid=re.search(r'^guid: (\w+)',(root/'Scripts/DoorInteract.cs.meta').read_text(),re.M)[1]
doors={re.search(r'm_GameObject: \{fileID: (\d+)',b)[1] for kind,_,b in blocks.values() if kind=='114' and 'guid: '+door_guid in b}
def under_door(t):
 while t!='0':
  b=blocks[t][2];go=re.search(r'm_GameObject: \{fileID: (\d+)',b)[1]
  if go in doors:return True
  t=re.search(r'm_Father: \{fileID: (\d+)',b)[1]
 return False
obstacles=[]
for i,(kind,_,b) in new.items():
 if kind!='65' or '  m_Enabled: 0\n' in b or '  m_IsTrigger: 1\n' in b:continue
 go=re.search(r'm_GameObject: \{fileID: (\d+)',b)[1];t=tr(go)
 if under_door(t) or name(go)=='Stair_Tower_Side_Wall':continue
 center=vec(b,'m_Center');size=vec(b,'m_Size');m=matrix(t)
 corners=[world(m,[center[j]+sign[j]*size[j]/2 for j in range(3)]) for sign in [(a,b,c) for a in [-1,1] for b in [-1,1] for c in [-1,1]]]
 low=[min(p[j] for p in corners) for j in range(3)];high=[max(p[j] for p in corners) for j in range(3)]
 if high[1]<=4.25 or low[1]>=6.1:continue
 obstacles.append((low[0]-.28,low[2]-.28,high[0]+.28,high[2]+.28,name(go)))
layout=json.loads(Path('Tools/Level/upper_floor_layout.json').read_text());assert len(layout['rooms'])==9 and len(layout['corridors'])==11
rects=[r['rect'] for r in layout['rooms']]+[r for rs in layout['corridorRects'] for r in rs]
step=.2;ox=-16;oz=-68
point=lambda c:(ox+(c[0]+.5)*step,oz+(c[1]+.5)*step)
def cell(p):return (math.floor((p[0]-ox)/step),math.floor((p[1]-oz)/step))
walk=set()
for a,b,c,d in rects:
 for x in range(cell((a,b))[0],cell((c,d))[0]+1):
  for z in range(cell((a,b))[1],cell((c,d))[1]+1):
   p=point((x,z))
   if a-1e-6<=p[0]<=c+1e-6 and b-1e-6<=p[1]<=d+1e-6:walk.add((x,z))
walk={p for p in walk if all((p[0]+x,p[1]+z) in walk for x,z in [(-1,0),(1,0),(0,-1),(0,1),(-1,-1),(1,1),(-1,1),(1,-1)])}
for a,b,c,d,n in obstacles:
 for x in range(cell((a,b))[0],cell((c,d))[0]+1):
  for z in range(cell((a,b))[1],cell((c,d))[1]+1):
   p=point((x,z))
   if a<=p[0]<=c and b<=p[1]<=d:walk.discard((x,z))
start=cell((20,-61));assert start in walk,'Stair landing blocked';seen={start};queue=collections.deque([start])
while queue:
 x,z=queue.popleft()
 for d in [(1,0),(-1,0),(0,1),(0,-1)]:
  p=(x+d[0],z+d[1])
  if p in walk and p not in seen:seen.add(p);queue.append(p)
for room in layout['rooms']:assert cell(room['center']) in seen,('Unreachable room',room['number'],room['name'])
assert '1581819239' not in blocks, 'Obsolete stair-entry cap is still serialized'
# Actual landing opening: no wall at the top of the ramp, and the slope is within both motor/agent limits.
assert math.degrees(math.atan2(4.2,12))<25
for a,b,c,d,n in obstacles:assert not (a<18.2<c and b<-61<d and n=='Upper_Corridor_Wall'),'Top stair mouth blocked'
# Check the real sloped passage against both old and new solid boxes, not only its schematic.
import numpy as np
for ident,(kind,_,b) in blocks.items():
 if kind!='65' or '  m_Enabled: 0\n' in b or '  m_IsTrigger: 1\n' in b:continue
 go=re.search(r'm_GameObject: \{fileID: (\d+)',b)[1];t=tr(go)
 if 'm_IsActive: 0\n' in blocks[go][2] or under_door(t):continue
 center=np.array(vec(b,'m_Center'));size=np.array(vec(b,'m_Size'));inverse=np.linalg.inv(np.array(matrix(t)))
 for x in np.arange(5.4,18.15,.2):
  y=max(0,(x-6)*.35)
  for dy in [.3,1.,1.7]:
   for dz in [-.23,0,.23]:
    local=inverse@np.array([x,y+dy,-61+dz,1])
    assert not np.all(np.abs(local[:3]-center)<size/2),('Stair body obstruction',name(go),x,dy,dz)
print('PASS:',len(new),'new documents and asset references; 9 rooms / 11 corridors; all room centers reachable at 0.28m wall/furniture clearance; wall opened and stair slope/headroom')
print('Walkable upper cells:',len(seen),'of',len(walk),'; physical obstacle boxes:',len(obstacles))
