using UnityEngine;

public class HealthPickup : FallingObject
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent(out PlayerHealth playerHealth))
        {
            playerHealth.RestoreHealth(25);

            FindAnyObjectByType<MissileHitFlash>()?.FlashGreen();
            Destroy(gameObject);
        }
    }
}
