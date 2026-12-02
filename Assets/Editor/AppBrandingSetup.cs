using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Icon processing is editor-only. No textures, cameras or per-frame work are added to gameplay.
public sealed class AppBrandingSetup : IPreprocessBuildWithReport
{
    public const string AppName="Escape Room: Slendrina";
    private const string Root="Assets/Branding/Slendrina";
    private const string Generated=Root+"/Generated";
    private static readonly int[] ReferenceSizes={81,108,162,216,324,432};
    private static readonly Color32 Background=new Color32(22,6,9,255);
    public int callbackOrder=>-1100;

    private static void Folder(string path)
    {
        if(AssetDatabase.IsValidFolder(path))return;
        int cut=path.LastIndexOf('/');Folder(path.Substring(0,cut));
        AssetDatabase.CreateFolder(path.Substring(0,cut),path.Substring(cut+1));
    }
    private static Texture2D Import(string path,bool readable,bool transparent)
    {
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        TextureImporter importer=AssetImporter.GetAtPath(path) as TextureImporter;
        if(importer==null)throw new InvalidOperationException("Missing launcher texture: "+path);
        if(importer.textureType!=TextureImporterType.Default || importer.mipmapEnabled ||
            importer.isReadable!=readable || importer.npotScale!=TextureImporterNPOTScale.None ||
            importer.textureCompression!=TextureImporterCompression.Uncompressed ||
            importer.alphaIsTransparency!=transparent || importer.maxTextureSize!=2048 || !importer.sRGBTexture)
        {
            importer.textureType=TextureImporterType.Default;importer.mipmapEnabled=false;
            importer.isReadable=readable;importer.npotScale=TextureImporterNPOTScale.None;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency=transparent;importer.maxTextureSize=2048;
            importer.sRGBTexture=true;importer.SaveAndReimport();
        }
        Texture2D texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(texture==null)throw new InvalidOperationException("Cannot load launcher texture: "+path);
        return texture;
    }
    private static Texture2D Export(Texture2D source,int size,string stem,float scale=1,bool transparent=false)
    {
        if(size<1 || size>2048)throw new InvalidOperationException("Unexpected launcher size: "+size);
        Texture2D output=new Texture2D(size,size,TextureFormat.RGBA32,false);
        try
        {
            Color32[] pixels=new Color32[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float u=((x+.5f)/size-.5f)/scale+.5f,v=((y+.5f)/size-.5f)/scale+.5f;
                pixels[y*size+x]=source==null?Background:u<0 || u>1 || v<0 || v>1?
                    new Color32(0,0,0,0):(Color32)source.GetPixelBilinear(u,v);
            }
            output.SetPixels32(pixels);output.Apply(false,false);
            string path=Generated+"/"+stem+"_"+size+".png";byte[] bytes=output.EncodeToPNG();
            if(!File.Exists(path) || !File.ReadAllBytes(path).SequenceEqual(bytes))File.WriteAllBytes(path,bytes);
            return Import(path,false,transparent);
        }
        finally {UnityEngine.Object.DestroyImmediate(output);}
    }

