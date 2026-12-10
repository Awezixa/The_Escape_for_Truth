using UnityEngine;
using UnityEngine.Rendering.Universal;

// fades the level lights down during a power cut and gives the player a small torch
public class BlackoutLighting : MonoBehaviour
{
    [SerializeField] Light2D globalLight;           // the Global Light 2D
    [SerializeField] Light2D playerTorch;           // a Point Light 2D parented to the Player
    [SerializeField] Light2D[] otherLights = new Light2D[0];   // optional: room lamps that should go out too
    [SerializeField, Range(0f, 1f)] float blackoutLevel = 0.1f;   // fraction of the normal brightness that is left
    [SerializeField] float torchIntensity = 1f;
    [SerializeField] float fadeSeconds = 0.8f;

    float globalNormal;
    float[] otherNormal;
    float amount;   // 0 = lights on, 1 = full blackout

    void Start()
    {
        if (globalLight) globalNormal = globalLight.intensity;

        if (otherLights == null) otherLights = new Light2D[0];
        otherNormal = new float[otherLights.Length];
        for (int i = 0; i < otherLights.Length; i++)
            otherNormal[i] = otherLights[i] ? otherLights[i].intensity : 0f;

        if (playerTorch) { playerTorch.intensity = 0f; playerTorch.enabled = false; }
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        float target = (gm != null && !gm.PowerOn) ? 1f : 0f;
        amount = Mathf.MoveTowards(amount, target, Time.deltaTime / Mathf.Max(0.01f, fadeSeconds));

        if (globalLight)
            globalLight.intensity = Mathf.Lerp(globalNormal, globalNormal * blackoutLevel, amount);

        for (int i = 0; i < otherLights.Length; i++)
            if (otherLights[i]) otherLights[i].intensity = Mathf.Lerp(otherNormal[i], 0f, amount);

        if (playerTorch)
        {
            playerTorch.enabled = amount > 0.001f;
            playerTorch.intensity = torchIntensity * amount;
        }
    }
}