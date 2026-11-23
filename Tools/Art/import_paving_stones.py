"""Optimize the uploaded flat PBR paving surface, preserving its authored texture mapping.
Usage: python this_file.py /path/to/paving.glb. No GLB plugin is needed in the APK.
"""
from pathlib import Path
import sys,json,struct,hashlib
import numpy as np
p=Path(sys.argv[1]);raw=p.read_bytes();length=struct.unpack_from('<I',raw,12)[0];doc=json.loads(raw[20:20+length]);off=20+length;binary=raw[off+8:];out=Path('Assets/Resources/ForestPaving');out.mkdir(parents=True,exist_ok=True)
def accessor(i):
 a=doc['accessors'][i];view=doc['bufferViews'][a['bufferView']];cols={'VEC3':3,'VEC2':2,'SCALAR':1,'VEC4':4}[a['type']];dt=np.dtype({5126:'<f4',5125:'<u4',5123:'<u2'}[a['componentType']]);return np.ndarray((a['count'],cols),dtype=dt,buffer=binary,offset=view.get('byteOffset',0)+a.get('byteOffset',0),strides=(view.get('byteStride',cols*dt.itemsize),dt.itemsize)).copy()
points=[];source_uv=[];source_triangles=0

def visit(index,parent):
 global source_triangles
 node=doc['nodes'][index];m=parent@np.array(node.get('matrix',np.eye(4).flatten(order='F'))).reshape(4,4,order='F')
 if 'mesh' in node:
  for primitive in doc['meshes'][node['mesh']]['primitives']:
   positions=accessor(primitive['attributes']['POSITION']);w=(m@np.c_[positions,np.ones(len(positions))].T).T[:,:3];w[:,2]*=-1;points.append(w);source_uv.append(accessor(primitive['attributes']['TEXCOORD_0']));source_triangles+=doc['accessors'][primitive['indices']]['count']//3
 for child in node.get('children',[]):visit(child,m)
visit(0,np.eye(4));positions=np.concatenate(points);uv=np.concatenate(source_uv)
assert abs(positions[:,1]).max()<.00001,'Source is not flat; do not simplify away its shape'
assert np.allclose(positions.min(0)[[0,2]],[-3,-3],atol=.00001) and np.allclose(positions.max(0)[[0,2]],[3,3],atol=.00001)
# The source is a coplanar 3x3 tiling. Verify the exact UV equivalence before removing redundant subdivisions.
expected=(positions[:,[0,2]]+3)/2;error=np.max(np.abs((expected-uv+.5)%1-.5));assert error<.00001,error
material=doc['materials'][0];textures={'Albedo':material['pbrMetallicRoughness']['baseColorTexture']['index'],'ORM':material['pbrMetallicRoughness']['metallicRoughnessTexture']['index'],'Normal':material['normalTexture']['index']}
for name,index in textures.items():
 image=doc['images'][doc['textures'][index]['source']];assert image['mimeType']=='image/png';view=doc['bufferViews'][image['bufferView']];start=view.get('byteOffset',0);(out/(name+'.png')).write_bytes(binary[start:start+view['byteLength']])
side=33;vertices=[];indices=[]
for row in range(side):
 for col in range(side):
  x=-3+6*col/(side-1);z=-3+6*row/(side-1);vertices.append((x,0,z,0,1,0,(x+3)/2,(z+3)/2))
for row in range(side-1):
 for col in range(side-1):
  a=row*side+col;indices.extend((a,a+side,a+1,a+1,a+side,a+side+1))
with (out/'Geometry.bytes').open('wb') as f:
 f.write(struct.pack('<4i',0x50564732,1,len(vertices),len(indices)))
 for v in vertices:f.write(struct.pack('<8f',*v))
 for i in indices:f.write(struct.pack('<i',i))
texture_hashes={name:hashlib.sha256((out/(name+'.png')).read_bytes()).hexdigest() for name in textures}
manifest={'textureSHA256':texture_hashes,'source':p.name,'sha256':hashlib.sha256(raw).hexdigest(),'asset':doc['asset']['extras'],'sourceVertices':len(positions),'sourceTriangles':source_triangles,'optimizedVertices':len(vertices),'optimizedTriangles':len(indices)//3,'coplanarHeightError':float(abs(positions[:,1]).max()),'periodicUVError':float(error),'note':'Original coplanar source resampled without losing its surface; source UVs are exactly equivalent modulo seamless repeats; all three embedded PBR images copied unchanged.','patches':[{'name':'Old_House_Path_Remnant','center':[-.15,24],'size':5.2,'yaw':-7,'seed':.7},{'name':'Overgrown_Forest_Path_Remnant','center':[.25,214],'size':5.6,'yaw':11,'seed':2.3}]}
Path('Tools/Art/paving_stones_source.json').write_text(json.dumps(manifest,indent=2)+'\n');print('PAVING',len(positions),'->',len(vertices),'vertices;',len(indices)//3,'triangles; UV error',error)
