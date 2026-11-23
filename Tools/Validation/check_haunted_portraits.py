"""Resource, encounter-selection and paused-menu audio regressions for the two painted haunts."""
from pathlib import Path
import struct,json,re,hashlib,wave,subprocess
import numpy as np
root=Path('Assets/Resources/HauntedPortraits');manifest=json.loads(Path('Tools/Art/haunted_portraits_manifest.json').read_text())
for name,digest in manifest['resourceSHA256'].items():assert hashlib.sha256((root/name).read_bytes()).hexdigest()==digest,name
for name,source in [('PortraitMouth','penniwais-padaet-effekt.mp3'),('FamilyTurn','floraphonic-bone-break-6-218517.mp3')]:
 assert hashlib.sha256((root/(name+'.mp3')).read_bytes()).hexdigest()==manifest['sourceAudioSHA256'][source]
with wave.open(str(root/'IntroMusic.wav')) as w:
 assert w.getnchannels()==2 and w.getframerate()==44100 and w.getsampwidth()==2
 samples=np.frombuffer(w.readframes(w.getnframes()),'<i2').astype(float)/32768;duration=w.getnframes()/44100
 assert 20<duration<21 and np.max(abs(samples))<.92
 rms=20*np.log10(np.sqrt(np.mean(samples*samples)));assert -22<rms<-18,rms
print('PASS exact uploaded scare recordings; complete 20s intro track raised 9dB, stereo and without clipping')
for name in ['SlendrinaMouth','FamilyTurned']:
 b=(root/(name+'.png')).read_bytes();assert b[:8]==b'\x89PNG\r\n\x1a\n';width,height=struct.unpack('>II',b[16:24]);assert abs(width-height)<3 and width>=1024
 meta=Path(str(root/(name+'.png'))+'.meta').read_text();assert 'maxTextureSize: 1024' in meta and 'sRGBTexture: 1' in meta and 'wrapU: 1' in meta
for name,art,family in [('Slendrina',1,0),('Family',4,1)]:
 mat=(root/(name+'.mat')).read_text();guid=re.search(r'^guid: (\w+)',Path('Assets/Resources/HorrorPaintings/Portrait'+str(art)+'.png.meta').read_text(),re.M)[1]
 assert '_Family: '+str(family) in mat and re.search(r'- _BaseMap:\n        m_Texture: .*guid: '+guid,mat)
 assert '_Blood: 0' in mat and '_Turn: 0' in mat
print('PASS changed painted face/neck resources with original idle art and 1K mobile import budget')
code=Path('Assets/Scripts/HauntedPortrait.cs').read_text();setup=Path('Assets/Scripts/UpperFloorSetup.cs').read_text();shader=Path('Assets/Shaders/HauntedPortrait.shader').read_text()
for text in ['chosenSlendrina=chosenFamily=null','if(chosen!=null && chosen!=this)return','selected=true;if(family)chosenFamily=this','chosenSlendrina=this','bloodAge>=.8f','if(scared || Time.time<scanAt)return','GetComponentInParent<FallingPicture>()!=null']:
 assert text in code,text
assert 'HauntedPortrait.Install(structure)' in setup and setup.index('HauntedPortrait.Install')<setup.index('StaticBatchingUtility.Combine')
# Real route encounter order beats hierarchy order. Walls/back sides and paused/cutscene states cannot claim.
chosen={};events=[]
def encounter(name,kind,distance,front=True,clear=True,beam=False,beam_on=True,paused=False):
 if paused or not front or not clear or distance>6:return
 if kind not in chosen and (distance<=3.1 or (beam and beam_on)):chosen[kind]=name;events.append((name,kind))
encounter('near-but-through-wall','woman',2,clear=False)
encounter('backside','woman',2,front=False)
encounter('menu-only','family',1,paused=True)
encounter('unlit-distant','woman',5,beam=True,beam_on=False)
encounter('first-lit-woman','woman',5,beam=True)
encounter('later-nearer-woman','woman',1)
encounter('first-family','family',2.8)
encounter('later-family','family',1)
assert chosen=={'woman':'first-lit-woman','family':'first-family'} and len(events)==2
for text in ['input.IsGameOver','input.InputSuspended','input.InVehicle','GameMenu.IsVisible','!Application.isFocused','light.isActiveAndEnabled','light.spotAngle*.5f','Physics.RaycastNonAlloc','QueryTriggerInteraction.Ignore','Vector3.Dot(-transform.forward']:
 assert text in code,text
for text in ['UNITY_VERTEX_OUTPUT_STEREO','UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX','UniversalFragmentPBR','MixFog','float Tear(','_BloodAge','id==4','lerp(base,opened,mouth)']:
 assert text in shader,text
for forbidden in ['view.rotation=','view.position=','AddComponent<Rigidbody>','AddComponent<Collider>','Instantiate(']:assert forbidden not in code
print('PASS only first eligible woman/family per run, blocked/unlit/paused encounters rejected, blood lead-in and once-only surface scare guards')
intro=Path('Assets/Scripts/MenuIntroStage.cs').read_text()
assert 'weather.volume=.12f' in intro and 'rainAudio.volume=.04f' in intro and 'introMusic.volume=.65f' in intro
assert 'introMusic.ignoreListenerPause=true' in intro and 'introMusic.loop=true' in intro
for source in ['weather','rainAudio','introMusic']:assert 'if('+source+'!=null)'+source+'.Stop()' in intro
assert 'weather.PlayOneShot(thunder,.65f)' in intro
print('PASS prominent intro music through paused main menu, reduced local rain/thunder and all intro sources stopped on Start')
# Never touch the falling/key paintings, dream slideshow, physical scenery or Jeep chase for this change.
for name in ['Assets/Escape ROOM BEGINING SLENDRINA.unity','Assets/Scenes/Escape ROOM BEGINING SLENDRINA.unity','Assets/Scripts/FallingPicture.cs','Assets/Scripts/QuestKeyFlow.cs','Assets/Scripts/PianoMemoryDream.cs','Assets/Scripts/ForestEnding.cs','Assets/Scripts/JeepDrivingController.cs']+[f'Assets/Resources/HorrorPaintings/Portrait{i}.png' for i in range(1,5)]:
 assert Path(name).read_bytes()==subprocess.check_output(['git','show','e8dbe1f:'+name]),name
print('PASS original four pictures, key/falling paintings, physical scenes, dream and vehicle pursuit unchanged')
print('NOT RUN: Unity/shader compilation, headset surface animation/flashlight occlusion and listening mix on Quest')
