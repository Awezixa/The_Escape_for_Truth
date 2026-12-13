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
            return;
        }

        Debug.Log("Level Passed");
        unlockNewLevel();

        // next level in the build list; after the last level go back to the main menu (build index 0)
        int next = SceneManager.GetActiveScene().buildIndex + 1;
        if (next >= SceneManager.sceneCountInBuildSettings) next = 0;
        SceneManager.LoadScene(next);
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
