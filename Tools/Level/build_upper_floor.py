"""Serialize a different 9-room / 11-corridor upper floor and real stair connection.
Run once from the project root, then run polish_upper_floor.py for current supports/art/walls.
Existing objects, GUIDs and prefab stripped headers are retained.
"""
from pathlib import Path
import re,math,json
exec(Path(__file__).with_name('scene_utils.py').read_text())
assert not any('m_Name: Second_Floor\n' in b[2] for b in blocks.values()),'Upper floor already exists; do not duplicate it'
next_id=9000000000000;Y=4.2;H=3.2;W=2.4
folder=Path('Assets/EnvironmentDetails')
def guid(p):return re.search(r'^guid: (\w+)',Path(str(p)+'.meta').read_text(),re.M)[1]
def mat(n):return guid(folder/(n+'.mat'))
wood=mat('AgedWood0');metal=mat('Flashlight_BlackMetal');cloth=mat('BookCloth2');paper=mat('YellowedPaper');stone=mat('WornStone');blood=mat('UpperBlood');floorMat=mat('HauntedFloor');ceilMat=mat('HauntedCeiling')
quest=next(i for i,(k,_,b) in blocks.items() if k=='114' and 'guid: '+script_guid('QuestKeyFlow') in b)
anchor=re.search(r'hidingPoints:\n  - \{fileID: (\d+)',body(quest))[1];template=re.search(r'm_GameObject: \{fileID: (\d+)',body(anchor))[1]
def parent(t,owner):
 if t in new_roots:new_roots.remove(t)
 field(t,'m_Father',f'{{fileID: {owner}}}');s=body(owner)
 if '  m_Children: []' in s:s=s.replace('  m_Children: []',f'  m_Children:\n  - {{fileID: {t}}}')
 else:s=s.replace('  m_Father:',f'  - {{fileID: {t}}}\n  m_Father:')
 setbody(owner,s)
def empty(name,pos=(0,0,0),yaw=0,owner=None):
 go,t,mapping=clone(template,name,pos,yaw);assert len(mapping)==2
 if owner:parent(t,owner)
 return go,t
root,rootT=empty('Second_Floor');_,structure=empty('Upper_Static_Architecture',owner=rootT);_,props=empty('Upper_Interactive_Objects',owner=rootT)
add_script(root,'UpperFloorSetup',f'  structure: {{fileID: {structure}}}\n')
rooms=[
 (10,'PortraitGallery',(6,-56),(8,6)),(11,'Nursery',(-4,-48),(8,8)),(12,'Conservatory',(16,-46),(10,8)),
 (13,'Infirmary',(6,-35),(8,8)),(14,'Archive',(-10,-29),(8,8)),(15,'Washroom',(20,-29),(8,8)),
 (16,'InvertedSeance',(6,-18),(10,8)),(17,'Dormitory',(-8,-14),(8,8)),(18,'TailorAndMannequins',(20,-12),(8,8))]
paths=[[(20,-61),(20,-65),(6,-65),(6,-59)],[(2,-56),(-4,-56),(-4,-52)],[(10,-56),(16,-56),(16,-50)],
 [(-4,-44),(-4,-36),(2,-36)],[(16,-42),(16,-36.5),(10,-36.5)],[(2,-32.5),(-2,-32.5),(-2,-29),(-6,-29)],
 [(10,-32.5),(13,-32.5),(13,-29),(16,-29)],[(6,-31),(6,-22)],[(-10,-25),(-10,-21),(-8,-21),(-8,-18)],
 [(20,-25),(20,-16)],[(-4,-14),(-1.5,-14),(-1.5,-18),(1,-18)]]
