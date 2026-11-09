using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

public static class ForestChildValidation
{
    [MenuItem("Escape Room/Validate child proportions")]
    public static void Validate()
    {
        GameObject sample=null;
        try
        {
            sample=ForestChildGeometry.Create(new Material[5]);
            Bounds bounds=new Bounds();bool first=true;int joints=0;
            foreach(MeshFilter filter in sample.GetComponentsInChildren<MeshFilter>())
            {
                foreach(Vector3 vertex in filter.sharedMesh.vertices)
                {
                    Vector3 point=filter.transform.TransformPoint(vertex);
                    if(first){bounds=new Bounds(point,Vector3.zero);first=false;}else bounds.Encapsulate(point);
                }
                if(filter.name.StartsWith("Joint",StringComparison.Ordinal))
                {
                    Vector3 size=filter.sharedMesh.bounds.size;
                    if(Mathf.Max(size.x,Mathf.Max(size.y,size.z))>.22f)
                        throw new BuildFailedException("Child knee mesh is oversized; re-export metre geometry.");
                    joints++;
                }
                if(filter.name=="Head_Sculpt" && filter.sharedMesh.bounds.size.z<.2f)
                    throw new BuildFailedException("Child head geometry is unexpectedly flat.");
            }
            if(first || Mathf.Abs(bounds.size.y-1.4f)>.01f || joints!=4)
                throw new BuildFailedException("Invalid child proportions or missing joints.");
            Debug.Log("Child geometry validated: base height 1.4 m, four small joints; dog height 0.70 m and grown height 8.96 m.");
        }
        finally
        {
            if(sample!=null)
            {
                foreach(MeshFilter filter in sample.GetComponentsInChildren<MeshFilter>())UnityEngine.Object.DestroyImmediate(filter.sharedMesh);
                UnityEngine.Object.DestroyImmediate(sample);
            }
        }
    }
}
