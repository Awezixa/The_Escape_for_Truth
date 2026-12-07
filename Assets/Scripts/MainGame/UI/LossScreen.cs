using TMPro;
using UnityEngine;
using UnityEngine.UI;
public class LossScreen : MonoBehaviour
{
    public TMP_Text lossReason;

    public void LossMessage(string reason)
    {
        gameObject.SetActive(true);
        lossReason.text = reason;
    }



}