roomRects={n:(p[0]-size[0]/2,p[1]-size[1]/2,p[0]+size[0]/2,p[1]+size[1]/2) for n,_,p,size in rooms}
portals={n:[] for n,_,_,_ in rooms}
def contains(rect,p,eps=1e-6):return rect[0]-eps<=p[0]<=rect[2]+eps and rect[1]-eps<=p[1]<=rect[3]+eps
for route in paths:
 for p in [route[0],route[-1]]:
  for n,r in roomRects.items():
   if contains(r,p) and (abs(p[0]-r[0])<.001 or abs(p[0]-r[2])<.001 or abs(p[1]-r[1])<.001 or abs(p[1]-r[3])<.001):portals[n].append(p)
assert len(portals[10])==3 and all(portals[n] for n in portals)
rectGroups=[]
for index,path in enumerate(paths):
 rects=[]
 for a,b in zip(path,path[1:]):
  if a[0]==b[0]:rects.append((a[0]-W/2,min(a[1],b[1]),a[0]+W/2,max(a[1],b[1])))
  else:rects.append((min(a[0],b[0]),a[1]-W/2,max(a[0],b[0]),a[1]+W/2))
 for x,z in path[1:-1]:rects.append((x-W/2,z-W/2,x+W/2,z+W/2))
 if index==0:rects.append((18,-63,22,-59))
 rectGroups.append(rects)
allWalk=list(roomRects.values())+[r for rs in rectGroups for r in rs]
def walk(p):return any(contains(r,p) for r in allWalk)
collisions=[];floors=[];ceilings=[];roomGroups={};roomMarkers=[]
def box(name,p,size,material=wood,owner=None,collision=False,yaw=0):
 go,t=cube(name,p,size,material,parent=owner or structure,collider=collision,yaw=yaw)
 if collision and size[1]<2.2 and p[1]>Y and p[1]<Y+1.8:collisions.append((p[0]-size[0]/2,p[2]-size[2]/2,p[0]+size[0]/2,p[2]+size[2]/2,name))
 return go,t
def meshpart(name,p,size,material,mesh,owner=None,rotation=None):
 go,t=box(name,p,size,material,owner)
 mf=next(i for i in re.findall(r'component: \{fileID: (\d+)',body(go)) if blocks[i][0]=='33');field(mf,'m_Mesh',f'{{fileID: {mesh}, guid: 0000000000000000e000000000000000, type: 0}}')
 if rotation:
  x,y,z=[math.radians(a) for a in rotation];cx,sx=math.cos(x/2),math.sin(x/2);cy,sy=math.cos(y/2),math.sin(y/2);cz,sz=math.cos(z/2),math.sin(z/2)
  field(t,'m_LocalRotation',v((sx*cy*cz-cx*sy*sz,cx*sy*cz+sx*cy*sz,cx*cy*sz-sx*sy*cz,cx*cy*cz+sx*sy*sz)))
 return go,t
def wallsegment(name,a,b,material,owner,door=False):
 dx,dz=b[0]-a[0],b[1]-a[1];length=math.hypot(dx,dz)
 if length<.03:return
 box(name,((a[0]+b[0])/2,Y+H/2,(a[1]+b[1])/2),(length,H,.16),material,owner,True,yaw=-math.degrees(math.atan2(dz,dx)))
def roomwall(n,side,lo,hi,fixed,material,owner):
 doorSpans=[]
 for x,z in portals[n]:
  coordinate=x if side in ['S','N'] else z
  on=abs((z if side in ['S','N'] else x)-fixed)<.01
  if on:doorSpans.append((coordinate-1.1,coordinate+1.1))
 cursor=lo
 for start,end in sorted(doorSpans):
  if start>cursor:
   a,b=((cursor,fixed),(start,fixed)) if side in ['S','N'] else ((fixed,cursor),(fixed,start));wallsegment(f'Upper_Room{n}_{side}_Wall',a,b,material,owner)
  p=((start+end)/2,Y+2.92,fixed) if side in ['S','N'] else (fixed,Y+2.92,(start+end)/2)
  size=(end-start,.56,.16) if side in ['S','N'] else (.16,.56,end-start)
  box('Upper_Door_Lintel',p,size,material,owner,True);cursor=end
 if hi>cursor:
  a,b=((cursor,fixed),(hi,fixed)) if side in ['S','N'] else ((fixed,cursor),(fixed,hi));wallsegment(f'Upper_Room{n}_{side}_Wall',a,b,material,owner)
