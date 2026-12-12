using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class MissileHitFlash : MonoBehaviour
{
    private Image overlay;
    private Color missileColor;

    private void Awake()
    {
        overlay = GetComponent<Image>();
        missileColor = overlay.color;
        overlay.canvasRenderer.SetAlpha(0f);
    }

    public void Flash()
    {
        FlashColor(missileColor);
    }

    public void FlashGreen()
    {
        FlashColor(new Color(0.04f, 0.55f, 0.14f, 0.10f));
    }

    private void FlashColor(Color color)
    {
        overlay.color = color;
        overlay.CrossFadeAlpha(1f, 0f, true);
        overlay.CrossFadeAlpha(0f, 0.2f, true);
    }
}