"""Patch both game scenes: clear nursery wardrobe, floor-level exits and supplied scare."""
from pathlib import Path
import re
exec(Path(__file__).with_name('scene_utils.py').read_text())
next_id=9300000000000
wardrobe=next(go for go,(kind,_,s) in blocks.items() if kind=='1' and 'm_Name: Wardrobe_UpperNursery\n' in s)
field(transform_of(wardrobe),'m_LocalPosition',v((-1.2,5.31,-44.65)))
hide_guid=script_guid('HidingSpot')
for component,(kind,_,s) in list(blocks.items()):
 if kind!='114' or 'guid: '+hide_guid not in s:continue
 go=re.search(r'm_GameObject: \{fileID: (\d+)',s)[1]
 upper='Upper' in re.search(r'm_Name: (.*)',body(go))[1]
 exit_t=re.search(r'exitPoint: \{fileID: (\d+)',s)[1]
 # Exit marker is in scaled furniture space: shift only the world vertical coordinate.
 root_y=float(re.search(r'm_LocalPosition: \{x: [^,]+, y: ([^,]+)',body(transform_of(go)))[1])
 scale_y=float(re.search(r'm_LocalScale: \{x: [^,]+, y: ([^,]+)',body(transform_of(go)))[1])
 line=re.search(r'm_LocalPosition: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)',body(exit_t));x,y,z=map(float,line.groups())
 field(exit_t,'m_LocalPosition',v((x,((5.2 if upper else 1)-root_y)/scale_y,z)))
player=next(go for go,(kind,_,s) in blocks.items() if kind=='1' and 'm_Name: Player\n' in s)
if not any(kind=='114' and 'guid: '+script_guid('SlendermanScare') in s for kind,_,s in blocks.values()):
 audio_guid=re.search(r'guid: (\w+)',Path('Assets/Resources/Slenderman/Appearance.mp3.meta').read_text())[1]
 add_script(player,'SlendermanScare',f'  appearanceSound: {{fileID: 8300000, guid: {audio_guid}, type: 3}}\n  minimumInterval: 65\n  maximumInterval: 110\n')
scene.write_text(source[:parts[0].start()]+''.join(f'--- !u!{kind} &{i}{suffix}\n{s}' for i,(kind,suffix,s) in blocks.items()))
Path('Assets/Scenes/Escape ROOM BEGINING SLENDRINA.unity').write_bytes(scene.read_bytes())
print('Updated nursery wardrobe, all hiding exits and Slenderman scare in both scenes')
