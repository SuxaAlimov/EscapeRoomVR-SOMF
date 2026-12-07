"""Authored, articulated clown sculpture; exports native metre-based geometry for Quest/PC/Mac.
Run: blender -b --python Tools/Art/build_pennywise.py
No photograph, face card, Blender runtime, or FBX import is used by the game.
"""
import bpy, math, random, struct, os
from pathlib import Path
from mathutils import Vector
random.seed(881)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
root=Path(os.getcwd());work=Path(os.environ.get('PENNYWISE_ART_WORKDIR','/workspace/work/pennywise-phone'));work.mkdir(parents=True,exist_ok=True)
colors=[(.43,.40,.34),(.012,.008,.009),(.11,.008,.006),(.045,.025,.017),(.68,.37,.025),(.58,.48,.29),(.24,.235,.21),(.25,.23,.19),(.10,.075,.055)]
labels=['Porcelain','Shadow','Rouge','Hair','Amber','Teeth','Suit','Ruff','Crease']
materials=[]
for name,color in zip(labels,colors):
 m=bpy.data.materials.new(name);m.diffuse_color=(*color,1);m.use_nodes=True;p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*color,1);p.inputs['Roughness'].default_value=.72
 n=m.node_tree.nodes.new('ShaderNodeTexNoise');n.inputs['Scale'].default_value=95;n.inputs['Detail'].default_value=3
 bump=m.node_tree.nodes.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.2;bump.inputs['Distance'].default_value=.004;m.node_tree.links.new(n.outputs['Fac'],bump.inputs['Height']);m.node_tree.links.new(bump.outputs['Normal'],p.inputs['Normal'])
 if name=='Amber':p.inputs['Emission Color'].default_value=(.7,.19,.002,1);p.inputs['Emission Strength'].default_value=.6
 materials.append(m)
def empty(name,p=(0,0,0),parent=None):
 o=bpy.data.objects.new(name,None);bpy.context.collection.objects.link(o);o.parent=parent;o.location=p if not parent else Vector(p)-parent.matrix_world.translation;bpy.context.view_layer.update();return o
rig=empty('BodyRoot');head=empty('HeadRoot',(0,0,1.73),rig);jaw=empty('JawRoot',(0,-.015,1.56),head)
larm=empty('LeftArm',(-.285,0,1.32),rig);rarm=empty('RightArm',(.285,0,1.32),rig)
lf=empty('LeftForearm',(-.375,-.015,.98),larm);rf=empty('RightForearm',(.375,-.015,.98),rarm)
groups=[rig,head,jaw,larm,rarm,lf,rf]
def attach(o,p,parent,mat):
 o.parent=parent;o.location=Vector(p)-parent.matrix_world.translation;o.data.materials.clear();o.data.materials.append(materials[mat]);
 for f in o.data.polygons:f.use_smooth=True
 return o
def sphere(name,p,scale,mat,parent=rig,seg=28,rings=18):
 bpy.ops.mesh.primitive_uv_sphere_add(segments=seg,ring_count=rings);o=bpy.context.object;o.name=name;o.scale=scale;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);return attach(o,p,parent,mat)
def tube(name,points,radius,mat,parent=rig,radii=None,res=3):
 c=bpy.data.curves.new(name,'CURVE');c.dimensions='3D';c.resolution_u=5;c.bevel_depth=radius;c.bevel_resolution=res;c.use_fill_caps=True
 s=c.splines.new('BEZIER');s.bezier_points.add(len(points)-1)
 for i,(b,p) in enumerate(zip(s.bezier_points,points)):
  b.co=Vector(p)-parent.matrix_world.translation;b.handle_left_type=b.handle_right_type='AUTO';b.radius=radii[i] if radii else 1
 o=bpy.data.objects.new(name,c);bpy.context.collection.objects.link(o);o.parent=parent;c.materials.append(materials[mat]);bpy.context.view_layer.objects.active=o;o.select_set(True);bpy.ops.object.convert(target='MESH');o.select_set(False);return o
