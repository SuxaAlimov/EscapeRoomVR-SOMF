"""Combine supplied static GLBs into UV-preserving, skinned native meshes for PC/Quest.
Usage: PENNYWISE_SOURCE_DIR=/path/to/extracted/parts blender -b --python this_file.
Expected suit.glb, hair.glb, roar.glb, legacy.bytes (previous authored head fallback).
The first supplied head archive exceeded the transfer limit; replace fallback when received.
"""
import bpy,struct,math,os,json
from pathlib import Path
from mathutils import Vector
source=Path(os.environ.get('PENNYWISE_SOURCE_DIR','/workspace/work/pennywise-import'));root=Path.cwd();output=root/'Assets/Resources'
def clear():
 bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
def load(label,height,center):
 clear();bpy.ops.import_scene.gltf(filepath=str(source/(label+'.glb')))
 obj=next(o for o in bpy.context.scene.objects if o.type=='MESH')
 bpy.context.view_layer.objects.active=obj;obj.select_set(True);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 vertices=[obj.matrix_world@v.co for v in obj.data.vertices];lo=Vector([min(v[j] for v in vertices) for j in range(3)]);hi=Vector([max(v[j] for v in vertices) for j in range(3)]);middle=(lo+hi)/2;scale=height/(hi.z-lo.z)
 for v in obj.data.vertices:v.co=(obj.matrix_world@v.co-middle)*scale+Vector(center)
 obj.matrix_world.identity()
 if label=='suit':
  d=obj.modifiers.new('Quest_Costume_Budget','DECIMATE');d.ratio=min(1,64000/len(obj.data.polygons));bpy.ops.object.modifier_apply(modifier=d.name)
 # Export split UV vertices; the photographic cloth/face texture remains bound to its true surface.
 mesh=obj.data;mesh.calc_loop_triangles();uv=mesh.uv_layers.active;vertices=[];indices=[];lookup={}
 for triangle in mesh.loop_triangles:
  for li in triangle.loops:
   ix=mesh.loops[li].vertex_index;v=mesh.vertices[ix];tex=tuple(uv.data[li].uv);key=(ix,round(tex[0],7),round(tex[1],7))
   if key not in lookup:
    lookup[key]=len(vertices);p=v.co;n=v.normal;vertices.append([p.x,p.z,-p.y,n.x,n.z,-n.y,*tex])
   indices.append(lookup[key])
 print('OPTIMIZED',label,len(vertices),'vertices',len(indices)//3,'triangles',flush=True)
 return vertices,indices
suit=load('suit',1.65,(0,0,.825));hair=load('hair',.42,(0,.012,1.94));roar=load('roar',.54,(0,0,1.86))
def legacy_head():
 f=(source/'legacy.bytes').open('rb')
 def integer():return struct.unpack('<i',f.read(4))[0]
 def text():return f.read(integer()).decode()
 def vec():return struct.unpack('<3f',f.read(12))
 assert integer()==0x48435245 and integer()==1;f.read(4);groups=[]
 for _ in range(integer()):
  name=text();parent=integer();p=vec();groups.append(tuple(p[j]+(groups[parent][j] if parent>=0 else 0) for j in range(3)))
 parts=[]
 for _ in range(integer()):
  name=text();group=integer();material=integer();vc=integer();ic=integer();vertices=[list(struct.unpack('<8f',f.read(32))) for _ in range(vc)];indices=[integer() for _ in range(ic)]
  if group not in [1,2]:continue
  for v in vertices:
   for j in range(3):v[j]+=groups[group][j]
   v[1]+=.14
  parts.append((name,material,vertices,indices,group))
 return parts
legacy=legacy_head()
groups=[('BodyRoot',-1,(0,0,0)),('HeadRoot',0,(0,1.87,0)),('JawRoot',1,(0,1.70,.015)),('LeftArm',0,(-.255,1.38,0)),('RightArm',0,(.255,1.38,0)),('LeftForearm',3,(-.37,1.04,.01)),('RightForearm',4,(.37,1.04,.01)),('LeftLeg',0,(-.14,.78,0)),('RightLeg',0,(.14,.78,0)),('LeftShin',7,(-.14,.39,.01)),('RightShin',8,(.14,.39,.01))]
def smooth(a,b,x):
 t=max(0,min(1,(x-a)/(b-a)));return t*t*(3-2*t)
def weights(v,kind,legacygroup=1):
 x,y,z=v[:3]
 if kind=='legacy':return [(legacygroup,1)]
 if kind=='hair':return [(1,1)]
 if kind=='neck':
  head=smooth(1.54,1.70,y);return [(0,1-head),(1,head)]
 if kind=='roar':
  jaw=1-smooth(1.71,1.87,y);return [(1,1-jaw),(2,jaw)]
 # Skin arms from the original hanging rest pose; smooth transitions preserve continuous sleeves.
 threshold=.205 if y>1.3 else .24 if y>1.05 else .30
 arm=smooth(threshold,threshold+.065,abs(x))*smooth(.55,.72,y)
 if arm>.001:
  upper=3 if x<0 else 4;fore=5 if x<0 else 6;f=1-smooth(1.00,1.14,y)
  return [(0,1-arm),(upper,arm*(1-f)),(fore,arm*f)]
 leg=(1-smooth(.67,.81,y))*smooth(.015,.065,abs(x));upper=7 if x<0 else 8;shin=9 if x<0 else 10;lower=1-smooth(.34,.47,y)
 return [(0,1-leg),(upper,leg*(1-lower)),(shin,leg*lower)]
def export(name,parts,boiler=False):
 with (output/(name+'.bytes')).open('wb') as f:
  def integer(v):f.write(struct.pack('<i',v))
  def text(v):b=v.encode();integer(len(b));f.write(b)
  integer(0x48435245);integer(2);f.write(struct.pack('<f',2.30 if not boiler else 2.22));integer(len(groups))
  for label,parent,pivot in groups:
   p=list(pivot)
   if boiler and label=='HeadRoot':p[1]=1.86
   if boiler and label=='JawRoot':p[1]=1.75
   # Parent pivots use the same variant-specific values.
   pp=list(groups[parent][2]) if parent>=0 else [0,0,0]
   if boiler and parent==1:pp[1]=1.86
   text(label);integer(parent);f.write(struct.pack('<3f',*[p[j]-pp[j] for j in range(3)]))
  integer(len(parts))
  for label,material,vertices,indices,kind,group in parts:
   text(label);integer(0);integer(material);integer(len(vertices));integer(len(indices))
   for v in vertices:
    f.write(struct.pack('<8f',*v));w=[(i,g) for i,g in weights(v,kind,group) if g>.00001];total=sum(g for _,g in w);w=[(i,g/total) for i,g in w];w +=[(0,0)]*(4-len(w))
    f.write(struct.pack('<4i',*[i for i,_ in w]));f.write(struct.pack('<4f',*[g for _,g in w]))
   for ix in indices:integer(ix)
 print('SKINNED EXPORT',name,len(parts),'parts',flush=True)
# A small continuous neck joins the separate head and collar; it bends with the head bone.
neckV=[];neckT=[]
for ring in range(5):
 y=1.50+ring*.055;r=.057-ring*.003
 for i in range(20):
  a=i*math.pi*2/20;neckV.append([math.cos(a)*r,y,-.025+math.sin(a)*r,math.cos(a),0,math.sin(a),i/20,ring/4])
for ring in range(4):
 for i in range(20):
  a=ring*20+i;b=ring*20+(i+1)%20;neckT.extend([a,b,a+20,b,b+20,a+20])
neck=('Fitted_Neck',0,neckV,neckT,'neck',0)
phone=[('Uploaded_Costume',9,*suit,'suit',0),neck]+[(name,mat,v,t,'legacy',g) for name,mat,v,t,g in legacy]
boiler=[('Uploaded_Costume',9,*suit,'suit',0),('Uploaded_Roaring_Head',10,*roar,'roar',1),('Uploaded_Chapter2_Hair',11,*hair,'hair',1),neck]
export('PennywiseGeometry',phone);export('PennywiseBoilerGeometry',boiler,True)
# Assembly preview built from the exported materials and true mesh UVs.
clear()
materials=[]
for label in ['suit','roar','hair']:
 bpy.ops.import_scene.gltf(filepath=str(source/(label+'.glb')));obj=next(o for o in bpy.context.selected_objects if o.type=='MESH');materials.append(obj.data.materials[0]);bpy.data.objects.remove(obj,do_unlink=True)
for label,mat,vertices,indices,_,_ in boiler:
 mesh=bpy.data.meshes.new(label);mesh.from_pydata([(v[0],-v[2],v[1]) for v in vertices],[],[indices[i:i+3] for i in range(0,len(indices),3)]);mesh.update();uv=mesh.uv_layers.new(name='ImportedUV')
 for poly in mesh.polygons:
  poly.use_smooth=True
  for li in poly.loop_indices:uv.data[li].uv=vertices[mesh.loops[li].vertex_index][6:8]
 skin=bpy.data.materials.get('Preview_Neck') or bpy.data.materials.new('Preview_Neck');skin.diffuse_color=(.43,.40,.34,1);mesh.materials.append(materials[mat-9] if mat>=9 else skin);o=bpy.data.objects.new(label,mesh);bpy.context.collection.objects.link(o)
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=20;scene.cycles.use_denoising=False;scene.world.color=(.08,.08,.08)
for name,p,power in [('Key',(-2,-3,3),180),('Fill',(2,-1,2),70)]:
 d=bpy.data.lights.new(name,'AREA');d.energy=power;d.size=2;o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o);o.location=p;o.rotation_euler=(Vector((0,0,1.5))-o.location).to_track_quat('-Z','Y').to_euler()
d=bpy.data.cameras.new('Camera');o=bpy.data.objects.new('Camera',d);bpy.context.collection.objects.link(o);o.location=(.35,-3.5,1.8);o.rotation_euler=(Vector((0,0,1.15))-o.location).to_track_quat('-Z','Y').to_euler();d.lens=55;scene.camera=o
scene.render.resolution_x=850;scene.render.resolution_y=1000;scene.render.resolution_percentage=100;scene.render.filepath=str(source/'boiler-assembled.png');bpy.ops.render.render(write_still=True)
