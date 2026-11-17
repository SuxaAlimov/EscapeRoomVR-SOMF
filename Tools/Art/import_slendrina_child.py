"""Bake the supplied FBX's animation with restrained idle/walk poses to a compact cross-platform vertex cache.
CHILD_SOURCE_DIR must contain the extracted FBX/PNG files. No Blender or FBX importer needed at runtime.
The supplied FBX has nested unit scales; evaluating its modifier stack preserves the source animation.
"""
import bpy,math,struct,os
from pathlib import Path
from mathutils import Vector
work=Path(os.environ.get('CHILD_SOURCE_DIR','/workspace/work/upper-floor/child'));root=Path.cwd();out=root/'Assets/Resources/SlendrinaChildOfficial.bytes'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False);bpy.ops.import_scene.fbx(filepath=str(next(work.glob('*.fbx'))))
arm=next(o for o in bpy.data.objects if o.type=='ARMATURE');body=bpy.data.objects['Baby'];scene=bpy.context.scene;fps=scene.render.fps/scene.render.fps_base
for image in bpy.data.images:
 p=work/Path(image.filepath.replace('\\','/')).name
 if p.exists():image.filepath=str(p);image.reload()
# Body only: the supplied seasonal Santa hat is a separate object, not part of the horror character.
for o in bpy.data.objects:
 if o.type=='MESH' and o!=body:o.hide_render=True
labels=['Bip01 Head','Bip01 Head','Bip01 L Hand','Bip01 L Foot','Bip01 R Hand','Bip01 R Foot']
group_indices={g.name:g.index for g in body.vertex_groups}
def influence(v,name):
 return next((g.weight for g in v.groups if g.group==group_indices.get(name,-999)),0)
weights=[[influence(v,label) for v in body.data.vertices] for label in labels]
headweights=weights[0]
rest_pose={}
def evaluate(action,frame):
 arm.animation_data.action=action;scene.frame_set(int(frame),subframe=frame-int(frame));bpy.context.view_layer.update()
 # The source look-around and crawl have metres of lateral head/limb swing after scaling.
 # Keep the reference body pose and retain only bounded rotations on the real limb bones.
 if rest_pose and any('|'+name+'|' in action.name for name in ('idle','walk')):
  moving='|walk|' in action.name
  animated={b.name:b.matrix_basis.copy() for b in arm.pose.bones}
  arm.animation_data.action=None
  limits={'UpperArm':3,'Forearm':5,'Hand':2,'Thigh':3,'Calf':5,'Foot':2}
  for bone in arm.pose.bones:
   baseline=rest_pose[bone.name];bone.matrix_basis=baseline.copy()
   limit=next((angle for label,angle in limits.items() if bone.name.endswith(' '+label)),0) if moving else 0
   if limit:
    initial=baseline.to_quaternion();desired=animated[bone.name].to_quaternion()
    angle=initial.rotation_difference(desired).angle
    rotation=initial.slerp(desired,min(1,math.radians(limit)/max(.00001,angle)))
    bone.rotation_mode='QUATERNION';bone.rotation_quaternion=rotation
  bpy.context.view_layer.update()
 dep=bpy.context.evaluated_depsgraph_get();o=body.evaluated_get(dep);mesh=o.to_mesh();matrix=o.matrix_world.copy();normal=matrix.to_3x3().inverted().transposed()
 p=[matrix@v.co for v in mesh.vertices];n=[(normal@v.normal).normalized() for v in mesh.vertices]
 result=(p,n,mesh.copy());o.to_mesh_clear();return result
idle=next(a for a in bpy.data.actions if '|idle|' in a.name);p,n,mesh=evaluate(idle,idle.frame_range[0]);low=min(v.z for v in p);high=max(v.z for v in p);scale=1.4/(high-low)
rest_pose={bone.name:bone.matrix_basis.copy() for bone in arm.pose.bones}
# Stable UV seam split topology. Evaluated mesh indices remain constant across all source clips.
mesh.calc_loop_triangles();uv=mesh.uv_layers.active;lookup={};mapping=[];tex=[];indices=[]
for tri in mesh.loop_triangles:
 for li in tri.loops:
  ix=mesh.loops[li].vertex_index;t=tuple(uv.data[li].uv);key=(ix,round(t[0],6),round(t[1],6))
  if key not in lookup:lookup[key]=len(mapping);mapping.append(ix);tex.append(t)
  indices.append(lookup[key])
