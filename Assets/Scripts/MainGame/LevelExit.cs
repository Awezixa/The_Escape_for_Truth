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
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);// basically checks secen then increases to next when player reaches the scene
        //pass in build index for level want to change to
    }

    void unlockNewLevel()
    {
        if(SceneManager.GetActiveScene().buildIndex >= PlayerPrefs.GetInt("ReachedIndex"))
        {
            PlayerPrefs.SetInt("ReachedInex", SceneManager.GetActiveScene().buildIndex +1);
            PlayerPrefs.SetInt("UnlockedLevel", PlayerPrefs.GetInt("UnlockedLevel", 1)+1);
            PlayerPrefs.Save();


        }
    }


}