    [MenuItem("Escape Room/App/1. Configure name and icons")]
    public static void Configure()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play mode before setting launcher icons.");
        Folder(Generated);
        Texture2D artwork=Import(Root+"/LauncherSource.png",true,false);
        Texture2D foreground=Import(Root+"/ForegroundSource.png",true,true);
        Dictionary<int,Texture2D> legacy=new Dictionary<int,Texture2D>();
        Dictionary<int,Texture2D> backgrounds=new Dictionary<int,Texture2D>(),foregrounds=new Dictionary<int,Texture2D>();
        foreach(int size in ReferenceSizes)
        {
            legacy[size]=Export(artwork,size,"Launcher");
            backgrounds[size]=Export(null,size,"AdaptiveBackground");
            // Extra transparent padding protects the face/key under adaptive circle/squircle masks.
            foregrounds[size]=Export(foreground,size,"AdaptiveForeground",.75f,true);
        }
        PlayerSettings.productName=AppName;
        int[] defaults=PlayerSettings.GetIconSizes(NamedBuildTarget.Unknown,IconKind.Any);
        if(defaults.Length==0)defaults=new[]{128};
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown,defaults.Select(size=>
        {
            if(!legacy.ContainsKey(size))legacy[size]=Export(artwork,size,"Launcher");
            return legacy[size];
        }).ToArray(),IconKind.Any);
        PlatformIconKind[] kinds=PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android);
        int assigned=0;
        foreach(PlatformIconKind kind in kinds)
        {
            if(kind.ToString().IndexOf("monochrome",StringComparison.OrdinalIgnoreCase)>=0)continue;
            PlatformIcon[] slots=PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android,kind);bool changed=false;
            foreach(PlatformIcon slot in slots)
            {
                if(slot.width!=slot.height)continue; // Do not replace unrelated Android TV banners.
                int size=slot.width;
                if(slot.minLayerCount>=2)
                {
                    if(!backgrounds.ContainsKey(size))backgrounds[size]=Export(null,size,"AdaptiveBackground");
                    if(!foregrounds.ContainsKey(size))foregrounds[size]=Export(foreground,size,"AdaptiveForeground",.75f,true);
                    // Unity Android's adaptive layer order: background, foreground (optional monochrome omitted).
                    slot.SetTextures(backgrounds[size],foregrounds[size]);
                }
                else
                {
                    if(!legacy.ContainsKey(size))legacy[size]=Export(artwork,size,"Launcher");
                    slot.SetTextures(legacy[size]);
                }
                changed=true;assigned++;
            }
            if(changed)PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android,kind,slots);
        }
        AssetDatabase.SaveAssets();
        if(assigned==0)Debug.LogWarning("Default icon configured. Android icon slots are unavailable: install Android Build Support and run this command again before the Quest APK.");
        else Debug.Log("App name and "+assigned+" Android launcher slots configured, including adaptive Background/Foreground. Rebuild/install the APK to see the icon on Quest. Generated PNGs: "+Generated);
        Selection.activeObject=artwork;
    }

    [MenuItem("Escape Room/App/2. Validate name and icons")]
    public static void Validate()
    {
        if(PlayerSettings.productName!=AppName)throw new BuildFailedException("App branding: run Escape Room/App/1. Configure name and icons.");
        Texture2D[] defaults=PlayerSettings.GetIcons(NamedBuildTarget.Unknown,IconKind.Any);
        if(defaults.Length==0 || defaults.Any(t=>t==null))throw new BuildFailedException("App branding: default launcher icon missing.");
        PlatformIconKind[] kinds=PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android);int adaptive=0;
        foreach(PlatformIconKind kind in kinds)
        {
            if(kind.ToString().IndexOf("monochrome",StringComparison.OrdinalIgnoreCase)>=0)continue;
            foreach(PlatformIcon slot in PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android,kind))
            {
                if(slot.width!=slot.height)continue;
                int layers=slot.minLayerCount>=2?2:1;
                if(layers==2)adaptive++;
                for(int i=0;i<layers;i++)
                    if(slot.layerCount<=i || slot.GetTexture(i)==null ||
                        !AssetDatabase.GetAssetPath(slot.GetTexture(i)).StartsWith(Generated+"/"))
                        throw new BuildFailedException("App branding: missing custom icon/layer for "+slot.width+"px. Run Configure name and icons.");
            }
        }
        if(adaptive==0)throw new BuildFailedException("App branding: Android adaptive slots unavailable. Install Android Build Support, configure icons and rebuild.");
        Debug.Log("App branding validated: custom default/Android icons and adaptive layers assigned. On-device launcher appearance still needs an APK test.");
    }
    public void OnPreprocessBuild(BuildReport report)
    {if(report.summary.platform==BuildTarget.Android)Validate();}
}
