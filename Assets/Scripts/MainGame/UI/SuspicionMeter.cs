using UnityEngine;
using UnityEngine.UI;

public class SuspicionMeter : MonoBehaviour
{
    public Image[] segments;

    public float riseSpeed = 0.4f;
    public float workSpeed = 0.15f;

    [Range(0f, 1f)] public float suspicion;
    public bool caught => GameManager.Instance != null && GameManager.Instance.IsGameOver;

    private CameraBehaviour[] cameras;
    private WorkStation[] desks;

    public float guardRiseSpeed = 0.2f;   // camera is 0.4, so a guard is half as fast

    public bool noSuspicionGain;   // cheat: suspicion can go down but never up
    float lastSuspicion;

    void Start()
    {
        cameras = FindObjectsByType<CameraBehaviour>(FindObjectsSortMode.None);
        desks = FindObjectsByType<WorkStation>(FindObjectsSortMode.None);
        UpdateSegments();
    }

    // Runs after the desk and camera Update functions.
    void LateUpdate()
    {
        if (caught) return;

        if (IsPlayerWorking())
        {
            suspicion -= workSpeed * Time.deltaTime;
        }
        else if (IsPlayerSeen())
        {
            suspicion += riseSpeed * Time.deltaTime;
        }

        // There is no automatic decrease when the player is hiding.
        suspicion = Mathf.Clamp01(suspicion);
        // cheat: undo any rise since the last frame, whatever caused it
        if (noSuspicionGain && suspicion > lastSuspicion) suspicion = lastSuspicion;
        lastSuspicion = suspicion;
        UpdateSegments();
    }

    bool IsPlayerWorking()
    {
        foreach (WorkStation desk in desks)
        {
            if (desk != null && desk.isWorking) return true;
        }
        return false;
    }

    public bool IsPlayerSeen()
    {
        foreach (CameraBehaviour cam in cameras)
        {
            if (cam != null && cam.isActiveAndEnabled && cam.playerDetected) return true;
        }
        return false;
    }

    public void AddSuspicion(float amount)
    {
        if (caught) return;

        suspicion = Mathf.Clamp01(suspicion + amount);
        UpdateSegments();
    }


    //specific for the server room, to max out suspicion
    public void SetSuspicion(float value)
    {
        if (caught) return;

        suspicion = Mathf.Clamp01(value);
        UpdateSegments();
    }


    void UpdateSegments()
    {
        float filled = suspicion * segments.Length;

        for (int i = 0; i < segments.Length; i++)
        {
            if (segments[i] == null) continue;

            Color c = segments[i].color;
            c.a = Mathf.Clamp01(filled - i);
            segments[i].color = c;
        }
    }


    public void ResetSuspicion()
    {
        if (caught) return;

        suspicion = 0f;
        //drainTimer = 0f;
        UpdateSegments();
    }

    // called every frame a guard can see the player
    public void SeenByGuard()
    {
        AddSuspicion(guardRiseSpeed * Time.deltaTime);
    }


}