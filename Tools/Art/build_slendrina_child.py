"""Build the original crawler mesh. Run with Blender 4.3: blender -b --python this_file.
Only the exported FBX is required by Unity; Blender is not needed on Windows/Mac.
"""
import bpy,math,os,random
from mathutils import Vector
from pathlib import Path
random.seed(381)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
root=Path(os.getcwd());out=root/'Assets/Models/SlendrinaChild/SlendrinaChild.fbx'
work=Path(os.environ.get('SLENDRINA_ART_WORKDIR',str(root/'ArtPreview')));work.mkdir(parents=True,exist_ok=True)
def empty(name,pos=(0,0,0),parent=None):
 o=bpy.data.objects.new(name,None);bpy.context.collection.objects.link(o);o.location=pos;o.parent=parent;return o
model=empty('SlendrinaChild')
headroot=empty('HeadRoot',(0,-.46,1.03),model)
def mat(name,color,rough=.5,emission=False):
 m=bpy.data.materials.new(name);m.diffuse_color=(*color,1);m.use_nodes=True;p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*color,1);p.inputs['Roughness'].default_value=rough
 if emission:p.inputs['Emission Color'].default_value=(*color,1);p.inputs['Emission Strength'].default_value=.6
 return m
skin=mat('ChildSkin',(.28,.30,.28));face=mat('ChildFace',(.43,.39,.35));dark=mat('MouthInterior',(.008,.004,.005));eyes=mat('CloudedEyes',(.85,.88,.79),.25,True);teeth=mat('OldTeeth',(.60,.55,.39),.3)
def sphere(name,p,scale,material,parent=None,segments=24,rings=16):
 bpy.ops.mesh.primitive_uv_sphere_add(segments=segments,ring_count=rings,location=(0,0,0));o=bpy.context.object;o.name=name;o.parent=parent;o.location=p;o.scale=scale;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 if material:o.data.materials.append(material)
 for f in o.data.polygons:f.use_smooth=True
 return o
# Organic torso, neck and shoulders are merged into one continuous surface.
parts=[]
for name,p,s in [('Belly',(0,.03,.45),(.28,.44,.26)),('Chest',(0,-.28,.61),(.28,.29,.25)),('Neck',(0,-.42,.83),(.14,.15,.26)),('LeftShoulder',(-.26,-.25,.69),(.18,.18,.18)),('RightShoulder',(.26,-.25,.69),(.18,.18,.18)),('Pelvis',(0,.36,.54),(.28,.23,.23))]:parts.append(sphere(name,p,s,skin,model))
def merge_remesh(objects,name,voxel):
 bpy.ops.object.select_all(action='DESELECT')
 for o in objects:o.select_set(True)
 bpy.context.view_layer.objects.active=objects[0];bpy.ops.object.join();o=objects[0];o.name=name
 modifier=o.modifiers.new('OrganicMerge','REMESH');modifier.mode='VOXEL';modifier.voxel_size=voxel;modifier.use_smooth_shade=True;bpy.ops.object.modifier_apply(modifier=modifier.name)
 sm=o.modifiers.new('SkinRelax','SMOOTH');sm.factor=.65;sm.iterations=3;bpy.ops.object.modifier_apply(modifier=sm.name)
 for f in o.data.polygons:f.use_smooth=True
 return o
body=merge_remesh(parts,'Torso_Organic',.022)
# Skull, cheeks, brow and nose are a single sculpted volume, not a face card.
parts=[]
for name,p,s in [('Skull',(0,0,.08),(.245,.22,.31)),('JawBase',(0,-.025,-.17),(.185,.17,.14)),('CheekL',(-.145,-.115,-.045),(.11,.105,.12)),('CheekR',(.145,-.115,-.045),(.11,.105,.12)),('NasalBridge',(0,-.205,.02),(.047,.075,.135)),('NoseTip',(0,-.255,-.04),(.073,.065,.05)),('BrowL',(-.115,-.17,.125),(.12,.045,.03)),('BrowR',(.115,-.17,.125),(.12,.045,.03))]:parts.append(sphere(name,p,s,face,headroot,32,24))
head=merge_remesh(parts,'Head_Sculpt',.009)
def cut(p,size,name):
 cutter=sphere(name,p,size,None,headroot,32,24);bpy.context.view_layer.objects.active=head
 mod=head.modifiers.new(name,'BOOLEAN');mod.operation='DIFFERENCE';mod.solver='EXACT';mod.object=cutter;bpy.ops.object.modifier_apply(modifier=mod.name);bpy.data.objects.remove(cutter,do_unlink=True)
