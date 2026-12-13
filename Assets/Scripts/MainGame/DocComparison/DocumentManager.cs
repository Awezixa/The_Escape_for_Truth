using UnityEngine;

public enum EState { Start, Working, End }

//notes for certain things

//flow for papers please collection and validation
/// <summary>
/// 1. PLayer collects a document on the map and addes it to queue - doc manager adds note to it aknowledging whether it is valid or not
/// 2. Player goes to work/ review the docs and the deal function deals from the queue in order of collection
/// 3. Discarding or keeping spends the review slots and applies the rules for the papers Keeping (invalid - lose 1 life, valid - docs kept increase)
/// </summary>


public class DocumentManager : MonoBehaviour
{
    [SerializeField] DocumentView[] documents;   // the papers that can be on the desk at once
    [SerializeField] DocumentGenerator generator;
    public static DocumentManager instance = null;

    public EState state { get; private set; } = EState.Start;
    public DocumentView current { get; private set; }

    bool[] dealt;                 // dealt[i] = paper i currently holds a document
    DocumentRequest[] source;     // source[i] = the pickup behind paper i, or null for a bonus (archive) paper

    //sounds
    public AudioClip dsicardSound;
    public AudioClip keepSound;


    void Awake()
    {
        if (instance == null) instance = this;
        else { Destroy(this); return; }

        dealt = new bool[documents.Length];
        source = new DocumentRequest[documents.Length];
        foreach (DocumentView d in documents) d.gameObject.SetActive(false);   // desk starts empty
    }

    public void SetState(EState s) => state = s;
    public void Select(DocumentView doc) => current = doc;

    // called when the player goes to work
    public void OpenDesk()
    {
        int needed = Mathf.Min(documents.Length, GameManager.Instance.ReviewAvailable);

        // hide papers beyond what's available. Bonus papers go first, so collected documents stay.
        while (CountOnDesk() > needed)
        {
            int idx = IndexToHide();
            if (idx < 0) break;
            Undeal(idx);
        }

        // papers already on the desk keep their documents; deal more if needed
        for (int i = 0; i < documents.Length && CountOnDesk() < needed; i++)
        {
            if (!dealt[i]) Deal(i);
        }

        int sel = System.Array.IndexOf(documents, current);
        if (current == null || sel < 0 || !dealt[sel]) SelectDefault();
    }

    public void KeepCurrent()
    {
        if (!CanDecide()) return;

        int idx = System.Array.IndexOf(documents, current);
        bool wasValid = current.isValid;
        bool fromBonus = source[idx] == null;

        if (!GameManager.Instance.KeepDocument(wasValid, fromBonus)) return;
        Resolve();

        if (!wasValid) GameManager.Instance.LoseReviewLife();   // kept a bad one. Delete this line if it should only fail the goal quietly.
        SoundManager.Play(keepSound, transform);

    }

    public void ForgetCurrent()
    {
        if (!CanDecide()) return;

        int idx = System.Array.IndexOf(documents, current);
        bool wasValid = current.isValid;
        bool fromBonus = source[idx] == null;

        if (!GameManager.Instance.DiscardDocument(fromBonus)) return;
        Resolve();

        if (wasValid) GameManager.Instance.LoseReviewLife();    // threw away a real one
        SoundManager.Play(dsicardSound, transform);
    }

    bool CanDecide()
    {
        return state == EState.Working && current != null
               && System.Array.IndexOf(documents, current) >= 0;
    }

    // removes the decided paper, and deals a new one only if more are still waiting
    void Resolve()
    {
        int idx = System.Array.IndexOf(documents, current);
        current = null;

        dealt[idx] = false;
        source[idx] = null;   // decided, so that pickup is used up
        documents[idx].gameObject.SetActive(false);

        if (CountOnDesk() < GameManager.Instance.ReviewAvailable)
            Deal(idx);

        SelectDefault();
    }




    /// <summary>
    /// Function that deals the papers when the player goes to work
    /// Reads the queue and dequese the items based on order they were collected
    /// In connection with game manager, they know what is valid and not valid and what has what position in queue when dealing
    /// </summary>
    void Deal(int i)
    {
        // a collected document if there is one waiting, otherwise null (an archive bonus paper)
        DocumentRequest request = GameManager.Instance.TakePending();

        generator.Generate(documents[i], request);
        source[i] = request;
        dealt[i] = true;
        documents[i].gameObject.SetActive(true);   // pop-in animation plays

        Debug.Log("Dealt paper " + i + " from " + (request != null ? "a pickup (" + request.validity + ")" : "the archive/random pool")
                  + " -> valid = " + documents[i].isValid);
    }

    // takes a paper off the desk without deciding it
    void Undeal(int i)
    {
        if (source[i] != null) GameManager.Instance.ReturnPending(source[i]);   // a collected document goes back to the pile
        source[i] = null;
        dealt[i] = false;
        documents[i].gameObject.SetActive(false);
    }

    // prefer hiding a bonus paper (no pickup behind it)
    int IndexToHide()
    {
        for (int i = documents.Length - 1; i >= 0; i--)
            if (dealt[i] && source[i] == null) return i;
        for (int i = documents.Length - 1; i >= 0; i--)
            if (dealt[i]) return i;
        return -1;
    }

    int CountOnDesk()
    {
        int n = 0;
        for (int i = 0; i < dealt.Length; i++) if (dealt[i]) n++;
        return n;
    }

    // so Keep and Discard work without clicking when only one paper is showing
    void SelectDefault()
    {
        for (int i = 0; i < dealt.Length; i++)
        {
            if (dealt[i]) { current = documents[i]; return; }
        }
        current = null;
    }
}