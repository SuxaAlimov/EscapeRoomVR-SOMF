"""Blender: export supplied Jeep bind geometry, actual rig parts, UVs and materials.
blender -b --python Tools/Art/import_jeep.py -- /path/to/jeep.glb
Textures retain their authored channels; geometry has no model-importer subasset IDs.
"""
import bpy,struct,json,hashlib,math,sys
from pathlib import Path
from mathutils import Vector
source=Path(sys.argv[sys.argv.index('--')+1])
raw=source.read_bytes();json_length=struct.unpack_from('<I',raw,12)[0];doc=json.loads(raw[20:20+json_length])
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False);bpy.ops.import_scene.gltf(filepath=str(source.resolve()))
out=Path('Assets/Resources/SuppliedJeep');out.mkdir(parents=True,exist_ok=True)
for o in bpy.data.objects:
 if o.animation_data:o.animation_data_clear()
bpy.context.view_layer.update()
rig=next(o for o in bpy.data.objects if o.type=='ARMATURE')
def bone(s):return next(b for b in rig.data.bones if b.name.startswith(s+'_') and b.name[len(s)+1:].isdigit())
def unity(p):return Vector((-p.x,p.z,-p.y))
objs=[o for o in bpy.data.objects if o.type=='MESH' and o.name!='Icosphere']
deps=bpy.context.evaluated_depsgraph_get()
low=min((o.evaluated_get(deps).matrix_world@Vector(c)).z for o in objs for c in o.evaluated_get(deps).bound_box)
shift=Vector((0,-low,0))
def pivot(s):return unity(rig.matrix_world@bone(s).head_local)+shift
names=['Body','DriverDoor','SteeringWheel','WheelLF','WheelRF','WheelLR','WheelRR','WiperL','WiperR']
pivots=[Vector(),pivot('boneDoorLF'),pivot('boneSteeringWheel'),pivot('hubLF'),pivot('hubRF'),pivot('hubLR'),pivot('hubRR'),pivot('boneWiperL'),pivot('boneWiperR')]
def category(s):
 if any(t in s for t in ['DoorLF','MirrorL']):return 1
 if 'SteeringWheel' in s:return 2
 for i,n in enumerate(['LF','RF','LR','RR']):
  if any(s.startswith(t+n+'_') for t in ['hub','spindle','rotor','wheel','tire']):return i+3
 if any(t in s for t in ['WiperL','BladeL']):return 7
 if any(t in s for t in ['WiperR','BladeR']):return 8
 return 0
source_materials={m['name'][:63]:m for m in doc['materials']}
def mapped_uv(mesh,li,ref):
 idx=ref.get('texCoord',0);ext=ref.get('extensions',{}).get('KHR_texture_transform',{});idx=ext.get('texCoord',idx)
 uv=mesh.uv_layers[min(idx,len(mesh.uv_layers)-1)].data[li].uv if mesh.uv_layers else (0.,0.)
 scale=ext.get('scale',[1,1]);offset=ext.get('offset',[0,0]);r=ext.get('rotation',0);u,v=uv[0]*scale[0],uv[1]*scale[1]
 return (math.cos(r)*u-math.sin(r)*v+offset[0],math.sin(r)*u+math.cos(r)*v+offset[1])