cut((-.108,-.205,.075),(.092,.12,.075),'Deep_Eye_Socket_L');cut((.108,-.205,.075),(.092,.12,.075),'Deep_Eye_Socket_R')
cut((0,-.19,-.16),(.115,.17,.115),'Open_Mouth')
for side in [-1,1]:
 sphere('Eye_'+str(side),(side*.108,-.175,.075),(.060,.045,.052),eyes,headroot,24,16)
 sphere('Ear_'+str(side),(side*.242,.0,.015),(.045,.055,.09),face,headroot,20,12)
 sphere('Nostril_'+str(side),(side*.032,-.303,-.065),(.014,.012,.012),dark,headroot,16,10)
sphere('Mouth_Inner',(0,.035,-.16),(.108,.085,.11),dark,headroot,24,16)
jawroot=empty('JawRoot',(0,-.01,-.17),headroot)
sphere('Lower_Jaw',(0,-.055,-.055),(.15,.08,.068),face,jawroot,24,16)
for row in [0,1]:
 for tooth in range(8):
  x=(tooth-3.5)*.023;y=-.225+abs(x)*.13;z=-.09 if row==0 else -.205
  bpy.ops.mesh.primitive_cone_add(vertices=10,radius1=.012 if row else .002,radius2=.002 if row else .012,depth=.047+random.random()*.013)
  o=bpy.context.object;o.name='Tooth';o.parent=headroot if row==0 else jawroot;o.location=(x,y,z) if row==0 else (x,y+.01,z+.17);o.data.materials.append(teeth)
# Spherical UVs on the actual sculpt: the forehead wound and mottling wrap around geometry.
for obj in [head]+[o for o in bpy.data.objects if o.type=='MESH' and o.name.startswith(('Ear_','Lower_Jaw'))]:
 uv=obj.data.uv_layers.new(name='OrganicSkinUV') if not obj.data.uv_layers else obj.data.uv_layers.active
 for poly in obj.data.polygons:
  for li in poly.loop_indices:
   v=obj.data.vertices[obj.data.loops[li].vertex_index].co
   uv.data[li].uv=(.5+math.atan2(v.x,-v.y)/(2*math.pi),.5+math.atan2(v.z,math.sqrt(v.x*v.x+v.y*v.y))/math.pi)
# Separate, tapered flesh segments allow four-legged gait and growth animation in Unity.
def limb_mesh(name):
 verts=[];faces=[];rings=13;sides=12
 for ring in range(rings):
  z=-1+2*ring/(rings-1);radius=.5*(.60+.35*math.sin(math.pi*ring/(rings-1)))
  for side in range(sides):
   a=side*math.pi*2/sides;r=radius*(1+.045*math.sin(side*3+ring*1.7));verts.append((r*math.cos(a),r*math.sin(a),z))
 for ring in range(rings-1):
  for side in range(sides):
   a=ring*sides+side;b=ring*sides+(side+1)%sides;faces.append((a,b,b+sides,a+sides))
 faces.extend([tuple(range(sides-1,-1,-1)),tuple((rings-1)*sides+i for i in range(sides))])
 mesh=bpy.data.meshes.new(name);mesh.from_pydata(verts,[],faces);mesh.materials.append(skin);mesh.update();o=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(o);o.parent=model
 for f in mesh.polygons:f.use_smooth=True
 return o
