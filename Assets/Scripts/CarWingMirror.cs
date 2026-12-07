using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Physical planar reflection, with an individual render for each eye on Quest.
public class CarWingMirror : MonoBehaviour
{
    private Camera reflectionCamera;
    private RenderTexture left,right;
    private Material surface;
    private Renderer mirrorRenderer;
    private bool live;
    private Transform focus;
    public void SetFocus(Transform target){focus=target;}
    private float nextFrame;
    private static float nextSharedFrame;
    public void Configure(Material material)
    {
        mirrorRenderer=GetComponent<Renderer>();surface=new Material(material);mirrorRenderer.sharedMaterial=surface;
        int size=Application.isMobilePlatform?256:512;
        left=new RenderTexture(size,size,16,RenderTextureFormat.ARGB32);right=new RenderTexture(size,size,16,RenderTextureFormat.ARGB32);left.Create();right.Create();
        surface.SetTexture("_MirrorLeft",left);surface.SetTexture("_MirrorRight",right);surface.SetFloat("_MirrorFlipY",SystemInfo.graphicsUVStartsAtTop?1:0);
        GameObject go=new GameObject("Jeep_Mirror_Reflection_Camera");go.transform.SetParent(transform.parent,false);
        reflectionCamera=go.AddComponent<Camera>();reflectionCamera.enabled=false;reflectionCamera.stereoTargetEye=StereoTargetEyeMask.None;
        UniversalAdditionalCameraData data=go.AddComponent<UniversalAdditionalCameraData>();data.renderPostProcessing=false;data.renderShadows=false;data.allowXRRendering=false;
        StartCoroutine(Refresh());
    }
    public void SetLive(bool value){live=value;nextFrame=0;}
    private IEnumerator Refresh()
    {
        WaitForEndOfFrame wait=new WaitForEndOfFrame();
        while(true)
        {
            yield return wait;
            if(!live || GameMenu.IsVisible || Time.unscaledTime<nextFrame || Time.unscaledTime<nextSharedFrame || reflectionCamera==null)continue;
            Transform view=PlayerInteraction.CameraTransform;Camera source=view!=null?view.GetComponent<Camera>():null;
            if(source==null || !Application.isFocused)continue;
            if(focus!=null)
            {
                Vector3 incident=(transform.position-source.transform.position).normalized;
                Vector3 reflected=(focus.position-transform.position).normalized;
                Vector3 normal=(reflected-incident).normalized;
                if(normal.sqrMagnitude>.001f)transform.rotation=Quaternion.LookRotation(normal,Vector3.up);
            }
            // A mirror needs refreshing only while it is near the player's view.
            if(Vector3.Angle(source.transform.forward,transform.position-source.transform.position)>85)continue;
            // Both mirrors share the refresh budget: no four full scene renders every XR frame.
            bool mobile=Application.isMobilePlatform || source.stereoEnabled;
            nextSharedFrame=Time.unscaledTime+(mobile?.09f:.03f);
            nextFrame=Time.unscaledTime+(mobile?.20f:.08f);
            mirrorRenderer.enabled=false;
            try
            {
                RenderEye(source,left,Camera.StereoscopicEye.Left);
                if(source.stereoEnabled)RenderEye(source,right,Camera.StereoscopicEye.Right);
                else{Graphics.Blit(left,right);surface.SetMatrix("_ReflectionRightVP",surface.GetMatrix("_ReflectionLeftVP"));}
            }
            finally{mirrorRenderer.enabled=true;}
        }
    }
    private void RenderEye(Camera source,RenderTexture output,Camera.StereoscopicEye eye)
    {
        Vector3 normal=transform.forward;Vector3 point=transform.position;
        Vector4 plane=new Vector4(normal.x,normal.y,normal.z,-Vector3.Dot(normal,point));Matrix4x4 reflection=Reflection(plane);
        Matrix4x4 sourceView=source.stereoEnabled?source.GetStereoViewMatrix(eye):source.worldToCameraMatrix;
        Matrix4x4 projection=source.stereoEnabled?source.GetStereoProjectionMatrix(eye):source.projectionMatrix;
        Matrix4x4 reflectedView=sourceView*reflection;
        Vector3 eyePosition=sourceView.inverse.MultiplyPoint(Vector3.zero);Vector3 reflectedPosition=reflection.MultiplyPoint(eyePosition);
        reflectionCamera.CopyFrom(source);reflectionCamera.enabled=false;reflectionCamera.stereoTargetEye=StereoTargetEyeMask.None;reflectionCamera.allowHDR=false;reflectionCamera.allowMSAA=false;
        reflectionCamera.transform.position=reflectedPosition;reflectionCamera.worldToCameraMatrix=reflectedView;reflectionCamera.projectionMatrix=projection;reflectionCamera.farClipPlane=120;
        Vector3 cameraPoint=reflectedView.MultiplyPoint(point+normal*.015f);Vector3 cameraNormal=reflectedView.MultiplyVector(normal).normalized;
        Vector4 clip=new Vector4(cameraNormal.x,cameraNormal.y,cameraNormal.z,-Vector3.Dot(cameraPoint,cameraNormal));
        reflectionCamera.projectionMatrix=reflectionCamera.CalculateObliqueMatrix(clip);
        reflectionCamera.cullingMask=source.cullingMask & ~(1<<5); // The HUD does not belong in the glass.
        UniversalRenderPipeline.SingleCameraRequest request=new UniversalRenderPipeline.SingleCameraRequest();request.destination=output;
        if(!RenderPipeline.SupportsRenderRequest(reflectionCamera,request))return;
        surface.SetMatrix(eye==Camera.StereoscopicEye.Left?"_ReflectionLeftVP":"_ReflectionRightVP",GL.GetGPUProjectionMatrix(reflectionCamera.projectionMatrix,true)*reflectedView);
        bool previousCulling=GL.invertCulling;
        try{GL.invertCulling=true;RenderPipeline.SubmitRenderRequest(reflectionCamera,request);}
        finally{GL.invertCulling=previousCulling;}
    }
    private static Matrix4x4 Reflection(Vector4 p)
    {
        Matrix4x4 m=Matrix4x4.identity;
        for(int row=0;row<3;row++)
        {
            for(int col=0;col<3;col++)m[row,col]=(row==col?1:0)-2*p[row]*p[col];
            m[row,3]=-2*p.w*p[row];
        }
        return m;
    }
    private void OnDestroy()
    {
        if(left!=null){left.Release();Destroy(left);}if(right!=null){right.Release();Destroy(right);}
        if(surface!=null)Destroy(surface);if(reflectionCamera!=null)Destroy(reflectionCamera.gameObject);
    }
}
