using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer))]
public abstract class FallingObject : MonoBehaviour
{
    [SerializeField] private float fallSpeed = 2f;

    private Camera gameCamera;
    private SpriteRenderer objectSprite;
    public void SetFallSpeed(float speed)
    {
        fallSpeed = speed;
    }
    protected void Start()
    {
        gameCamera = Camera.main;
        objectSprite = GetComponent<SpriteRenderer>();
        GetComponent<Rigidbody2D>().linearVelocity = Vector2.down * fallSpeed;
    }

    protected void Update()
    {
        float screenBottom = gameCamera.transform.position.y - gameCamera.orthographicSize;
        if (objectSprite.bounds.max.y < screenBottom)
        {
            Destroy(gameObject);
        }
    }
}