for i in range(4):
 side=-1 if i<2 else 1;front=i%2==0
 shoulder=Vector((side*.23,-.28 if front else .29,.62));knee=Vector((side*.65,-.36 if front else .48,.95));foot=Vector((side*.91,-.86 if front else .94,.04))
 for tag,a,b,width in [('UpperLimb',shoulder,knee,.13),('LowerLimb',knee,foot,.10)]:
  o=limb_mesh(tag+str(i));o.location=(a+b)/2;o.rotation_euler=(b-a).to_track_quat('Z','Y').to_euler();o.scale=(width,width,(b-a).length/2)
 sphere('Joint'+str(i),knee,(.085,.085,.085),skin,model,20,12)
 handroot=empty('Hand'+str(i),foot,model)
 sphere('Palm'+str(i),(0,-.01,.015),(.065,.095,.035),skin,handroot,20,12)
 for finger in range(4):
  bpy.ops.mesh.primitive_cone_add(vertices=10,radius1=.016,radius2=.005,depth=.14)
  o=bpy.context.object;o.name='Claw';o.parent=handroot;o.location=((finger-1.5)*.026,-.095,.01);o.rotation_euler=(math.pi/2,0,(finger-1.5)*.13);o.data.materials.append(teeth)
# Combine tiny parts per animated parent, reducing render calls on standalone Quest.
def join_parts(objects,name):
 if not objects:return
 bpy.ops.object.select_all(action='DESELECT')
 for o in objects:o.select_set(True)
 bpy.context.view_layer.objects.active=objects[0];bpy.ops.object.join();objects[0].name=name
for owner,name in [(headroot,'ToothUpper'),(jawroot,'ToothLower')]:
 join_parts([o for o in list(bpy.data.objects) if o.parent==owner and o.name.startswith('Tooth')],name)
for i in range(4):
 owner=bpy.data.objects['Hand'+str(i)];join_parts([o for o in list(bpy.data.objects) if o.parent==owner and o.name.startswith('Claw')],'ClawGroup'+str(i))
join_parts([o for o in list(bpy.data.objects) if o.name.startswith('Eye_')],'Eye_Pair')
# Preview uses the same face albedo as the runtime material.
face_image=root/'Assets/EnvironmentDetails/ChildFaceSkin.png'
if face_image.exists():
 texture=face.node_tree.nodes.new('ShaderNodeTexImage');texture.image=bpy.data.images.load(str(face_image));face.node_tree.links.new(texture.outputs['Color'],face.node_tree.nodes.get('Principled BSDF').inputs['Base Color'])
# Calibration markers remove dependence on FBX coordinate conventions in Unity.
empty('ForwardMarker',(0,-1,0),model);empty('UpMarker',(0,0,1),model)
bpy.ops.object.select_all(action='SELECT')
out.parent.mkdir(parents=True,exist_ok=True)
bpy.ops.export_scene.fbx(filepath=str(out),use_selection=True,add_leaf_bones=False,axis_forward='-Z',axis_up='Y',bake_space_transform=True,apply_unit_scale=True,bake_anim=False,object_types={'EMPTY','MESH'},use_mesh_modifiers=True,path_mode='AUTO')
import sys
sys.path.insert(0,str(root/'Tools/Art'))
from export_child_geometry import export_geometry
export_geometry(root/'Assets/Resources/SlendrinaChildGeometry.bytes')
bpy.ops.wm.save_as_mainfile(filepath=str(work/'SlendrinaChild.blend'))
# Preview the actual exported model's authored geometry, using a CPU render.
bpy.ops.object.camera_add(location=(2.5,-3.6,1.9));cam=bpy.context.object;cam.rotation_euler=(Vector((0,-.02,.7))-cam.location).to_track_quat('-Z','Y').to_euler();bpy.context.scene.camera=cam;cam.data.lens=52
for p,power,size in [((2,-3,4),450,4),((-2,1,3),350,3)]:
 bpy.ops.object.light_add(type='AREA',location=p);o=bpy.context.object;o.data.energy=power;o.data.shape='DISK';o.data.size=size;o.rotation_euler=(-o.location).to_track_quat('-Z','Y').to_euler()
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.device='CPU';scene.cycles.samples=16;scene.cycles.use_denoising=False;scene.render.resolution_x=768;scene.render.resolution_y=640;scene.render.resolution_percentage=100;scene.render.film_transparent=True;scene.render.filepath=str(work/'model-preview.png');bpy.ops.render.render(write_still=True)