# Real rooms with individually named floors, varied dimensions, walls and navigation anchors.
for n,name,(x,z),(sx,sz) in rooms:
 _,group=empty(f'Upper_Room_{n}_{name}',owner=structure);roomGroups[n]=group;r=roomRects[n];wall=mat('HauntedWall'+str(n%3))
 _,f=box(f'Floor_Room{n}_Upper_{name}',(x,Y-.10,z),(sx,.20,sz),stone if n==15 else floorMat,group,True)
 _,c=box(f'Ceiling_UpperRoom{n}',(x,Y+H+.08,z),(sx+.16,.16,sz+.16),ceilMat,group,True);floors.append(f);ceilings.append(c)
 for side,lo,hi,fixed in [('S',r[0],r[2],r[1]),('N',r[0],r[2],r[3]),('W',r[1],r[3],r[0]),('E',r[1],r[3],r[2])]:roomwall(n,side,lo,hi,fixed,wall,group)
 _,marker=empty(f'Upper_Room_{n}_Patrol',(x,Y+.1,z),owner=props);roomMarkers.append(marker)
# Grid union per corridor removes coincident floor/ceiling faces at bends.
def union_cells(rects,stair=False):
 xs=sorted(set(a for r in rects for a in [r[0],r[2]]));zs=sorted(set([a for r in rects for a in [r[1],r[3]]]+([-62.1,-59.9] if stair else [])));cells=[]
 for i in range(len(xs)-1):
  for j in range(len(zs)-1):
   if any(contains(r,((xs[i]+xs[i+1])/2,(zs[j]+zs[j+1])/2)) for r in rects):cells.append((xs[i],zs[j],xs[i+1],zs[j+1]))
 return cells
for index,rs in enumerate(rectGroups):
 _,group=empty('Upper_Corridor_'+str(index+1),owner=structure);cells=union_cells(rs,index==0);edges=[]
 for a,b,c,d in cells:
  box('Upper_Corridor_Floor',((a+c)/2,Y-.10,(b+d)/2),(c-a,.20,d-b),floorMat,group,True)
  box('Upper_Corridor_Ceiling',((a+c)/2,Y+H+.08,(b+d)/2),(c-a,.16,d-b),ceilMat,group,True)
  for p,q,normal in [((a,b),(c,b),(0,-1)),((a,d),(c,d),(0,1)),((a,b),(a,d),(-1,0)),((c,b),(c,d),(1,0))]:
   middle=((p[0]+q[0])/2+normal[0]*.05,(p[1]+q[1])/2+normal[1]*.05)
   isStairPortal=index==0 and abs(middle[0]-18)<.06 and -62.1<middle[1]<-59.9
   if not walk(middle) and not isStairPortal:wallsegment('Upper_Corridor_Wall',p,q,mat('HauntedWall1'),group)
# Open the exact user-named first-floor wall and bridge into a stair tower.
field('1581819239','m_IsActive','0')
_,stairGroup=empty('Library_To_Upper_Stair',owner=structure)
for z in [-62.13,-59.87]:box('Stair_Entry_Jamb',(5.94,1.35,z),(.22,2.7,.15),wood,stairGroup,True)
box('Stair_Entry_Lintel',(5.94,2.76,-61),(.22,.28,2.4),wood,stairGroup,True)
angle=math.degrees(math.atan2(Y,12));length=math.hypot(12,Y)
# A continuous collision ramp eliminates per-step VR camera bob; visual treads remain separate.
_,ramp=box('Stair_Smooth_Collision_Ramp',(12,Y/2-.12,-61),(length,.24,2.25),wood,stairGroup,True)
field(ramp,'m_LocalRotation',v((0,0,math.sin(math.radians(angle)/2),math.cos(math.radians(angle)/2))))
for step in range(20):box('Stair_Old_Tread',(6+(step+.5)*.6,(step+1)*.21-.07,-61),(.60,.14,2.25),wood,stairGroup,False)
for z in [-62.22,-59.78]:
 _,t=box('Stair_Tower_Side_Wall',(12,Y/2+1.62,z),(length+.3,3.5,.18),mat('HauntedWall2'),stairGroup,True)
 field(t,'m_LocalRotation',v((0,0,math.sin(math.radians(angle)/2),math.cos(math.radians(angle)/2))))
