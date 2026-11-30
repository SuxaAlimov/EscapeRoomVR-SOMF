using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using TMPro;

[RequireComponent(typeof(NavMeshAgent))]
public class GhostChase : MonoBehaviour
{
    public Transform player;
    public PlayerHiding playerHiding;
    public AudioSource detectionSound;
    public float chaseSpeed = 2.5f;
    public float acceleration = 8f;
    public float rotationSpeed = 5f;
    public float detectionDistance = 15f;
    public float catchDistance = 1.3f;
    public float warningDistance = 7f;
    public float searchRadius = 5f;
    public float searchDuration = 8f;
    public float fieldOfView = 150f;
    public float patrolSpeed = 1.7f;
    [Tooltip("Room centers used for patrol, including rooms 1-9.")]
    public Transform[] patrolPoints;
    [Tooltip("Only rooms 5-9 belong in this array.")]
    public Transform[] spawnPoints;
    public TMP_Text runWarningText;
    public TMP_Text deathText;
    public float pulseSpeed = 4f;
    public float minTextScale = 0.9f;
    public float maxTextScale = 1.2f;

    public bool IsChasing => state == State.Chase;
    public bool HasCaughtPlayer => state == State.Caught;
    public bool DeathScreenReady {get;private set;}

    private enum State { Patrol, Chase, Search, Caught }
    private State state;
    private NavMeshAgent agent;
    private NavMeshPath route;
    private Vector3 lastSeenPosition;
    private Vector3 warningScale = Vector3.one;
    private float searchUntil;
    private float nextPlan;
    private float nextSight;
    private float lastDetectionCue=-100f;
    private float lastVisible=-100f;
    private float pulse;
    private float stuckTime;
    private bool visible;
    private bool wasHidden;
    private int lastPatrol = -1;

    private Vector3 PlayerPosition
    {
        get
        {
            // Room-scale movement can move the headset away from the Player root.
            Transform view = PlayerInteraction.CameraTransform;
            return view != null ? new Vector3(view.position.x, player.position.y, view.position.z)
                : player.position;
        }
    }

    private void Awake()
    {
        route = new NavMeshPath();
        agent = GetComponent<NavMeshAgent>();
        // HouseNavigation builds the collider-based NavMesh before Start runs.
        agent.enabled = false;
        if (runWarningText != null)
        {
            warningScale = runWarningText.transform.localScale;
            runWarningText.gameObject.SetActive(false);
        }
        if (deathText != null) deathText.gameObject.SetActive(false);
    }

    private void Start()
    {
        if (player == null)
        {
            PlayerHiding found = FindFirstObjectByType<PlayerHiding>();
            if (found != null) player = found.transform;
        }
        ResolveRoomAnchors();
        if (player == null || !SpawnInLateRoom())
        {
            Debug.LogError("GhostChase: Assign rooms 5-9 as spawn points and ensure they have a NavMesh.", this);
            enabled = false;
            return;
        }
        playerHiding = player.GetComponent<PlayerHiding>();
        agent.speed = patrolSpeed;
        agent.acceleration = Mathf.Min(acceleration, 4.5f);
        agent.angularSpeed = 150f;
        agent.stoppingDistance = 0.2f;
        agent.updatePosition = true;
        agent.updateRotation = true;
        state = State.Patrol;
        ChooseRoom();
    }

    private void ResolveRoomAnchors()
    {
        if (patrolPoints != null && patrolPoints.Length > 0 &&
            spawnPoints != null && spawnPoints.Length > 0) return;
        // Older scene copies share this script; use their existing floor centers
        // when they do not yet have the explicit room markers from SLENDRINA.
        List<Transform> patrol = new List<Transform>();
        List<Transform> lateRooms = new List<Transform>();
        foreach (Transform candidate in FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            int room = 0;
            var match=System.Text.RegularExpressions.Regex.Match(candidate.name,@"^Floor_Room(\d+)(?:_|$)");
            if(match.Success)int.TryParse(match.Groups[1].Value,out room);
            if (candidate.name == "Floor_Junction_Room") room = 9;
            if (room == 0) continue;
            patrol.Add(candidate);
            if (room >= 5) lateRooms.Add(candidate);
        }
        if (patrolPoints == null || patrolPoints.Length == 0) patrolPoints = patrol.ToArray();
        if (spawnPoints == null || spawnPoints.Length == 0) spawnPoints = lateRooms.ToArray();
    }

