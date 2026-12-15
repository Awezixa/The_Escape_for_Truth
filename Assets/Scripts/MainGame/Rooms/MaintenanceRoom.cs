using System.Collections.Generic;
using UnityEngine;

public class MaintenanceRoom : Room
{

    public float maxOutageSeconds = 60f;   // the power comes back by itself after this long. 0 = only when a guard enters.

    Collider2D roomCollider;
    ContactFilter2D filter;
    readonly List<Collider2D> hits = new List<Collider2D>();
    float outageTime;

    protected override string EnterHint => "Maintenance room: no working or taking documents in here";



    protected override void Reset()
    {
        base.Reset();//clear room first
        roomName = "Maintenance Room";
        restrictions = roomRestrictions.Work | roomRestrictions.Collect;
    }

    void Awake()
    {
        roomCollider = GetComponent<Collider2D>();
        filter = new ContactFilter2D();
        filter.useTriggers = false;   // guards have solid colliders
    }

    protected override void OnPlayerEnter()
    {
        base.OnPlayerEnter();
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        if (gm.PowerOn) { outageTime = 0f; return; }

        outageTime += Time.deltaTime;

        if (GuardInside() || (maxOutageSeconds > 0f && outageTime >= maxOutageSeconds))
            gm.RestorePower();
    }

    bool GuardInside()
    {
        int count = Physics2D.OverlapBox(roomCollider.bounds.center, roomCollider.bounds.size, 0f, filter, hits);
        for (int i = 0; i < count; i++)
            if (hits[i].GetComponentInParent<GuardBrain>() != null) return true;
        return false;
    }


}
