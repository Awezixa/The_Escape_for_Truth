using System.Collections.Generic;
using UnityEngine;

public class GuardBrain : MonoBehaviour
{
    enum State { Patrol, Investigate, Chase, Search, Return }//if need add more states to perform other acctions add here
    /// <summary>
    /// Patrol - Follows waypoints around map
    /// Investigate - For thrown objects and distractions
    /// Chase - chasing the player
    /// Search - if player exits/ escapes chase
    /// Return - walks back along its own trail to where it left the patrol, so it never cuts through walls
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
    public float blackoutTimeout = 30f;     // how long a guard keeps trying to reach the breaker


    [Header("Searching")]
    public float searchTime = 5f;     // seconds spent looking around in place
    public float lookAngle = 60f;     // how far the guard turns to each side
    public int lookSweeps = 2;

    [Header("Returning to patrol")]
    public float returnSpeed = 2.5f;
    public float crumbSpacing = 0.5f;   // how often the guard drops a point on its trail while off the patrol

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

    // the route walked since leaving the patrol. Walking it backwards always gets the guard home without hitting a wall.
    readonly List<Vector2> trail = new List<Vector2>();
    float guardRadius = 0.3f;   // set from the collider, used to check a shortcut is wide enough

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

        Collider2D col = GetComponent<Collider2D>();
        if (col) guardRadius = Mathf.Max(col.bounds.extents.x, col.bounds.extents.y);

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
                if (searchTimer <= 0f) StartReturn();
                break;

            case State.Return:
                if (shouldChase) { StartChase(); break; }

                FaceMovement();
                if (trail.Count == 0) SetState(State.Patrol);   // back where it left the patrol, carry on from its current node
                break;
        }

        lastPos = transform.position;
    }

    // WaypointFollow moves the guard on patrol and PursuePlayer during a chase. The guard moves itself for the rest.
    void FixedUpdate()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver) return;

        if (state == State.Investigate)
            rb.linearVelocity = (investigateTarget - rb.position).normalized * investigateSpeed;
        else if (state == State.Search)
            rb.linearVelocity = Vector2.zero;
        else if (state == State.Return)
            FollowTrailBack();

        // remember where it has been while off the patrol
        if (state == State.Investigate || state == State.Chase)
        {
            if (trail.Count == 0 || Vector2.Distance(trail[trail.Count - 1], rb.position) >= crumbSpacing)
                trail.Add(rb.position);
        }
    }

    // ---- transitions ----

    // one place that switches the movement parts on and off
    void SetState(State next)
    {
        // leaving the patrol: start a new trail from the spot it left
        if (state == State.Patrol && next != State.Patrol)
        {
            trail.Clear();
            trail.Add(rb.position);
        }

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

    void StartReturn()
    {
        if (trail.Count == 0) { SetState(State.Patrol); return; }

        SetState(State.Return);
        ShortcutTrail();
        Debug.Log(name + " is heading back to its patrol");
    }

    public void Investigate(Vector2 position) => Investigate(position, investigateTimeout);

    public void Investigate(Vector2 position, float timeout)
    {
        if (state == State.Chase) return;   // already after the player

        investigateTarget = position;
        investigateTimer = timeout;
        SetState(State.Investigate);
        Debug.Log(name + " is investigating");
    }

    // the power went out: every guard that isn't already chasing heads for the breaker
    public static void RespondToBlackout(Vector2 position)
    {
        foreach (GuardBrain g in all) g.Investigate(position, g.blackoutTimeout);
    }


    // ---- helpers ----

    // walks to the newest point on the trail, then the one before it, until it is back at the patrol
    void FollowTrailBack()
    {
        if (trail.Count == 0) { rb.linearVelocity = Vector2.zero; return; }

        Vector2 target = trail[trail.Count - 1];
        Vector2 toTarget = target - rb.position;
        float step = returnSpeed * Time.fixedDeltaTime;

        if (toTarget.magnitude <= step)
        {
            rb.linearVelocity = toTarget / Time.fixedDeltaTime;   // lands on the point this step
            trail.RemoveAt(trail.Count - 1);
            ShortcutTrail();
        }
        else
        {
            rb.linearVelocity = toTarget.normalized * returnSpeed;
        }
    }

    // skips any part of the trail it can walk straight past, so it doesn't copy every zig-zag of the chase.
    // only points with a clear, guard-wide path are used, so it still can't clip a wall.
    void ShortcutTrail()
    {
        for (int i = 0; i < trail.Count - 1; i++)   // oldest point first, the furthest shortcut wins
        {
            Vector2 toPoint = trail[i] - rb.position;
            if (toPoint.sqrMagnitude < 0.0001f || !Physics2D.CircleCast(rb.position, guardRadius, toPoint.normalized, toPoint.magnitude, obstacleMask))
            {
                trail.RemoveRange(i + 1, trail.Count - i - 1);
                return;
            }
        }
    }

    // the guard is solid now, so it may never get within catchDistance. Touching the player during a chase also catches them.
    void OnCollisionStay2D(Collision2D collision)
    {
        if (state != State.Chase || !collision.gameObject.CompareTag("Player")) return;
        if (GameManager.Instance != null && !GameManager.Instance.IsGameOver) GameManager.Instance.PlayerCaught();
    }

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