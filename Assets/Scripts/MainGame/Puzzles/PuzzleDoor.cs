using UnityEngine;

public class PuzzleDoor : MonoBehaviour
{
    [SerializeField] PressurePlate[] plates;     // every plate listed must be pressed
    [SerializeField] Collider2D doorBlocker;     // a solid collider, not a trigger
    [SerializeField] SpriteRenderer doorSprite;
    [SerializeField] bool stayOpen = true;       // once opened, it stays open even if the plate is released

    [Header("Sounds")]
    [SerializeField] AudioClip openSound;
    [SerializeField] AudioClip closeSound;       // only used if Stay Open is unticked
    [SerializeField, Range(0f, 1f)] float soundVolume = 0.8f;

    bool isOpen;
    Transform player;
    const float HintDistance = 1.6f;   // how close the player has to be to the door to see the hint

    public Collider2D Blocker => doorBlocker;   // GridPathfinder treats it as a wall while it is enabled

    void Awake()
    {
        // if the sprite slot was left empty, look for one on this object and then its children
        if (doorSprite == null) doorSprite = GetComponent<SpriteRenderer>();
        if (doorSprite == null) doorSprite = GetComponentInChildren<SpriteRenderer>();
    }

    void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p) player = p.transform;

        if (plates == null || plates.Length == 0)
            Debug.LogWarning(name + ": no plates assigned, so this door will never open.", this);
        if (doorBlocker == null || doorBlocker.isTrigger)
            Debug.LogWarning(name + ": assign a solid (non-trigger) Collider2D as the door blocker.", this);
        if (doorSprite == null)
            Debug.LogWarning(name + ": no Door Sprite found, so the door will open but stay visible.", this);
    }

    void Update()
    {
        if (plates == null || plates.Length == 0) return;
        if (isOpen && stayOpen) return;

        bool allPressed = true;
        foreach (PressurePlate p in plates)
        {
            if (p == null || !p.IsPressed) { allPressed = false; break; }
        }

        if (allPressed != isOpen) SetOpen(allPressed);
    }

    // the door has no handle, so tell the player what opens it
    void OnGUI()
    {
        if (isOpen || player == null || doorBlocker == null || Time.timeScale == 0f) return;
        GameManager gm = GameManager.Instance;
        if (gm != null && (gm.IsWorking || gm.IsUsingKeypad || gm.IsGameOver)) return;

        if (Vector2.Distance(player.position, doorBlocker.ClosestPoint(player.position)) > HintDistance) return;
        PromptBox.Draw("No handle. This door opens when something is pushed onto its pressure plate");
    }

    void SetOpen(bool open)
    {
        isOpen = open;
        if (doorBlocker) doorBlocker.enabled = !open;
        if (doorSprite) doorSprite.enabled = !open;

        SoundManager.Play(open ? openSound : closeSound, transform, soundVolume);   // an empty slot plays nothing
        Debug.Log(name + (open ? " opened" : " closed"));
    }
}