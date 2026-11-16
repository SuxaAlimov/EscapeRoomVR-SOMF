using UnityEngine;

// Optional item: never increments the main fragment quest and is kept in the pocket.
public class CarKeyPickup : MonoBehaviour
{
    public const string InventoryID = "OptionalCarKey";
    private bool collected;
    private Vector3 rest;

    public static void Create(Transform cache, Material metal, Material plastic)
    {
        GameObject root = new GameObject("Optional_Car_Key");
        root.transform.SetPositionAndRotation(cache.position, cache.rotation);
        Part(root.transform, PrimitiveType.Cube, "Key_Blade", new Vector3(0,-.05f,0), new Vector3(.026f,.12f,.012f), metal);
        Part(root.transform, PrimitiveType.Cube, "Key_Tooth_1", new Vector3(.018f,-.075f,0), new Vector3(.032f,.018f,.012f), metal);
        Part(root.transform, PrimitiveType.Cube, "Key_Tooth_2", new Vector3(.014f,-.102f,0), new Vector3(.026f,.018f,.012f), metal);
        Part(root.transform, PrimitiveType.Cube, "Old_Black_Fob", new Vector3(0,.035f,0), new Vector3(.085f,.09f,.028f), plastic!=null?plastic:metal);
        for(int i=0;i<12;i++)
        {
            float angle=i*Mathf.PI*2/12;
            Transform ring=Part(root.transform,PrimitiveType.Cube,"Key_Ring",new Vector3(Mathf.Sin(angle)*.026f,.096f+Mathf.Cos(angle)*.026f,0),new Vector3(.016f,.007f,.007f),metal);
            ring.localRotation=Quaternion.Euler(0,0,-angle*Mathf.Rad2Deg);
        }
        BoxCollider pickup=root.AddComponent<BoxCollider>();pickup.center=new Vector3(0,.005f,0);pickup.size=new Vector3(.10f,.25f,.05f);
        root.AddComponent<CarKeyPickup>();
    }
    private static Transform Part(Transform parent,PrimitiveType shape,string name,Vector3 position,Vector3 scale,Material material)
    {
        GameObject go=GameObject.CreatePrimitive(shape);go.name=name;go.transform.SetParent(parent,false);
        go.transform.localPosition=position;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=material;
        Collider collider=go.GetComponent<Collider>();collider.enabled=false;Destroy(collider);return go.transform;
    }
    private void Start(){rest=transform.position;InteractableHint.Attach(gameObject);}
    private void Update()
    {
        if(collected)return;
        transform.position=rest+Vector3.up*Mathf.Sin(Time.time*1.4f)*.012f;
        if(!PlayerInteraction.TryPickup(transform,2.4f,KeyCode.E))return;
        PlayerInventory inventory=PlayerInteraction.Active!=null?PlayerInteraction.Active.GetComponent<PlayerInventory>():null;
        if(inventory==null)return;
        collected=true;inventory.AddKey(InventoryID);
        if(QuestKeyFlow.Active!=null)QuestKeyFlow.Active.ShowMessage("Car key found. Optional escape unlocked: find the car outside.",9f);
        gameObject.SetActive(false);Destroy(gameObject);
    }
}