_,roof=box('Stair_Sloping_Ceiling',(12,Y/2+3.2,-61),(length+.2,.18,2.5),ceilMat,stairGroup,False);field(roof,'m_LocalRotation',v((0,0,math.sin(math.radians(angle)/2),math.cos(math.radians(angle)/2))))
# Supporting columns under the outer landing/gallery, outside first-floor walking rooms.
for x,z in [(20,-65),(6,-65),(22,-61)]:box('Stair_Tower_Old_Support',(x,1.9,z),(.30,3.8,.30),wood,stairGroup,True)
# Creaking doors face the inside of their room; enemy opening and away-from-player behavior are reused.
doorTemplate=next(b for k,_,b in blocks.values() if k=='114' and 'guid: '+script_guid('DoorInteract') in b)
sounds=''.join(line+'\n' for line in doorTemplate.splitlines() if line.startswith(('  openSound:','  closeSound:')))
for n,name,p,size in rooms:
 x,z=portals[n][0];r=roomRects[n]
 yaw=0 if abs(z-r[1])<.01 else 180 if abs(z-r[3])<.01 else 90 if abs(x-r[0])<.01 else -90
 right=(math.cos(math.radians(yaw)),-math.sin(math.radians(yaw)))
 door,dt=empty('Upper_Door_Room_'+str(n),(x-right[0]*.95,Y,z-right[1]*.95),yaw,props)
 box('Upper_Aged_Door_Leaf',(.95,1.30,0),(1.9,2.5,.12),wood,dt,True)
 # Door leaf coordinates are local to the unit hinge. Do not include it in static batching.
 for yy in [.65,1.85]:box('Door_Raised_Panel',(.95,yy,.075),(1.52,.92,.04),mat('AgedWood1'),dt)
 meshpart('Door_Old_Handle',(1.62,1.22,.13),(.11,.055,.06),metal,10207,dt)
 add_script(door,'DoorInteract','  openAngle: 95\n  rotationSpeed: 3\n  interactionDistance: 2.5\n'+sounds)
# Furnishings stay at room edges, with the central routes kept open.
def bed(group,x,z):
 box('Old_Bed_Frame',(x,Y+.38,z),(1.5,.25,2.15),wood,group,True);box('Stained_Mattress',(x,Y+.59,z),(1.42,.20,2.05),cloth,group)
 box('Bed_Pillow',(x,Y+.75,z-.65),(.8,.14,.45),paper,group)
 for xx in [-.69,.69]:box('Bed_Headboard_Post',(x+xx,Y+.80,z-.99),(.10,1.6,.10),wood,group)
 box('Bed_Headboard',(x,Y+1.1,z-.99),(1.45,.50,.08),wood,group)
def table(group,x,z,ceiling=False):
 if ceiling:
  y=Y+H-.45;box('Inverted_Dining_Table',(x,y,z),(2.6,.12,1.2),wood,group)
  for xx in [-1.05,1.05]:
   for zz in [-.4,.4]:box('Inverted_Table_Leg',(x+xx,y-.38,z+zz),(.10,.8,.10),wood,group)
 else:
  box('Old_Table_Top',(x,Y+.85,z),(2.0,.12,.85),wood,group,True)
  for xx in [-.8,.8]:
   for zz in [-.3,.3]:box('Table_Leg',(x+xx,Y+.4,z+zz),(.09,.8,.09),wood,group)
