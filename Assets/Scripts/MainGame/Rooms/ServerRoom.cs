using UnityEngine;

public class ServerRoom : Room
{
    public float timeLimit = 60f;
    public bool resetTimerOnExit = true;     // true = every visit starts a fresh countdown
    public float timeInRoom;
    bool alarmRaised;

    protected override string EnterHint => alarmRaised ? null
        : "Security room: suspicion maxed. The alarm goes off in " + Mathf.CeilToInt(timeLimit) + " seconds";

    [Header("Sounds")]
    public AudioClip timerSound;                    // loops while the player is inside and the countdown is running
    public AudioClip alarmSound;
    [Range(0f, 1f)] public float timerVolume = 0.6f;
    public bool speedUpAsTimeRunsOut = true;        // the loop gets faster as the alarm gets closer

    AudioSource timerSource;
    bool soundPausedByGame;

    protected override void Reset()
    {
        base.Reset();
        roomName = "Server Room";
        restrictions = roomRestrictions.Work;
        gizmoColour = Color.red;
    }

    void Start()
    {
        // one looping source, kept as a child of this room
        if (SoundManager.instance != null && timerSound != null)
            timerSource = SoundManager.instance.CreateLoopSource(timerSound, transform, timerVolume);
    }

    protected override void OnPlayerEnter()
    {
        base.OnPlayerEnter();   // logs entry and applies restriction

        SuspicionMeter meter = FindFirstObjectByType<SuspicionMeter>();
        if (meter != null) meter.SetSuspicion(1f);
        Debug.Log("Server room entered: suspicion maxed out");

        StartTimerSound();
    }

    void Update()
    {
        HandlePauseSound();

        if (!playerInside || alarmRaised) return;

        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        timeInRoom += Time.deltaTime;   // Time.deltaTime is 0 while paused
        gm.SetRoomTimer("Alarm in", Mathf.Max(0f, timeLimit - timeInRoom));

        // the loop plays faster as time runs out (1x at the start, 1.5x at the end)
        if (speedUpAsTimeRunsOut && timerSource != null)
            timerSource.pitch = Mathf.Lerp(1f, 1.5f, timeInRoom / timeLimit);

        if (timeInRoom >= timeLimit) RaiseAlarm();
    }

    void RaiseAlarm()
    {
        alarmRaised = true;   // once per level
        StopTimerSound();     // the countdown is over, so the alarm takes over
        Debug.Log("Sound the alarm!");

        Vector2 centre = GetComponent<Collider2D>().bounds.center;
        GameManager.Instance.RaiseAlarm(centre);
        GuardBrain.RespondToAlarm(centre);     
        SoundManager.Play(alarmSound, transform);
    }

    protected override void OnPlayerExit()
    {
        StopTimerSound();
        if (GameManager.Instance != null) GameManager.Instance.ClearRoomTimer();
        if (resetTimerOnExit && !alarmRaised) timeInRoom = 0f;

        base.OnPlayerExit();
    }

    // ---- timer sound helpers ----

    void StartTimerSound()
    {
        if (timerSource == null || alarmRaised) return;
        timerSource.pitch = 1f;
        if (!timerSource.isPlaying) timerSource.Play();
    }

    void StopTimerSound()
    {
        soundPausedByGame = false;
        if (timerSource != null) timerSource.Stop();
    }

    // audio ignores Time.timeScale, so the loop would keep playing on the pause menu and the loss screen
    void HandlePauseSound()
    {
        if (timerSource == null) return;

        if (Time.timeScale == 0f && timerSource.isPlaying)
        {
            timerSource.Pause();
            soundPausedByGame = true;
        }
        else if (Time.timeScale > 0f && soundPausedByGame)
        {
            timerSource.UnPause();
            soundPausedByGame = false;
        }
    }
}