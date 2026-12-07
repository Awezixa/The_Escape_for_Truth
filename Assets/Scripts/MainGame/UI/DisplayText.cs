using TMPro;
using UnityEngine;
using UnityEngine.UI;
public class DisplayText : MonoBehaviour
{
    public TMP_Text documentCount;   // normal HUD: documents kept so far
    public TMP_Text reviewCount;     // inside the desk: documents waiting for review
    public TMP_Text timerText;       // room countdown, only visible while a timed room is active
    public Image[] lifeIcons;




    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        if (documentCount) documentCount.text = "Documents: " + gm.docsKept + " / " + gm.docsNeeded;
        if (reviewCount) reviewCount.text = "To review: " + gm.docsToReview;

        if (timerText)
        {
            if (gm.AlarmActive)
            {
                timerText.enabled = true;
                timerText.text = "ALARM!";
            }
            else if (gm.roomTimerActive)
            {
                timerText.enabled = true;
                timerText.text = gm.roomTimerLabel + ": " + Mathf.CeilToInt(gm.roomTimeRemaining) + "s";
            }
            else
            {
                timerText.enabled = false;
            }
        }

        //to generate and show consimption of the life icons when player discards an invalid document
        for (int i = 0; i < lifeIcons.Length; i++)
        {
            if (!lifeIcons[i]) continue;
            // full colour for lives left, faded for lives lost
            lifeIcons[i].color = i < gm.reviewLives ? Color.white : new Color(1f, 1f, 1f, 0.25f);
        }
    }
}
