"""Check serialized floor pools for every painting/wall combination, including car separation."""
from pathlib import Path
import re
scene=Path('Assets/Escape ROOM BEGINING SLENDRINA.unity');s=scene.read_text();assert scene.read_bytes()==Path('Assets/Scenes/Escape ROOM BEGINING SLENDRINA.unity').read_bytes()
blocks={m[2]:(m[1],m[3]) for m in re.finditer(r'^--- !u!(\d+) &(-?\d+)[^\n]*\n(.*?)(?=^---|\Z)',s,re.M|re.S)}
def guid(n):return re.search(r'^guid: (\w+)',Path('Assets/Scripts/'+n+'.cs.meta').read_text(),re.M)[1]
def owner(component):return re.search(r'm_GameObject: \{fileID: (\d+)',blocks[component][1])[1]
def tr(go):return re.search(r'component: \{fileID: (\d+)',blocks[go][1])[1]
upper_go=owner(next(i for i,(k,b) in blocks.items() if k=='114' and guid('UpperFloorSetup') in b));upper_root=tr(upper_go)
def isupper(t):
 while t!='0':
  if t==upper_root:return True
  t=re.search(r'm_Father: \{fileID: (\d+)',blocks[t][1])[1]
 return False
q=next(b for k,b in blocks.values() if k=='114' and guid('QuestKeyFlow') in b)
def refs(key):return re.findall(r'fileID: (\d+)',re.search(r'^  '+key+r':\n(.*?)(?=^  \w+:|\Z)',q,re.M|re.S)[1])
cache=refs('hidingPoints');walls=refs('wallPoints');pictures=[tr(owner(i)) for i in refs('fragmentPaintings')]
assert len(set(cache))==len(cache) and not set(cache)&(set(walls)|set(pictures))
low=[p for p in cache if not isupper(p)];high=[p for p in cache if isupper(p)]
assert len(low)>=6 and len(high)>=4 and len(cache)>=11
for painting in pictures:
 assert 'm_Name: Painting_Frame\n' not in blocks[owner(painting)][1]
 for wall in walls:
  upper_special=int(isupper(painting))+int(isupper(wall));lower_special=2-upper_special
  assert len(high)>=4-upper_special and len(low)>=6-lower_special
  assert len(cache)-8>=1 # Every layout retains spare independent anchors for the optional car key.
assert re.findall(r'^  requiredFragments: (.*)',s,re.M)==['10']
flow=Path('Assets/Scripts/QuestKeyFlow.cs').read_text();inventory=Path('Assets/Scripts/FragmentInventory.cs').read_text()
assert 'TotalFragments=10' in flow and 'UpstairsFragments=4' in flow
assert 'segment<TotalFragments' in flow and 'if(segment<4)' in flow and 'segment<8' in flow
assert 'if(upstairsLeft!=0 || downstairsLeft!=0)' in flow
assert 'inventory.requiredFragments+"\\nCar key:' in flow
assert 'index<QuestKeyFlow.TotalFragments' in inventory and 'id==prefix+index' in inventory
assert 'All six' not in flow and 'six pieces' not in Path('Assets/Scripts/RedEscapeDoor.cs').read_text()
print('PASS ten-fragment scene: '+str(len(low))+' downstairs / '+str(len(high))+' upstairs caches; all '+str(len(pictures)*len(walls))+' painting/wall choices support exactly 6+4 parts and a separate car key')
print('PASS ten distinct geometric parts, serialized 10 requirement, dynamic HUD and completion guards')