materials=[];groups={};bounds=[]
for o in objs:
 ev=o.evaluated_get(deps);m=ev.to_mesh();m.calc_loop_triangles();uv=m.uv_layers.active;normal=ev.matrix_world.to_3x3().inverted().transposed()
 cats=[]
 for v in o.data.vertices:
  weights={}
  for g in v.groups:
   c=category(o.vertex_groups[g.group].name);weights[c]=weights.get(c,0)+g.weight
  cats.append(max(weights,key=weights.get) if weights else 0)
 for t in m.loop_triangles:
  mat=o.material_slots[t.material_index].material
  if mat not in materials:materials.append(mat)
  matid=materials.index(mat);cat=max([cats[i] for i in t.vertices],key=lambda c:sum(cats[i]==c for i in t.vertices))
  parent=o
  while parent:
   for wheel,label in enumerate(['LF','RF','LR','RR']):
    if parent.name.startswith(('rim_'+label+'_','tyre_'+label+'_')):cat=wheel+3
   parent=parent.parent
  sm=source_materials.get(mat.name,{})
  pbr=sm.get('pbrMetallicRoughness',{})
  key=(cat,matid);verts,inds,lookup=groups.setdefault(key,([],[],{}))
  for li in reversed(t.loops):
   l=m.loops[li];p=unity(ev.matrix_world@m.vertices[l.vertex_index].co)+shift;n=unity(normal@l.normal).normalized();tex=mapped_uv(m,li,pbr.get('baseColorTexture',{}));nu=mapped_uv(m,li,sm.get('normalTexture',{}));mu=mapped_uv(m,li,pbr.get('metallicRoughnessTexture',{}))
   attr=m.color_attributes.active_color
   color=tuple(attr.data[li if attr.domain=='CORNER' else l.vertex_index].color) if attr else (1,1,1,1)
   bounds.append(tuple(p));v=(*tuple(p-pivots[cat]),*tuple(n),*tex,*nu,*mu,*color);vk=tuple(round(x,6) for x in v)
   if vk not in lookup:lookup[vk]=len(verts);verts.append(v)
   inds.append(lookup[vk])
 ev.to_mesh_clear()
with (out/'Geometry.bytes').open('wb') as f:
 def integer(x):f.write(struct.pack('<i',x))
 def string(s):b=s.encode();integer(len(b));f.write(b)
 integer(0x4A454550);integer(1);integer(len(names))
 for name,p in zip(names,pivots):string(name);f.write(struct.pack('<3f',*p))
 integer(len(groups))
 for (group,matid),(verts,inds,_) in sorted(groups.items()):
  integer(group);integer(matid);integer(len(verts));integer(len(inds))
  for v in verts:f.write(struct.pack('<16f',*v))
  for i in inds:integer(i)
# glTF importer keeps texture transform nodes. Read the authored Principled inputs.
images={}
def image_of(socket):
 if not socket.is_linked:return None
 todo=[socket.links[0].from_node];seen=set()
 while todo:
  n=todo.pop()
  if n in seen:continue
  seen.add(n)
  if n.type=='TEX_IMAGE':return n.image
  for inp in n.inputs:
   if inp.is_linked:todo.append(inp.links[0].from_node)
 return None
def save_image(im):
 if im is None:return ''
 if im.name not in images:
  name='Texture_%03d'%len(images);im.filepath_raw=str((out/(name+'.png')).resolve());im.file_format='PNG';im.save();images[im.name]=name
 return images[im.name]
md=[]
for mat in materials:
 p=next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
 base=p.inputs['Base Color'];normal=p.inputs['Normal'];metal=p.inputs['Metallic'];rough=p.inputs['Roughness'];alpha=p.inputs['Alpha']
 sm=source_materials.get(mat.name,{});pbr=sm.get('pbrMetallicRoughness',{});factor=pbr.get('baseColorFactor',[1,1,1,1])
 md.append({'name':mat.name,'color':factor,'metallic':pbr.get('metallicFactor',1),'roughness':pbr.get('roughnessFactor',1),'normalScale':sm.get('normalTexture',{}).get('scale',1),'alpha':factor[3],'transparent':'glass' in mat.name.lower(),'cutoff':source_materials.get(mat.name,{}).get('alphaMode')=='MASK','albedo':save_image(image_of(base)),'normal':save_image(image_of(normal)),'metallicMap':save_image(image_of(metal)),'roughnessMap':save_image(image_of(rough))})
manifest={'materials':md,'groups':[{'name':n,'pivot':list(p)} for n,p in zip(names,pivots)],'vertices':sum(len(v) for v,_,_ in groups.values()),'triangles':sum(len(i)//3 for _,i,_ in groups.values()),'bounds':[[min(p[a] for p in bounds),max(p[a] for p in bounds)] for a in range(3)],'source':'jeep_grand_wagoneer_1991 (1).glb','author':'geyges','url':'https://sketchfab.com/3d-models/jeep-grand-wagoneer-1991-8efea05e4eec410c97ee17a02786af92','license':'Sketchfab Standard (as supplied)','sourceSHA256':hashlib.sha256(raw).hexdigest()}
Path('Tools/Art/jeep_source.json').write_text(json.dumps(manifest,indent=2)+'\n');print('EXPORTED',manifest['vertices'],manifest['triangles'],manifest['bounds'],manifest['groups'])
