"""Bake the uploaded Slenderman GLB's real mesh, textures and reaching-hand idle pose.
SLENDERMAN_SOURCE points to the supplied GLB. Run with Blender from the project root.
No GLB importer or Blender installation is needed by Unity or the Quest APK.
"""
import bpy,struct,math,os,json,hashlib
from pathlib import Path
from mathutils import Vector
source=Path(os.environ['SLENDERMAN_SOURCE']);out=Path('Assets/Resources/Slenderman');out.mkdir(parents=True,exist_ok=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False);bpy.ops.import_scene.gltf(filepath=str(source))
scene=bpy.context.scene;arm=next(o for o in scene.objects if o.type=='ARMATURE');meshes=sorted([o for o in scene.objects if o.type=='MESH' and o.name.startswith('Object_')],key=lambda o:o.name)
assert len(meshes)==9
for track in arm.animation_data.nla_tracks:track.mute=True
arm.animation_data.action=next(a for a in bpy.data.actions if '@hand_idle' in a.name);scene.frame_set(0);bpy.context.view_layer.update()
# The author faces Blender -X. Preserve that pose and map it to Unity +Z.
def point(v):return (-v.y,v.z,-v.x)
initial=[]
for obj in meshes:
 o=obj.evaluated_get(bpy.context.evaluated_depsgraph_get());m=o.to_mesh();initial +=[o.matrix_world@v.co for v in m.vertices];o.to_mesh_clear()
lo=min(v.z for v in initial);hi=max(v.z for v in initial);scale=2.6/(hi-lo)
headbone=next(b for b in arm.pose.bones if b.name.startswith('Head_'))
base=arm.matrix_world@arm.pose.bones[0].head;base=Vector((base.x,base.y,lo))
def position(v):return point((v-base)*scale)
materials=[];parts=[]
for obj in meshes:
 mat=obj.data.materials[0]
 if mat not in materials:materials.append(mat)
 mesh=obj.data;mesh.calc_loop_triangles();uv=mesh.uv_layers.active;lookup={};mapping=[];tex=[];indices=[]
 for tri in mesh.loop_triangles:
  for li in tri.loops:
   ix=mesh.loops[li].vertex_index;u=tuple(uv.data[li].uv);key=(ix,round(u[0],6),round(u[1],6))
   if key not in lookup:lookup[key]=len(mapping);mapping.append(ix);tex.append(u)
   indices.append(lookup[key])
 parts.append((obj,materials.index(mat),mapping,tex,indices))
for i,mat in enumerate(materials):
 bs=next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED');link=bs.inputs['Base Color'].links[0];image=link.from_node.image
 image.filepath_raw=str(out/('Surface'+str(i)+'.png'));image.file_format='PNG';image.save()
frames=[];start,end=arm.animation_data.action.frame_range;duration=(end-start)/(scene.render.fps/scene.render.fps_base);samples=math.ceil(duration*10)+1
for f in range(samples):
 at=start+(end-start)*f/(samples-1);scene.frame_set(int(at),subframe=at-int(at));bpy.context.view_layer.update();dep=bpy.context.evaluated_depsgraph_get();frame=[]
 head=position(arm.matrix_world@headbone.head+Vector((0,0,.13)))
 for obj,_,mapping,_,_ in parts:
  e=obj.evaluated_get(dep);m=e.to_mesh();normal=e.matrix_world.to_3x3().inverted().transposed();frame.append([(position(e.matrix_world@m.vertices[ix].co),point((normal@m.vertices[ix].normal).normalized())) for ix in mapping]);e.to_mesh_clear()
 frames.append((head,frame))
with (out/'Geometry.bytes').open('wb') as f:
 def integer(n):f.write(struct.pack('<i',n))
 integer(0x534C4E44);integer(1);integer(len(parts));integer(samples);f.write(struct.pack('<f',duration))
 for obj,material,mapping,uv,indices in parts:
  integer(material);integer(len(mapping));integer(len(indices))
  for u in uv:f.write(struct.pack('<2f',*u))
  for ix in indices:integer(ix)
 for head,frame in frames:
  f.write(struct.pack('<3f',*head))
  for points in frame:
   for p,n in points:
    assert max(abs(v) for v in p)<8
    f.write(struct.pack('<6h',*[round(v*4095.875) for v in p],*[round(max(-1,min(1,v))*32767) for v in n]))
manifest={'source':source.name,'sha256':hashlib.sha256(source.read_bytes()).hexdigest(),'author':'Zeal','sourceUrl':'https://sketchfab.com/3d-models/slenderman-d7e824cab015406f9cba6bf75471c6f1','license':'CC-BY-4.0','clip':'slenderman.mdl/@hand_idle','duration':duration,'frames':samples,'height':2.6,'materials':[m.name for m in materials],'parts':[{'name':o.name,'material':mi,'vertices':len(mp),'triangles':len(ix)//3} for o,mi,mp,uv,ix in parts]}
Path('Tools/Art/slenderman_source.json').write_text(json.dumps(manifest,indent=2)+'\n');print('EXPORTED',manifest,flush=True)
