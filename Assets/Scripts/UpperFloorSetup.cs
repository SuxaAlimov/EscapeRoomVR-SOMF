using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// Serialized architecture is visible in Scene view and present before navigation bakes.
[DefaultExecutionOrder(-130)]
public class UpperFloorSetup : MonoBehaviour
{
    public Transform structure;
    private void Awake()
    {
        HauntedPortrait.Install(structure);
        // Also clean an older scene retained in an editor session after pulling this fix.
        GameObject corridor=GameObject.Find("Long_Corridor_2");
        Transform cap=corridor!=null?corridor.transform.Find("Wall_Right_Back_Room6 (1)"):null;
        if(cap!=null){cap.gameObject.SetActive(false);Destroy(cap.gameObject);}
    }
    private void Start()
    {
        // Interactive doors, paintings and hiding places remain outside this static batch.
        if(structure!=null)
        {
            bool alreadyBatched=false;
            foreach(Renderer renderer in structure.GetComponentsInChildren<Renderer>(true))
                if(renderer.isPartOfStaticBatch){alreadyBatched=true;break;}
            if(!alreadyBatched)StaticBatchingUtility.Combine(structure.gameObject);
        }
        StartCoroutine(CheckNavigation());
    }
    private IEnumerator CheckNavigation()
    {
        // HouseNavigation (-100) builds from physical colliders later in the same frame.
        yield return null;
        Vector3 foot=new Vector3(5.25f,.1f,-61);
        if(!NavMesh.SamplePosition(foot,out NavMeshHit start,1,NavMesh.AllAreas))
        {Debug.LogError("Upper floor: no navigation at the library stair entrance",this);yield break;}
        NavMeshPath path=new NavMeshPath();int count=0;
        foreach(Transform anchor in GetComponentsInChildren<Transform>())
        {
            if(!anchor.name.StartsWith("Upper_Room_") || !anchor.name.EndsWith("_Patrol"))continue;
            count++;
            if(!NavMesh.SamplePosition(anchor.position,out NavMeshHit end,.8f,NavMesh.AllAreas) ||
                !NavMesh.CalculatePath(start.position,end.position,NavMesh.AllAreas,path) || path.status!=NavMeshPathStatus.PathComplete)
                Debug.LogError("Upper floor: stair/room navigation is disconnected: "+anchor.name,this);
        }
        if(count!=9)Debug.LogError("Upper floor requires nine room patrol anchors",this);
    }
}
