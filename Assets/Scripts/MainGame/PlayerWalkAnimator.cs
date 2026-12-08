using UnityEngine;

// Flips through walk-cycle sprites while the player is moving and shows the idle sprite when standing still.
// Put it on the same GameObject as the player's SpriteRenderer (the "visual" child).
// If no frames are assigned it loads every sprite in Assets/Resources/<resourcesFolder>, sorted by name.
[RequireComponent(typeof(SpriteRenderer))]
public class PlayerWalkAnimator : MonoBehaviour
{
    [SerializeField] Sprite idleSprite;                 // left empty = whatever the SpriteRenderer shows at start
    [SerializeField] Sprite[] walkFrames;               // left empty = loaded from Resources
    [SerializeField] string resourcesFolder = "PlayerWalk";
    [SerializeField] float framesPerSecond = 10f;       // at normal walking speed; sprinting plays faster
    [SerializeField] float maxSpeedUp = 2f;             // cap on how much faster sprinting can make it
    [SerializeField] float moveThreshold = 0.05f;       // below this speed the player counts as standing

    SpriteRenderer sr;
    Rigidbody2D rb;
    PlayerControls controls;
    float frameTimer;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        rb = GetComponentInParent<Rigidbody2D>();
        controls = GetComponentInParent<PlayerControls>();

        if (idleSprite == null) idleSprite = sr.sprite;

        if (walkFrames == null || walkFrames.Length == 0)
        {
            walkFrames = Resources.LoadAll<Sprite>(resourcesFolder);
            System.Array.Sort(walkFrames, (a, b) => string.CompareOrdinal(a.name, b.name));
        }

        if (walkFrames.Length == 0)
            Debug.LogWarning($"PlayerWalkAnimator: no walk frames found in Resources/{resourcesFolder}, showing the idle sprite only.");
    }

    void Update()
    {
        float speed = rb ? rb.linearVelocity.magnitude : 0f;

        if (speed < moveThreshold || walkFrames.Length == 0)
        {
            frameTimer = 0f;
            sr.sprite = idleSprite;
            return;
        }

        // play the cycle faster when moving faster (sprinting), relative to the normal walk speed
        float speedUp = (controls != null && controls.Speed > 0f) ? speed / controls.Speed : 1f;
        speedUp = Mathf.Clamp(speedUp, 0.5f, maxSpeedUp);

        frameTimer += Time.deltaTime * framesPerSecond * speedUp;
        int frame = (int)frameTimer % walkFrames.Length;
        sr.sprite = walkFrames[frame];
    }
}
