using System;
using EscapeRoom.Research;
using UnityEngine;

// Real new C# source and inventory logic, compiled with API facades. NO engine/render/XR simulation claim.
public sealed class SafeGameBehaviour:MonoBehaviour{}
public sealed class TestPassthroughBehaviour:MonoBehaviour{}
public sealed class TestPassthroughFeature:UnityEngine.XR.OpenXR.Features.OpenXRFeature{}
public sealed class EqualLookingComponent:MonoBehaviour
{
    public override bool Equals(object obj)=>obj is EqualLookingComponent;
    public override int GetHashCode()=>1;
}
public static class SmokeTests
{
    private static void Check(bool ok,string name){if(!ok)throw new Exception(name);}
    public static int Main()
    {
        var config=new ResearchRecordingSettings();Check(!config.recordingEnabled && config.framesPerSecond==1 && config.imageWidth==512,"opt-in defaults");
        Resources.Asset=config;ResearchRecorder.Attach(new PlayerInteraction());Check(GameObject.AddedComponents==0,"disabled recording installed components");
        var inventory=new PlayerInventory();inventory.AddKey("car");inventory.AddKey("car");Check(inventory.GetKeysSnapshot().Length==1,"duplicate changed key state");
        string[] keys=inventory.GetKeysSnapshot();keys[0]="tampered";Check(inventory.HasKey("car"),"snapshot exposed mutable inventory");Check(inventory.RemoveKey("car") && !inventory.RemoveKey("car"),"remove-key behavior changed");
        var fragments=new FragmentInventory();int completed=0;fragments.Completed+=()=>completed++;
        Check(!fragments.AddFragment("not-a-quest-piece"),"invalid fragment accepted");
        for(int i=0;i<10;i++)Check(fragments.AddFragment("GoldenPart"+i),"valid fragment rejected");
        Check(!fragments.AddFragment("GoldenPart0") && fragments.GetFragmentCount()==10 && completed==1 && fragments.HasAllFragments(),"fragment completion behavior changed");
        string[] copy=fragments.GetFragmentsSnapshot();copy[0]="tampered";Check(fragments.GetFragmentsSnapshot()[0]!="tampered","fragment snapshot mutable");
        UnityEngine.Object.ActiveObjects=new object[]{new SafeGameBehaviour{isActiveAndEnabled=true}};Resources.LoadedObjects=new object[0];
        Check(ResearchCaptureSafety.SceneOnlyCaptureAllowed(out _),"ordinary scene blocked");
        UnityEngine.Object.ActiveObjects=new object[]{new TestPassthroughBehaviour{isActiveAndEnabled=true}};Check(!ResearchCaptureSafety.SceneOnlyCaptureAllowed(out _),"active passthrough not blocked");
        UnityEngine.Object.ActiveObjects=new object[]{new TestPassthroughBehaviour{isActiveAndEnabled=false}};Check(ResearchCaptureSafety.SceneOnlyCaptureAllowed(out _),"disabled component falsely blocks");
        Resources.LoadedObjects=new object[]{new TestPassthroughFeature{enabled=true}};Check(!ResearchCaptureSafety.SceneOnlyCaptureAllowed(out _),"feature not blocked");
        byte[] rgba={1,2,3,4,5,6,7,8};ResearchPixelLayout.FlipRgbaRows(rgba,1,2);Check(rgba[0]==5 && rgba[4]==1,"pixel row conversion wrong");
        var probe=new LiveContextProbe();
        var id=typeof(LiveContextProbe).GetMethod("Id",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
        var observedA=new EqualLookingComponent();var observedB=new EqualLookingComponent();
        string tokenA=(string)id.Invoke(probe,new object[]{observedA});
        Check(tokenA==(string)id.Invoke(probe,new object[]{observedA}),"observed identity was not stable");
        Check(tokenA!=(string)id.Invoke(probe,new object[]{observedB}),"different observed components share identity");
        Console.WriteLine("PASS stable reference identities without obsolete Unity native IDs.");
        Console.WriteLine("PASS real inventory logic, immutable snapshots, opt-in guard, known-passthrough guard and optional row conversion (API facades).");
        Console.WriteLine("NOT Unity compilation, GPU/frame capture, real passthrough or Quest execution.");return 0;
    }
}
