from pathlib import Path
import re,uuid,shutil,math,json
scene=Path('Assets/Escape ROOM BEGINING SLENDRINA.unity')
source=scene.read_text()
parts=list(re.finditer(r'^--- !u!(\d+) &(\d+)([^\n]*)\n(.*?)(?=^---|\Z)',source,re.M|re.S))
blocks={m[2]:[m[1],m[3],m[4]] for m in parts}
next_id=6000000000000
new_roots=[]
placements=[]
def alloc():
 global next_id
 next_id+=1;assert str(next_id) not in blocks
 return str(next_id)
def body(i):return blocks[str(i)][2]
def setbody(i,s):blocks[str(i)][2]=s
def field(i,key,value):
 s,n=re.subn(r'(^  '+re.escape(key)+r': )[^\n]*',lambda m:m[1]+value,body(i),count=1,flags=re.M)
 assert n,(i,key);setbody(i,s)
def v(x):return '{'+', '.join(f'{axis}: {value:.7g}' for axis,value in zip('xyzw',x))+'}'
def quat(yaw):return v((0,math.sin(math.radians(yaw)/2),0,math.cos(math.radians(yaw)/2)))
def transform_of(go):return re.search(r'component: \{fileID: (\d+)',body(go))[1]
def script_guid(name):return re.search('guid: (\\w+)',Path('Assets/Scripts/'+name+'.cs.meta').read_text())[1]
def add_script(go,name,fields=''):
 ident=alloc();blocks[ident]=['114','',f'''MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go}}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {script_guid(name)}, type: 3}}
  m_Name:
  m_EditorClassIdentifier: Assembly-CSharp::{name}
'''+fields]
 s=body(go);a=s.index('  m_Layer:');setbody(go,s[:a]+f'  - component: {{fileID: {ident}}}\n'+s[a:]);return ident

def children(t):
 s=body(t).split('  m_Children:')[1].split('  m_Father:')[0]
 return re.findall(r'fileID: (\d+)',s)
def clone(go,name,pos,yaw=0):
 ids=[]
 def collect(g):
  ids.append(g)
  comps=re.findall(r'component: \{fileID: (\d+)',body(g));ids.extend(comps)
  for t in children(comps[0]):collect(re.search(r'm_GameObject: \{fileID: (\d+)',body(t))[1])
 collect(str(go));mapping={old:alloc() for old in ids}
 for old,new in mapping.items():
  k,suffix,s=blocks[old]
  s=re.sub(r'fileID: (-?\d+)',lambda m:'fileID: '+mapping.get(m[1],m[1]),s)
  blocks[new]=[k,suffix,s]
 root=mapping[str(go)];t=transform_of(root)
 field(root,'m_Name',name);field(t,'m_LocalPosition',v(pos));field(t,'m_LocalRotation',quat(yaw));field(t,'m_LocalEulerAnglesHint',v((0,yaw,0)))
 new_roots.append(t);placements.append(dict(name=name,position=pos,yaw=yaw))
 return root,t,mapping

def meta(path,kind='DefaultImporter'):
 guid=uuid.uuid4().hex;p=Path(str(path)+'.meta')
 p.write_text(f'fileFormatVersion: 2\nguid: {guid}\n'+('folderAsset: yes\n' if Path(path).is_dir() else '')+f'{kind}:\n  externalObjects: {{}}\n')
 return guid

template_go='891233659';template_transform='891233663';template_renderer='891233661';template_mesh='891233662';template_collider='891233660'
def cube(name,pos,size,mat,parent='0',collider=True,yaw=0):
 go,t,r,mesh=[alloc() for _ in range(4)];c=alloc() if collider else None
 comps=[t,r,mesh]+([c] if c else [])
 blocks[go]=['1','',f'''GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  serializedVersion: 6
  m_Component:
'''+''.join(f'  - component: {{fileID: {i}}}\n' for i in comps)+f'''  m_Layer: 0
  m_Name: {name}
  m_TagString: Untagged
  m_Icon: {{fileID: 0}}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
''']
 for ident,template in [(t,template_transform),(r,template_renderer),(mesh,template_mesh)]+([(c,template_collider)] if c else []):
  blocks[ident]=[blocks[template][0],'',re.sub(r'm_GameObject: \{fileID: \d+\}',f'm_GameObject: {{fileID: {go}}}',body(template))]
 field(t,'m_LocalPosition',v(pos));field(t,'m_LocalScale',v(size));field(t,'m_LocalRotation',quat(yaw));field(t,'m_LocalEulerAnglesHint',v((0,yaw,0)));field(t,'m_Father',f'{{fileID: {parent}}}')
 setbody(t,re.sub(r'  m_Children:.*?(?=  m_Father:)', '  m_Children: []\n',body(t),flags=re.S))
 setbody(r,re.sub(r'(  m_Materials:\n  - )\{[^}]+\}',lambda m:m[1]+f'{{fileID: 2100000, guid: {mat}, type: 2}}',body(r)))
 if parent=='0':new_roots.append(t)
 else:
  s=body(parent)
  if '  m_Children: []' in s:s=s.replace('  m_Children: []',f'  m_Children:\n  - {{fileID: {t}}}')
  else:s=s.replace('  m_Father:',f'  - {{fileID: {t}}}\n  m_Father:')
  setbody(parent,s)
 return go,t
