using System;
using UnityEngine;

namespace EscapeRoom.Research
{
    [Serializable] public sealed class LiveContextSnapshot
    {
        public double time_s;
        public string token="",target_id="",target_kind="",interact_key="",visible_fragment_id="",
            fragment_picture_id="",visible_fallen_picture_id="",hiding_kind="",hiding_key="";
        public bool in_reach,chase_active;
    }

    // Explicit engine telemetry, NOT a claim that CLIP recognized or localized an object.
    // Queries are restricted to nearby camera-visible objects. No hidden-item coordinates leave Unity.
    public sealed class LiveContextProbe
    {
        private GhostChase[] ghosts=new GhostChase[0];
        private PaperFragment[] fragments=new PaperFragment[0];
        private FallingPicture[] pictures=new FallingPicture[0];
        private HidingSpot[] spots=new HidingSpot[0];
        private float refreshAt,sampleAt;
        private LiveContextSnapshot sample;
        // Weak reference identities avoid version-specific Unity native ID APIs.
        // The same component keeps its token; destroyed objects are not retained.
        private sealed class ObservedIdentity { public string value; }
        private readonly System.Runtime.CompilerServices.ConditionalWeakTable<Component,ObservedIdentity> identities=
            new System.Runtime.CompilerServices.ConditionalWeakTable<Component,ObservedIdentity>();
        private long nextIdentity;
        public LiveContextSnapshot Sample(PlayerInteraction player,double now)
        {
            if(sample!=null && now>=sample.time_s && Time.realtimeSinceStartup<sampleAt)return sample;
            sampleAt=Time.realtimeSinceStartup+.2f;
            sample=new LiveContextSnapshot{time_s=now};
            if(player==null || player.View==null)return sample;
            Camera camera=player.View.GetComponent<Camera>();
            if(camera==null)return sample;
            if(Time.realtimeSinceStartup>=refreshAt)
            {
                refreshAt=Time.realtimeSinceStartup+2;
                ghosts=UnityEngine.Object.FindObjectsByType<GhostChase>(FindObjectsSortMode.None);
                fragments=UnityEngine.Object.FindObjectsByType<PaperFragment>(FindObjectsSortMode.None);
                pictures=UnityEngine.Object.FindObjectsByType<FallingPicture>(FindObjectsSortMode.None);
                spots=UnityEngine.Object.FindObjectsByType<HidingSpot>(FindObjectsSortMode.None);
            }
            foreach(var ghost in ghosts)
                if(ghost!=null && ghost.isActiveAndEnabled && ghost.player==player.transform && ghost.IsChasing && !ghost.HasCaughtPlayer)
                    sample.chase_active=true;
            Ray ray=PlayerInteraction.AimRay;
            var hits=Physics.RaycastAll(ray.origin,ray.direction,6,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
            foreach(var hit in hits)
            {
                if(hit.transform==player.transform || hit.transform.IsChildOf(player.transform))continue;
                Component target=null;float reach=0;string kind="",key="E";
                var fragment=hit.collider.GetComponentInParent<PaperFragment>();
                var torch=hit.collider.GetComponentInParent<FlashlightPickup>();
                var finalKey=hit.collider.GetComponentInParent<GoldenKeyPickup>();
                var hiding=hit.collider.GetComponentInParent<HidingSpot>();
                var red=hit.collider.GetComponentInParent<RedEscapeDoor>();
                var door=hit.collider.GetComponentInParent<DoorInteract>();
                if(fragment!=null && (fragment.revealPicture==null || fragment.revealPicture.HasFallen))
                {target=fragment;reach=fragment.pickupDistance;kind="fragment";Remember(fragment);}
                else if(torch!=null && !torch.IsHeld){target=torch;reach=torch.pickupDistance;key=torch.pickupKey.ToString();kind="flashlight";}
                else if(finalKey!=null && !finalKey.IsHeld){target=finalKey;reach=2.4f;kind="golden_key";}
                else if(hiding!=null && hiding.hidePoint!=null){target=hiding;reach=hiding.interactionDistance;key=hiding.interactionKey.ToString();kind="hiding";SetHiding(hiding);}
                else if(red!=null){target=red;reach=2.5f;kind="red_door";}
                else if(door!=null){target=door;reach=door.interactionDistance;kind="door";}
                if(target!=null)
                {
                    sample.target_id=Id(target);sample.target_kind=kind;sample.interact_key=key;
                    sample.in_reach=Vector3.Distance(ray.origin,hit.collider.bounds.center)<=reach;
                }
                break; // The first solid surface is the same obstruction used by interaction rays.
            }
            if(sample.visible_fragment_id.Length==0)
                foreach(var fragment in fragments)
                    if(fragment!=null && fragment.isActiveAndEnabled &&
                       (fragment.revealPicture==null || fragment.revealPicture.HasFallen) && Visible(camera,fragment,player))
                    {
                        Remember(fragment);
                        if(sample.target_kind.Length==0 && Vector3.Dot(ray.direction,(fragment.transform.position-ray.origin).normalized)>.985f)
                        {
                            sample.target_id=Id(fragment);sample.target_kind="fragment";sample.interact_key="E";
                            sample.in_reach=Vector3.Distance(ray.origin,fragment.transform.position)<=fragment.pickupDistance;
                        }
                        break;
                    }
            foreach(var picture in pictures)
                if(picture!=null && picture.isActiveAndEnabled && picture.HasFallen && Visible(camera,picture,player))
                {sample.visible_fallen_picture_id=Id(picture);break;}
            if(sample.hiding_kind.Length==0)
                foreach(var hiding in spots)
                    if(hiding!=null && hiding.isActiveAndEnabled && hiding.hidePoint!=null && Visible(camera,hiding,player))
                    {SetHiding(hiding);break;}
            sample.token=sample.chase_active+":"+sample.target_id+":"+sample.target_kind+":"+sample.in_reach+":"+sample.interact_key;
            return sample;
        }
        private void Remember(PaperFragment fragment)
        {
            sample.visible_fragment_id=fragment.fragmentID;
            if(fragment.revealPicture!=null && fragment.revealPicture.HasFallen)sample.fragment_picture_id=Id(fragment.revealPicture);
        }
        private void SetHiding(HidingSpot spot)
        {
            var presentation=spot.GetComponent<HidingSpotPresentation>();
            sample.hiding_kind=presentation!=null && presentation.lid!=null?"barrel":"wardrobe";
            sample.hiding_key=spot.interactionKey.ToString();
        }
        private string Id(Component item)
        {
            if(!identities.TryGetValue(item,out ObservedIdentity identity))
            {
                identity=new ObservedIdentity{value="observed_"+(++nextIdentity).ToString(System.Globalization.CultureInfo.InvariantCulture)};
                identities.Add(item,identity);
            }
            return identity.value;
        }
        private static bool Visible(Camera camera,Component item,PlayerInteraction player)
        {
            foreach(Collider shape in item.GetComponentsInChildren<Collider>())
            {
                if(shape==null || !shape.enabled || shape.isTrigger || (camera.cullingMask & (1<<shape.gameObject.layer))==0)continue;
                Vector3 center=shape.bounds.center;
                Vector3 viewport=camera.WorldToViewportPoint(center);
                if(viewport.z<=camera.nearClipPlane || viewport.x<0 || viewport.x>1 || viewport.y<0 || viewport.y>1 || Vector3.Distance(camera.transform.position,center)>8)continue;
                Vector3 toward=center-camera.transform.position;
                var hits=Physics.RaycastAll(camera.transform.position,toward.normalized,toward.magnitude+.02f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
                foreach(var hit in hits)
                {
                    if(hit.transform==player.transform || hit.transform.IsChildOf(player.transform))continue;
                    if(hit.transform==item.transform || hit.transform.IsChildOf(item.transform))return true;
                    break;
                }
            }
            return false;
        }
    }
}
