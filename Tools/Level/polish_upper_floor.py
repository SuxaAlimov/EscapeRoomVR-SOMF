"""One-time serialized furniture support, wall thickness/camera clipping and horror paintings.
Run from the project root on the existing second-floor scene; preserve all authored scene objects.
"""
from pathlib import Path
import re,math,json
exec(Path(__file__).with_name('scene_utils.py').read_text())
assert not any('m_Name: Upper_Cache_Table_Leg\n' in b[2] for b in blocks.values()),'Furniture polish already applied'
next_id=9200000000000
layout=json.loads(Path('Tools/Level/upper_floor_layout.json').read_text());Y=layout['floorY'];ceiling=Y+3.2
upper_go=next(i for i,(k,_,b) in blocks.items() if k=='1' and 'm_Name: Upper_Static_Architecture\n' in b);structure=transform_of(upper_go)
wood=re.search(r'^guid: (\w+)',Path('Assets/EnvironmentDetails/AgedWood0.mat.meta').read_text(),re.M)[1]
metal=re.search(r'^guid: (\w+)',Path('Assets/EnvironmentDetails/Flashlight_BlackMetal.mat.meta').read_text(),re.M)[1]
def name(go):return re.search(r'^  m_Name: (.*)',body(go),re.M)[1].strip("'\" ")
def vector(t,key):
 line=re.search(r'^  '+key+r': (.*)',body(t),re.M)[1];return [float(re.search(axis+r': ([^,}]+)',line)[1]) for axis in 'xyz']
def box(n,p,size,material=wood):return cube(n,p,size,material,parent=structure,collider=False)
existing=[(go,name(go),transform_of(go)) for go,(k,_,b) in list(blocks.items()) if k=='1' and int(go)>=9000000000000]
supports=[];moved=[]
for go,n,t in existing:
 x,y,z=vector(t,'m_LocalPosition')
 if n=='Upper_Cache_Shelf':
  for dx in [-.27,.27]:
   for dz in [-.12,.12]:box('Upper_Cache_Table_Leg',(x+dx,Y+.41,z+dz),(.055,.82,.055))
  supports.append((n,x,z))
 elif n=='Old_Bed_Frame':
  for dx in [-.65,.65]:
   for dz in [-.90,.90]:box('Upper_Bed_Foot',(x+dx,Y+.14,z+dz),(.12,.28,.12))
  supports.append((n,x,z))
 elif n=='Broken_Cradle':
  for dx in [-.5,.5]:
   for dz in [-.25,.25]:box('Upper_Cradle_Leg',(x+dx,Y+.25,z+dz),(.08,.50,.08))
  supports.append((n,x,z))
 elif n=='Old_Wash_Basin':box('Upper_Basin_Pedestal',(x,Y+.39,z),(.36,.78,.36));supports.append((n,x,z))
 elif n=='Inverted_Table_Leg':
  field(t,'m_LocalPosition',v((x,ceiling-.225,z)));field(t,'m_LocalScale',v((.10,.45,.10)));moved.append(n)
 elif n=='Chair_Leg' and y>Y+2.8:
  field(t,'m_LocalPosition',v((x,ceiling-.125,z)));field(t,'m_LocalScale',v((.055,.25,.055)))
  box('Ceiling_Chair_Mount',(x,ceiling-.04,z),(.10,.16,.10));supports.append((n,x,z))
 elif n in ['Old_Chair_Seat','Chair_Back'] and y>Y+2.1:
  field(t,'m_LocalPosition',v((x,y+.3,z)));moved.append(n)
 elif n=='Blank_Porcelain_Head':box('Upper_Mannequin_Neck',(x,Y+1.445,z),(.12,.12,.12));supports.append((n,x,z))
 elif n=='Old_Medical_Jar':field(t,'m_LocalPosition',v((x,y-.015,z)));moved.append(n)
 elif n=='Organ_Key':field(t,'m_LocalPosition',v((x,Y+.985,z-.82)));moved.append(n)
 elif n in ['Old_Chair_Seat','Chair_Leg','Chair_Back'] and x>17 and z<-42 and z>-44 and y<Y+2:
  field(t,'m_LocalPosition',v((x,y,z-.6)));moved.append(n)
# A real wooden keyboard shelf joins the organ's cabinet instead of keys extending through the wall.
room12=next(r for r in layout['rooms'] if r['number']==12);x,z=room12['center'];front=z+room12['size'][1]/2-.90
box('Upper_Organ_Keyboard_Board',(x+2.6,Y+.94,front),(2.22,.08,.52))
for dx in [-.8,.8]:box('Upper_Organ_Keyboard_Bracket',(x+2.6+dx,Y+.77,front+.18),(.08,.34,.30),metal)
# The near plane previously extended through a thin wall before the collision capsule stopped.
wall_count=0
for go,n,t in existing:
 if n=='Upper_Corridor_Wall' or re.match(r'^Upper_Room\d+_[NSEW]_Wall$',n):
  size=vector(t,'m_LocalScale');assert abs(size[2]-.16)<.001
  size[2]=.28;field(t,'m_LocalScale',v(size));wall_count+=1
