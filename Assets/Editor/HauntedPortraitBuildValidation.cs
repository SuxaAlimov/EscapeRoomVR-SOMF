using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public class HauntedPortraitBuildValidation : IPreprocessBuildWithReport
{
    public int callbackOrder=>24;
    [MenuItem("Escape Room/Validate haunted portraits")]
    public static void Validate()
    {
        foreach(string name in new[]{"Slendrina","Family"})
        {
            Material mat=Resources.Load<Material>("HauntedPortraits/"+name);
            if(mat==null || mat.shader==null || ShaderUtil.ShaderHasError(mat.shader))
                throw new BuildFailedException("Haunted portrait material/shader is invalid: "+name);
            foreach(string map in new[]{"_BaseMap","_ScareMap"})
                if(mat.GetTexture(map)==null)throw new BuildFailedException("Missing painted animation texture: "+name+" "+map);
        }
        foreach(string name in new[]{"IntroMusic","PortraitMouth","FamilyTurn"})
        {
            AudioClip clip=Resources.Load<AudioClip>("HauntedPortraits/"+name);
            if(clip==null || clip.length<.3f)throw new BuildFailedException("Missing haunted portrait/intro audio: "+name);
        }
        Material original=Resources.Load<Material>("HorrorPaintings/Portrait1");
        Material originalFamily=Resources.Load<Material>("HorrorPaintings/Portrait4");
        Material woman=Resources.Load<Material>("HauntedPortraits/Slendrina");
        Material family=Resources.Load<Material>("HauntedPortraits/Family");
        if(original==null || originalFamily==null || woman.GetTexture("_BaseMap")!=original.GetTexture("_BaseMap") || family.GetTexture("_BaseMap")!=originalFamily.GetTexture("_BaseMap"))
            throw new BuildFailedException("Haunted portraits must retain their original idle artwork");
        Debug.Log("Haunted portrait resources validated. Playtest first-encounter selection, flashlight/wall occlusion, in-canvas animation, intro mix and Quest appearance.");
    }
    public void OnPreprocessBuild(BuildReport report){Validate();}
}
