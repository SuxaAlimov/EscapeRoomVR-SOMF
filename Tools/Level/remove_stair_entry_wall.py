"""Remove the obsolete Long_Corridor_2 end cap completely, keeping its stair doorway open."""
from pathlib import Path
import re
scene=Path('Assets/Escape ROOM BEGINING SLENDRINA.unity');s=scene.read_text();parts=list(re.finditer(r'^--- !u!(\d+) &(-?\d+)([^\n]*)\n(.*?)(?=^---|\Z)',s,re.M|re.S));blocks={m[2]:m for m in parts}
go='1581819239'
if go in blocks:
 assert 'm_Name: Wall_Right_Back_Room6 (1)\n' in blocks[go][4]
 components=re.findall(r'component: \{fileID: (\d+)',blocks[go][4]);removed={go,*components};transform=components[0]
 for m in reversed(parts):
  if m[2] in removed:s=s[:m.start()]+s[m.end():]
 s,n=re.subn(r'^  - \{fileID: '+transform+r'}\n','',s,flags=re.M);assert n==1
 for ident in removed:assert not re.search(r'fileID: '+ident+r'\b',s),ident
 scene.write_text(s);Path('Assets/Scenes/Escape ROOM BEGINING SLENDRINA.unity').write_bytes(scene.read_bytes());print('Removed obsolete corridor cap and',len(components),'components; stair, floor and side walls retained')
else:print('Corridor cap already removed')
