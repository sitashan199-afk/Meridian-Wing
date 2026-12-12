using UnityEngine;

public class Missile : FallingObject
{
    [SerializeField] private int damage = 25;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent(out PlayerHealth playerHealth))
        {
            playerHealth.TakeDamage(damage);
            FindAnyObjectByType<MissileHitFlash>()?.Flash();
            Destroy(gameObject);
        }
    }
}
