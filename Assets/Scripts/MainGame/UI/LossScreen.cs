using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
public class LossScreen : MonoBehaviour
{
    public TMP_Text lossReason;

    public void LossMessage(string reason)
    {
        gameObject.SetActive(true);
        lossReason.text = reason;
    }

    public void RestartLevel()
    {
        Time.timeScale = 1;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void Exit()
    {
        Time.timeScale = 1;
        SceneManager.LoadScene("MainMenu");
    }








}