def chair(group,x,z,upside=False):
 y=Y+H-.55 if upside else Y+.46;sign=-1 if upside else 1
 box('Old_Chair_Seat',(x,y,z),(.46,.08,.46),wood,group)
 for xx in [-.18,.18]:
  for zz in [-.18,.18]:box('Chair_Leg',(x+xx,y-sign*.23,z+zz),(.055,.46,.055),wood,group)
 box('Chair_Back',(x,y+sign*.31,z+.2),(.44,.60,.055),wood,group)
def bookcase(group,x,z):
 box('Archive_Back',(x,Y+1.1,z),(1.4,2.2,.10),wood,group)
 for xx in [-.68,.68]:box('Archive_Side',(x+xx,Y+1.1,z+.15),(.08,2.2,.4),wood,group)
 for row in range(4):
  yy=Y+.22+row*.49;box('Archive_Shelf',(x,yy,z+.15),(1.4,.06,.42),wood,group)
  for book in range(7):box('Dusty_Book',(x-.53+book*.17,yy+.19,z+.19),(.12,.30+(book%3)*.03,.22),mat('BookCloth'+str((book+row)%5)),group)
for n,name,(x,z),(sx,sz) in rooms:
 g=roomGroups[n];r=roomRects[n]
 if n==10:
  for xx in [x-2.6,x+2.6]:
   box('Portrait_Bench',(xx,Y+.46,z+.9),(1.8,.12,.48),wood,g,True)
   for dx in [-.65,.65]:box('Bench_Leg',(xx+dx,Y+.22,z+.9),(.1,.44,.32),wood,g)
 elif n==11:
  bed(g,r[0]+1.15,r[1]+1.5);box('Broken_Cradle',(r[2]-1,Y+.55,r[1]+1),(1.2,.12,.7),wood,g)
  for xx in [-.5,.5]:box('Cradle_Post',(r[2]-1+xx,Y+.6,r[1]+1),(.08,1.1,.75),wood,g)
 elif n==12:
  box('Abandoned_Organ_Case',(x+2.6,Y+1,z+sz/2-.4),(2.2,2,.5),wood,g,True)
  for key in range(24):box('Organ_Key',(x+1.65+key*.078,Y+.95,z+sz/2-.08),(.068,.035,.24),paper if key%3 else metal,g)
  chair(g,x+2.6,z+sz/2-1.0)
 elif n==13:
  bed(g,x,r[1]+1.4);table(g,x+1.9,z+2.7)
  for jar in range(4):meshpart('Old_Medical_Jar',(x+1.3+jar*.35,Y+1.1,z+2.7),(.13,.35,.13),mat('BookCloth4'),10206,g)
 elif n==14:
  for xx in [x-2.3,x+2.3]:bookcase(g,xx,r[1]+.3)
  table(g,x-1.9,z+.8);chair(g,x-1.9,z+1.5)
 elif n==15:
  box('Cracked_Bathtub',(x+2.3,Y+.5,z),(1.2,.85,2.5),stone,g,True)
  box('Tub_Dark_Interior',(x+2.3,Y+.94,z),(.9,.025,2.2),metal,g)
  box('Old_Wash_Basin',(x-2,Y+.85,z+2.8),(1.3,.16,.55),paper,g)
  meshpart('Broken_Water_Pipe',(x-2,Y+.45,z+2.8),(.08,.9,.08),metal,10206,g)
 elif n==16:
  table(g,x,z,True)
  for xx,zz in [(x-1.8,z-.8),(x+1.8,z-.8),(x-1.8,z+1),(x+1.8,z+1)]:chair(g,xx,zz,True)
  # The floor stays open under a ceiling dining set: an unnatural seance chamber.
  meshpart('Seance_Blood_Circle',(x,Y+.018,z),(2.8,2.8,2.8),blood,10210,g,(90,0,0))
 elif n==17:
  for xx in [r[0]+1.2,r[2]-1.2]:bed(g,xx,r[3]-1.5)
 elif n==18:
  table(g,x-1.6,z+2.5);chair(g,x-1.6,z+1.7)
  for i in range(3):
   xx=r[0]+.8+i*.9;zz=r[1]+.6
   meshpart('Sewing_Mannequin_Torso',(xx,Y+1.05,zz),(.40,.76,.28),paper,10207,g)
   meshpart('Blank_Porcelain_Head',(xx,Y+1.62,zz),(.25,.33,.24),paper,10207,g)
   box('Mannequin_Stand',(xx,Y+.40,zz),(.04,.8,.04),metal,g)
   box('Mannequin_Base',(xx,Y+.03,zz),(.5,.06,.4),wood,g)
