using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Each drip starts inside the foot of a glyph; there is no separate blood banner.
public class LetterBloodGraphic : MaskableGraphic
{
    public TMP_Text text;
    private float elapsed;
    protected override void Awake() { base.Awake(); raycastTarget = false; }
    private void LateUpdate()
    {
        if (text == null || !text.gameObject.activeInHierarchy) return;
        elapsed += Time.deltaTime;
        text.ForceMeshUpdate();
        SetVerticesDirty();
    }
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (text == null) return;
        TMP_TextInfo info = text.textInfo;
        for (int i = 0; i < info.characterCount; i++)
        {
            TMP_CharacterInfo glyph = info.characterInfo[i];
            if (!glyph.isVisible || glyph.character == '\'' || char.IsWhiteSpace(glyph.character)) continue;
            float width = glyph.topRight.x - glyph.bottomLeft.x;
            float size = glyph.pointSize;
            float root = glyph.baseLine + size * 0.025f;
            float fraction = glyph.character == 'E' || glyph.character == 'R' || glyph.character == 'A' ? 0.22f : 0.5f;
            Drip(vh, glyph.bottomLeft.x + width * fraction, root, size, i);
            if (glyph.character == 'A' || glyph.character == 'R')
                Drip(vh, glyph.bottomLeft.x + width * 0.8f, root, size, i + 13);
        }
    }
    private void Drip(VertexHelper vh, float x, float y, float size, int seed)
    {
        float progress = Mathf.Clamp01((elapsed - (seed % 4) * 0.12f) / 2.8f);
        float length = size * (0.3f + (seed * 7 % 13) * 0.055f) * progress;
        float half = size * (0.012f + (seed % 3) * 0.004f);
        Color32 c = new Color32(165, 0, 0, 245);
        int start = vh.currentVertCount;
        vh.AddVert(new Vector2(x-half*1.8f,y+size*.025f),c,Vector2.zero);
        vh.AddVert(new Vector2(x+half*1.8f,y+size*.025f),c,Vector2.zero);
        vh.AddVert(new Vector2(x+half,y-length),c,Vector2.zero);
        vh.AddVert(new Vector2(x-half,y-length),c,Vector2.zero);
        vh.AddTriangle(start,start+1,start+2); vh.AddTriangle(start,start+2,start+3);
        int center=vh.currentVertCount;
        vh.AddVert(new Vector2(x,y-length),c,Vector2.zero);
        for(int j=0;j<=10;j++)
        {
            float a=j*Mathf.PI*2f/10f;
            vh.AddVert(new Vector2(x+Mathf.Cos(a)*half*1.25f,y-length+Mathf.Sin(a)*half*1.5f),c,Vector2.zero);
            if(j>0) vh.AddTriangle(center,center+j,center+j+1);
        }
    }
}
