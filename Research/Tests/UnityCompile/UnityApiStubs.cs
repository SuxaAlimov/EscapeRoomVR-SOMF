// Compile-only API facades, never shipped to Unity or used as runtime/rendering tests.
// The real Unity/URP/XR assemblies and actual editor compilation remain required.
using System;
using System.Collections;
namespace UnityEngine
{
 public class Object {public string name;public HideFlags hideFlags;public static object[] ActiveObjects=new object[0];public static T[] FindObjectsByType<T>(FindObjectsSortMode mode){var list=new System.Collections.Generic.List<T>();foreach(object item in ActiveObjects)if(item is T value)list.Add(value);return list.ToArray();}public static void Destroy(Object o){}public static void DontDestroyOnLoad(Object o){}public static T FindFirstObjectByType<T>()=>default(T); }
 public class Component:Object {public GameObject gameObject;public Transform transform;public T GetComponent<T>()=>default(T);public T GetComponentInChildren<T>(bool includeInactive=false)=>default(T);}
 public class Behaviour:Component {public bool enabled,isActiveAndEnabled;}
 public class MonoBehaviour:Behaviour {public Coroutine StartCoroutine(IEnumerator e)=>null;public void StopAllCoroutines(){} }
 public class ScriptableObject:Object{public static T CreateInstance<T>()=>default(T);}
 public class Coroutine{}
 public class WaitForEndOfFrame{}
 public class WaitForSecondsRealtime{public WaitForSecondsRealtime(float s){}}
 public enum RuntimeInitializeLoadType{AfterSceneLoad}
 public class RuntimeInitializeOnLoadMethodAttribute:Attribute{public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t){}}
 public enum RuntimePlatform{Android,WindowsPlayer}
 public class GameObject:Object {public GameObject(string n){}public static int AddedComponents;public T AddComponent<T>(){AddedComponents++;return default(T);}public UnityEngine.SceneManagement.Scene scene;}
 public class Transform:Component {public Transform parent;public Vector3 position;public Quaternion rotation;public int GetSiblingIndex()=>0;public void SetPositionAndRotation(Vector3 p,Quaternion q){} }
 public struct Vector3 {public float x,y,z;public static Vector3 zero=>default(Vector3);}
 public struct Quaternion {public float x,y,z,w;public static Quaternion identity=>default(Quaternion);}
 public struct Matrix4x4 {public float this[int r,int c]{get=>0;set{}}}
 public struct Color {public static Color black=>default(Color);}
 public struct Rect {public Rect(float x,float y,float w,float h){} }
 public struct LayerMask {public int value;public static implicit operator LayerMask(int v)=>new LayerMask{value=v};}
 public enum HideFlags{HideAndDontSave}
 public enum FindObjectsSortMode{None}
 public enum KeyCode{F9}
 public enum StereoTargetEyeMask{None}
 public enum CameraClearFlags{SolidColor}
 public enum TextureFormat{RGBA32}
 public enum RenderTextureFormat{ARGB32}
 public enum RenderTextureReadWrite{sRGB}
 public class Camera:Behaviour {public enum StereoscopicEye{Left,Right}public bool stereoEnabled;public Matrix4x4 nonJitteredProjectionMatrix;public Matrix4x4 GetStereoProjectionMatrix(StereoscopicEye eye)=>default(Matrix4x4);public int cullingMask;public float fieldOfView,nearClipPlane,farClipPlane,aspect;public bool allowHDR,allowMSAA;public StereoTargetEyeMask stereoTargetEye;public CameraClearFlags clearFlags;public Color backgroundColor;public RenderTexture targetTexture;public Matrix4x4 projectionMatrix;public void CopyFrom(Camera source){}public void ResetProjectionMatrix(){} }
 public class RenderTexture:Object {public int width,height,antiAliasing;public bool useMipMap;public static RenderTexture active;public RenderTexture(int w,int h,int d,RenderTextureFormat f,RenderTextureReadWrite r){width=w;height=h;}public bool Create()=>true;public void Release(){} }
 public class Texture2D:Object {public Texture2D(int w,int h,TextureFormat f,bool m,bool l){}public void ReadPixels(Rect r,int x,int y,bool m){}public Unity.Collections.NativeArray<T> GetRawTextureData<T>() where T:struct=>default(Unity.Collections.NativeArray<T>);}
 public static class Resources {public static object Asset;public static object[] LoadedObjects=new object[0];public static T Load<T>(string path)=>Asset is T value?value:default(T);public static T[] FindObjectsOfTypeAll<T>(){var list=new System.Collections.Generic.List<T>();foreach(object item in LoadedObjects)if(item is T value)list.Add(value);return list.ToArray();}}
 public static class JsonUtility {public static string ToJson(object obj,bool prettyPrint=false)=>"{}";public static T FromJson<T>(string s)=>default(T);}
 public static class ImageConversion {public static byte[] EncodeArrayToJPG(Array a,UnityEngine.Experimental.Rendering.GraphicsFormat f,uint w,uint h,uint rowBytes=0,int quality=75)=>new byte[0];}
 public static class SystemInfo {public static bool supportsAsyncGPUReadback;}
 public static class Application {public static bool isFocused;public static string unityVersion,version,persistentDataPath,dataPath;public static RuntimePlatform platform;}
 public static class Time {public static int frameCount;public static float realtimeSinceStartup;}
 public static class Mathf {public static float Abs(float v)=>Math.Abs(v);public static float Min(float a,float b)=>Math.Min(a,b);public static float Max(float a,float b)=>Math.Max(a,b);public static int Clamp(int v,int a,int b)=>v;public static float Clamp(float v,float a,float b)=>v;}
 public static class Debug {public static void Log(object o,Object context=null){}public static void LogError(object o,Object context=null){}public static void LogWarning(object o){} }
 public static class Screen{public static int width=1920,height=1080;}
 public class RectOffset{public RectOffset(int a,int b,int c,int d){}}
 public enum TextAnchor{MiddleLeft}
 public class GUIStyle{public GUIStyle(GUIStyle s){}public int fontSize;public bool wordWrap;public TextAnchor alignment;public RectOffset padding;public float CalcHeight(GUIContent c,float w)=>100;}
 public class GUISkin{public GUIStyle box,label;}
 public class GUIContent{public GUIContent(string s){}}
 public static class GUI{public static GUISkin skin;public static void Label(Rect r,string s,GUIStyle g){}public static void Box(Rect r,string s,GUIStyle g){}}
 public static class GUIUtility{public static string systemCopyBuffer;}
 public class CreateAssetMenuAttribute:Attribute {public string menuName;}
 public class ContextMenu:Attribute {public ContextMenu(string name){} }
 public class RangeAttribute:Attribute {public RangeAttribute(float a,float b){} }
 public class TooltipAttribute:Attribute {public TooltipAttribute(string s){} }
}
namespace Unity.Collections {public struct NativeArray<T> where T:struct {public T[] ToArray()=>new T[0];} }
namespace UnityEngine.Experimental.Rendering {public enum GraphicsFormat{R8G8B8A8_UNorm} }
namespace UnityEngine.Rendering
{
 public static class RenderPipeline {public static bool SupportsRenderRequest<T>(UnityEngine.Camera c,T request)=>true;public static void SubmitRenderRequest<T>(UnityEngine.Camera c,T request){} }
 public struct AsyncGPUReadbackRequest {public bool hasError;public void WaitForCompletion(){}public Unity.Collections.NativeArray<T> GetData<T>() where T:struct=>default(Unity.Collections.NativeArray<T>);}
 public static class AsyncGPUReadback {public static AsyncGPUReadbackRequest Request(UnityEngine.RenderTexture r,int mip,UnityEngine.TextureFormat f,Action<AsyncGPUReadbackRequest> callback)=>default(AsyncGPUReadbackRequest);}
}
namespace UnityEngine.Rendering.Universal
{
 public class UniversalAdditionalCameraData:UnityEngine.MonoBehaviour {public bool allowXRRendering,renderPostProcessing,renderShadows;}
 public class UniversalRenderPipeline {public class SingleCameraRequest {public UnityEngine.RenderTexture destination;} }
}
namespace UnityEngine.SceneManagement {public struct Scene {public string name;}public static class SceneManager {public static Scene GetActiveScene()=>default(Scene);} }
namespace UnityEngine.XR.OpenXR.Features {public class OpenXRFeature:UnityEngine.ScriptableObject {public bool enabled;} }
namespace UnityEditor
{
 public class MenuItem:Attribute {public MenuItem(string s){} }
 public static class AssetDatabase{public static T LoadAssetAtPath<T>(string p)=>default(T);public static void CreateAsset(UnityEngine.Object o,string p){}public static void SaveAssets(){}}
 public static class Undo{public static void RecordObject(UnityEngine.Object o,string s){}}
 public static class EditorUtility{public static void SetDirty(UnityEngine.Object o){}public static void RevealInFinder(string p){}}
 public static class EditorApplication {public static bool isPlaying;}
 public static class Selection {public static UnityEngine.Object activeObject;}
 public static class EditorGUIUtility {public static void PingObject(UnityEngine.Object o){} }
}
public class PlayerInteraction:UnityEngine.MonoBehaviour {public static PlayerInteraction Active;public UnityEngine.Transform View;public bool IsVR,InputSuspended,IsGameOver,InVehicle;}
public class PlayerHiding:UnityEngine.MonoBehaviour {public bool IsHidden,IsTransitioning;}
public class QuestKeyFlow:UnityEngine.MonoBehaviour {public const int TotalFragments=10;public bool HasFinalKey,ExitUnlocked;}
public static class GameMenu {public static bool IsVisible;}
public static class DesktopInput {public static bool Pressed(UnityEngine.KeyCode c)=>false;}

public class FlashlightPickup:UnityEngine.MonoBehaviour {public bool IsHeld;public UnityEngine.Behaviour flashlightLight;}

namespace UnityEngine.Networking
{
 public class UploadHandler{}
 public class UploadHandlerRaw:UploadHandler{public UploadHandlerRaw(byte[] b){}}
 public class DownloadHandler{public string text;}
 public class DownloadHandlerBuffer:DownloadHandler{}
 public class UnityWebRequest:System.IDisposable
 {
  public enum Result{Success,ConnectionError}
  public UnityWebRequest(string url,string method){}
  public UploadHandler uploadHandler;public DownloadHandler downloadHandler;
  public int timeout;public long responseCode;public Result result;
  public void SetRequestHeader(string k,string v){}public object SendWebRequest()=>null;
  public void Abort(){}public void Dispose(){}
 }
}
