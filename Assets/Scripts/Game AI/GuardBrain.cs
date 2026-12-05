using System.Collections.Generic;
using UnityEngine;

public class GuardBrain : MonoBehaviour
{
    enum State { Patrol, Investigate, Chase, Search }//if need add more states to perform other acctions add here
    /// <summary>
    /// Patrol - Follows waypoints around map
    /// Investigate - For thrown objects and distractions
    /// Chase - chasing the player
    /// Search - if player exits/ escapes chase
    /// </summary>





    [Header("Vision")]
    public float viewDistance = 6f;
    public float fieldOfView = 70f;      // total cone angle in degrees
    public LayerMask obstacleMask;       // tick Walls

    [Header("Chase")]
    [Range(0f, 1f)] public float chaseThreshold = 0.6f;   // suspicion needed before this guard chases
    public float catchDistance = 0.5f;

    [Header("Investigating noises")]
    public float investigateSpeed = 3.5f;
    public float arriveDistance = 1f;
    public float investigateTimeout = 8f;   // gives up if it can't get there (a wall in the way)

    [Header("Searching")]
    public float searchTime = 5f;     // seconds spent looking around in place
    public float lookAngle = 60f;     // how far the guard turns to each side
    public int lookSweeps = 2;

    //scripts that guard may need for behaviours
    [SerializeField] WaypointFollow patrol;
    [SerializeField] PursuePlayer pursue;

    State state = State.Patrol;
    Transform player;
    SuspicionMeter meter;
    Rigidbody2D rb;
    Vector2 lastPos;

    float searchTimer, searchBaseAngle;
    Vector2 investigateTarget;
    float investigateTimer;

    // every active guard, so a noise can reach all of them
    static readonly List<GuardBrain> all = new List<GuardBrain>();
    void OnEnable() => all.Add(this);
    void OnDisable() => all.Remove(this);

    // anything can call this: GuardBrain.MakeNoise(position, radius)
    public static void MakeNoise(Vector2 position, float radius)
    {
        foreach (GuardBrain g in all)
        {
            if (Vector2.Distance(g.transform.position, position) <= radius)
                g.Investigate(position);
        }
    }

    void Start()
    {
        if (!patrol) patrol = GetComponent<WaypointFollow>();
        if (!pursue) pursue = GetComponent<PursuePlayer>();
        rb = GetComponent<Rigidbody2D>();

        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p) player = p.transform;

        meter = FindFirstObjectByType<SuspicionMeter>();
        if (meter == null) Debug.LogWarning("GuardBrain: no SuspicionMeter found in the scene.");

        lastPos = transform.position;
        SetState(State.Patrol);
    }

    // ---- the state machine ----

    void Update()
    {
        if (!player || meter == null) return;
        if (GameManager.Instance.IsGameOver) return;

        bool sees = CanSeePlayer();

        // seeing the player raises suspicion, at a slower rate than a camera does
        if (sees && state != State.Chase) meter.SeenByGuard();

        bool shouldChase = sees && meter.suspicion >= chaseThreshold;

        switch (state)
        {
            case State.Patrol:
                FaceMovement();
                if (shouldChase) StartChase();
                break;

            case State.Investigate:
                if (shouldChase) { StartChase(); break; }//for when player breaks line of sight and breaks chase

                Vector2 toTarget = investigateTarget - (Vector2)transform.position;
                investigateTimer -= Time.deltaTime;

                if (toTarget.magnitude <= arriveDistance || investigateTimer <= 0f)
                    StartSearch();
                else
                    FaceDirection(toTarget);
                break;

            case State.Chase:
                if (!pursue.inChase) { StartSearch(); break; }   // PursuePlayer lost the player

                if (Vector2.Distance(transform.position, player.position) <= catchDistance)
                    GameManager.Instance.PlayerCaught();
                break;

            case State.Search:
                if (shouldChase) { StartChase(); break; }

                LookAround();
                if (searchTimer <= 0f) SetState(State.Patrol);   // the patrol resumes from its current node
                break;
        }

        lastPos = transform.position;
    }

    // the guard only drives its own movement while investigating
    void FixedUpdate()
    {
        if (state == State.Investigate)
            rb.linearVelocity = (investigateTarget - rb.position).normalized * investigateSpeed;
        else if (state == State.Patrol || state == State.Search)
            rb.linearVelocity = Vector2.zero;
    }

    // ---- transitions ----

    // one place that switches the movement parts on and off
    void SetState(State next)
    {
        state = next;
        rb.linearVelocity = Vector2.zero;

        pursue.inChase = next == State.Chase;
        pursue.enabled = next == State.Chase;
        patrol.enabled = next == State.Patrol;
    }

    void StartChase()
    {
        SetState(State.Chase);
        Debug.Log(name + " is pursuing the player!");
    }

    void StartSearch()
    {
        searchTimer = searchTime;
        searchBaseAngle = transform.eulerAngles.z;
        SetState(State.Search);
        Debug.Log(name + " is looking around");
    }

    public void Investigate(Vector2 position)
    {
        if (state == State.Chase) return;   // already after the player

        investigateTarget = position;
        investigateTimer = investigateTimeout;
        SetState(State.Investigate);
        Debug.Log(name + " is investigating a noise");
    }

    // ---- helpers ----

    void FaceMovement()
    {
        Vector2 delta = (Vector2)transform.position - lastPos;
        if (delta.sqrMagnitude > 0.00001f) FaceDirection(delta);
    }

    void FaceDirection(Vector2 direction)
    {
        transform.rotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.right, direction));
    }

    void LookAround()
    {
        searchTimer -= Time.deltaTime;

        float t = Mathf.Clamp01(1f - searchTimer / searchTime);   // 0 at the start of the search, 1 at the end
        float angle = searchBaseAngle + Mathf.Sin(t * Mathf.PI * 2f * lookSweeps) * lookAngle;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);     // the vision cone turns with it
    }

    bool CanSeePlayer()
    {
        Vector2 toPlayer = (Vector2)player.position - (Vector2)transform.position;
        float dist = toPlayer.magnitude;

        if (dist > viewDistance) return false;
        if (Vector2.Angle(transform.right, toPlayer) > fieldOfView / 2f) return false;

        // a wall between us blocks the view
        return !Physics2D.Raycast(transform.position, toPlayer.normalized, dist, obstacleMask);
    }

    // select the guard in the Scene view to see its cone edges
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 left = Quaternion.Euler(0, 0, fieldOfView / 2f) * transform.right * viewDistance;
        Vector3 right = Quaternion.Euler(0, 0, -fieldOfView / 2f) * transform.right * viewDistance;
        Gizmos.DrawLine(transform.position, transform.position + left);
        Gizmos.DrawLine(transform.position, transform.position + right);

        if (Application.isPlaying && state == State.Investigate)
            Gizmos.DrawWireSphere(investigateTarget, 0.4f);
    }
}