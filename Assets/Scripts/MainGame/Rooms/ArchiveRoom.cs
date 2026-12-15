using UnityEngine;

public class ArchiveRoom : Room
{
    public int extraDocuments = 3;            
    public bool refreshEachVisit = false;     // false = one shared pool of 3; true = a fresh 3 every time they enter

    int remaining;

    protected override string EnterHint
    {
        get
        {
            GameManager gm = GameManager.Instance;
            int extra = gm != null ? gm.bonusReviews : 0;
            if (extra <= 0) return null;
            return "Archive: " + extra + (extra == 1 ? " extra paper" : " extra papers") + " to check at the desk in here (<k>F</k>)";
        }
    }

    void Awake()
    {
        remaining = extraDocuments;
    }

    protected override void Reset()
    {
        base.Reset();
        roomName = "Archive Room";
        gizmoColour = Color.magenta;
    }

    protected override void OnPlayerEnter()
    {
        base.OnPlayerEnter();   // normal restriction 

        if (refreshEachVisit) remaining = extraDocuments;//can change so player can only have extra reviews once
        GameManager.Instance.SetBonusReviews(remaining);
        Debug.Log("Archive bonus active: " + remaining + " extra document(s)");
    }

    protected override void OnPlayerExit()
    {
        GameManager gm = GameManager.Instance;
        if (gm != null)
        {
            remaining = gm.bonusReviews;     // remember what wasn't used
            gm.SetBonusReviews(0);           // the bonus only works inside the room
            if (gm.IsWorking) gm.SetWorking(false);   // close the desk, since the extra papers are gone
        }

        base.OnPlayerExit();
    }
}
