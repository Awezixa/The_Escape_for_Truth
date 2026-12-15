using UnityEngine;

public class Cheats : MonoBehaviour
{
    [Header("Cheats")]
    public bool cheatsEnabled = true;                // master switch: untick to turn every cheat off
    public KeyCode noSuspicionKey = KeyCode.I;       // toggles "suspicion can't rise"
    public KeyCode giveDocumentsKey = KeyCode.O;     // adds documents to review
    public int documentsToGive = 3;

    SuspicionMeter meter;

    void Start()
    {
        meter = FindFirstObjectByType<SuspicionMeter>();
        if (meter == null) Debug.LogWarning("Cheats: no SuspicionMeter found in the scene.");
    }

    void Update()
    {
        if (!cheatsEnabled || Time.timeScale == 0f) return;   // not while paused or after game over

        if (Input.GetKeyDown(noSuspicionKey) && meter != null)
        {
            meter.noSuspicionGain = !meter.noSuspicionGain;
            Debug.Log("CHEAT: no suspicion gain " + (meter.noSuspicionGain ? "ON" : "OFF"));
        }

        if (Input.GetKeyDown(giveDocumentsKey) && GameManager.Instance != null)
        {
            for (int i = 0; i < documentsToGive; i++)
                GameManager.Instance.DocumentPickUp(new DocumentRequest(DocValidity.Random));
            Debug.Log("CHEAT: gave " + documentsToGive + " random documents to review");
        }
    }

    // a reminder on screen while the cheat is on, so it can't be left on by accident
    void OnGUI()
    {
        if (cheatsEnabled && meter != null && meter.noSuspicionGain)
            GUI.Label(new Rect(10, 10, 300, 24), "CHEAT: no suspicion gain");
    }
}