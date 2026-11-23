using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public class JeepBuildValidation : IPreprocessBuildWithReport
{
    public int callbackOrder=>22;
    [MenuItem("Escape Room/Validate Jeep driving assets")]
    public static void Validate()
    {
        ImportedJeepVisual jeep=null;
        GameObject sample=null;
        try
        {
            sample=new GameObject("Jeep_Build_Validation");
            Material frame=Resources.Load<Material>("SuppliedForest/Ground");
            EscapeCarVehicle car=sample.AddComponent<EscapeCarVehicle>();car.Build(frame,frame,frame,frame,frame);
            jeep=sample.GetComponentInChildren<ImportedJeepVisual>();
            Light cabin=null;int headlights=0;
            foreach(Light light in sample.GetComponentsInChildren<Light>())
            {
                if(light.name=="Jeep_Wheel_And_Hands_Light")cabin=light;
                if(light.name!="Jeep_Headlight")continue;
                headlights++;
                if(light.type!=LightType.Spot || light.range<50 || light.transform.forward.y>=-.04f || light.renderMode!=LightRenderMode.ForcePixel || EscapeCarVehicle.HeadlightIntensity<500)
                    throw new BuildFailedException("Jeep headlights do not illuminate the road");
            }
            if(headlights!=2 || cabin==null || Vector3.Distance(cabin.transform.position,car.SteeringWheel.position)>1)
                throw new BuildFailedException("Jeep is missing its paired headlights or wheel/hand light");
            car.SetSteering(.5f);
            if(Quaternion.Angle(Quaternion.identity,car.SteeringWheel.localRotation)<60)
                throw new BuildFailedException("Jeep steering wheel does not rotate");
            jeep.SetLampEmission(true,true,true);int glowing=0;MaterialPropertyBlock block=new MaterialPropertyBlock();
            foreach(Renderer renderer in jeep.GetComponentsInChildren<Renderer>())
            {renderer.GetPropertyBlock(block);Color emission=block.GetColor("_LampEmissionColor");if(emission.maxColorComponent>0)glowing++;}
            if(glowing<4)throw new BuildFailedException("Jeep lamp lenses do not emit light");
            Material road=Resources.Load<Material>("DrivingRoad/Surface");
            if(road==null || ShaderUtil.ShaderHasError(road.shader))throw new BuildFailedException("Fixed asphalt/ground transition shader failed");
            if(jeep.Parts.Length!=9 || jeep.Parts[1].childCount==0 || jeep.Parts[2].childCount==0)
                throw new BuildFailedException("Supplied Jeep is missing its working door or steering wheel");
            for(int i=3;i<=6;i++)if(jeep.Parts[i].childCount==0)throw new BuildFailedException("Missing supplied Jeep wheel "+i);
            Bounds bounds=new Bounds();bool known=false;
            foreach(MeshFilter filter in jeep.GetComponentsInChildren<MeshFilter>())
            {
                Mesh mesh=filter.sharedMesh;if(mesh==null || mesh.colors.Length!=mesh.vertexCount || mesh.uv2.Length!=mesh.vertexCount || mesh.uv3.Length!=mesh.vertexCount)
                    throw new BuildFailedException("Jeep lost authored color or UV channels");
                Renderer renderer=filter.GetComponent<Renderer>();
                if(renderer.sharedMaterial==null || ShaderUtil.ShaderHasError(renderer.sharedMaterial.shader))throw new BuildFailedException("Jeep material/shader failed");
                if(!known){bounds=renderer.bounds;known=true;}else bounds.Encapsulate(renderer.bounds);
            }
            if(!known || bounds.size.z<4.5f || bounds.size.z>5.2f || bounds.size.y<1.8f || bounds.size.y>2.2f)
                throw new BuildFailedException("Jeep scale is invalid");
            ImportedForestVisual.ValidateSource();
            Debug.Log("Jeep assets validated. Quest testing is still required for steering reach, collision/reverse, frame rate, rain and both ending paths.");
        }
        finally{if(sample!=null)Object.DestroyImmediate(sample);else if(jeep!=null)Object.DestroyImmediate(jeep.gameObject);}
    }
    public void OnPreprocessBuild(BuildReport report){Validate();}
}
