"""Prepare static, scene-derived LDR cubemap panoramas with Blender (no runtime capture).
Run export_floor_capture_scene.py first, then blender -b --python this file.
Unity can optionally rebake the same probes using Escape Room/Refresh floor reflections.
"""
import bpy,json,math,os
from pathlib import Path
from mathutils import Vector,Matrix
root=Path('Assets/EnvironmentDetails/InteriorFloors');source=json.loads(Path('/tmp/interior_floor_capture.json').read_text());layout=json.loads(Path('Tools/Level/floor_surface_layout.json').read_text())
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
C=Matrix(((1,0,0,0),(0,0,-1,0),(0,1,0,0),(0,0,0,1)));ci=C.inverted();materials={}
for key,mat in source['materials'].items():
 m=bpy.data.materials.new(mat['name']);m.use_nodes=True;n=m.node_tree.nodes;links=m.node_tree.links;bs=n.get('Principled BSDF');bs.inputs['Base Color'].default_value=mat['color'];bs.inputs['Roughness'].default_value=max(.20,1-mat['smoothness']);bs.inputs['Specular IOR Level'].default_value=.30
 ambient=n.new('ShaderNodeMixRGB');ambient.blend_type='MULTIPLY';ambient.inputs[0].default_value=1;ambient.inputs[1].default_value=mat['color'];ambient.inputs[2].default_value=(.055,.068,.088,1);links.new(ambient.outputs[0],bs.inputs['Emission Color']);bs.inputs['Emission Strength'].default_value=1
 if mat['texture']:
  tex=n.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(str(Path(mat['texture']).resolve()),check_existing=True);tex.extension='REPEAT';tc=n.new('ShaderNodeTexCoord');mapping=n.new('ShaderNodeVectorMath');mapping.operation='MULTIPLY';mapping.inputs[1].default_value=(*mat['tiling'],1);links.new(tc.outputs['UV'],mapping.inputs[0]);links.new(mapping.outputs[0],tex.inputs['Vector']);links.new(tex.outputs['Color'],bs.inputs['Base Color']);links.new(tex.outputs['Color'],ambient.inputs[1])
  if mat['floor']:
   normal=n.new('ShaderNodeTexImage');normal.image=bpy.data.images.load(str((root/'OakNormal.png').resolve()));normal.image.colorspace_settings.name='Non-Color';normal.extension='REPEAT';links.new(mapping.outputs[0],normal.inputs['Vector']);nm=n.new('ShaderNodeNormalMap');nm.inputs['Strength'].default_value=2;links.new(normal.outputs['Color'],nm.inputs['Color']);links.new(nm.outputs['Normal'],bs.inputs['Normal'])
   gloss=n.new('ShaderNodeTexImage');gloss.image=bpy.data.images.load(str((root/'OakSpecular.png').resolve()));gloss.extension='REPEAT';links.new(mapping.outputs[0],gloss.inputs['Vector']);mul=n.new('ShaderNodeMath');mul.operation='MULTIPLY';mul.inputs[1].default_value=.761;links.new(gloss.outputs['Alpha'],mul.inputs[0]);inv=n.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;links.new(mul.outputs[0],inv.inputs[1]);links.new(inv.outputs[0],bs.inputs['Roughness'])
 materials[key]=m
# Static primitive geometry is combined by material; no monsters or player are captured.
prototypes={}
for primitive in [10202,10206,10207,10208,10210]:
 if primitive==10202:bpy.ops.mesh.primitive_cube_add(size=1)
 elif primitive==10206:bpy.ops.mesh.primitive_cylinder_add(vertices=16,radius=.5,depth=2)
 elif primitive in [10207,10208]:bpy.ops.mesh.primitive_uv_sphere_add(segments=12,ring_count=8,radius=.5)
 else:bpy.ops.mesh.primitive_plane_add(size=1)
 o=bpy.context.object;mesh=o.data;mesh.calc_loop_triangles();prototypes[primitive]=([(ci@v.co.to_4d()).to_3d() for v in mesh.vertices],[(tuple(t.vertices),[tuple(mesh.uv_layers.active.data[li].uv) for li in t.loops]) for t in mesh.loop_triangles]);bpy.data.objects.remove(o,do_unlink=True)
batches={k:([],[],[]) for k in materials}
for obj in source['objects']:
 vertices,triangles,uvs=batches[obj['material']];m=Matrix(obj['matrix']);points,faces=prototypes[obj['primitive']];start=len(vertices)
 for p in points:vertices.append(tuple((C@(m@p.to_4d())).to_3d()))
 for face,uv in faces:
  triangles.append(tuple(start+i for i in face))
  for i,t in zip(face,uv):
   if source['materials'][obj['material']]['floor']:
    wp=m@points[i].to_4d();uvs.append((wp.x/6,wp.z/6))
   else:uvs.append(t)
for key,(points,faces,uvs) in batches.items():
 if not points:continue
 mesh=bpy.data.meshes.new(key);mesh.from_pydata(points,[],faces);mesh.update();uv=mesh.uv_layers.new()
 for i,t in enumerate(uvs):uv.data[i].uv=t
 mesh.materials.append(materials[key]);obj=bpy.data.objects.new(key,mesh);bpy.context.collection.objects.link(obj)
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=4;scene.cycles.use_denoising=False;scene.cycles.max_bounces=2;scene.cycles.diffuse_bounces=1;scene.cycles.glossy_bounces=1;scene.world.color=(.007,.01,.015);scene.view_settings.view_transform='Standard';scene.render.image_settings.file_format='PNG';scene.render.image_settings.color_mode='RGB';scene.render.image_settings.color_depth='8';scene.render.resolution_percentage=100
for light in source['lights']:
 m=Matrix(light['matrix']);pos=(C@m.translation.to_4d()).to_3d();forward=(C.to_3x3()@m.to_3x3()@Vector((0,0,1))).normalized();kind='SUN' if light['type']==1 else 'SPOT' if light['type']==0 else 'POINT';d=bpy.data.lights.new(light['name'],kind);d.color=light['color'];d.energy=light['intensity']*(1 if kind=='SUN' else 8);obj=bpy.data.objects.new(d.name,d);bpy.context.collection.objects.link(obj);obj.location=pos;obj.rotation_euler=forward.to_track_quat('-Z','Y').to_euler()
d=bpy.data.cameras.new('ReflectionCapture');camera=bpy.data.objects.new(d.name,d);bpy.context.collection.objects.link(camera);scene.camera=camera;d.type='PANO'
if hasattr(d,'panorama_type'):d.panorama_type='EQUIRECTANGULAR'
else:d.cycles.panorama_type='EQUIRECTANGULAR'
camera.rotation_euler=Vector((0,-1,0)).to_track_quat('-Z','Y').to_euler();scene.render.resolution_x=512;scene.render.resolution_y=256
for index,probe in enumerate(layout['probes']):
 path=root/'Reflections'/(probe['name']+'.png')
 if path.exists() and os.environ.get('REBAKE_FLOORS')!='1':continue
 camera.location=(C@Vector((*probe['position'],1))).to_3d();scene.render.filepath=str(path.resolve());bpy.ops.render.render(write_still=True);print('CAPTURED',index+1,len(layout['probes']),probe['name'],flush=True)
