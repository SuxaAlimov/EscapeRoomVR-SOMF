"""Export authored Blender coordinates as explicit metre-based Unity mesh data.
Called by build_slendrina_child.py; .bytes needs no FBX importer or Blender at runtime.
"""
import bpy,struct,math
from pathlib import Path
from mathutils import Vector

def export_geometry(output):
    objects=bpy.data.objects
    def unity(p):return (p.x,p.z,-p.y)
    groups=[('BodyRoot',-1,Vector((0,0,0))),('HeadRoot',0,objects['HeadRoot'].matrix_world.translation.copy()),('JawRoot',1,objects['JawRoot'].matrix_world.translation.copy())]
    groups += [('Hand'+str(i),0,objects['Hand'+str(i)].matrix_world.translation.copy()) for i in range(4)]
    groups += [('Joint'+str(i),0,objects['Joint'+str(i)].matrix_world.translation.copy()) for i in range(4)]
    group_names={n:i for i,(n,_,_) in enumerate(groups)}
    parts=[];all_points=[]
    for obj in objects:
        if obj.type!='MESH' or obj.name.startswith(('UpperLimb','LowerLimb')):continue
        group=0;parent=obj
        while parent:
            if parent.name in group_names:group=group_names[parent.name];break
            parent=parent.parent
        mesh=obj.data;mesh.calc_loop_triangles();normal_matrix=obj.matrix_world.to_3x3().inverted().transposed();pivot=groups[group][2]
        vertices=[];triangles=[];lookup={};uv=mesh.uv_layers.active
        for triangle in mesh.loop_triangles:
            for loop_index in triangle.loops:
                index=mesh.loops[loop_index].vertex_index;vertex=mesh.vertices[index]
                world=obj.matrix_world@vertex.co;all_points.append(unity(world))
                normal=normal_matrix@vertex.normal;normal.normalize()
                tex=tuple(uv.data[loop_index].uv) if uv else (0.,0.)
                key=(index,round(tex[0],6),round(tex[1],6))
                if key not in lookup:
                    lookup[key]=len(vertices);vertices.append((*unity(world-pivot),*unity(normal),*tex))
                triangles.append(lookup[key])
        name=obj.name
        material=2 if name.startswith('Eye_') else 3 if name.startswith(('Mouth_','Nostril_')) else 4 if name.startswith(('Tooth','Claw')) else 1 if name.startswith(('Head_Sculpt','Ear_','Lower_Jaw')) else 0
        parts.append((name,group,material,vertices,triangles))
    low=min(v[1] for v in all_points);height=max(v[1] for v in all_points)-low
    output=Path(output);output.parent.mkdir(parents=True,exist_ok=True)
    with output.open('wb') as f:
        def integer(n):f.write(struct.pack('<i',n))
        def text(s):b=s.encode('utf8');integer(len(b));f.write(b)
        integer(0x48435245);integer(1);f.write(struct.pack('<f',height));integer(len(groups))
        for name,parent,pivot in groups:
            text(name);integer(parent)
            local=pivot-groups[parent][2] if parent>=0 else Vector((0,0,0))
            p=list(unity(local))
            if parent<0:p[1]=-low
            f.write(struct.pack('<3f',*p))
        integer(len(parts))
        for name,group,material,vertices,indices in parts:
            text(name);integer(group);integer(material);integer(len(vertices));integer(len(indices))
            for vertex in vertices:f.write(struct.pack('<8f',*vertex))
            for index in indices:integer(index)
    print('Geometry export:',len(parts),'meshes, height',height,'metres;',output)
