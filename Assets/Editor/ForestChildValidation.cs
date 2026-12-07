using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

public static class ForestChildValidation
{
    [MenuItem("Escape Room/Validate child proportions")]
    public static void Validate()
    {
        ImportedChildVisual sample=null;
        try
        {
            sample=ImportedChildVisual.Create(null);sample.Pose("idle",0,true,0);
            MeshFilter filter=sample.GetComponent<MeshFilter>();
            if(filter==null || Mathf.Abs(filter.sharedMesh.bounds.size.y-1.4f)>.02f || sample.Feet.Length!=4)
                throw new BuildFailedException("Invalid supplied child proportions or foot anchors");
            foreach(string clip in new[]{"idle","walk","attack","eat","deadelec"})if(sample.Duration(clip)<=0)throw new BuildFailedException("Missing supplied child animation "+clip);
            Debug.Log("Supplied child: original atlas/animations, 1.4 m base, 0.7 m juvenile, 8.96 m grown. Test the full pursuit and both capture outcomes on Quest.");
        }
        finally{if(sample!=null)Object.DestroyImmediate(sample.gameObject);}
    }
}
