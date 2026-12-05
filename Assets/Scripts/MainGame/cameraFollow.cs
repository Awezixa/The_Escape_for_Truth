using UnityEngine;

public class cameraFollow : MonoBehaviour
{
    private Vector3 offset = new Vector3(0f,0f,-10f);
    private float smoothTime = 0.25f;
    private Vector3 velocity = Vector3.zero;

    [SerializeField] private Transform target;


    [SerializeField] bool clampToMap = true;
    [SerializeField] bool useBoundsFromPlayer = true;      // read worldMin / worldMax from PlayerControls
    [SerializeField] Vector2 mapMin = new Vector2(-20f, -20f);   // used only if the box above is unticked
    [SerializeField] Vector2 mapMax = new Vector2(20f, 20f);

    Camera cam;
    PlayerControls playerControls;


    void Awake()
    {
        cam = GetComponent<Camera>();
    }


    void Start()
    {
        if (target) playerControls = target.GetComponent<PlayerControls>();
    }

    void LateUpdate()
    {
        if (!target) return;

        Vector3 targetPosition = ClampToMap(target.position + offset);
        transform.position = Vector3.SmoothDamp(transform.position, targetPosition, ref velocity, smoothTime);
    }

    Vector3 ClampToMap(Vector3 pos)
    {
        Vector2 min = mapMin;
        Vector2 max = mapMax;

        if(useBoundsFromPlayer && playerControls != null)
        {
            min = playerControls.worldMin;
            max = playerControls.worldMax;
        }

        // how much of the world the camera shows from its centre
        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;

        float minX = min.x + halfWidth, maxX = max.x - halfWidth;
        float minY = min.y + halfHeight, maxY = max.y - halfHeight;

        // if the map is smaller than the view, just centre on it
        pos.x = minX > maxX ? (min.x + max.x) / 2f : Mathf.Clamp(pos.x, minX, maxX);
        pos.y = minY > maxY ? (min.y + max.y) / 2f : Mathf.Clamp(pos.y, minY, maxY);
        return pos;

    }





}
