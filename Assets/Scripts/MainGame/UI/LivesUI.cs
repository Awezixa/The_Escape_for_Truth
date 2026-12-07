using TMPro;
using UnityEngine;
using UnityEngine.UI;

// plays the lost-life animation. Put it on the Lives object inside the PapersPlease panel.
public class LivesUI : MonoBehaviour
{
    [SerializeField] Image[] lifeIcons;      // left to right, one per starting life
    [SerializeField] TMP_Text livesText;     // optional

    [Header("Look")]
    [SerializeField] Color aliveColour = Color.white;
    [SerializeField] Color flashColour = Color.red;
    [SerializeField] Color lostColour = new Color(0f, 0f, 0f, 0.35f);   // blacked out
    [SerializeField] float flashTime = 0.15f;   // time at full red
    [SerializeField] float fadeTime = 0.6f;     // then fades to the lost colour

    int shownLives = -1;
    float[] sinceLost;            // seconds since each icon was lost
    float sinceAnyLoss = 99f;

    void Awake()
    {
        sinceLost = new float[lifeIcons.Length];
        for (int i = 0; i < sinceLost.Length; i++) sinceLost[i] = 99f;
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        int lives = gm.reviewLives;
        if (shownLives < 0) shownLives = lives;   // first frame: show the starting state, no animation

        if (lives < shownLives)   // a life was just lost: start the animation on those icons
        {
            for (int i = lives; i < shownLives && i < sinceLost.Length; i++) sinceLost[i] = 0f;
            sinceAnyLoss = 0f;
        }
        shownLives = lives;

        float dt = Time.unscaledDeltaTime;   // unscaled, so it still plays if the game is paused
        sinceAnyLoss += dt;

        for (int i = 0; i < lifeIcons.Length; i++)
        {
            if (!lifeIcons[i]) continue;

            if (i < lives)
            {
                lifeIcons[i].color = aliveColour;
                sinceLost[i] = 99f;
                continue;
            }

            sinceLost[i] += dt;
            float t = Mathf.Clamp01((sinceLost[i] - flashTime) / fadeTime);   // stays red while flashing, then fades
            lifeIcons[i].color = Color.Lerp(flashColour, lostColour, t);
        }

        if (livesText)
        {
            livesText.text = "Lives: " + lives;
            float tt = Mathf.Clamp01((sinceAnyLoss - flashTime) / fadeTime);
            livesText.color = Color.Lerp(flashColour, aliveColour, tt);   // flashes red, then returns to normal
        }
    }
}