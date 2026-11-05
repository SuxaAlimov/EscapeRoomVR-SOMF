using UnityEngine;
public static class DoorOpening
{
    public static Quaternion AwayFrom(Transform hinge, Quaternion closed, Vector3 leafCenter, Vector3 actor, float angle)
    {
        Matrix4x4 parent=hinge.parent!=null?hinge.parent.localToWorldMatrix:Matrix4x4.identity;
        Quaternion positive=closed*Quaternion.Euler(0,Mathf.Abs(angle),0);
        Quaternion negative=closed*Quaternion.Euler(0,-Mathf.Abs(angle),0);
        Vector3 a=parent.MultiplyPoint3x4(hinge.localPosition+positive*Vector3.Scale(hinge.localScale,leafCenter));
        Vector3 b=parent.MultiplyPoint3x4(hinge.localPosition+negative*Vector3.Scale(hinge.localScale,leafCenter));
        return (a-actor).sqrMagnitude>(b-actor).sqrMagnitude?positive:negative;
    }
}
