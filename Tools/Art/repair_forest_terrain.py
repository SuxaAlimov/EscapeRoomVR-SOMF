"""Replace the imported terrain's irregular outline with a watertight rectangular height field.
Keep original terrain UVs by interpolation; preserve all tree/undergrowth bytes unchanged.
Called by the GLB importer and usable once on an existing native forest cache.
"""
from pathlib import Path
import struct,json
import numpy as np
from scipy.interpolate import LinearNDInterpolator,NearestNDInterpolator

def repair_cache(path,manifest_path=None):
 path=Path(path);raw=path.read_bytes();magic,version,res=struct.unpack_from('<iii',raw);assert (magic,version)==(0x32545346,1)
 heights=np.frombuffer(raw,dtype='<f4',count=res*res,offset=12).reshape(res,res)
 start=12+res*res*4;vc,ic=struct.unpack_from('<ii',raw,start)
 original=np.frombuffer(raw,dtype='<f4',count=vc*8,offset=start+8).reshape(vc,8)
 end=start+8+vc*32+ic*4
 if vc==65*65 and np.isclose(np.ptp(original[:,0]),80):return
 uv_sampler=LinearNDInterpolator(original[:,[0,2]],original[:,6:8]);nearest=NearestNDInterpolator(original[:,[0,2]],original[:,6:8])
 vertices=[]
 for row in range(65):
  z=row*76/64
  for col in range(65):
   x=-40+col*80/64;u=np.clip((x+38)/76,0,1)*(res-1);v=z/76*(res-1)
   a,b=int(u),int(v);c,d=min(a+1,res-1),min(b+1,res-1)
   y=((heights[b,a]*(1-u+a)+heights[b,c]*(u-a))*(1-v+b)+(heights[d,a]*(1-u+a)+heights[d,c]*(u-a))*(v-b))
   uv=np.asarray(uv_sampler(x,z)).reshape(2)
   if not np.isfinite(uv).all():uv=np.asarray(nearest(x,z)).reshape(2)
   vertices.append((x,float(y),z,0,1,0,float(uv[0]),float(uv[1])))
 triangles=[]
 for row in range(64):
  for col in range(64):
   a=row*65+col;triangles.extend((a,a+65,a+1,a+1,a+65,a+66))
 encoded=struct.pack('<ii',len(vertices),len(triangles))+np.asarray(vertices,dtype='<f4').tobytes()+np.asarray(triangles,dtype='<i4').tobytes()
 path.write_bytes(raw[:start]+encoded+raw[end:])
 if manifest_path:
  manifest_path=Path(manifest_path);report=json.loads(manifest_path.read_text());report.update(terrainGrid=65,terrainWidth=80,terrainRectangular=True);manifest_path.write_text(json.dumps(report,indent=2))
 print('Repaired terrain: 65x65 rectangular grid, 80x76m, 8192 upward triangles; source UVs interpolated; vegetation unchanged')

if __name__=='__main__':repair_cache('Assets/Resources/SuppliedForest/Geometry.bytes','Tools/Art/supplied_forest_manifest.json')
