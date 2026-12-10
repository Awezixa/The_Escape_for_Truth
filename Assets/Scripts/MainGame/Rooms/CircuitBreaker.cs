using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class CircuitBreaker : MonoBehaviour
{
    [SerializeField] KeyCode interactKey = KeyCode.E;
    [SerializeField] bool singleUse = true;        // false = the player can cut the power again after it comes back
    [SerializeField] AudioClip switchSound;        // optional

    bool playerNearby;
    bool used;

    void Reset() { GetComponent<Collider2D>().isTrigger = true; }

    bool CanUse()
    {
        GameManager gm = GameManager.Instance;
        return gm != null && !used && gm.PowerOn && !gm.IsGameOver && !gm.IsWorking
               && !gm.IsUsingKeypad && Time.timeScale != 0f;
    }

    void Update()
    {
        if (playerNearby && CanUse() && Input.GetKeyDown(interactKey)) Cut();
    }

    void Cut()
    {
        if (singleUse) used = true;

        //sends alert to guard brain where room is to go look for player
        GameManager.Instance.CutPower(transform.position);

        // max out suspicion
        SuspicionMeter meter = FindFirstObjectByType<SuspicionMeter>();
        if (meter != null) meter.AddSuspicion(1f);

        // send the guards
        GuardBrain.RespondToBlackout(transform.position);

        if (SoundManager.instance != null && switchSound)
            SoundManager.instance.PlaySFXClip(switchSound, transform, 1f);
    }

    void OnTriggerEnter2D(Collider2D c) { if (c.CompareTag("Player")) playerNearby = true; }
    void OnTriggerExit2D(Collider2D c) { if (c.CompareTag("Player")) playerNearby = false; }

    void OnGUI()
    {
        if (!playerNearby || !CanUse()) return;
        GUI.Box(new Rect((Screen.width - 300) / 2f, Screen.height - 55, 300, 28), "Press " + interactKey + " to cut the power");
    }
}
