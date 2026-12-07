"""Offline dream timing/assets, furniture contacts, new scene references and camera-clearance checks."""
from pathlib import Path
import re,json,hashlib
from PIL import Image,ImageStat
root=Path('Assets');s=(root/'Escape ROOM BEGINING SLENDRINA.unity').read_text();assert (root/'Scenes/Escape ROOM BEGINING SLENDRINA.unity').read_bytes()==s.encode()
blocks={m[2]:(m[1],m[3]) for m in re.finditer(r'^--- !u!(\d+) &(-?\d+)[^\n]*\n(.*?)(?=^---|\Z)',s,re.M|re.S)}
metas={re.search(r'^guid: (\w+)',p.read_text(),re.M)[1] for p in root.rglob('*.meta') if re.search(r'^guid: (\w+)',p.read_text(errors='ignore'),re.M)}
new={i:b for i,b in blocks.items() if 9200000000000<int(i)<9300000000000}
for ident,(kind,b) in new.items():
 for ref in re.finditer(r'\{fileID: (-?\d+)([^}]*)}',b):
  if ref[1]!='0' and 'guid:' not in ref[2]:assert ref[1] in blocks,(ident,ref[1])
 for guid in re.findall(r'guid: (\w+)',b):assert guid in metas or guid.startswith('0000000000000000'),(ident,guid)

def name(go):return re.search(r'^  m_Name: (.*)',blocks[go][1],re.M)[1]
def transform(go):return re.search(r'component: \{fileID: (\d+)',blocks[go][1])[1]
def vector(t,key):
 value=re.search(r'^  '+key+r': (.*)',blocks[t][1],re.M)[1];return [float(re.search(axis+r': ([^,}]+)',value)[1]) for axis in 'xyz']
objects=[(i,name(i),transform(i)) for i,(kind,b) in blocks.items() if kind=='1']
byname={}
for i,n,t in objects:byname.setdefault(n,[]).append(t)
assert len(byname['Upper_Cache_Table_Leg'])==36 and len(byname['Upper_Bed_Foot'])==16
assert len(byname['Upper_Cradle_Leg'])==4 and len(byname['Upper_Basin_Pedestal'])==1 and len(byname['Ceiling_Chair_Mount'])==16
floor=4.2;ceiling=7.4
for label in ['Upper_Cache_Table_Leg','Upper_Bed_Foot','Upper_Cradle_Leg','Upper_Basin_Pedestal']:
 for t in byname[label]:
  p=vector(t,'m_LocalPosition');size=vector(t,'m_LocalScale');assert abs((p[1]-size[1]/2)-floor)<.002,(label,p,size)
for t in byname['Inverted_Table_Leg']:
 p=vector(t,'m_LocalPosition');size=vector(t,'m_LocalScale');assert abs(p[1]+size[1]/2-ceiling)<.002
for label in ['Organ_Key','Upper_Organ_Keyboard_Board']:
 for t in byname[label]:assert vector(t,'m_LocalPosition')[2]<-42.5,('Organ extends through wall',label)
paintings=sum(len(v) for n,v in byname.items() if n.startswith('Upper_Horror_Canvas_'));assert paintings==33
for i,n,t in objects:
 if n=='Upper_Corridor_Wall' or re.match(r'^Upper_Room\d+_[NSEW]_Wall$',n):assert abs(vector(t,'m_LocalScale')[2]-.28)<.001
for kind,b in blocks.values():
 if kind=='20':assert float(re.search(r'near clip plane: (.*)',b)[1])==.025
# Every image is a real, distinct illustration with a full Unity color importer, not an empty placeholder.
hashes=set()
for folder,stem,count in [('Dream','Memory',12),('HorrorPaintings','Portrait',4)]:
 for index in range(count):
  p=root/'Resources'/folder/(stem+(str(index+1).zfill(2) if folder=='Dream' else str(index+1))+'.png');hashes.add(hashlib.sha256(p.read_bytes()).hexdigest())
  image=Image.open(p);assert image.width>=600 and image.height>=450 and max(ImageStat.Stat(image).stddev)>15
  meta=Path(str(p)+'.meta').read_text();assert 'swizzle: 50462976' in meta and 'sRGBTexture: 1' in meta
assert len(hashes)==16
film=(root/'Scripts/PianoMemoryDream.cs').read_text();seconds=[int(n) for n in re.search(r'Seconds=\{([^}]+)',film)[1].split(',')];assert len(seconds)==12 and sum(seconds)==33
assert sum(seconds[:8])==25 and seconds[8:]==[2,2,2,2]
import wave
with wave.open(str(root/'Resources/Dream/DreamMusic.wav')) as music:
 assert music.getnchannels()==2 and music.getframerate()==44100 and music.getnframes()==33*44100
assert 'Resources.Load<AudioClip>("Dream/DreamMusic"),.25f,false' in film
assert 'while(playing && canvas!=null)' in film and 'AudioSettings.dspTime-started' in film and 'foreach(Material material in ownedFonts)' in film
assert 'worldCamera=player.View.GetComponent<Camera>()' in film and 'RenderMode.WorldSpace' in film and 'new Vector3(0,0,2.2f)' in film
piano=(root/'Scripts/PianoHaunting.cs').read_text();start=piano.index('music.Stop();sobs.Stop();Extinguish();');end=piano.index('private Image MakeBlackout()')
sequence=piano[start:end];assert sequence.index('DropForHaunting')<sequence.index('yield return dream.Play')<sequence.index('RestoreBackgroundAudio();RestorePlayer()')<sequence.index('ResumeGhost();restored=true')
assert 'if(dream!=null)dream.StopDream()' in piano
assert 'canvas.name=="Slendrina_Dream_Memory"' in (root/'Scripts/VRHudLayout.cs').read_text()
shader=(root/'Shaders/DreamFilm.shader').read_text();assert 'UNITY_VERTEX_OUTPUT_STEREO' in shader and 'UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX' in shader and 'ZTest Always' in shader
print('PASS:',len(new),'new scene documents/references;',paintings,'framed paintings; bed/cache/cradle/basin/ceiling supports meet floor or ceiling; organ stays inside wall')
print('PASS: .28m upper walls and .025m camera near plane; 16 distinct imported illustrations; exact 33s timeline, stereo shader, cleanup and piano recovery order')
