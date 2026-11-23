using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public class ImportedForestValidation : IPreprocessBuildWithReport
{
    public int callbackOrder=>20;
    [MenuItem("Escape Room/Validate imported forest")]
    public static void Validate()
    {
        ImportedForestVisual.ValidateSource();
        ForestPavingPatches.ValidateAssets();
        Material paving=Resources.Load<Material>("ForestPaving/Surface");
        if(ShaderUtil.ShaderHasError(paving.shader))throw new BuildFailedException("Forest paving shader has compilation errors");
        Debug.Log("Supplied forest geometry/materials validated. Test lighting, tree collisions, weather and frame rate on the Quest headset.");
    }
    public void OnPreprocessBuild(BuildReport report){Validate();}
}
