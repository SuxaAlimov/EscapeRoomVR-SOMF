
using UnityEngine;
using UnityEngine.AI;
using TMPro;

public class GhostChase : MonoBehaviour
{
    [Header("References")]
    public Transform player;
    public PlayerHiding playerHiding;

    [Header("Horror Sounds")]
    public AudioSource detectionSound;

    [Header("Movement")]
    public float chaseSpeed = 2.5f;
    public float acceleration = 8f;
    public float rotationSpeed = 5f;

    [Header("Detection")]
    public float detectionDistance = 15f;
    public float catchDistance = 1.5f;
    public float warningDistance = 7f;

    [Header("Search")]
    public float searchRadius = 5f;
    public float searchDuration = 8f;

    [Header("UI")]
    public TMP_Text runWarningText;
    public TMP_Text deathText;

    [Header("Warning Animation")]
    public float pulseSpeed = 4f;
    public float minTextScale = 0.9f;
    public float maxTextScale = 1.2f;

    private NavMeshAgent agent;
    private bool chasing;
    private bool caughtPlayer;
    private bool pathWarningShown;

    private float searchTimer;
    private float pulseTimer;
    private Vector3 lastKnownPosition;
    private Vector3 warningOriginalScale = Vector3.one;

    private void Awake()
    {
        if (runWarningText != null)
        {
            warningOriginalScale = runWarningText.transform.localScale;
            runWarningText.gameObject.SetActive(false);
        }

        if (deathText != null)
            deathText.gameObject.SetActive(false);

    }

    private void OnDisable()
    {
        HideRunWarning();
        if (deathText != null)
            deathText.gameObject.SetActive(false);
    }

    private void Start()
    {
        agent = GetComponent<NavMeshAgent>();

        if (agent == null)
        {
            Debug.LogError("GhostChase: NavMeshAgent is missing!");
            enabled = false;
            return;
        }

        if (player == null)
        {
            GameObject playerObject = GameObject.Find("Player");

            if (playerObject != null)
                player = playerObject.transform;
        }

        if (player == null)
        {
            Debug.LogError(
                "GhostChase: Assign the correct Player in the Inspector!"
            );
            enabled = false;
            return;
        }

        if (playerHiding == null)
            playerHiding = player.GetComponent<PlayerHiding>();

        if (!agent.isOnNavMesh)
        {
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit spawn, 3f, agent.areaMask))
                agent.Warp(spawn.position);
            if (!agent.isOnNavMesh)
            {
                Debug.LogError("GhostChase: Slendrina cannot reach the NavMesh. Bake Navigation for this scene.", this);
                enabled = false;
                return;
            }
        }

        agent.speed = chaseSpeed;
        agent.acceleration = acceleration;
        agent.angularSpeed = rotationSpeed * 100f;

        Debug.Log("GhostChase ready. Tracking: " + player.name);
    }

    private void Update()
    {
        if (agent == null || player == null || caughtPlayer)
            return;

        if (!agent.isOnNavMesh)
            return;

        bool isHidden =
            playerHiding != null && playerHiding.IsHidden;

        if (isHidden)
        {
            HideRunWarning();

            if (chasing)
            {
                chasing = false;
                searchTimer = searchDuration;
                lastKnownPosition = player.position;
            }

            SearchForPlayer();
            return;
        }

        float distance = Vector3.Distance(
            transform.position,
            player.position
        );

        if (distance <= detectionDistance && !chasing)
        {
            chasing = true;
            lastKnownPosition = player.position;

            if (detectionSound != null)
            {
                detectionSound.Play();
            }
        }
        else if (chasing)
        {
            lastKnownPosition = player.position;
        }

        UpdateRunWarning(distance);

        if (chasing)
        {
            agent.isStopped = false;
            agent.speed = chaseSpeed;
            agent.SetDestination(player.position);

            if (!agent.pathPending &&
                agent.hasPath &&
                agent.pathStatus != NavMeshPathStatus.PathComplete &&
                !pathWarningShown)
            {
                Debug.LogWarning(
                    "GhostChase: Incomplete path. Check the NavMesh."
                );
                pathWarningShown = true;
            }

            if (distance <= catchDistance)
                CatchPlayer();

            return;
        }

        SearchForPlayer();
    }

    private void UpdateRunWarning(float distance)
    {
        if (runWarningText == null)
            return;

        bool shouldWarn =
            chasing && distance <= warningDistance;

        if (!shouldWarn)
        {
            HideRunWarning();
            return;
        }

        if (!runWarningText.gameObject.activeSelf)
            runWarningText.gameObject.SetActive(true);

        pulseTimer += Time.deltaTime * pulseSpeed;

        float pulse = (Mathf.Sin(pulseTimer) + 1f) / 2f;

        float scale = Mathf.Lerp(
            minTextScale,
            maxTextScale,
            pulse
        );

        runWarningText.transform.localScale =
            warningOriginalScale * scale;

        runWarningText.color = new Color(
            1f,
            0f,
            0f,
            Mathf.Lerp(0.65f, 1f, pulse)
        );
    }

    private void HideRunWarning()
    {
        if (runWarningText != null &&
            runWarningText.gameObject.activeSelf)
        {
            runWarningText.gameObject.SetActive(false);
            runWarningText.transform.localScale =
                warningOriginalScale;
        }
    }

    private void SearchForPlayer()
    {
        if (agent == null || caughtPlayer || !agent.isOnNavMesh)
            return;

        if (searchTimer > 0f)
        {
            agent.isStopped = false;
            searchTimer -= Time.deltaTime;

            if (!agent.pathPending &&
                (!agent.hasPath ||
                 agent.remainingDistance <= 0.5f))
            {
                Vector3 randomPosition =
                    lastKnownPosition +
                    Random.insideUnitSphere * searchRadius;

                if (NavMesh.SamplePosition(
                    randomPosition,
                    out NavMeshHit hit,
                    searchRadius,
                    NavMesh.AllAreas))
                {
                    agent.SetDestination(hit.position);
                }
            }
        }
        else
        {
            agent.isStopped = true;
            chasing = false;
        }
    }

    private void CatchPlayer()
    {
        if (caughtPlayer)
            return;

        caughtPlayer = true;
        chasing = false;

        agent.isStopped = true;
        agent.ResetPath();

        HideRunWarning();

        if (deathText != null)
        {
            deathText.gameObject.SetActive(true);
            deathText.text = "YOU'RE DEAD!";
            deathText.color = Color.red;
        }

        Debug.Log("YOU'RE DEAD! The ghost caught the player.");
        
    }
}
