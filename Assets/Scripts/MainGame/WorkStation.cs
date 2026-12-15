using UnityEngine;

// A desk the player can work at. Press F next to it to open the document comparison screen, F again to close it.
// The screen also closes if the player walks away from the desk, or a room/keypad/game over blocks working.
public class WorkStation : MonoBehaviour
{
    public bool isWorking;   // read by SuspicionMeter

    [SerializeField] KeyCode useKey = KeyCode.F;
    [SerializeField] float closeDistance = 1.5f;   // how far past the desk's use area the player can step before the screen closes

    bool playerNearby;
    Transform player;
    Collider2D[] areas;

    void Awake()
    {
        areas = GetComponents<Collider2D>();
    }

    void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p) player = p.transform;
    }

    void Update()
    {
        if (Time.timeScale == 0f) return;
        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        if (isWorking)
        {
            // something else (a room restriction, game over) already closed the desk screen
            if (!gm.IsWorking) { isWorking = false; return; }

            if (Input.GetKeyDown(useKey) || TooFar() || !gm.CanWork || gm.IsUsingKeypad || gm.IsGameOver)
                SetWorking(false);
            return;
        }

        if (playerNearby && Input.GetKeyDown(useKey) && gm.CanWork && !gm.IsWorking && !gm.IsUsingKeypad && !gm.IsGameOver)
            SetWorking(true);
    }

    void SetWorking(bool working)
    {
        isWorking = working;
        GameManager.Instance.SetWorking(working);
    }

    // distance from the player to the nearest edge of the desk's use area
    bool TooFar()
    {
        if (player == null) return !playerNearby;
        if (areas == null || areas.Length == 0) return Vector2.Distance(player.position, transform.position) > closeDistance;

        float nearest = float.MaxValue;
        foreach (Collider2D area in areas)
        {
            if (area == null || !area.enabled) continue;
            nearest = Mathf.Min(nearest, Vector2.Distance(player.position, area.ClosestPoint(player.position)));
        }
        return nearest > closeDistance;
    }

    void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player")) playerNearby = true;
    }

    void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player")) playerNearby = false;
    }

    void OnDisable()
    {
        playerNearby = false;
        // Update no longer runs once disabled, so close the screen here
        if (isWorking && GameManager.Instance != null) GameManager.Instance.SetWorking(false);
        isWorking = false;
    }

    void OnGUI()
    {
        GameManager gm = GameManager.Instance;
        if (Time.timeScale == 0f || gm == null) return;

        // at the desk: how to judge the papers and how to get back up
        if (isWorking && gm.IsWorking)
        {
            PromptBox.DrawBottomRight(gm.ReviewAvailable > 0
                ? "Check each paper against the sticky notes\nPress <k>" + useKey + "</k> to leave the desk"
                : "Nothing to check yet. Go and collect documents\nPress <k>" + useKey + "</k> to leave the desk");
            return;
        }

        if (!playerNearby || isWorking) return;
        if (gm.IsWorking || gm.IsUsingKeypad || gm.IsGameOver || !gm.CanWork) return;
        PromptBox.Draw("Press <k>" + useKey + "</k> to work at the desk");
    }
}