for ident,(kind,_,b) in list(blocks.items()):
 if kind=='20':setbody(ident,re.sub(r'^  near clip plane: [^\n]+','  near clip plane: 0.025',b,flags=re.M))
# Oil paintings: actual textured canvases in aged wooden frames, outside all door openings.
paintings=[]
def picture(p,yaw,index):
 material=re.search(r'^guid: (\w+)',Path('Assets/Resources/HorrorPaintings/Portrait'+str(index+1)+'.mat.meta').read_text(),re.M)[1]
 a=math.radians(yaw);right=(math.cos(a),0,-math.sin(a));normal=(-math.sin(a),0,-math.cos(a));w=1.16;h=1.05
 def at(dx=0,dy=0,dz=0):return (p[0]+right[0]*dx+normal[0]*dz,p[1]+dy,p[2]+right[2]*dx+normal[2]*dz)
 cube('Upper_Horror_Painting_Backing',p,(w+.10,h+.10,.055),wood,parent=structure,collider=False,yaw=yaw)
 for side in [-1,1]:
  cube('Upper_Horror_Painting_Frame',at(side*(w/2+.025),0,.02),(.05,h+.15,.085),wood,parent=structure,collider=False,yaw=yaw)
  cube('Upper_Horror_Painting_Frame',at(0,side*(h/2+.025),.02),(w+.15,.05,.085),wood,parent=structure,collider=False,yaw=yaw)
 go,t=cube('Upper_Horror_Canvas_'+str(index+1),at(dz=.052),(w,h,1),material,parent=structure,collider=False,yaw=yaw)
 mesh=next(i for i in re.findall(r'component: \{fileID: (\d+)',body(go)) if blocks[i][0]=='33');field(mesh,'m_Mesh','{fileID: 10210, guid: 0000000000000000e000000000000000, type: 0}')
 paintings.append({'position':p,'yaw':yaw,'art':index+1,'canvas':go})
for room in layout['rooms']:
 x,z=room['center'];a,b,c,d=room['rect'];sx,sz=room['size'];candidates=[]
 for side,locations in [('N',[(x-sx*.25,d),(x+sx*.25,d)]),('S',[(x-sx*.25,b),(x+sx*.25,b)]),('E',[(c,z-sz*.25),(c,z+sz*.25)]),('W',[(a,z-sz*.25),(a,z+sz*.25)])]:
  for px,pz in locations:
   if any(abs((door[1]-pz) if side in ['E','W'] else (door[0]-px))<1.9 and abs((door[0]-px) if side in ['E','W'] else (door[1]-pz))<.02 for door in room['portals']):continue
   yaw={'N':0,'S':180,'E':90,'W':-90}[side];angle=math.radians(yaw);px-=math.sin(angle)*.185;pz-=math.cos(angle)*.185;candidates.append(((px,Y+1.8,pz),yaw))
 assert len(candidates)>=3
 # Alternate opposing walls so each room feels dressed, with clear door-to-center routes.
 picks=[candidates[0],candidates[len(candidates)//2],candidates[-1]]
 for p,yaw in picks:picture(p,yaw,len(paintings)%4)
# Hall portraits use long straight sections only, away from room door thresholds.
for p,yaw in [((11,Y+1.8,-66.015),180),((16,Y+1.8,-66.015),180),((-5.015,Y+1.8,-40),-90),((17.015,Y+1.8,-39),90),((4.985,Y+1.8,-27),-90),((7.015,Y+1.8,-24.5),90)]:picture(p,yaw,len(paintings)%4)
roots=next(i for i,b in blocks.items() if b[0]=='1660057539');old={m[2] for m in parts};order=[m[2] for m in parts if m[2]!=roots]+[i for i in blocks if i not in old]+[roots]
s=source[:parts[0].start()]+''.join(f'--- !u!{blocks[i][0]} &{i}{blocks[i][1]}\n'+blocks[i][2] for i in order)
scene.write_text(s);Path('Assets/Scenes/Escape ROOM BEGINING SLENDRINA.unity').write_bytes(scene.read_bytes())
report={'supports':supports,'paintings':paintings,'thickerWalls':wall_count,'newBlocks':len(blocks)-len(parts),'nearClip':.025}
Path('Tools/Level/upper_floor_polish.json').write_text(json.dumps(report,indent=2))
print('UPPER POLISH:',len(supports),'furniture support groups;',len(paintings),'framed horror paintings;',wall_count,'thicker physical walls; cameras near clip .025m')
