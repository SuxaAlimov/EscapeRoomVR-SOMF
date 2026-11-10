using TMPro;
using UnityEngine;
using UnityEngine.UI;

// A real red heart mesh after YOU, so a missing emoji glyph cannot turn into a square on Quest.
[DefaultExecutionOrder(700)]
public class PianoHeartGraphic : MaskableGraphic
{
    public TMP_Text label;
    protected override void Awake(){base.Awake();raycastTarget=false;color=new Color(1,.025f,.10f);}
    private void LateUpdate()
    {
        if(label==null)return;label.ForceMeshUpdate();TMP_TextInfo info=label.textInfo;
        for(int i=info.characterCount-1;i>=0;i--)
        {
            var c=info.characterInfo[i];if(!c.isVisible)continue;
            float size=c.pointSize*.85f;rectTransform.sizeDelta=Vector2.one*size;
            rectTransform.localPosition=new Vector3(c.topRight.x+size*.7f,c.baseLine+size*.4f,0);break;
        }
        SetVerticesDirty();
    }
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();float size=rectTransform.rect.width;
        vh.AddVert(Vector3.zero,color,Vector2.zero);
        const int count=48;
        for(int i=0;i<=count;i++)
        {
            float t=i*Mathf.PI*2/count;
            float x=16*Mathf.Pow(Mathf.Sin(t),3);
            float y=13*Mathf.Cos(t)-5*Mathf.Cos(2*t)-2*Mathf.Cos(3*t)-Mathf.Cos(4*t)+2;
            vh.AddVert(new Vector3(x*size/34,y*size/34,0),color,Vector2.zero);
            if(i>0)vh.AddTriangle(0,i,i+1);
        }
    }
}