base_center=Vector(((min(v.x for v in p)+max(v.x for v in p))*.5,(min(v.y for v in p)+max(v.y for v in p))*.5,0))
print('CACHE',len(mapping),'vertices',len(indices)//3,'triangles','FPS',fps,'base scale',scale,flush=True)
def convert(v,center):return ((v.x-center.x)*scale,(v.z-center.z)*scale,-(v.y-center.y)*scale)
def anchor(points,w):
 total=sum(w)
 if total<.001:return sum(points,Vector())/len(points)
 return sum((p*g for p,g in zip(points,w)),Vector())/total
clips=[]
for name in ['idle','walk','attack','eat','deadelec']:
 action=next(a for a in bpy.data.actions if '|'+name+'|' in a.name);begin,end=action.frame_range;duration=(end-begin)/fps;samples=max(2,math.ceil(duration*(12 if name=='idle' else 20))+1);frames=[]
 for sample in range(samples):
  at=begin+(end-begin)*sample/(samples-1);points,normals,temp=evaluate(action,at);bpy.data.meshes.remove(temp)
  # Remove horizontal root drift and ground each pose; the gameplay motor owns movement.
  center=Vector((base_center.x,base_center.y,min(v.z for v in points)))
  positions=[convert(v,center) for v in points];norms=[(v.x,v.z,-v.y) for v in normals]
  anchors=[convert(anchor(points,w),center) for w in weights]
  # A mouth proxy on the front of the real head, used by the existing eating/capture camera.
  anchors[1]=(anchors[0][0],anchors[0][1]-.04,anchors[0][2]+.12)
  frames.append((positions,norms,anchors))
 clips.append((name,duration,frames));print('CLIP',name,duration,samples,flush=True)
out.parent.mkdir(parents=True,exist_ok=True)
with out.open('wb') as f:
 def integer(n):f.write(struct.pack('<i',n))
 def text(s):b=s.encode();integer(len(b));f.write(b)
 integer(0x32434353);integer(1);integer(len(mapping));integer(len(indices))
 for uv in tex:f.write(struct.pack('<2f',*uv))
 for i in indices:integer(i)
 for ix in mapping:f.write(bytes([max(0,min(255,round(headweights[ix]*255)))]))
 integer(len(clips))
 for name,duration,frames in clips:
  text(name);f.write(struct.pack('<f',duration));integer(len(frames))
  for points,norms,anchors in frames:
   for a in anchors:f.write(struct.pack('<3f',*a))
   for ix in mapping:
    p=points[ix];n=norms[ix];assert max(abs(v) for v in p)<8
    f.write(struct.pack('<6h',*[round(max(-32767,min(32767,v*4095.875))) for v in p],*[round(max(-1,min(1,v))*32767) for v in n]))
print('EXPORTED',out,out.stat().st_size,flush=True)
# Reference preview of the actual evaluated idle pose, using the supplied atlas.
p,n,temp=evaluate(idle,idle.frame_range[0]);bpy.data.meshes.remove(temp)
for o in list(bpy.data.objects):bpy.data.objects.remove(o,do_unlink=True)
m=bpy.data.meshes.new('Official_Child_Preview');points=[convert(v,Vector((base_center.x,base_center.y,min(x.z for x in p)))) for v in p];m.from_pydata([(points[i][0],-points[i][2],points[i][1]) for i in mapping],[],[indices[i:i+3] for i in range(0,len(indices),3)]);uv=m.uv_layers.new(name='AtlasUV')
for poly in m.polygons:
 poly.use_smooth=True
 for li in poly.loop_indices:uv.data[li].uv=tex[m.loops[li].vertex_index]
o=bpy.data.objects.new('Official_Child',m);bpy.context.collection.objects.link(o);mat=bpy.data.materials.new('Atlas');mat.use_nodes=True;bs=mat.node_tree.nodes.get('Principled BSDF');im=mat.node_tree.nodes.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(work/'TextureAtlasBabyPainted.png'));mat.node_tree.links.new(im.outputs['Color'],bs.inputs['Base Color']);bs.inputs['Roughness'].default_value=.7;m.materials.append(mat)
scene.render.engine='CYCLES';scene.cycles.samples=20;scene.cycles.use_denoising=False;scene.world.color=(.1,.1,.1)
for name,p in [('Key',(-2,-3,4)),('Fill',(2,-2,2))]:
 d=bpy.data.lights.new(name,'AREA');d.energy=180;d.size=3;o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o);o.location=p;o.rotation_euler=(Vector((0,0,.7))-o.location).to_track_quat('-Z','Y').to_euler()
d=bpy.data.cameras.new('Camera');o=bpy.data.objects.new('Camera',d);bpy.context.collection.objects.link(o);o.location=(2,-4,2.3);o.rotation_euler=(Vector((0,0,.7))-o.location).to_track_quat('-Z','Y').to_euler();d.type='ORTHO';d.ortho_scale=3.6;scene.camera=o
scene.render.resolution_x=1000;scene.render.resolution_y=800;scene.render.resolution_percentage=100;scene.render.filepath=str(work/'official-child.png');bpy.ops.render.render(write_still=True)
