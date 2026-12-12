using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    [SerializeField] GameObject pauseMenu;
    [SerializeField] GameObject optionsPanel;

    bool keypadWasOpen;   // stops the Escape that closes a door keypad from also pausing the game

    void Update()
    {
        GameManager gm = GameManager.Instance;
        bool keypadOpen = gm != null && gm.IsUsingKeypad;
        bool blocked = keypadOpen || keypadWasOpen;
        keypadWasOpen = keypadOpen;

        if (!Input.GetKeyDown(KeyCode.Escape) || blocked) return;

        if (OptionsOpen) BackToPauseMenu();   // the first Escape goes from the options back to the pause menu
        else TogglePause();                   // otherwise pause or resume
    }

    bool OptionsOpen => optionsPanel != null && optionsPanel.activeSelf;

    // the Options button hides the pause menu, so closing the options has to bring it back,
    // otherwise the game stays frozen with nothing on screen
    void BackToPauseMenu()
    {
        optionsPanel.SetActive(false);
        pauseMenu.SetActive(true);
    }

    // hook the pause button up to this one
    public void TogglePause()
    {
        if (pauseMenu.activeSelf || OptionsOpen) Resume();
        else Pause();
    }

    public void Pause()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver) return;   // the loss screen has its own buttons

        pauseMenu.SetActive(true);
        Time.timeScale = 0;
    }

    public void options()
    {
        optionsPanel.SetActive(true);   // the game is already paused, so the time scale needs no change
    }

    public void Resume()
    {
        if (optionsPanel != null) optionsPanel.SetActive(false);
        pauseMenu.SetActive(false);

        // never unfreeze a game that has already been lost
        if (GameManager.Instance == null || !GameManager.Instance.IsGameOver)
            Time.timeScale = 1;
    }

    public void Quit()
    {
        Time.timeScale = 1;   // before the load, so the main menu doesn't start frozen
        SceneManager.LoadScene("MainMenu");
    }
}