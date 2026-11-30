using System.Collections.Generic;
using UnityEngine;
using TMPro;

[DefaultExecutionOrder(-150)]
public class QuestKeyFlow : MonoBehaviour
{
    public static QuestKeyFlow Active {get;private set;}
    public const int TotalFragments=10;
    public const int UpstairsFragments=4;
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
        inventory.requiredFragments=TotalFragments;inventory.Completed+=SpawnFinalKey;
        ending=GetComponent<ForestEnding>();
        if(!ValidateFragmentPools(out string problem))
            throw new System.InvalidOperationException("Key placement: "+problem);
        int upstairsLeft=UpstairsFragments,downstairsLeft=TotalFragments-UpstairsFragments;
        // One fragment remains hidden behind a random painting, excluding Room 1.
        List<FallingPicture> pictures=new List<FallingPicture>(fragmentPaintings);
        pictures.RemoveAll(p=>p==null);
        FallingPicture picture=TakeDifferent(pictures,"EscapeRoom.HiddenPainting",fragmentPaintings);
        SpawnPiece(0,picture.transform,picture);
        if(IsUpstairs(picture.transform))upstairsLeft--;else downstairsLeft--;
        List<Transform> walls=UniquePoints(wallPoints);
        Transform wall=TakeDifferent(walls,"EscapeRoom.SingleWallFragment",wallPoints);
        SpawnPiece(1,wall);
        if(IsUpstairs(wall))upstairsLeft--;else downstairsLeft--;
        List<Transform> lower=CachePoints(false),upper=CachePoints(true);
        HashSet<Transform> occupied=new HashSet<Transform>{wall,picture.transform};
        lower.RemoveAll(p=>occupied.Contains(p));upper.RemoveAll(p=>occupied.Contains(p));
        for(int i=2;i<TotalFragments;i++)
        {
            bool upstairs=upstairsLeft>0;
            List<Transform> pool=upstairs?upper:lower;
            Transform anchor=TakeDifferent(pool,"EscapeRoom.GoldCache"+i,hidingPoints);
            occupied.Add(anchor);SpawnPiece(i,anchor);
            if(upstairs)upstairsLeft--;else downstairsLeft--;
        }
        if(upstairsLeft!=0 || downstairsLeft!=0)
            throw new System.InvalidOperationException("Key floor quotas were not fulfilled");
        // The optional car key uses a spare anchor and never counts as a quest fragment.
        List<Transform> carPoints=UniquePoints(hidingPoints);carPoints.RemoveAll(p=>occupied.Contains(p));
        Transform car=TakeDifferent(carPoints,"EscapeRoom.CarKeyCache",hidingPoints);
        CarKeyPickup.Create(car,carKeyMetal!=null?carKeyMetal:gold,carKeyPlastic);
        PlayerPrefs.Save();
    }
    public static bool IsUpstairs(Transform point)=>point!=null && point.GetComponentInParent<UpperFloorSetup>(true)!=null;
    private static List<Transform> UniquePoints(Transform[] source)
    {
        List<Transform> result=new List<Transform>();
        if(source!=null)foreach(Transform p in source)if(p!=null && !result.Contains(p))result.Add(p);
        return result;
    }
    private List<Transform> CachePoints(bool upstairs)
    {
        List<Transform> result=UniquePoints(hidingPoints);result.RemoveAll(p=>IsUpstairs(p)!=upstairs);return result;
    }
    public bool ValidateFragmentPools(out string problem)
    {
        if(CachePoints(false).Count<TotalFragments-UpstairsFragments || CachePoints(true).Count<UpstairsFragments)
        {problem="Assign at least six distinct downstairs caches and four upstairs caches";return false;}
        if(UniquePoints(wallPoints).Count<2 || fragmentPaintings==null || fragmentPaintings.Length<2 ||
            System.Array.Exists(fragmentPaintings,p=>p==null || p.name=="Painting_Frame"))
        {problem="Assign multiple wall anchors and paintings outside Room 1";return false;}
        // Cache anchors and wall/painting anchors must be separate so every floor quota can be met.
        foreach(Transform cache in UniquePoints(hidingPoints))
        {
            if(System.Array.IndexOf(wallPoints,cache)>=0 || System.Array.Exists(fragmentPaintings,p=>p.transform==cache))
            {problem="A cache is also assigned to a wall or painting";return false;}
        }
        problem=null;return true;
    }
    private static T TakeDifferent<T>(List<T> pool,string preference,T[] original) where T:UnityEngine.Object
    {
        if(pool.Count==0)throw new System.InvalidOperationException("No free key spawn anchors");
        Shuffle(pool);int previous=PlayerPrefs.GetInt(preference,-1);
        if(pool.Count>1 && System.Array.IndexOf(original,pool[0])==previous)
        {T swap=pool[0];pool[0]=pool[1];pool[1]=swap;}
        T chosen=pool[0];pool.RemoveAt(0);PlayerPrefs.SetInt(preference,System.Array.IndexOf(original,chosen));return chosen;
    }
    private void SpawnPiece(int index,Transform anchor,FallingPicture picture=null)
    {
        Transform part=CreateKey("GoldenFragment_"+index,index);
        part.SetPositionAndRotation(anchor.position-(picture!=null?anchor.forward*.065f:Vector3.zero),anchor.rotation);
        part.localScale=Vector3.one*1.4f;
        PaperFragment pickup=part.gameObject.AddComponent<PaperFragment>();pickup.fragmentID="GoldenPart"+index;pickup.revealPicture=picture;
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
            status.text="Key fragments: "+count+"/"+inventory.requiredFragments+"\nCar key: "+(car?"found":"not found");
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
        ShowMessage("All "+TotalFragments+" pieces found. Pick up the floating golden key!",10f);
    }
    public void TakeFinalKey()
    {
        HasFinalKey=true;GetComponent<PlayerInventory>().AddKey("GoldenMazeKey");
        EscapeRoom.Research.ResearchEvents.Puzzle(this,"take_final_key",true);
        ShowMessage("Now you can leave the maze, find a red door ASAP!!!!!",15f);
    }
    public bool UnlockExit()
    {
        if(ExitUnlocked)return true;
        if(!CanExit){EscapeRoom.Research.ResearchEvents.Puzzle(this,"unlock_red_exit",false,"missing_fragments_or_final_key");return false;}
        ExitUnlocked=true;
        HasFinalKey=false;
        PlayerInventory pocket=GetComponent<PlayerInventory>();
        if(pocket!=null)pocket.RemoveKey("GoldenMazeKey");
        foreach(GoldenKeyPickup key in FindObjectsByType<GoldenKeyPickup>(FindObjectsSortMode.None))
            if(key.IsHeld)key.Consume();
        EscapeRoom.Research.ResearchEvents.Puzzle(this,"unlock_red_exit",true);
        return true;
    }
    private Transform CreateKey(string name,int piece)
    {
        GameObject root=new GameObject(name);List<Renderer> renderers=new List<Renderer>();
        for(int segment=0;segment<TotalFragments;segment++)
        {
            if(piece>=0 && segment!=piece)continue;
            if(segment<4)
            {
                for(int j=0;j<3;j++)
                {
                    float angle=(segment*3+j)*Mathf.PI*2f/12f;
                    Add(root.transform,new Vector3(Mathf.Sin(angle)*.055f,.12f+Mathf.Cos(angle)*.055f,0),new Vector3(.034f,.016f,.018f),-angle*Mathf.Rad2Deg,renderers);
                }
            }
            else if(segment<8)
                Add(root.transform,new Vector3(0,.065f-(segment-4+.5f)*.05625f,0),new Vector3(.018f,.058f,.018f),0,renderers);
            else if(segment==8)
                Add(root.transform,new Vector3(.025f,-.105f,0),new Vector3(.05f,.018f,.018f),0,renderers);
            else Add(root.transform,new Vector3(.018f,-.145f,0),new Vector3(.037f,.016f,.018f),0,renderers);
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
