using UnityEngine;

public class FakeDocument : DocumentCollection
{
    void Reset() { suspicionWhenSeen = 0.30f; }

    // the paper this pickup becomes at the desk is always flawed
    protected override DocValidity Validity => DocValidity.Invalid;

    protected override void OnCollected()
    {
        Debug.Log("That was a fake!");
    }
}