using UnityEngine;
using UnityEngine.InputSystem;

public class WaypointFollow : MonoBehaviour
{
    [SerializeField] private WaypointPath path;
    [SerializeField] private float speed = 2f;
    [SerializeField] private bool loop = true;
    [SerializeField] private bool clickToPickNode = false;   // testing only: click a node to send the guard there
    [SerializeField] private float clickRadius = 0.5f;

    private int index;
    private bool done;
    private Rigidbody2D rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void Update()
    {
        if (path == null || path.Count == 0) return;

        // off by default: clicks on the desk or keypad could land near a node and send the guard through a wall
        if (clickToPickNode && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) PickNode();
    }

    // moves with the rigidbody's velocity, so walls and the player block the guard instead of it teleporting into them
    private void FixedUpdate()
    {
        if (path == null || path.Count == 0 || done)
        {
            if (rb) rb.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 target = path.Get(index);

        // no rigidbody: move the transform like before
        if (rb == null)
        {
            transform.position = Vector2.MoveTowards(transform.position, target, speed * Time.fixedDeltaTime);
            if ((Vector2)transform.position == target) NextNode();
            return;
        }

        Vector2 toTarget = target - rb.position;
        float step = speed * Time.fixedDeltaTime;

        if (toTarget.magnitude <= step)
        {
            rb.linearVelocity = toTarget / Time.fixedDeltaTime;   // lands exactly on the node this step
            NextNode();
        }
        else
        {
            rb.linearVelocity = toTarget.normalized * speed;
        }
    }

    private void OnDisable()
    {
        if (rb) rb.linearVelocity = Vector2.zero;   // stop when the guard switches to another behaviour
    }

    //loop logic for ai to follow nodes in set order till reach end, can make infite if change order
    private void NextNode()
    {
        if (index + 1 < path.Count) index++;
        else if (loop) index = 0;
        else done = true;
    }

    private void PickNode()
    {
        Vector3 click = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        for (int i = 0; i < path.Count; i++)
        {
            if (Vector2.Distance(click, path.Get(i)) > clickRadius) continue;
            index = i;
            done = false;
            break;
        }
    }
}