    private bool SpawnInLateRoom()
    {
        if (spawnPoints == null || spawnPoints.Length == 0) return false;
        int last = PlayerPrefs.GetInt("Slendrina.LastSpawnRoom", -1);
        int start = UnityEngine.Random.Range(0, spawnPoints.Length);
        // Prefer a different room from the previous play session; fall back only
        // if no alternative spawn has a walkable floor.
        for (int pass = 0; pass < 2; pass++)
        for (int i = 0; i < spawnPoints.Length; i++)
        {
            int index = (start + i) % spawnPoints.Length;
            if (pass == 0 && spawnPoints.Length > 1 && index == last) continue;
            Transform point = spawnPoints[index];
            if (point == null) continue;
            for (int attempt = 0; attempt < 8; attempt++)
            {
                Vector2 offset = UnityEngine.Random.insideUnitCircle * 0.8f;
                Vector3 candidate = point.position + new Vector3(offset.x, 0f, offset.y);
                if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 0.7f, agent.areaMask)) continue;
                if (Mathf.Abs(hit.position.y - point.position.y) > 0.4f) continue;
                if (!ClearBodyAt(hit.position)) continue;
                transform.position = hit.position;
                transform.rotation = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f);
                agent.enabled = true;
                if (!agent.Warp(hit.position)) { agent.enabled = false; continue; }
                PlayerPrefs.SetInt("Slendrina.LastSpawnRoom", index);
                PlayerPrefs.Save();
                return true;
            }
        }
        return false;
    }

    private void Update()
    {
        if(GameMenu.IsVisible)return;
        if (!agent.enabled || !agent.isOnNavMesh || player == null || state == State.Caught) return;
        bool hidden = playerHiding != null && playerHiding.IsHidden;
        if (hidden && !wasHidden)
        {
            // Forget the hiding location and walk to another room instead of camping.
            visible = false;
            state = State.Patrol;
            agent.ResetPath();
            ChooseRoom();
        }
        wasHidden = hidden;
        if (Time.time >= nextSight)
        {
            nextSight = Time.time + 0.12f;
            visible = !hidden && CanSeePlayer();
        }
        if (visible)
        {
            if (state != State.Chase && detectionSound != null &&
                Time.time-lastDetectionCue>=30f && Time.time-lastVisible>=4f)
            {
                detectionSound.Play();
                lastDetectionCue=Time.time;
            }
            lastVisible=Time.time;
            state = State.Chase;
            lastSeenPosition = PlayerPosition;
            if (Time.time >= nextPlan)
            {
                Plan(lastSeenPosition);
                nextPlan = Time.time + 0.25f;
            }
            if (Vector3.Distance(transform.position, PlayerPosition) <= catchDistance && CanSeePlayer())
            {
                CatchPlayer();
                if(state==State.Caught)return; // The capture sequence now owns the disabled agent.
            }
        }
        else if (state == State.Chase)
        {
            state = State.Search;
            searchUntil = Time.time + searchDuration;
            Plan(lastSeenPosition); // Remember only where she last actually saw the player.
            nextPlan = Time.time + 0.5f;
        }
        else if (state == State.Search)
        {
            if (Time.time >= searchUntil)
            {
                state = State.Patrol;
                ChooseRoom();
            }
            else if (Arrived() && Time.time >= nextPlan)
            {
                Vector2 offset = UnityEngine.Random.insideUnitCircle * searchRadius;
                Plan(lastSeenPosition + new Vector3(offset.x, 0f, offset.y));
                nextPlan = Time.time + 0.8f;
            }
        }
        else if (state == State.Patrol && Arrived() && Time.time >= nextPlan)
            ChooseRoom();

        if (!agent.pathPending && agent.hasPath &&
            agent.pathStatus != NavMeshPathStatus.PathComplete && Time.time >= nextPlan)
        {
            agent.ResetPath();
            if (state == State.Chase) Plan(lastSeenPosition); else ChooseRoom();
            nextPlan = Time.time + 0.8f;
        }
        // Keep a straight-line escape margin, including the optional gentle VR speed.
        QuestPlayerRig rig=player.GetComponent<QuestPlayerRig>();
        FirstPersonController desktop=player.GetComponent<FirstPersonController>();
        float walk=rig!=null && rig.IsVR?rig.WalkSpeed:desktop!=null?desktop.moveSpeed:3.2f;
        float pursuitSpeed=Mathf.Min(chaseSpeed,walk*.82f);
        agent.speed=state==State.Chase?pursuitSpeed:Mathf.Min(patrolSpeed,pursuitSpeed*.8f);
        UpdateWarning(state == State.Chase && visible &&
            Vector3.Distance(transform.position, PlayerPosition) <= warningDistance);
    }

    private bool CanSeePlayer()
    {
        Transform view = PlayerInteraction.CameraTransform;
        Vector3 target = view != null ? view.position : player.position + Vector3.up * 0.6f;
        Vector3 eye = transform.position + Vector3.up * 1.55f;
        Vector3 direction = target - eye;
        if (direction.magnitude > detectionDistance) return false;
        Vector3 flat = Vector3.ProjectOnPlane(direction, Vector3.up);
        if (flat.magnitude > 2f && Vector3.Angle(transform.forward, flat) > fieldOfView * 0.5f) return false;
        RaycastHit[] hits = Physics.RaycastAll(eye, direction.normalized, direction.magnitude,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (RaycastHit hit in hits)
        {
            if (hit.transform == transform || hit.transform.IsChildOf(transform)) continue;
            return hit.transform == player || hit.transform.IsChildOf(player);
        }
        return true; // Ray ended at the camera without an intervening solid object.
    }

    private bool Plan(Vector3 position)
    {
        if (route == null) route = new NavMeshPath();
        if (!NavMesh.SamplePosition(position, out NavMeshHit hit, 1.3f, agent.areaMask)) return false;
        if (!agent.CalculatePath(hit.position, route) || route.status != NavMeshPathStatus.PathComplete) return false;
        agent.isStopped = false;
        return agent.SetPath(route);
    }

    private bool Arrived()
    {
        return !agent.pathPending && (!agent.hasPath || agent.remainingDistance <= 0.5f);
    }

    private void ChooseRoom()
    {
        nextPlan = Time.time + 0.8f;
        if (patrolPoints == null || patrolPoints.Length == 0) return;
        int start = UnityEngine.Random.Range(0, patrolPoints.Length);
        for (int pass = 0; pass < 2; pass++)
        for (int i = 0; i < patrolPoints.Length; i++)
        {
            int index = (start + i) % patrolPoints.Length;
            Transform point = patrolPoints[index];
            if (point == null || (pass == 0 && index == lastPatrol)) continue;
            if (Vector3.Distance(transform.position, point.position) < 3f) continue;
            if (playerHiding != null && playerHiding.IsHidden &&
                Vector3.Distance(point.position, playerHiding.CurrentSpot != null
                    ? playerHiding.CurrentSpot.transform.position : PlayerPosition) < 7f) continue;
            if (!Plan(point.position)) continue;
            lastPatrol = index;
            return;
        }
    }

    private void LateUpdate()
    {
        if (agent == null || !agent.enabled || !agent.isOnNavMesh || state == State.Caught) return;
        // Let the native NavMeshAgent own movement. Manually feeding nextPosition
        // back into its transform can stall the simulation against floor contacts.
        Vector3 heading = agent.desiredVelocity;
        heading.y = 0f;
        bool doorInWay = false;
        if (heading.sqrMagnitude > 0.001f)
        {
            foreach (RaycastHit hit in Physics.SphereCastAll(transform.position + Vector3.up,
                0.25f, heading.normalized, 0.9f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform == transform || hit.transform.IsChildOf(transform)) continue;
                DoorInteract door = hit.collider.GetComponentInParent<DoorInteract>();
                if (door == null) continue;
                door.OpenForEnemy(transform);
                if (hit.distance < 0.4f) doorInWay = true;
            }
        }
        agent.isStopped = doorInWay;
        if (agent.hasPath && !agent.pathPending && agent.remainingDistance > 0.6f &&
            agent.velocity.sqrMagnitude < 0.01f && !doorInWay)
        {
            stuckTime += Time.deltaTime;
            if (stuckTime > 3f)
            {
                agent.ResetPath();
                if (state == State.Chase) Plan(lastSeenPosition); else ChooseRoom();
                stuckTime = 0f;
            }
        }
        else stuckTime = 0f;
    }

    private bool ClearBodyAt(Vector3 position)
    {
        foreach (Collider shape in Physics.OverlapCapsule(position + Vector3.up * 0.38f,
            position + Vector3.up * 1.5f, 0.28f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            if (shape.transform != transform && !shape.transform.IsChildOf(transform)) return false;
        return true;
    }

    private void UpdateWarning(bool show)
    {
        if (runWarningText == null) return;
        runWarningText.gameObject.SetActive(show);
        if (!show) { runWarningText.transform.localScale = warningScale; return; }
        runWarningText.text = "RUN! RUN! RUN!";
        float proximity = 1f - Mathf.Clamp01(Vector3.Distance(transform.position, PlayerPosition) / warningDistance);
        pulse += Time.deltaTime * Mathf.Lerp(1.2f, 2.4f, proximity);
        float phase = Mathf.Repeat(pulse, 1f);
        float first = Mathf.Exp(-Mathf.Pow((phase - 0.12f) / 0.055f, 2f));
        float second = 0.65f * Mathf.Exp(-Mathf.Pow((phase - 0.32f) / 0.065f, 2f));
        float beat = Mathf.Clamp01(first + second);
        runWarningText.transform.localScale = warningScale * Mathf.Lerp(minTextScale, maxTextScale, beat);
        runWarningText.color = new Color(1f, 0.08f * beat, 0f, Mathf.Lerp(0.65f, 1f, beat));
    }

    private void CatchPlayer()
    {
        if(PlayerScareOverlay.GraceActive)return;
        state = State.Caught;
        CharacterController controller = player != null ? player.GetComponent<CharacterController>() : null;
        if (controller != null) controller.enabled = false;
        if (PlayerInteraction.Active != null) PlayerInteraction.Active.IsGameOver = true;
        EscapeRoom.Research.ResearchEvents.Outcome(this,false,"slendrina_capture");
        agent.isStopped = true;
        agent.ResetPath();
        UpdateWarning(false);
        PlayerCaptureSequence capture=GetComponent<PlayerCaptureSequence>();
        if(capture!=null && capture.Begin(player))return;
        ShowDeathScreen();
    }

    public void ShowDeathScreen()
    {
        DeathScreenReady=true;GameMenu.QueueDeath();
        if (deathText != null)
        {
            deathText.text = "YOU'RE DEAD!";
            deathText.color = Color.red;
            deathText.gameObject.SetActive(true);
        }
    }

    private void OnDisable()
    {
        UpdateWarning(false);
        if (deathText != null) deathText.gameObject.SetActive(false);
    }
}