# Blood on actual wall faces, not at door centers; transparent quads have no colliders.
for n,name,(x,z),(sx,sz) in rooms:
 g=roomGroups[n];r=roomRects[n]
 meshpart('Upper_Dried_Blood_Wall',(x+sx*.25,Y+1.75,r[3]-.10),(1.5,1.9,1),blood,10210,g)
 meshpart('Upper_Smeared_Blood',(x-sx*.25,Y+1.6,r[1]+.10),(1.35,1.7,1),blood,10210,g)
# Reuse original shelf/corner-web dressing in every new room and at hall turns.
dressing=next(i for i,(k,_,b) in blocks.items() if k=='114' and 'guid: '+script_guid('HauntedRoomDressing') in b)
def append_array(comp,key,refs):
 s=body(comp);m=re.search(r'(^  '+key+r':\n)(.*?)(?=^  \w+:|\Z)',s,re.M|re.S);assert m,key
 setbody(comp,s[:m.end()]+s[m.end():] if not refs else s[:m.end()]+s[m.end():])
 # Insert after existing array entries, before the following field.
 old=m[0];new=old+''.join(f'  - {{fileID: {ref}}}\n' for ref in refs);setbody(comp,s[:m.start()]+new+s[m.end():])
append_array(dressing,'floors',floors);append_array(dressing,'ceilings',ceilings)
# Each corridor gets a tiny ceiling-corner pair consumed by the same lightweight web decorator.
webAnchors=[]
for i,path in enumerate(paths):
 for x,z in path[1:-1] or [path[0]]:
  _,a=empty('Upper_Corridor_WebCorner',(x+W/2-.1,Y+H-.05,z+W/2-.1),owner=props);webAnchors.append(a)
# Serialized wall/side table/desk caches make the new floor part of key randomization.
cache=[];wallcache=[]
for n,name,(x,z),(sx,sz) in rooms:
 _,a=empty(f'Upper_Key_Cache_{n}',(x+sx*.35,Y+.93,z+sz*.31),owner=props);cache.append(a)
 _,a=empty(f'Upper_Wall_Key_{n}',(x-sx*.34,Y+1.45,z+sz/2-.20),180,props);wallcache.append(a)
 # A small shelf under each cache; it remains outside the door-to-center routes.
 box('Upper_Cache_Shelf',(x+sx*.35,Y+.86,z+sz*.31),(.70,.10,.36),wood,roomGroups[n])
append_array(quest,'hidingPoints',cache);append_array(quest,'wallPoints',wallcache)
# Two extra falling paintings (outside original Rooms 1-4).
falling=next(i for i,(k,_,b) in blocks.items() if k=='1' and 'm_Name: Painting_Library\n' in b)
paintingRefs=[]
for name,p,yaw in [('Painting_UpperGallery',(6,Y+1.75,-53.25),180),('Painting_UpperDormitory',(-11.75,Y+1.75,-14),90)]:
 go,t,_=clone(falling,name,p,yaw);parent(t,props)
 component=next(i for i in re.findall(r'component: \{fileID: (\d+)',body(go)) if blocks[i][0]=='114' and script_guid('FallingPicture') in body(i));paintingRefs.append(component)
