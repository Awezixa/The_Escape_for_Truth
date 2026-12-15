using UnityEngine;
using UnityEngine.SceneManagement;
public class LevelExit : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D collision)
    {
        Debug.Log("Exit trigger touched by: " + collision.name + " (tag: " + collision.tag + ")");
        if (!collision.CompareTag("Player")) return;

        GameManager gm = GameManager.Instance;

        // the documents have to be checked and kept at a desk first, collecting them is not enough
        if (gm.docsKept < gm.docsNeeded)
        {
            Debug.Log("You need to keep the document first! (" + gm.docsKept + "/" + gm.docsNeeded + ")");
            // the player spawns inside the exit lift, so only warn once they come back to it later
            playerBlocked = Time.timeSinceLevelLoad > 2f;
            return;
        }

        Debug.Log("Level Passed");
        unlockNewLevel();

        // next level in the build list; after the last level go back to the main menu (build index 0)
        int next = SceneManager.GetActiveScene().buildIndex + 1;
        if (next >= SceneManager.sceneCountInBuildSettings) next = 0;
        SceneManager.LoadScene(next);
    }

    bool playerBlocked;   // the player is standing in the exit without enough documents

    void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player")) playerBlocked = false;
    }

    // without this the exit just does nothing, and the player can't tell why
    void OnGUI()
    {
        GameManager gm = GameManager.Instance;
        if (!playerBlocked || Time.timeScale == 0f || gm == null || gm.IsGameOver) return;

        int missing = gm.docsNeeded - gm.docsKept;
        if (missing <= 0) return;
        PromptBox.Draw("You can't leave yet. Keep " + missing + (missing == 1 ? " real document" : " real documents")
                       + " at a desk first (<k>F</k>)");
    }

    void unlockNewLevel()
    {
        // build index 0 is the main menu, so a level's build index is its level number
        int finishedLevel = SceneManager.GetActiveScene().buildIndex;
        // only unlock further when this is the furthest level reached, so replaying a level unlocks nothing new
        if (finishedLevel + 1 > PlayerPrefs.GetInt("UnlockedLevel", 1))
        {
            PlayerPrefs.SetInt("UnlockedLevel", finishedLevel + 1);
            PlayerPrefs.Save();
        }
    }


}
