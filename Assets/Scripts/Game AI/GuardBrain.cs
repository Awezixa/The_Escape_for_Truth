using UnityEngine;

public class GuardBrain : MonoBehaviour
{
    public float viewDistance = 6f;
    public float fieldOfView = 70f;      // total cone angle in degrees
    public LayerMask obstacleMask;       // tick Walls

    [Range(0f, 1f)] public float chaseThreshold = 0.6f;   // suspicion needed before this guard chases
    public float catchDistance = 0.5f;                    // how close counts as caught

    [SerializeField] WaypointFollow patrol;
    [SerializeField] PursuePlayer pursue;

    Transform player;
    SuspicionMeter meter;
    Vector2 lastPos;

    //for pause and look around for player after leaving chase
    public float searchTime = 5f;     // seconds spent looking around in place
    public float lookAngle = 60f;     // how far the guard turns to each side
    public int lookSweeps = 2;
    bool wasChasing;
    float searchTimer;
    float searchBaseAngle;



    void Start()
    {
        if (!patrol) patrol = GetComponent<WaypointFollow>();//to check and make sure guard is patrolling
        if (!pursue) pursue = GetComponent<PursuePlayer>();//to change to pursue when player has enough suspicion

        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p) player = p.transform;

        meter = FindFirstObjectByType<SuspicionMeter>();
        if (meter == null) Debug.LogWarning("GuardBrain: no SuspicionMeter found in the scene.");

        lastPos = transform.position;
    }

    void Update()
    {
        if (!player || meter == null) return;
        if (GameManager.Instance.IsGameOver) return;

        Vector2 pos = transform.position;

        // the chase just ended (the player got away): stop and look around
        if (wasChasing && !pursue.inChase)
        {
            searchTimer = searchTime;
            searchBaseAngle = transform.eulerAngles.z;
        }
        wasChasing = pursue.inChase;

        // while patrolling, face the way we're walking
        if (!pursue.inChase && searchTimer <= 0f)
        {
            Vector2 delta = pos - lastPos;
            if (delta.sqrMagnitude > 0.00001f)
                transform.rotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.right, delta));
        }
        lastPos = pos;


        if (!pursue.inChase && meter.suspicion >= chaseThreshold && CanSeePlayer())
        {
            pursue.inChase = true;
            searchTimer = 0f;   // stop searching, we found them
            Debug.Log(name + " is pursuing the player!");
        }

        if (searchTimer > 0f) LookAround();

        // patrol only runs when we're neither chasing nor searching
        patrol.enabled = !pursue.inChase && searchTimer <= 0f;

        // caught
        if (pursue.inChase && Vector2.Distance(pos, player.position) <= catchDistance)
        {
            GameManager.Instance.PlayerCaught();
        }
    }








    bool CanSeePlayer()
    {
        Vector2 toPlayer = (Vector2)player.position - (Vector2)transform.position;//distance between player and guard
        float dist = toPlayer.magnitude;

        if (dist > viewDistance) return false;
        if (Vector2.Angle(transform.right, toPlayer) > fieldOfView / 2f) return false;

        // a wall between us blocks the view
        return !Physics2D.Raycast(transform.position, toPlayer.normalized, dist, obstacleMask);
    }

    void LookAround()
    {
        searchTimer -= Time.deltaTime;

        float t = Mathf.Clamp01(1f - searchTimer / searchTime);   // 0 at the start of the search, 1 at the end
        float angle = searchBaseAngle + Mathf.Sin(t * Mathf.PI * 2f * lookSweeps) * lookAngle;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);     // the vision cone turns with it
    }















    // select the guard in the Scene view to see its cone edges
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 left = Quaternion.Euler(0, 0, fieldOfView / 2f) * transform.right * viewDistance;
        Vector3 right = Quaternion.Euler(0, 0, -fieldOfView / 2f) * transform.right * viewDistance;
        Gizmos.DrawLine(transform.position, transform.position + left);
        Gizmos.DrawLine(transform.position, transform.position + right);
    }
}