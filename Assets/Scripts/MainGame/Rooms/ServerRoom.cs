using UnityEngine;

public class ServerRoom : Room
{
    public float timeLimit = 60f;
    public bool resetTimerOnExit = true;     // true = every visit starts a fresh countdown. Can change to make it locked and trigger 
    public float timeInRoom;
    bool alarmRaised;

    public AudioClip timerSound;
    public AudioClip alarmSound;



    protected override void Reset()
    {
        base.Reset();
        roomName = "Server Room";
        restrictions = roomRestrictions.Work;
        gizmoColour = Color.red;
    }

    protected override void OnPlayerEnter()
    {
        base.OnPlayerEnter();   // logs entry and applies restriction

        SuspicionMeter meter = FindFirstObjectByType<SuspicionMeter>();
        if (meter != null) meter.SetSuspicion(1f);
        Debug.Log("Server room entered: suspicion maxed out");
    }

    void Update()
    {
        if (!playerInside || alarmRaised) return;

        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        timeInRoom += Time.deltaTime;   // Time.deltaTime is 0 while paused
        gm.SetRoomTimer(roomName, Mathf.Max(0f, timeLimit - timeInRoom));

        if (timeInRoom >= timeLimit) RaiseAlarm();
    }

    void RaiseAlarm()
    {
        alarmRaised = true;   // once per level
        Debug.Log("Sound the alarm!");
        GameManager.Instance.RaiseAlarm(GetComponent<Collider2D>().bounds.center);
        SoundManager.Play(alarmSound, transform);
    }

    protected override void OnPlayerExit()
    {
        if (GameManager.Instance != null) GameManager.Instance.ClearRoomTimer();
        if (resetTimerOnExit && !alarmRaised) timeInRoom = 0f;

        base.OnPlayerExit();
    }


}
