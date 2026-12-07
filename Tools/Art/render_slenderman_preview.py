"""Render the exported native geometry, not a substitute/procedural character."""
import bpy,struct,math
from pathlib import Path
from mathutils import Vector
root=Path('Assets/Resources/Slenderman');b=(root/'Geometry.bytes').read_bytes();o=0
magic,version,count,frames,duration=struct.unpack_from('<4if',b);o=20;parts=[]
for _ in range(count):
 material,vc,ic=struct.unpack_from('<3i',b,o);o+=12;uv=[struct.unpack_from('<2f',b,o+i*8) for i in range(vc)];o+=vc*8;indices=struct.unpack_from('<'+'i'*ic,b,o);o+=ic*4;parts.append((material,vc,uv,indices))
head=Vector(struct.unpack_from('<3f',b,o));o+=12
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False);materials=[]
for i in range(5):
 mat=bpy.data.materials.new('Surface'+str(i));mat.use_nodes=True;nodes=mat.node_tree.nodes;bs=nodes.get('Principled BSDF');image=nodes.new('ShaderNodeTexImage');image.image=bpy.data.images.load(str((root/('Surface'+str(i)+'.png')).resolve()));mat.node_tree.links.new(image.outputs['Color'],bs.inputs['Base Color']);bs.inputs['Roughness'].default_value=.75;materials.append(mat)
for index,(mi,vc,uv,indices) in enumerate(parts):
 points=[]
 for v in range(vc):
  p=struct.unpack_from('<6h',b,o);o+=12;points.append((p[0]/4095.875,-p[2]/4095.875,p[1]/4095.875))
 m=bpy.data.meshes.new('OriginalPart'+str(index));m.from_pydata(points,[],[indices[i:i+3] for i in range(0,len(indices),3)]);m.update();layer=m.uv_layers.new()
 for poly in m.polygons:
  poly.use_smooth=True
  for li in poly.loop_indices:layer.data[li].uv=uv[m.loops[li].vertex_index]
 m.materials.append(materials[mi]);obj=bpy.data.objects.new(m.name,m);bpy.context.collection.objects.link(obj)
s=bpy.context.scene;s.render.engine='CYCLES';s.cycles.samples=16;s.cycles.use_denoising=False;s.world.color=(.035,.04,.05)
for name,p,power in [('Key',(-2,-3,4),160),('Fill',(2,-2,2),70)]:
 d=bpy.data.lights.new(name,'AREA');d.energy=power;d.size=3;obj=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(obj);obj.location=p;obj.rotation_euler=(Vector((0,0,1.5))-obj.location).to_track_quat('-Z','Y').to_euler()
d=bpy.data.cameras.new('PreviewCamera');obj=bpy.data.objects.new('PreviewCamera',d);bpy.context.collection.objects.link(obj);obj.location=(.3,-5,2.4);obj.rotation_euler=(Vector((0,0,1.4))-obj.location).to_track_quat('-Z','Y').to_euler();d.type='ORTHO';d.ortho_scale=3.4;s.camera=obj;s.render.resolution_x=800;s.render.resolution_y=950;s.render.resolution_percentage=100;s.render.image_settings.file_format='JPEG';s.render.filepath=str(Path('Docs/Previews/Slenderman.jpg').resolve());bpy.ops.render.render(write_still=True)