# Unified skull with carved eye sockets, high cheekbones, narrow jaw and a deep mouth.
parts=[]
for name,p,scale in [('Skull',(0,.005,1.79),(.216,.183,.278)),('Chin',(0,-.015,1.542),(.126,.102,.09)),('CheekL',(-.14,-.10,1.654),(.043,.064,.097)),('CheekR',(.14,-.10,1.654),(.043,.064,.097)),('NoseBridge',(0,-.18,1.716),(.028,.043,.096)),('BrowL',(-.10,-.137,1.816),(.082,.032,.023)),('BrowR',(.10,-.137,1.816),(.082,.032,.023))]:parts.append(sphere(name,p,scale,0,head))
bpy.ops.object.select_all(action='DESELECT')
for o in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();skull=parts[0];skull.name='Sculpted_Face'
r=skull.modifiers.new('Continuous_Sculpt','REMESH');r.mode='VOXEL';r.voxel_size=.0055;bpy.ops.object.modifier_apply(modifier=r.name)
r=skull.modifiers.new('Relax','SMOOTH');r.factor=.62;r.iterations=3;bpy.ops.object.modifier_apply(modifier=r.name)
for pos,scale in [((-.09,-.18,1.765),(.074,.10,.052)),((.09,-.18,1.765),(.074,.10,.052)),((0,-.128,1.59),(.112,.14,.106))]:
 cutter=sphere('Cavity',pos,scale,1,head,32,24);bpy.context.view_layer.objects.active=skull;mod=skull.modifiers.new('Carved_Cavity','BOOLEAN');mod.operation='DIFFERENCE';mod.object=cutter;bpy.ops.object.modifier_apply(modifier=mod.name);bpy.data.objects.remove(cutter,do_unlink=True)
# Socket liners, physical eyeballs, golden irises and slit pupils: all solid geometry.
for side in [-1,1]:
 x=side*.09;sphere('Socket_Shadow',(x,-.105,1.765),(.061,.045,.042),1,head)
 sphere('Eyeball',(x,-.145,1.765),(.033,.025,.027),1,head)
 sphere('Golden_Iris',(x,-.172,1.765),(.012,.004,.014),4,head,24,16)
 sphere('Pupil',(x,-.177,1.765),(.004,.002,.01),1,head,20,12)
 sphere('Eye_Glint',(x-.004,-.179,1.771),(.002,.001,.002),0,head,12,8)
 sphere('Ear',(side*.213,.005,1.72),(.032,.04,.072),0,head,20,14)
 sphere('Ear_Recess',(side*.228,-.016,1.72),(.016,.018,.047),8,head,16,12)
 # Raised old clown paint traces follow the cheek, around the eyes and up the forehead.
 tube('Paint_Tear',[(side*.083,-.222,1.603),(side*.147,-.176,1.649),(side*.132,-.178,1.70),(side*.122,-.190,1.755),(side*.119,-.178,1.813),(side*.122,-.144,1.883)],.003,2,head,[.7,1,1,.65,.65,.1])
 tube('Angled_Brow',[(side*.028,-.204,1.81),(side*.075,-.193,1.833),(side*.14,-.158,1.837)],.007,1,head,[.1,1,.1])
 sphere('Nostril',(side*.018,-.23,1.685),(.012,.008,.009),1,head,16,10)
sphere('Dark_Red_Nose',(0,-.222,1.70),(.027,.018,.020),2,head)
sphere('Mouth_Throat',(0,-.075,1.588),(.102,.063,.098),1,head)
sphere('Jaw_Sculpt',(0,-.041,1.51),(.118,.075,.041),0,jaw)
# Asymmetrical smile/lips and two staggered rows of individual teeth.
tube('Upper_Lip',[(-.115,-.147,1.626),(-.067,-.200,1.646),(0,-.218,1.641),(.065,-.200,1.646),(.115,-.147,1.626)],.004,2,head)
tube('Lower_Lip',[(-.10,-.148,1.563),(-.058,-.184,1.528),(0,-.196,1.52),(.06,-.184,1.528),(.10,-.148,1.563)],.004,2,jaw)
for row in range(2):
 for i in range(11):
  x=(i-5)*.0167;z=1.622-abs(x)*.1 if row==0 else 1.543+abs(x)*.08;y=-.194+abs(x)*.45;length=.016+random.random()*.013
  bpy.ops.mesh.primitive_cone_add(vertices=8,radius1=.002 if row==0 else .008,radius2=.008 if row==0 else .002,depth=length)
  o=bpy.context.object;o.name='Pointed_Tooth';attach(o,(x,y,z-length/2 if row==0 else z+length/2),head if row==0 else jaw,5)
# Fine forehead/temple fissures and concentric frown wrinkles, never a flat face texture.
def front(x,z):return .005-.184*math.sqrt(max(.03,1-(x/.22)**2-((z-1.79)/.285)**2))-.002
for i in range(17):
 x=random.uniform(-.17,.17);z=random.uniform(1.87,2.014);pts=[]
 for j in range(4):
  xx=x+random.uniform(-.007,.007);zz=z-j*.012;pts.append((xx,front(xx,zz),zz))
 tube('Porcelain_Fissure',pts,.0009,8,head,res=1)