append_array(quest,'fragmentPaintings',paintingRefs)
# Hiding places retain their real opening/closing presentation and exit facing markers.
for templateGo,name,p in [('1799910651','Wardrobe_UpperNursery',(-1.2,Y+1.11,-44.65)),('1799910651','Wardrobe_UpperTailor',(23,Y+1.11,-15.3)),('1789617589','Barrel_UpperArchive',(-13,Y+.468,-31.9))]:
 go,t,_=clone(templateGo,name,p);parent(t,props)
ghost=next(i for i,(k,_,b) in blocks.items() if k=='114' and 'guid: '+script_guid('GhostChase') in b)
append_array(ghost,'patrolPoints',roomMarkers);append_array(ghost,'spawnPoints',roomMarkers)
# Soft room/corridor pools; the beam remains the strongest local light.
lightTemplate=next(i for i,(k,_,b) in blocks.items() if k=='108' and 'm_GameObject: {fileID: 579883140}' in b)
def light(name,p,intensity,range):
 go,t=empty(name,p,owner=props);ident=alloc();blocks[ident]=['108','',re.sub(r'm_GameObject: \{fileID: \d+}',f'm_GameObject: {{fileID: {go}}}',body(lightTemplate))]
 s=body(go);a=s.index('  m_Layer:');setbody(go,s[:a]+f'  - component: {{fileID: {ident}}}\n'+s[a:]);field(ident,'m_Enabled','0');field(ident,'m_Intensity',str(intensity));field(ident,'m_Range',str(range));field(ident,'m_Color','{r: 0.84, g: 0.78, b: 0.68, a: 1}')
for n,name,(x,z),size in rooms:light('Upper_Room_Light_'+str(n),(x,Y+2.7,z),.85,6.8)
for i,path in enumerate(paths):x,z=path[len(path)//2];light('Upper_Hall_Light_'+str(i+1),(x,Y+2.7,z),.55,5.5)
light('Stair_Lantern',(12,4.5,-61),.8,6)
# A web-only decorator for the many corridor turns.
add_script(root,'UpperCorridorWebs','  corners:\n'+''.join(f'  - {{fileID: {a}}}\n' for a in webAnchors)+f'  material: {{fileID: 2100000, guid: {mat("QuestTransparent")}, type: 2}}\n')
# Cloned furniture uses the house wood rather than a package default material.
for ident,block in blocks.items():
 if int(ident)>=9000000000000:block[2]=block[2].replace('31321ba15b8f8eb4c954353edc038b1d',wood)
roots=next(i for i,b in blocks.items() if b[0]=='1660057539');setbody(roots,body(roots)+''.join(f'  - {{fileID: {i}}}\n' for i in new_roots))
old={m[2] for m in parts};order=[m[2] for m in parts if m[2]!=roots]+[i for i in blocks if i not in old]+[roots]
s=source[:parts[0].start()]+''.join(f'--- !u!{blocks[i][0]} &{i}{blocks[i][1]}\n'+blocks[i][2] for i in order)
scene.write_text(s);Path('Assets/Scenes/Escape ROOM BEGINING SLENDRINA.unity').write_bytes(scene.read_bytes())
manifest={'floorY':Y,'rooms':[{'number':n,'name':name,'center':p,'size':size,'rect':roomRects[n],'portals':portals[n]} for n,name,p,size in rooms], 'corridors':paths,'corridorRects':rectGroups,'furnitureColliders':collisions,'stair':{'from':(6,0,-61),'to':(18,Y,-61),'width':2.25,'headroom':3.1},'upperRoot':root,'newBlocks':len(blocks)-len(parts)}
Path('Tools/Level/upper_floor_layout.json').write_text(json.dumps(manifest,indent=2))
print('UPPER FLOOR:',len(rooms),'rooms,',len(paths),'corridors,',len(blocks)-len(parts),'new serialized documents')

# An inactive old end cap can survive in an editor session; remove it from the authored scene too.
import subprocess,sys
subprocess.run([sys.executable,str(Path(__file__).with_name('remove_stair_entry_wall.py'))],check=True)
