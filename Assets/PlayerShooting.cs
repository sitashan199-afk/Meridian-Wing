using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerShooting : MonoBehaviour
{
    [SerializeField] private Rigidbody2D shotPrefab;
    [SerializeField] private float shotSpeed = 10f;
    [SerializeField] private float shotOffset = 0.65f;
    [SerializeField, Min(0.01f)] private float fireInterval = 0.15f;

    private float nextShotTime;

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.spaceKey.isPressed || Time.time < nextShotTime)
        {
            return;
        }

        nextShotTime = Time.time + fireInterval;

        Vector3 spawnPosition = transform.position + Vector3.up * shotOffset;
        Rigidbody2D shot = Instantiate(shotPrefab, spawnPosition, Quaternion.identity);
        shot.linearVelocity = Vector2.up * shotSpeed;

        Destroy(shot.gameObject, 2f);
    }
}