for z in [1.868,1.888,1.907]:
 pts=[(x,front(x,z),z+abs(x)*.025) for x in [-.11,-.06,0,.06,.11]];tube('Forehead_Fold',pts,.0006,8,head,res=1)
# Swept hair: scalp plus many tapered locks, with an exposed forehead and receding hairline.
sphere('Back_Hair',(0,.065,1.9),(.22,.145,.23),3,head)
for side in [-1,1]:
 for i in range(65):
  q=i/64;z=1.82+q*.24+random.uniform(-.013,.013);x=side*(.17+.03*math.sin(q*math.pi));y=.035+.045*math.cos(i)
  pts=[(x,y-.03,z),(side*(.23+.025*math.sin(i)),y+.01,z+.02),(side*(.29+.05*math.sin(q*math.pi)),y+.07,z-.03),(side*(.30+.035*math.cos(i)),y+.1,z-.10)]
  tube('Swept_Hair_Lock',pts,.005+random.random()*.006,3,head,[.8,1,.65,.02],res=2)
for i in range(13):
 x=(i-6)*.025;tube('Crown_Hair',[(x,.01,2.01),(x*.8,.04,2.08),(x*.7,.12,2.075),(x*.6,.16,1.99)],.009,3,head,[.9,1,.7,.05],res=2)
# Weathered Victorian costume, puffed sleeves, pleated collar and cuffs.
sphere('Clown_Torso',(0,.015,1.12),(.247,.157,.30),6)
sphere('Clown_Waist',(0,.018,.85),(.216,.145,.14),6)
for side in [-1,1]:
 sphere('Baggy_Trouser',(side*.13,.025,.54),(.128,.142,.29),6)
 sphere('Stocking',(side*.13,.005,.22),(.073,.075,.18),7)
 sphere('Pointed_Shoe',(side*.14,-.10,.072),(.104,.218,.074),3)
 arm=larm if side<0 else rarm;fore=lf if side<0 else rf
 sphere('Puffed_Sleeve',(side*.30,0,1.24),(.135,.125,.20),6,arm)
 sphere('Forearm_Sleeve',(side*.375,-.015,.87),(.081,.075,.145),6,fore)
 sphere('Glove_Palm',(side*.375,-.025,.705),(.052,.04,.076),0,fore)
 for finger in range(5):
  x=side*.375+(finger-2)*.019;z=.66+(abs(finger-2))*.013
  tube('Glove_Finger',[(x,-.032,.715),(x,-.038,z),(x,-.074,z-.025)],.010,0,fore,[1,.85,.45],res=2)
 for j in range(7):
  z=.8+j*.044;tube('Sleeve_Seam',[(side*.385,-.084,z),(side*.40,-.080,z+.017),(side*.392,-.074,z+.028)],.003,8,fore,res=1)
# Pleated radial rings are modeled surfaces, not stacked smooth toruses.
def pleat(name,z,radius,depth,folds,mat,parent):
 verts=[];faces=[];steps=folds*4
 for layer in range(2):
  for k in range(steps):
   a=k*2*math.pi/steps;r=.10 if layer==0 else radius*(1+.025*math.sin(a*folds));zz=z+math.sin(a*folds)*depth*(.3 if layer==0 else 1)
   verts.append((r*math.cos(a),r*math.sin(a)*.82,zz))
 for k in range(steps):faces.append((k,(k+1)%steps,(k+1)%steps+steps,k+steps))
 mesh=bpy.data.meshes.new(name);mesh.from_pydata(verts,[],faces);mesh.update();o=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(o);o.parent=parent;o.location=-parent.matrix_world.translation;mesh.materials.append(materials[mat]);return o
for i in range(4):pleat('Pleated_Ruff',1.43+i*.021,.34-i*.027,.022,36,7,rig)
for side,fore in [(-1,lf),(1,rf)]:
 for z in [.76,.78]:
  o=pleat('Pleated_Cuff',0,.095,.012,18,7,fore);o.location=Vector((side*.375,-.015,z))-fore.matrix_world.translation
for z in [.99,1.15,1.31]:
 sphere('Red_Pompom',(0,-.161,z),(.035,.033,.037),2)
 for i in range(8):
  a=i*math.pi/4;sphere('Pompom_Tuft',(.026*math.cos(a),-.173,z+.026*math.sin(a)),(.014,.016,.014),2,seg=12,rings=8)
for side in [-1,1]:
 for i in range(9):
  z=.87+i*.045;x=side*(.17+.02*math.sin(i));tube('Costume_Wrinkle',[(x,-.107,z),(x*.72,-.14,z+.01),(x*.6,-.142,z+.023)],.0025,8,res=1)
