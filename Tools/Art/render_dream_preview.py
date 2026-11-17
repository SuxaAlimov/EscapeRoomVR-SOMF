"""Render a standalone 33s review MP4 from the same art, timings and captions as the Unity dream.
This preview does not exercise Unity's UI shader, XR tracking or game-state restoration.
"""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont,ImageChops
import numpy as np,subprocess,re,json,math,argparse,bisect
ap=argparse.ArgumentParser();ap.add_argument('--output',default='ArtPreview/SlendrinaDream.mp4');args=ap.parse_args();dest=Path(args.output);dest.parent.mkdir(parents=True,exist_ok=True)
s=Path('Assets/Scripts/PianoMemoryDream.cs').read_text();block=s.split('string[] Captions={')[1].split('};')[0];captions=[json.loads('"'+x+'"') for x in re.findall(r'"((?:\\.|[^"\\])*)"',block)];seconds=[float(n) for n in re.search(r'Seconds=\{([^}]+)',s)[1].split(',')];assert len(captions)==len(seconds)==12 and sum(seconds)==33
starts=[sum(seconds[:i]) for i in range(len(seconds))]
images=[Image.open('Assets/Resources/Dream/Memory'+str(i+1).zfill(2)+'.png').convert('RGB') for i in range(len(seconds))]
font=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',24);small=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',14)
w,h=1024,576;pw,ph=788,443;left=(w-pw)//2;top=35
xx,yy=np.meshgrid(np.linspace(-1,1,pw),np.linspace(-1,1,ph));v=np.clip((xx*xx+yy*yy-.15)/1.3,0,1);v=v*v*(3-2*v);mask=Image.fromarray(np.uint8((1-v*.24)*255),'L').convert('RGB')
def smooth(t):t=max(0,min(1,t));return t*t*(3-2*t)
def picture(index,phase):
 im=images[index];size=1-(.015+.050*smooth(phase));x=(1-size)*(.25 if index%2==0 else .75);y=(1-size)*(.65-.3*phase);y=1-size-y
 return ImageChops.multiply(im.crop((x*im.width,y*im.height,(x+size)*im.width,(y+size)*im.height)).resize((pw,ph),Image.Resampling.LANCZOS),mask)
def wrapped(text):
 result=[]
 for paragraph in text.split('\n'):
  line=''
  for word in paragraph.split():
   test=(line+' '+word).strip()
   if font.getlength(test)>880 and line:result.append(line);line=word
   else:line=test
  result.append(line)
 return result
lines=[wrapped(text) for text in captions]
raw=dest.with_suffix('.silent.mp4');cmd=['ffmpeg','-y','-loglevel','error','-f','rawvideo','-pixel_format','rgb24','-video_size',f'{w}x{h}','-framerate','30','-i','-','-c:v','libx264','-preset','fast','-crf','21','-threads','2','-pix_fmt','yuv420p',str(raw)]
p=subprocess.Popen(cmd,stdin=subprocess.PIPE)
for frame in range(990):
 t=frame/30;shot=bisect.bisect_right(starts,t)-1;local=t-starts[shot];duration=seconds[shot];phase=local/duration
 art=picture(shot,phase)
 if shot<len(seconds)-1 and local>duration-.5:art=Image.blend(art,picture(shot+1,0),smooth((local-duration+.5)/.5))
 canvas=Image.new('RGB',(w,h));canvas.paste(art,(left,top));draw=ImageDraw.Draw(canvas)
 title='A LIFE BEFORE THE NIGHT' if shot<4 else 'A MEMORY BURIED IN ASH' if shot<8 else 'THE CURSE LIVES ON';alpha=min(1,local/.5)*.65;draw.text((w/2,14),title,font=small,anchor='mt',fill=tuple(int(v*alpha) for v in (230,222,207)))
 alpha=max(0,min(1,local/.3,(duration-local)/.25));y=500-(len(lines[shot])-2)*12
 for text in lines[shot]:draw.text((w/2,y),text,font=font,anchor='mt',fill=tuple(int(v*alpha) for v in (240,230,207)));y+=29
 black=max(1-min(1,t/.7),max(0,min(1,(t-32.35)/.65)))
 if black>0:canvas=Image.blend(canvas,Image.new('RGB',(w,h)),black)
 p.stdin.write(canvas.tobytes())
p.stdin.close();assert p.wait()==0
piano='Assets/Resources/Dream/DreamMusic.wav';fire='Assets/EnvironmentDetails/BoilerFire.wav';thunder='Assets/EnvironmentDetails/ForestThunder.wav'
subprocess.run(['ffmpeg','-y','-loglevel','error','-i',str(raw),'-i',piano,'-stream_loop','-1','-i',fire,'-i',thunder,'-stream_loop','-1','-i','Assets/EnvironmentDetails/ForestRain.wav','-filter_complex','[1:a]volume=0.25,afade=t=in:d=0.7,afade=t=out:st=32.35:d=0.65[a];[2:a]atrim=duration=15,volume=0.13,adelay=18000|18000[b];[3:a]volume=0.22,adelay=19000|19000[c];[4:a]atrim=duration=18,volume=0.08,adelay=15000|15000[d];[a][b][c][d]amix=inputs=4:normalize=0,atrim=duration=33,afade=t=out:st=32.35:d=0.65[out]','-map','0:v','-map','[out]','-c:v','copy','-c:a','aac','-b:a','160k','-t','33','-movflags','+faststart',str(dest)],check=True)
raw.unlink();print('Preview:',dest.resolve(),dest.stat().st_size,'bytes; 33 seconds')
