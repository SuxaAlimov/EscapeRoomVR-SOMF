"""Restore reliable built-in floor cubes and attach the native Unity UV generator."""
from pathlib import Path
import json,re
exec(Path(__file__).with_name('scene_utils.py').read_text())
layout=json.loads(Path('Tools/Level/floor_surface_layout.json').read_text());next_id=9500000000000
for floor in layout['floors']:field(floor['meshFilter'],'m_Mesh','{fileID: 10202, guid: 0000000000000000e000000000000000, type: 0}')
root=next(go for go,(kind,_,b) in blocks.items() if kind=='1' and 'm_Name: Interior_Floor_Reflections\n' in b)
if not any(kind=='114' and 'guid: '+script_guid('InteriorFloorGeometry') in b for kind,_,b in blocks.values()):
 add_script(root,'InteriorFloorGeometry','  floors:\n'+''.join('  - {fileID: '+f['meshFilter']+'}\n' for f in layout['floors']))
scene.write_text(source[:parts[0].start()]+''.join(f'--- !u!{kind} &{i}{suffix}\n{b}' for i,(kind,suffix,b) in blocks.items()));Path('Assets/Scenes/Escape ROOM BEGINING SLENDRINA.unity').write_bytes(scene.read_bytes());print('Restored',len(layout['floors']),'built-in floor meshes and native UV generation')
