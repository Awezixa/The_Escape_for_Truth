using UnityEngine;

public class DocumentCollection : MonoBehaviour
{
    private bool playerNearby = false;
    [Range(0f, 1f)] public float suspicionWhenSeen = 0.15f;   // fraction of the bar, 0.15 = 15%
    
    // what the desk paper made from this pickup must be. Subclasses override it.
    protected virtual DocValidity Validity => DocValidity.Valid;


    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm != null && gm.IsUsingKeypad) return;   // no collecting while typing a door code

        if (playerNearby && Input.GetKeyDown(KeyCode.E))
        {
            if (GameManager.Instance.CanCollect) collectDocument();
            else Debug.Log("Can't collect documents while on break.");
        }
    }

    void OnGUI()
    {
        GameManager gm = GameManager.Instance;
        if (!playerNearby || Time.timeScale == 0f || gm == null) return;
        if (gm.IsWorking || gm.IsUsingKeypad || gm.IsGameOver) return;

        PromptBox.Draw(gm.CanCollect ? "Press <k>E</k> to take the document"
                                     : "You can't take documents in this room");
    }

    void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            playerNearby = true;
        }
    }

    void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            playerNearby = false;
        }
    }

    void collectDocument()
    {
        GameManager.Instance.DocumentPickUp(new DocumentRequest(Validity));

        ApplySeenPenalty();
        OnCollected();
        Debug.Log("Document Collected!");
        Destroy(gameObject);
    }

    void ApplySeenPenalty()
    {
        SuspicionMeter meter = FindFirstObjectByType<SuspicionMeter>();
        if (meter != null && meter.IsPlayerSeen())
        {
            meter.AddSuspicion(suspicionWhenSeen);
            Debug.Log("Seen collecting! Suspicion +" + (suspicionWhenSeen * 100f) + "%");
        }
    }


    protected virtual void OnCollected()
    {

    }

}
