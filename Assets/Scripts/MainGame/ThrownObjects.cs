using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class ThrownObjectNoise : MonoBehaviour
{
    public float noiseRadius = 8f;       // guards closer than this hear it
    public float minImpactSpeed = 2f;    // soft bumps make no noise
    public float cooldown = 1f;          // stops a bouncing object spamming noises

    public AudioClip collisionSound;



    Rigidbody2D rb;
    float nextAllowed;

    void Awake() => rb = GetComponent<Rigidbody2D>();

    void OnCollisionEnter2D(Collision2D c)
    {
        if (rb.bodyType != RigidbodyType2D.Dynamic) return;   // ignore it while the player is carrying it
        if (Time.time < nextAllowed) return;
        if (c.relativeVelocity.magnitude < minImpactSpeed) return;


        SoundManager.Play(collisionSound, transform);
        nextAllowed = Time.time + cooldown;
        GuardBrain.MakeNoise(c.GetContact(0).point, noiseRadius);
    }
}