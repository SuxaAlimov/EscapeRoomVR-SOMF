using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

// Fail before an APK ships with missing sound, a broken receiver or unbundled native artwork.
public class TelephoneBuildValidation : IProcessSceneWithReport
{
    public int callbackOrder => 115;
    public void OnProcessScene(Scene scene,BuildReport report)
    {if(report!=null && scene.path==QuestBuildSetup.ScenePath)Check(scene);}
    [MenuItem("Escape Room/Validate telephone and clown")]
    public static void ValidateActive()
    {Check(SceneManager.GetActiveScene());Debug.Log("Telephone, native clown surfaces and supplied sound references validated. Test the encounter in Play Mode and on Quest.");}
    private static void Check(Scene scene)
    {
        var roots=scene.GetRootGameObjects();
        HauntedTelephone[] phones=roots.SelectMany(root=>root.GetComponentsInChildren<HauntedTelephone>(true)).ToArray();
        if(phones.Length!=1)Fail("Expected one telephone in the library of the updated scene.");
        HauntedTelephone phone=phones[0];
        if(phone.receiver==null || phone.receiverCradle==null || phone.ambushSpot==null || phone.cordMaterial==null || phone.GetComponent<Collider>()==null)
            Fail("Assign the telephone's receiver, cradle, apparition marker, cord and interaction collider.");
        if(phone.voiceLine==null || Mathf.Abs(phone.voiceLine.length-7)>0.06f)Fail("The telephone voice must contain its first seven seconds.");
        if(phone.effect==null || phone.effect.length<20 || phone.attack==null || phone.attack.length<2.8f || phone.ringSound==null)
            Fail("Assign the full supplied telephone effect, clown attack and bell ring.");
        if(Resources.Load<TextAsset>(PennywiseActor.ResourceName)==null || Resources.Load<TextAsset>(PennywiseActor.BoilerResourceName)==null)Fail("Missing PennywiseGeometry resource.");
        foreach(string name in PennywiseActor.SurfaceNames)
        {
            Material surface=Resources.Load<Material>("Pennywise/"+name);if(surface==null || surface.shader==null || !surface.shader.isSupported)Fail("Missing clown material/shader: "+name);
            if(name=="ImportedSuit" || name=="ImportedHair" || name=="RoaringFace" || name=="SmilingFace")
            {
                Texture2D color=surface.GetTexture("_BaseMap") as Texture2D;
                if(color==null)Fail("Missing source color texture for "+name);
                TextureImporter importer=AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(color)) as TextureImporter;
                if(importer==null || importer.textureType!=TextureImporterType.Default || !importer.sRGBTexture)
                    Fail("Use Default/sRGB color import settings for "+name);
            }
        }
        foreach(string name in new[]{"Skin","Nails","Sleeve"})
            if(Resources.Load<Material>("PlayerHands/"+name)==null)Fail("Missing tracked-hand surface: "+name);
        PlayerScareOverlay boiler=roots.SelectMany(root=>root.GetComponentsInChildren<PlayerScareOverlay>(true)).FirstOrDefault();
        if(boiler==null || boiler.scream!=phone.attack)Fail("The boiler must use the supplied Pennywise attack recording.");
    }
    private static void Fail(string reason){throw new BuildFailedException("Telephone/clown setup: "+reason);}
}
