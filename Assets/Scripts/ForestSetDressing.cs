using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Decorative litter is batched and has no blocking colliders. The doorway stays open.
public class ForestSetDressing : MonoBehaviour
{
    public Material ruinedPlaster,rottenPlanks,leafMaterial,windowDark;
    private Transform forest;
    private readonly Dictionary<Material,Batch> batches=new Dictionary<Material,Batch>();
    private readonly List<Mesh> meshes=new List<Mesh>();
    private ParticleSystem windLeaves;
    private class Batch
    {
        public readonly List<Vector3> v=new List<Vector3>();
        public readonly List<int> t=new List<int>();
        public readonly List<Vector2> uv=new List<Vector2>();
        public readonly List<Color> colors=new List<Color>();
    }
    public void Build(Transform space,Material bark,Material stone,Material earth,Material foliage,Func<float,float,float> height)
    {
        forest=space;System.Random random=new System.Random(5439);
        BuildHouse(stone,bark,foliage);
        for(int i=0;i<210;i++)
        {
            float x=(float)random.NextDouble()*74-37,z=(float)random.NextDouble()*419+3;
            if(Mathf.Abs(z-320)<6 || Mathf.Abs(x)<4.8f)continue;
            Vector3 p=new Vector3(x,height(x,z)+.10f,z);
            Vector3 direction=new Vector3((float)random.NextDouble()-.5f,0,(float)random.NextDouble()-.5f).normalized;
            float length=.8f+(float)random.NextDouble()*2.4f;
            Branch(p-direction*length*.5f,p+direction*length*.5f,.10f+(float)random.NextDouble()*.09f,bark);
            for(int twig=0;twig<3;twig++)
            {
                Vector3 a=p+direction*(twig-1)*.25f;
                Branch(a,a+Quaternion.Euler(0,40+twig*41,0)*direction*.55f+Vector3.up*.06f,.018f,bark);
            }
        }
        for(int i=0;i<2600;i++)
        {
            float x=(float)random.NextDouble()*76-38,z=(float)random.NextDouble()*420+2;
            if(Mathf.Abs(z-320)<4.2f)continue;
            Vector3 p=new Vector3(x,height(x,z)+.027f,z);
            float size=.07f+(float)random.NextDouble()*.10f;
            Color color=new Color(.22f+(float)random.NextDouble()*.12f,.13f+(float)random.NextDouble()*.07f,.045f,.9f);
            Leaf(p,Quaternion.Euler(90,(float)random.NextDouble()*360,0),size,color);
        }
        // Fine snapped branches on the trail are low visual details, never new trip hazards.
        for(int i=0;i<90;i++)
        {
            float x=(float)random.NextDouble()*5.2f-2.6f,z=(float)random.NextDouble()*410+8;
            if(Mathf.Abs(z-320)<6)continue;
            Vector3 p=new Vector3(x,.025f,z),d=new Vector3(.15f,0,.25f);
            Branch(p-d,p+d,.018f,bark);Branch(p,p+new Vector3(-.24f,0,.11f),.010f,bark);
        }
        Flush();BuildWindLeaves();
    }
    public void BuildMenuHouse(Transform space,Material stone,Material wood,Material foliage)
    {
        forest=space;BuildHouse(stone,wood,foliage);Flush();
        foreach(Collider shape in GetComponentsInChildren<Collider>())shape.enabled=false;
    }
    private void BuildHouse(Material stone,Material wood,Material foliage)
    {
        // Main facade has a 2.6 m clear opening around the already-authored red exit.
        Box(new Vector3(-6.15f,3.2f,-.85f),new Vector3(9.7f,6.4f,.45f),Quaternion.identity,ruinedPlaster);
        Box(new Vector3(6.15f,3.2f,-.85f),new Vector3(9.7f,6.4f,.45f),Quaternion.identity,ruinedPlaster);
        Box(new Vector3(0,4.95f,-.85f),new Vector3(2.6f,2.9f,.45f),Quaternion.identity,ruinedPlaster);
        WallCollider(new Vector3(-6.15f,3.2f,-.85f),new Vector3(9.7f,6.4f,.45f));WallCollider(new Vector3(6.15f,3.2f,-.85f),new Vector3(9.7f,6.4f,.45f));
        Box(new Vector3(-10.85f,3.2f,-5.3f),new Vector3(.4f,6.4f,8.6f),Quaternion.identity,ruinedPlaster);
        Box(new Vector3(10.85f,3.2f,-5.3f),new Vector3(.4f,6.4f,8.6f),Quaternion.identity,ruinedPlaster);
        for(int side=-1;side<=1;side+=2)
        {
            Box(new Vector3(side*6.0f,.25f,-.53f),new Vector3(9.0f,.5f,.45f),Quaternion.identity,stone);
            for(int window=0;window<2;window++)
            {
                Vector3 p=new Vector3(side*(3.65f+window*4.7f),window==0?4.5f:2.6f,-.58f);
                Box(p,new Vector3(1.65f,1.85f,.05f),Quaternion.identity,windowDark);
                for(int edge=-1;edge<=1;edge+=2)
                {
                    Box(p+new Vector3(edge*.9f,0,.06f),new Vector3(.13f,2.05f,.12f),Quaternion.identity,rottenPlanks);
                    Box(p+new Vector3(0,edge*.99f,.06f),new Vector3(1.9f,.13f,.12f),Quaternion.identity,rottenPlanks);
                }
                for(int plank=0;plank<3;plank++)Box(p+new Vector3(0,-.55f+plank*.5f,.13f),new Vector3(2.0f,.18f,.08f),Quaternion.Euler(0,0,(plank%2==0?1:-1)*12),rottenPlanks);
            }
            // A damaged porch rests to the sides, preserving the path out of the door.
            Branch(new Vector3(side*1.6f,0,.8f),new Vector3(side*1.5f,2.9f,.8f),.08f,wood);
            for(int crack=0;crack<7;crack++)
            {
                Vector3 a=new Vector3(side*(2.4f+crack*.9f),5.8f-crack*.5f,-.59f);
                Branch(a,a+new Vector3(side*.3f,-.65f,.005f),.016f,stone);
            }
        }
        // Exposed rafters and missing roof boards make the silhouette visibly broken.
        for(int beam=0;beam<8;beam++)
        {
            float z=-.4f-beam*1.2f;
            Branch(new Vector3(-11.3f,6.3f,z),new Vector3(0,8.2f,z),.10f,wood);
            Branch(new Vector3(0,8.2f,z),new Vector3(11.3f,6.3f,z),.10f,wood);
        }
        for(int side=-1;side<=1;side+=2)for(int x=0;x<18;x++)for(int z=0;z<6;z++)
        {
            if((x*7+z*11+(side<0?3:0))%13<3)continue;
            float px=side*(.25f+x*.63f),py=8.2f-Mathf.Abs(px)*.168f;
            Box(new Vector3(px,py,-.4f-z*1.5f),new Vector3(.60f,.08f,1.46f),Quaternion.Euler(0,0,-side*9.5f),rottenPlanks);
        }
        Box(new Vector3(7.4f,7.8f,-6.1f),new Vector3(1.0f,2.7f,.9f),Quaternion.Euler(0,0,6),stone);
        for(int i=0;i<38;i++)
        {
            float side=i%2==0?-1:1;Vector3 p=new Vector3(side*(2.3f+(i%11)*.67f),.08f,-.1f+(i%5)*.42f);
            Box(p,new Vector3(.28f+(i%3)*.12f,.12f,.23f),Quaternion.Euler(i*11,i*39,i*7),stone);
            if(i%4==0)Box(p+Vector3.up*.1f,new Vector3(.12f,.07f,1.1f),Quaternion.Euler(0,i*29,5),rottenPlanks);
        }
        // Ragged ivy beside upper windows.
        for(int i=0;i<50;i++)
        {
            float x=i%2==0?-9.6f:9.7f,y=1.2f+(i%25)*.18f;
            Box(new Vector3(x+Mathf.Sin(i*2)*.12f,y,-.5f),new Vector3(.18f,.28f,.02f),Quaternion.Euler(0,0,i*31),foliage);
        }
    }
    private void WallCollider(Vector3 p,Vector3 size)
    {GameObject go=new GameObject("Ruined_House_Wall");go.transform.SetParent(forest,false);go.transform.localPosition=p;go.AddComponent<BoxCollider>().size=size;}
    private Batch Get(Material material)
    {if(!batches.TryGetValue(material,out Batch batch)){batch=new Batch();batches[material]=batch;}return batch;}
    private void Quad(Material material,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color)
    {Batch q=Get(material);int n=q.v.Count;q.v.AddRange(new[]{a,b,c,d});q.t.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});q.uv.AddRange(new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up});for(int i=0;i<4;i++)q.colors.Add(color);}
    private void Box(Vector3 p,Vector3 size,Quaternion rotation,Material material)
    {
        foreach(Vector3 normal in new[]{Vector3.forward,Vector3.back,Vector3.right,Vector3.left,Vector3.up,Vector3.down})
        {
            Vector3 u=Vector3.Cross(normal,Mathf.Abs(normal.y)>.9f?Vector3.forward:Vector3.up).normalized,v=Vector3.Cross(normal,u),a=normal*.5f;
            Quad(material,p+rotation*Vector3.Scale(a-u*.5f-v*.5f,size),p+rotation*Vector3.Scale(a+u*.5f-v*.5f,size),p+rotation*Vector3.Scale(a+u*.5f+v*.5f,size),p+rotation*Vector3.Scale(a-u*.5f+v*.5f,size),Color.white);
        }
    }
    private void Branch(Vector3 a,Vector3 b,float radius,Material material)
    {
        Vector3 axis=(b-a).normalized,u=Vector3.Cross(axis,Mathf.Abs(axis.y)>.9f?Vector3.forward:Vector3.up).normalized*radius,v=Vector3.Cross(axis,u);
        for(int i=0;i<7;i++)
        {
            float x=i*Mathf.PI*2/7,y=(i+1)*Mathf.PI*2/7;
            Vector3 p=u*Mathf.Cos(x)+v*Mathf.Sin(x),q=u*Mathf.Cos(y)+v*Mathf.Sin(y);
            Quad(material,a+p,a+q,b+q*.65f,b+p*.65f,Color.white);
        }
    }
    private void Leaf(Vector3 p,Quaternion rotation,float size,Color color)
    {Quad(leafMaterial,p+rotation*(Vector3.down*size),p+rotation*(Vector3.left*size*.45f),p+rotation*(Vector3.up*size),p+rotation*(Vector3.right*size*.45f),color);}
    private void Flush()
    {
        foreach(var pair in batches)
        {
            Batch b=pair.Value;Mesh mesh=new Mesh();if(b.v.Count>65535)mesh.indexFormat=IndexFormat.UInt32;mesh.SetVertices(b.v);mesh.SetTriangles(b.t,0);mesh.SetUVs(0,b.uv);mesh.SetColors(b.colors);mesh.RecalculateNormals();mesh.RecalculateBounds();meshes.Add(mesh);
            GameObject go=new GameObject("Ruined_House_And_Forest_"+pair.Key.name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(forest,false);go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<Renderer>().sharedMaterial=pair.Key;
            if(pair.Key==leafMaterial)go.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        }
    }
    private void BuildWindLeaves()
    {
        GameObject go=new GameObject("Wind_Blown_Leaves");go.transform.SetParent(forest,false);windLeaves=go.AddComponent<ParticleSystem>();windLeaves.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=windLeaves.main;main.loop=true;main.startLifetime=new ParticleSystem.MinMaxCurve(3,5);main.startSpeed=.15f;main.startSize=new ParticleSystem.MinMaxCurve(.08f,.17f);main.maxParticles=Application.isMobilePlatform?80:150;main.simulationSpace=ParticleSystemSimulationSpace.World;main.gravityModifier=.04f;main.startColor=new Color(.34f,.22f,.07f,.8f);main.startRotation3D=true;main.startRotationX=new ParticleSystem.MinMaxCurve(0,Mathf.PI);main.startRotationY=new ParticleSystem.MinMaxCurve(0,Mathf.PI*2);
        var emission=windLeaves.emission;emission.rateOverTime=Application.isMobilePlatform?14:26;var shape=windLeaves.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(14,1,20);
        var velocity=windLeaves.velocityOverLifetime;velocity.enabled=true;velocity.x=new ParticleSystem.MinMaxCurve(1.4f,2.7f);velocity.y=new ParticleSystem.MinMaxCurve(.1f,.35f);velocity.z=new ParticleSystem.MinMaxCurve(-.3f,.4f);
        var noise=windLeaves.noise;noise.enabled=true;noise.strength=.3f;noise.frequency=.5f;noise.scrollSpeed=.4f;noise.quality=ParticleSystemNoiseQuality.Low;
        var rotation=windLeaves.rotationOverLifetime;rotation.enabled=true;rotation.separateAxes=true;rotation.x=new ParticleSystem.MinMaxCurve(-3,3);rotation.y=new ParticleSystem.MinMaxCurve(-2,2);rotation.z=new ParticleSystem.MinMaxCurve(-3,3);
        var collision=windLeaves.collision;collision.enabled=true;collision.type=ParticleSystemCollisionType.World;collision.quality=ParticleSystemCollisionQuality.Low;collision.lifetimeLoss=.6f;
        ParticleSystemRenderer renderer=go.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=leafMaterial;renderer.renderMode=ParticleSystemRenderMode.Billboard;renderer.shadowCastingMode=ShadowCastingMode.Off;windLeaves.Play();go.SetActive(false);
    }
    private void LateUpdate()
    {
        if(windLeaves==null || forest==null)return;
        ForestEnding ending=GetComponent<ForestEnding>();bool outside=ending!=null && ending.HasStarted;
        windLeaves.gameObject.SetActive(outside);if(outside){Vector3 p=forest.InverseTransformPoint(transform.position);windLeaves.transform.position=forest.TransformPoint(new Vector3(p.x,.65f,p.z+4));}
    }
    private void OnDestroy(){foreach(Mesh mesh in meshes)if(mesh!=null)Destroy(mesh);}
}
