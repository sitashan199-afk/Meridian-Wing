using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(SpriteRenderer))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float speed = 6f;

    private Camera gameCamera;
    private SpriteRenderer jetSprite;

    private void Awake()
    {
        gameCamera = Camera.main;
        jetSprite = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        bool leftPressed = keyboard != null && keyboard.leftArrowKey.isPressed;
        bool rightPressed = keyboard != null && keyboard.rightArrowKey.isPressed;
#else
        bool leftPressed = Input.GetKey(KeyCode.LeftArrow);
        bool rightPressed = Input.GetKey(KeyCode.RightArrow);
#endif

        float direction = (rightPressed ? 1f : 0f) - (leftPressed ? 1f : 0f);
        Vector3 position = transform.position;
        position.x += direction * speed * Time.deltaTime;

        float cameraHalfWidth = gameCamera.orthographicSize * gameCamera.aspect;
        float jetHalfWidth = jetSprite.bounds.extents.x;
        float travelLimit = Mathf.Max(0f, cameraHalfWidth - jetHalfWidth);
        float centerX = gameCamera.transform.position.x;

        position.x = Mathf.Clamp(position.x, centerX - travelLimit, centerX + travelLimit);
        transform.position = position;
    }
}
