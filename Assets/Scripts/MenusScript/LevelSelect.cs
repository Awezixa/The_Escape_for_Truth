using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
public class LevelSelect : MonoBehaviour
{

    public Button[] buttons;

    [Tooltip("Scene to load for each level button, in the same order as the buttons")]
    public string[] levelScenes = { "TheFirstStep", "ThingsAreChanging", "TheTruthEscalates" };

    [Tooltip("Turned back on when the player leaves the level select (main menu buttons, logo)")]
    public GameObject[] showOnBack;


    //For locking and unlocking of levels
    private void Awake()
    {
        int unlockedLevel = Mathf.Clamp(PlayerPrefs.GetInt("UnlockedLevel", 1), 1, buttons.Length);
        for (int i = 0; i < buttons.Length; i++)
        {
            buttons[i].interactable = i < unlockedLevel; // locked folders use the button's Disabled sprite
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) Back();
    }


    // levelNumber starts at 1 (folder 1 = first level)
    public void OpenLevel(int levelNumber)
    {
        int i = levelNumber - 1;
        if (i >= 0 && i < levelScenes.Length && !string.IsNullOrEmpty(levelScenes[i]))
            SceneManager.LoadScene(levelScenes[i]);
        else
            Debug.LogWarning("LevelSelect: no scene set for level " + levelNumber);
    }

    // Back button / Escape: close the level select and show the main menu again
    public void Back()
    {
        foreach (GameObject go in showOnBack)
            if (go != null) go.SetActive(true);
        gameObject.SetActive(false);
    }
}
