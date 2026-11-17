using UnityEngine;
using UnityEngine.UI;

// Sparse drifting dust/embers over the illustrated film; no head or camera movement.
public class DreamDustGraphic : MaskableGraphic
{
    public bool Fire,Rain;
    public float Strength=.2f;
    private static readonly Vector2[] Corners={new Vector2(-1,-1),new Vector2(-1,1),new Vector2(1,1),new Vector2(1,-1)};
    private void Update(){SetVerticesDirty();}
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();Rect r=rectTransform.rect;float time=Time.unscaledTime;
        for(int i=0;i<30;i++)
        {
            float seed=Mathf.Repeat(i*.6180339f,1),speed=Fire?(.035f+seed*.035f):(.008f+seed*.012f);
            Vector2 p=new Vector2(r.xMin+Mathf.Repeat(seed+Mathf.Sin(time*.2f+i)*.035f,1)*r.width,r.yMin+Mathf.Repeat(i*.374f+time*speed,1)*r.height);
            float size=Fire?1.7f:1.0f;Color tint=Fire?new Color(1,.26f,.055f,Strength*(.5f+seed*.5f)):new Color(.8f,.73f,.59f,Strength*.5f);
            int start=vh.currentVertCount;foreach(Vector2 d in Corners)
            {UIVertex v=UIVertex.simpleVert;v.position=p+d*size;v.color=tint;vh.AddVert(v);}vh.AddTriangle(start,start+1,start+2);vh.AddTriangle(start,start+2,start+3);
        }
        if(Rain)for(int i=0;i<50;i++)
        {
            float x=Mathf.Repeat(i*.618f+time*.018f,1),y=Mathf.Repeat(i*.371f-time*(.8f+(i%4)*.12f),1);
            Vector2 p=new Vector2(r.xMin+x*r.width,r.yMin+y*r.height);
            Vector2 tail=new Vector2(-3,12),side=new Vector2(.45f,0);int start=vh.currentVertCount;
            foreach(Vector2 corner in Corners)
            {
                UIVertex vertex=UIVertex.simpleVert;Vector2 q=p+side*corner.x+tail*(corner.y*.5f);
                q.x=Mathf.Clamp(q.x,r.xMin,r.xMax);q.y=Mathf.Clamp(q.y,r.yMin,r.yMax);vertex.position=q;vertex.color=new Color(.55f,.68f,.80f,.13f);vh.AddVert(vertex);
            }
            vh.AddTriangle(start,start+1,start+2);vh.AddTriangle(start,start+2,start+3);
        }
    }
}
