using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Applies tactile hover and press scale feedback using unscaled time.
/// </summary>
public class UIButtonBounce : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerDownHandler,
    IPointerUpHandler,
    ISelectHandler,
    IDeselectHandler
{
    public float hoverScale = 1.05f;
    public float pressScale = 0.95f;
    public float lerpSpeed = 16f;

    private bool isHovered;
    private bool isPressed;
    private bool isSelected;
    private Vector3 baseScale = Vector3.one;

    private void Awake()
    {
        baseScale = transform.localScale;
    }

    private void OnEnable()
    {
        isHovered = false;
        isPressed = false;
        isSelected = false;
        transform.localScale = baseScale;
    }

    private void Update()
    {
        float targetFactor = 1f;
        if (isPressed)
            targetFactor = pressScale;
        else if (isHovered || isSelected)
            targetFactor = hoverScale;

        Vector3 targetScale = baseScale * targetFactor;
        transform.localScale = Vector3.Lerp(
            transform.localScale,
            targetScale,
            Time.unscaledDeltaTime * lerpSpeed
        );
    }

    public void OnPointerEnter(PointerEventData eventData) => isHovered = true;
    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        isPressed = false;
    }

    public void OnPointerDown(PointerEventData eventData) => isPressed = true;
    public void OnPointerUp(PointerEventData eventData) => isPressed = false;
    public void OnSelect(BaseEventData eventData) => isSelected = true;
    public void OnDeselect(BaseEventData eventData) => isSelected = false;
}