# Apply modifiers; combine per pivot/material for a bounded mobile draw-call count.
bpy.context.view_layer.update()
for owner in groups:
 for mi in range(len(materials)):
  objects=[o for o in list(bpy.data.objects) if o.type=='MESH' and o.parent==owner and o.data.materials and o.data.materials[0]==materials[mi]]
  if not objects:continue
  bpy.ops.object.select_all(action='DESELECT')
  for o in objects:o.select_set(True)
  bpy.context.view_layer.objects.active=objects[0];bpy.ops.object.join();o=objects[0];o.name=owner.name+'_'+labels[mi]
  if len(o.data.polygons)>9000:
   d=o.modifiers.new('Quest_Budget','DECIMATE');d.ratio=9000/len(o.data.polygons);bpy.ops.object.modifier_apply(modifier=d.name)
# Export in the same validated native container, explicit world metres and pivot-local vertices.
def unity(v):return (v.x,v.z,-v.y)
meshes=[o for o in bpy.data.objects if o.type=='MESH'];out=root/'Assets/Resources/PennywiseGeometry.bytes';out.parent.mkdir(parents=True,exist_ok=True)
with out.open('wb') as f:
 def integer(x):f.write(struct.pack('<i',x))
 def text(x):b=x.encode();integer(len(b));f.write(b)
 integer(0x48435245);integer(1);f.write(struct.pack('<f',2.15));integer(len(groups))
 for i,g in enumerate(groups):
  parent=groups.index(g.parent) if g.parent in groups else -1;pv=g.matrix_world.translation-(g.parent.matrix_world.translation if parent>=0 else Vector())
  text(g.name);integer(parent);f.write(struct.pack('<3f',*unity(pv)))
 integer(len(meshes));total=0
 for o in meshes:
  mesh=o.data;mesh.calc_loop_triangles();pivot=o.parent.matrix_world.translation;normal=o.matrix_world.to_3x3().inverted().transposed();vertices=[];indices=[];lookup={}
  for tri in mesh.loop_triangles:
   for ix in tri.vertices:
    if ix not in lookup:
     v=o.matrix_world@mesh.vertices[ix].co-pivot;n=(normal@mesh.vertices[ix].normal).normalized();lookup[ix]=len(vertices);vertices.append((*unity(v),*unity(n),.5+math.atan2((o.matrix_world@mesh.vertices[ix].co).x,-(o.matrix_world@mesh.vertices[ix].co).y)/(2*math.pi),(o.matrix_world@mesh.vertices[ix].co).z%1))
    indices.append(lookup[ix])
  text(o.name);integer(groups.index(o.parent));integer(materials.index(o.data.materials[0]));integer(len(vertices));integer(len(indices));total+=len(vertices)
  for v in vertices:f.write(struct.pack('<8f',*v))
  for ix in indices:integer(ix)
print('PENNYWISE EXPORTED',len(meshes),'parts',total,'vertices',out)
bpy.ops.wm.save_as_mainfile(filepath=str(work/'Pennywise.blend'))
# Portrait and full-body review renders.
bpy.context.scene.render.engine='CYCLES';bpy.context.scene.cycles.samples=24;bpy.context.scene.cycles.use_denoising=False
bpy.context.scene.world.color=(.035,.04,.05)
def area(name,p,power,color,size):
 d=bpy.data.lights.new(name,'AREA');d.energy=power;d.color=color;d.shape='DISK';d.size=size;o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o);o.location=p;o.rotation_euler=(Vector((0,0,1.7))-o.location).to_track_quat('-Z','Y').to_euler()
area('Cold_Key',(-1.7,-2.7,3),160,(.60,.73,1),2);area('Rim',(1.2,.8,2.8),250,(.65,.72,1),1);area('Warm_Bounce',(1,-2,1),45,(1,.54,.25),1.2)
d=bpy.data.cameras.new('Preview');camera=bpy.data.objects.new('Preview',d);bpy.context.collection.objects.link(camera);bpy.context.scene.camera=camera
scene=bpy.context.scene;scene.render.resolution_x=900;scene.render.resolution_y=900;scene.render.resolution_percentage=100
for name,p,target,lens in [('portrait',(0,-1.52,1.78),(0,0,1.75),68),('body',(.4,-3.6,1.45),(0,0,1.12),57)]:
 camera.location=p;camera.rotation_euler=(Vector(target)-camera.location).to_track_quat('-Z','Y').to_euler();d.lens=lens;scene.render.filepath=str(work/(name+'.png'));bpy.ops.render.render(write_still=True)
