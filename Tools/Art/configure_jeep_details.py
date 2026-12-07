"""Native lamp mapping and terrain-blended, prebuilt asphalt for the Jeep route."""
from pathlib import Path
import json,re,uuid
import numpy as np
from PIL import Image

def meta(path,kind,folder=False):
 p=Path(str(path)+'.meta')
 if p.exists():return re.search(r'^guid: (\w+)',p.read_text(),re.M)[1]
 g=uuid.uuid5(uuid.NAMESPACE_URL,'somf/jeep-details/v1/'+str(path)).hex
 p.write_text(f'fileFormatVersion: 2\nguid: {g}\n'+('folderAsset: yes\n' if folder else '')+kind+':\n  externalObjects: {}\n');return g

def configure_lamps(doc):
 names={'headlights':['glass.021__'],'indicators':['glass.018__','glass.027__'],'tails':['glass.028__']}
 lamps={key:[i for i,m in enumerate(doc['materials']) if any(m['name'].startswith(prefix) for prefix in prefixes)] for key,prefixes in names.items()}
 assert all(lamps.values()),lamps
 p=Path('Assets/Resources/SuppliedJeep/LampSurfaces.json');p.write_text(json.dumps(lamps,indent=2)+'\n');meta(p,'TextScriptImporter')
 return lamps

def configure_road():
 root=Path('Assets/Resources/DrivingRoad');root.mkdir(exist_ok=True);meta(root,'DefaultImporter',True)
 p=root/'AsphaltORM.png';Image.fromarray(np.array([[[255,199,0,255]]],dtype=np.uint8)).save(p);orm=meta(p,'TextureImporter')
 s=Path('Assets/Resources/OfficialChild/Atlas.png.meta').read_text();s=re.sub(r'^guid: \w+','guid: '+orm,s,flags=re.M).replace('sRGBTexture: 1','sRGBTexture: 0');Path(str(p)+'.meta').write_text(s)
 s=Path('Assets/Resources/ForestPaving/Surface.mat').read_text().replace('m_Name: Supplied_Forest_Paving','m_Name: Fixed_Broken_Asphalt_Road')
 texture_guids={
  '_PavingBaseMap':re.search(r'^guid: (\w+)',Path('Assets/EnvironmentDetails/WetAsphalt.png.meta').read_text(),re.M)[1],
  '_PavingNormalMap':re.search(r'^guid: (\w+)',Path('Assets/Resources/SuppliedForest/GroundNormal.png.meta').read_text(),re.M)[1],
  '_PavingORMMap':orm}
 for prop,g in texture_guids.items():s=re.sub(r'(- '+prop+r':\n        m_Texture: \{fileID: 2800000, guid: )\w+',lambda m:m[1]+g,s)
 s=s.replace('_PavingNormalScale: 1','_PavingNormalScale: 0.15')
 p=root/'Surface.mat';p.write_text(s);meta(p,'NativeFormatImporter')

if __name__=='__main__':
 print('Lamp source surfaces:',configure_lamps(json.loads(Path('Tools/Art/jeep_source.json').read_text())))
 configure_road();print('Prepared fixed road-end PBR material')
