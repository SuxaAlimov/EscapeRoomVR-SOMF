using System.Collections.Generic;
using UnityEngine;
using TMPro;

[DefaultExecutionOrder(-150)]
public class QuestKeyFlow : MonoBehaviour
{
    public static QuestKeyFlow Active {get;private set;}
    public Material gold;
    public Transform[] hidingPoints;
    public Material carKeyMetal, carKeyPlastic;
    public Transform[] wallPoints;
    public FallingPicture[] fragmentPaintings;
    public bool HasFinalKey {get;private set;}
    public bool ExitUnlocked {get;private set;}
    public bool CanExit => ExitUnlocked || (HasFinalKey && inventory != null && inventory.HasAllFragments());
    private FragmentInventory inventory;
    private TMP_Text message, status;
    private int shownCount=-1;
    private bool shownCarKey;
    private ForestEnding ending;
    private float messageUntil;
    private bool spawned;
    private PianoHeartGraphic pianoHeart;

    private void Awake()
    {
        Active=this;inventory=GetComponent<FragmentInventory>();
        inventory.requiredFragments=6;inventory.Completed+=SpawnFinalKey;
        ending=GetComponent<ForestEnding>();
        // The hidden piece changes paintings every run; Room 1 is not in this pool.
        int pictureIndex=Random.Range(0,fragmentPaintings.Length);
        int previousPaintingIndex=PlayerPrefs.GetInt("EscapeRoom.HiddenPainting",-1);
        if(pictureIndex==previousPaintingIndex && fragmentPaintings.Length>1)
            pictureIndex=(pictureIndex+Random.Range(1,fragmentPaintings.Length))%fragmentPaintings.Length;
        PlayerPrefs.SetInt("EscapeRoom.HiddenPainting",pictureIndex);
        FallingPicture picture=fragmentPaintings[pictureIndex];
        Transform hidden=CreateKey("GoldenFragment_0",0);
        hidden.SetPositionAndRotation(picture.transform.position-picture.transform.forward*.065f,picture.transform.rotation);
        PaperFragment hiddenPickup=hidden.gameObject.AddComponent<PaperFragment>();
        hiddenPickup.fragmentID="GoldenPart0";hiddenPickup.revealPicture=picture;

        int wallIndex=Random.Range(0,wallPoints.Length);
        int oldWall=PlayerPrefs.GetInt("EscapeRoom.SingleWallFragment",-1);
        if(wallIndex==oldWall && wallPoints.Length>1)
            wallIndex=(wallIndex+Random.Range(1,wallPoints.Length))%wallPoints.Length;
        PlayerPrefs.SetInt("EscapeRoom.SingleWallFragment",wallIndex);
        Transform wallPart=CreateKey("GoldenFragment_1",1);
        wallPart.SetPositionAndRotation(wallPoints[wallIndex].position,wallPoints[wallIndex].rotation);
        wallPart.localScale=Vector3.one*1.4f;
        wallPart.gameObject.AddComponent<PaperFragment>().fragmentID="GoldenPart1";
        List<Transform> points=new List<Transform>(hidingPoints);Shuffle(points);
        for(int i=2;i<6;i++)
        {
            int slot=i-2;
            int previousCacheIndex=PlayerPrefs.GetInt("EscapeRoom.GoldCache"+i,-1);
            if(System.Array.IndexOf(hidingPoints,points[slot])==previousCacheIndex)
            {
                Transform swap=points[slot];points[slot]=points[4];points[4]=swap;
            }
            PlayerPrefs.SetInt("EscapeRoom.GoldCache"+i,System.Array.IndexOf(hidingPoints,points[slot]));
            Transform part=CreateKey("GoldenFragment_"+i,i);
            part.SetPositionAndRotation(points[i-2].position,points[i-2].rotation);
            PaperFragment pickup=part.gameObject.AddComponent<PaperFragment>();pickup.fragmentID="GoldenPart"+i;
        }
        // Slot 5 is distinct from the four fragment cache slots (0..3).
        if(points.Count>5 && points[5]!=null)
            CarKeyPickup.Create(points[5],carKeyMetal!=null?carKeyMetal:gold,carKeyPlastic);
        PlayerPrefs.Save();
    }
    private void Start()
    {
        GhostChase ghost=FindFirstObjectByType<GhostChase>();
        if(ghost==null||ghost.deathText==null)return;
        GameObject go=new GameObject("EscapeQuest_Message",typeof(RectTransform),typeof(CanvasRenderer),typeof(TextMeshProUGUI));
        go.transform.SetParent(ghost.deathText.canvas.transform,false);
        message=go.GetComponent<TextMeshProUGUI>();message.font=ghost.deathText.font;message.fontSize=30;message.enableAutoSizing=true;message.fontSizeMin=20;message.fontSizeMax=30;message.textWrappingMode=TextWrappingModes.Normal;
        message.color=new Color(1f,.82f,.32f);message.alignment=TextAlignmentOptions.Center;message.raycastTarget=false;
        RectTransform rect=message.rectTransform;rect.anchorMin=new Vector2(.05f,.05f);rect.anchorMax=new Vector2(.95f,.23f);rect.offsetMin=rect.offsetMax=Vector2.zero;
        go.SetActive(false);
        GameObject readout=new GameObject("Quest_Inventory_Status",typeof(RectTransform),typeof(CanvasRenderer),typeof(TextMeshProUGUI));
        readout.transform.SetParent(ghost.deathText.canvas.transform,false);
        status=readout.GetComponent<TextMeshProUGUI>();status.font=ghost.deathText.font;
        status.enableAutoSizing=true;status.fontSizeMin=18;status.fontSizeMax=26;
        status.textWrappingMode=TextWrappingModes.NoWrap;status.alignment=TextAlignmentOptions.TopLeft;
        status.color=new Color(1f,.86f,.45f,.95f);status.raycastTarget=false;
        RectTransform area=status.rectTransform;area.anchorMin=new Vector2(.08f,.84f);area.anchorMax=new Vector2(.46f,.97f);
        area.offsetMin=area.offsetMax=Vector2.zero;
    }
    private static void Shuffle<T>(List<T> items)
    {
        for(int i=items.Count-1;i>0;i--){int j=Random.Range(0,i+1);T value=items[i];items[i]=items[j];items[j]=value;}
    }
    private void Update()
    {
        bool gameOver=PlayerInteraction.Active!=null && PlayerInteraction.Active.IsGameOver;
        if(message!=null && (Time.time>messageUntil || gameOver))message.gameObject.SetActive(false);
        if(status==null)return;
        status.gameObject.SetActive(!gameOver && (ending==null || !ending.HasStarted));
        int count=inventory.GetFragmentCount();
        PlayerInventory pocket=GetComponent<PlayerInventory>();
        bool car=pocket!=null && pocket.HasKey(CarKeyPickup.InventoryID);
        if(count!=shownCount || car!=shownCarKey)
        {
            shownCount=count;shownCarKey=car;
            status.text="Key fragments: "+count+"/6\nCar key: "+(car?"found":"not found");
        }
    }
    public void ShowMessage(string text,float seconds)
    {
        if(message==null)return;
        bool heart=text.Contains("♥") || text.Contains("❤");
        text=text.Replace("♥","").Replace("❤","").Replace("\uFE0F","").TrimEnd();
        if(pianoHeart==null && heart)
        {
            GameObject go=new GameObject("Piano_Red_Heart",typeof(RectTransform),typeof(CanvasRenderer),typeof(PianoHeartGraphic));go.transform.SetParent(message.transform,false);
            pianoHeart=go.GetComponent<PianoHeartGraphic>();pianoHeart.label=message;
        }
        if(pianoHeart!=null)pianoHeart.gameObject.SetActive(heart);
        message.text=text+(heart?"<space=1.3em>":"");message.gameObject.SetActive(true);messageUntil=Time.time+seconds;
        VRHudLayout vrHud=GetComponent<VRHudLayout>();if(vrHud!=null)vrHud.Refresh();
    }
    private void SpawnFinalKey()
    {
        if(spawned)return;spawned=true;
        Transform view=PlayerInteraction.CameraTransform;
        Transform key=CreateKey("Complete_Golden_Key",-1);
        Vector3 position=view.position+view.forward*.7f-Vector3.up*.18f;
        if(Physics.Raycast(view.position,view.forward,out RaycastHit hit,.85f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))position=hit.point-view.forward*.16f;
        key.position=position;key.gameObject.AddComponent<GoldenKeyPickup>();
        ShowMessage("All six pieces found. Pick up the floating golden key!",10f);
    }
    public void TakeFinalKey()
    {
        HasFinalKey=true;GetComponent<PlayerInventory>().AddKey("GoldenMazeKey");
        ShowMessage("Now you can leave the maze, find a red door ASAP!!!!!",15f);
    }
    public bool UnlockExit()
    {
        if(ExitUnlocked)return true;
        if(!CanExit)return false;
        ExitUnlocked=true;
        HasFinalKey=false;
        PlayerInventory pocket=GetComponent<PlayerInventory>();
        if(pocket!=null)pocket.RemoveKey("GoldenMazeKey");
        foreach(GoldenKeyPickup key in FindObjectsByType<GoldenKeyPickup>(FindObjectsSortMode.None))
            if(key.IsHeld)key.Consume();
        return true;
    }
    private Transform CreateKey(string name,int piece)
    {
        GameObject root=new GameObject(name);List<Renderer> renderers=new List<Renderer>();
        for(int segment=0;segment<6;segment++)
        {
            if(piece>=0 && segment!=piece)continue;
            if(segment<3)
            {
                for(int j=0;j<4;j++)
                {
                    float angle=(segment*4+j)*Mathf.PI*2f/12f;
                    Add(root.transform,new Vector3(Mathf.Sin(angle)*.055f,.12f+Mathf.Cos(angle)*.055f,0),new Vector3(.034f,.016f,.018f),-angle*Mathf.Rad2Deg,renderers);
                }
            }
            else if(segment==3)Add(root.transform,new Vector3(0,.02f,0),new Vector3(.018f,.09f,.018f),0,renderers);
            else if(segment==4)Add(root.transform,new Vector3(0,-.065f,0),new Vector3(.018f,.08f,.018f),0,renderers);
            else
            {
                Add(root.transform,new Vector3(0,-.125f,0),new Vector3(.018f,.05f,.018f),0,renderers);
                Add(root.transform,new Vector3(.025f,-.11f,0),new Vector3(.05f,.018f,.018f),0,renderers);
                Add(root.transform,new Vector3(.018f,-.145f,0),new Vector3(.037f,.016f,.018f),0,renderers);
            }
        }
        Bounds bounds=renderers[0].bounds;foreach(Renderer r in renderers)bounds.Encapsulate(r.bounds);
        Vector3 center=bounds.center;
        foreach(Transform child in root.transform)child.position-=center;
        BoxCollider collider=root.AddComponent<BoxCollider>();collider.size=bounds.size+new Vector3(.008f,.008f,.006f);
        return root.transform;
    }
    private void Add(Transform parent,Vector3 position,Vector3 scale,float angle,List<Renderer> renderers)
    {
        GameObject part=GameObject.CreatePrimitive(PrimitiveType.Cube);part.name="Gold_Key_Segment";part.transform.SetParent(parent,false);
        part.transform.localPosition=position;part.transform.localScale=scale;part.transform.localRotation=Quaternion.Euler(0,0,angle);
        Collider c=part.GetComponent<Collider>();c.enabled=false;Destroy(c);
        Renderer renderer=part.GetComponent<Renderer>();renderer.sharedMaterial=gold;renderers.Add(renderer);
    }
    private void OnDestroy(){if(inventory!=null)inventory.Completed-=SpawnFinalKey;if(Active==this)Active=null;}
}
