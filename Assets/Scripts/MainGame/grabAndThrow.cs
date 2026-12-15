using UnityEngine;

public class grabAndThrow : MonoBehaviour
{
    [SerializeField] private float rayDistance = 1.5f;
    [SerializeField] private float holdDistance = 0.8f;
    [SerializeField] private LayerMask grabMask;   // set in the Inspector: Throwable + the trolley's layer
    [SerializeField] private LayerMask wallMask;   // tick Walls in the Inspector
    [SerializeField] private float minHoldDistance = 0.3f;   // the held item never sits inside the player
    private float holdRadius = 0.3f;               // set from the held object's size

    const string ThrowableTag = "Throwable";
    const string MoveableTag = "Movable";

    private GameObject grabbedObject;
    private Rigidbody2D grabbedRb;
    private bool isThrowable;
    private PlayerControls controls;
    private FixedJoint2D grabJoint;

    public float throwDistance = 4.0f;
    public float throwSpeed = 7.0f;
    public float momentum = 0.5f;

    private Rigidbody2D playerRb;
    private GameObject lookingAt;   // the grabbable thing in front of the player this frame, for the hint

    private void Start()
    {
        playerRb = GetComponent<Rigidbody2D>();
        controls = GetComponent<PlayerControls>();
    }


    

void Update()
    {


        Vector2 dir = controls.facing;

        // held throwable follows the facing direction
        if (grabbedObject != null && isThrowable)
        { 
            grabbedObject.transform.position = GetHoldPosition(dir);  
        }


        // no grabbing or throwing while typing a door code
        if (GameManager.Instance != null && GameManager.Instance.IsUsingKeypad) return;

        Vector2 origin = (Vector2)transform.position + dir * 0.6f;
        RaycastHit2D hitInfo = Physics2D.CircleCast(origin, 0.4f, dir, rayDistance, grabMask);
        Debug.DrawRay(origin, dir * rayDistance, hitInfo.collider != null ? Color.green : Color.red);
        lookingAt = hitInfo.collider != null ? hitInfo.collider.gameObject : null;

        if (Input.GetKeyDown(KeyCode.E))
        {
            if (grabbedObject == null && hitInfo.collider != null)
            {
                tryGrab(hitInfo.collider.gameObject, dir);
            }
            else if (grabbedObject != null && !isThrowable)
            {
                releaseObj();
            }
        }

        if (Input.GetKeyDown(KeyCode.T) && grabbedObject != null && isThrowable)
        {
            throwObj(dir);
        }
    }

    void tryGrab(GameObject obj, Vector2 dir)
    {
        bool throwable = obj.CompareTag(ThrowableTag);
        bool moveable = obj.CompareTag(MoveableTag);
        if (!throwable && !moveable) return;

        grabbedObject = obj;
        grabbedRb = obj.GetComponent<Rigidbody2D>();
        isThrowable = throwable;
        grabbedRb.linearVelocity = Vector2.zero;

        if (isThrowable)
        {
            Collider2D col = obj.GetComponent<Collider2D>();
            holdRadius = Mathf.Max(col.bounds.extents.x, col.bounds.extents.y);   // measure BEFORE the physics is switched off

            grabbedRb.bodyType = RigidbodyType2D.Kinematic;
            grabbedRb.simulated = false;   // no collisions while carried, so it can't shove the player
            obj.transform.position = GetHoldPosition(dir);
            obj.transform.SetParent(transform);
        }
        else
        {
            grabJoint = obj.AddComponent<FixedJoint2D>();
            grabJoint.connectedBody = playerRb;
            grabJoint.enableCollision = true;
        }
    }

    void releaseObj()
    {
        if (grabJoint != null)
        {
            Destroy(grabJoint);
            grabJoint = null;
        }
        grabbedRb.linearVelocity = Vector2.zero;
        ClearGrab();
    }

    void ClearGrab()
    {
        grabbedObject = null;
        grabbedRb = null;
    }

    void throwObj(Vector2 dir)
    {
        grabbedObject.transform.SetParent(null);

        // start in front of the player, but if that spot is inside a wall, start from the player's centre
        Vector2 spawn = GetHoldPosition(dir);
        if (Physics2D.OverlapCircle(spawn, holdRadius * 0.9f, wallMask))
            spawn = transform.position;
        grabbedObject.transform.position = spawn;

        grabbedRb.bodyType = RigidbodyType2D.Dynamic;
        grabbedRb.simulated = true;    // physics back on
        grabbedRb.position = spawn;
        grabbedRb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        Vector2 displacement = dir * throwDistance + playerRb.linearVelocity * momentum;
        grabbedRb.linearVelocity = displacement.normalized * throwSpeed;

        ClearGrab();
    }

    // tells the player what E and T do, since nothing in the world says it
    void OnGUI()
    {
        GameManager gm = GameManager.Instance;
        if (Time.timeScale == 0f || gm == null || gm.IsWorking || gm.IsUsingKeypad || gm.IsGameOver) return;

        if (grabbedObject != null)
        {
            PromptBox.Draw(isThrowable ? "Press <k>T</k> to throw it and make a noise"
                                       : "Walk to push it     Press <k>E</k> to let go", 1);
            return;
        }

        if (lookingAt == null) return;
        if (lookingAt.CompareTag(ThrowableTag)) PromptBox.Draw("Press <k>E</k> to pick it up", 1);
        else if (lookingAt.CompareTag(MoveableTag)) PromptBox.Draw("Press <k>E</k> to grab it", 1);
    }

    // where the held object should sit: in front of the player, but never inside a wall
    Vector2 GetHoldPosition(Vector2 dir)
    {
        RaycastHit2D hit = Physics2D.CircleCast(transform.position, holdRadius, dir, holdDistance, wallMask);
        float dist = hit.collider != null ? hit.distance : holdDistance;
        return (Vector2)transform.position + dir * Mathf.Max(dist, minHoldDistance);   // never closer than minHoldDistance
    }





}