using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[DisallowMultipleComponent]
[RequireComponent(typeof(Image))]
public class TileImageHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler
{
    private Image source;
    private TileNameTooltip tooltipPrefab;
    private TileNameTooltip tooltip;
    private Sprite hoveredSprite;
    private Vector2 pointerPosition, offset;
    private Camera eventCamera;
    private float delay, hoverStarted;
    private int pointerId;
    private bool hovering;

    public void Configure(Image image, TileNameTooltip prefab, float hoverDelay, Vector2 pointerOffset)
    {
        if (source != image || tooltipPrefab != prefab || (image != null && hoveredSprite != image.sprite))
            ResetHover();
        source = image;
        tooltipPrefab = prefab;
        delay = Mathf.Max(0f, hoverDelay);
        offset = pointerOffset;
        if (source != null) hoveredSprite = source.sprite;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        hovering = true;
        pointerId = eventData.pointerId;
        pointerPosition = eventData.position;
        eventCamera = eventData.enterEventCamera;
        hoveredSprite = source != null ? source.sprite : null;
        ResetHover();
    }

    public void OnPointerMove(PointerEventData eventData)
    {
        if (!hovering || eventData.pointerId != pointerId) return;
        pointerPosition = eventData.position;
        eventCamera = eventData.enterEventCamera;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (eventData.pointerId != pointerId) return;
        hovering = false;
        ResetHover();
    }

    private void LateUpdate()
    {
        if (!hovering) return;
        if (source == null || !source.isActiveAndEnabled || source.sprite == null || tooltipPrefab == null)
        {
            ResetHover();
            return;
        }
        if (hoveredSprite != source.sprite)
        {
            hoveredSprite = source.sprite;
            ResetHover();
        }
        if (IsMousePressed())
        {
            ResetHover();
            return;
        }
        if (Time.unscaledTime - hoverStarted < delay) return;

        if (tooltip == null)
        {
            Canvas canvas = source.GetComponentInParent<Canvas>();
            if (canvas == null) return;
            tooltip = Instantiate(tooltipPrefab, canvas.rootCanvas.transform, false);
            tooltip.gameObject.SetActive(true);
            if (!tooltip.SetName(source.sprite.name))
            {
                hovering = false;
                ResetHover();
                return;
            }
        }
        tooltip.FollowPointer(pointerPosition, eventCamera, offset);
    }

    private static bool IsMousePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null && (Mouse.current.leftButton.isPressed || Mouse.current.rightButton.isPressed);
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetMouseButton(0) || Input.GetMouseButton(1);
#else
        return false;
#endif
    }

    private void ResetHover()
    {
        hoverStarted = Time.unscaledTime;
        if (tooltip == null) return;
        tooltip.gameObject.SetActive(false);
        Destroy(tooltip.gameObject);
        tooltip = null;
    }

    private void OnDisable()
    {
        hovering = false;
        ResetHover();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
        {
            hovering = false;
            ResetHover();
        }
    }
}
