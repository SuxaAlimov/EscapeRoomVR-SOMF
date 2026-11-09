using UnityEngine;
using UnityEngine.XR;

// Shared lightweight fire for candle, tree and creature effects; material is serialized for APK shader retention.
public static class HorrorWorldEffects
{
    public static GameObject Fire(Transform owner,Vector3 local,float size,Material material,AudioClip crackle=null)
    {
        GameObject go=new GameObject("Living_Flames");go.transform.SetParent(owner,false);go.transform.localPosition=local;
        ParticleSystem ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;main.loop=true;main.startLifetime=new ParticleSystem.MinMaxCurve(.35f,.8f);main.startSpeed=new ParticleSystem.MinMaxCurve(size*.45f,size*1.2f);main.startSize=new ParticleSystem.MinMaxCurve(size*.3f,size*.7f);main.maxParticles=80;main.simulationSpace=ParticleSystemSimulationSpace.Local;
        main.startColor=new Color(1,.65f,.12f,.8f);main.gravityModifier=-.08f;main.scalingMode=ParticleSystemScalingMode.Shape;
        var emission=ps.emission;emission.rateOverTime=size<.2f?8:32;
        var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=10;shape.radius=size*.22f;shape.rotation=new Vector3(-90,0,0);
        var color=ps.colorOverLifetime;color.enabled=true;
        Gradient gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(new Color(1,.85f,.24f),0),new GradientColorKey(new Color(1,.21f,.015f),.55f),new GradientColorKey(new Color(.12f,.045f,.02f),1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.9f,.12f),new GradientAlphaKey(0,1)});color.color=gradient;
        var renderer=go.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=material;renderer.renderMode=ParticleSystemRenderMode.Billboard;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
        Light glow=go.AddComponent<Light>();glow.type=LightType.Point;glow.color=new Color(1,.32f,.055f);glow.range=size<.2f?1.8f:Mathf.Max(.7f,size*4);glow.intensity=size<.2f?.55f:1.8f;glow.shadows=LightShadows.None;
        if(crackle!=null){AudioSource audio=go.AddComponent<AudioSource>();audio.playOnAwake=false;audio.clip=crackle;audio.loop=true;audio.spatialBlend=1;audio.dopplerLevel=0;audio.minDistance=2;audio.maxDistance=25;audio.volume=.13f;audio.Play();}
        go.AddComponent<HorrorFireMotion>();ps.Play();return go;
    }
    public static GameObject GroundDebris(Vector3 position,Material material)
    {
        GameObject go=new GameObject("Impact_Soil_And_Stones");go.transform.position=position+Vector3.up*.06f;
        ParticleSystem particles=go.AddComponent<ParticleSystem>();particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=particles.main;main.loop=false;main.duration=.2f;main.startLifetime=new ParticleSystem.MinMaxCurve(.6f,1.6f);main.startSpeed=new ParticleSystem.MinMaxCurve(.8f,2.6f);main.startSize=new ParticleSystem.MinMaxCurve(.025f,.11f);main.gravityModifier=.8f;main.maxParticles=32;main.simulationSpace=ParticleSystemSimulationSpace.World;
        var shape=particles.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.rotation=new Vector3(-90,0,0);shape.angle=65;shape.radius=1.6f;
        var emission=particles.emission;emission.rateOverTime=0;emission.SetBursts(new[]{new ParticleSystem.Burst(0,24)});
        GameObject cube=GameObject.CreatePrimitive(PrimitiveType.Cube);cube.SetActive(false);
        var renderer=particles.GetComponent<ParticleSystemRenderer>();renderer.renderMode=ParticleSystemRenderMode.Mesh;renderer.mesh=cube.GetComponent<MeshFilter>().sharedMesh;renderer.sharedMaterial=material;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        Object.Destroy(cube);particles.Play();Object.Destroy(go,2.5f);return go;
    }
    public static void Impact(float strength,float seconds)
    {
        PlayerInteraction input=PlayerInteraction.Active;
        if(input!=null && input.IsVR)
        {
            foreach(XRNode hand in new[]{XRNode.LeftHand,XRNode.RightHand})
            {InputDevice device=InputDevices.GetDeviceAtXRNode(hand);if(device.TryGetHapticCapabilities(out HapticCapabilities h) && h.supportsImpulse)device.SendHapticImpulse(0,Mathf.Clamp01(strength*3),seconds);}
            return; // Physical head tracking always owns the XR camera.
        }
        Transform view=PlayerInteraction.CameraTransform;if(view==null)return;
        HorrorCameraImpact shake=view.GetComponent<HorrorCameraImpact>();if(shake==null)shake=view.gameObject.AddComponent<HorrorCameraImpact>();shake.Pulse(strength,seconds);
    }
}
