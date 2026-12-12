using System;
using UnityEngine;

public class EnemyPlane : FallingObject
{
    public event Action ShotDown;

    private bool wasShotDown;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (wasShotDown || !other.CompareTag("PlayerShot"))
        {
            return;
        }

        wasShotDown = true;
        Destroy(other.gameObject);
        Destroy(gameObject);
        ShotDown?.Invoke();
    }
}