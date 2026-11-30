using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform), typeof(Image))]
public class HandTileFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private RectTransform rect;
    private Outline playableOutline;
    private GameNetworkManager networkManager;
    private TileDragHandler drag;
    private TileFlyIn flight;
    private Vector3 baseScale;
    private float hoverScale = 1.08f, smoothTime = 0.12f, scaleFactor = 1f, velocity;
    private bool hovered, playable;

    private void Awake()
    {
        rect = (RectTransform)transform;
        baseScale = rect.localScale;
        playableOutline = gameObject.AddComponent<Outline>();
        playableOutline.enabled = false;
    }

    public void Configure(GameNetworkManager manager, Color outlineColor, Vector2 outlineSize,
        float hoverMultiplier, float hoverSmoothTime)
    {
        networkManager = manager;
        drag = GetComponent<TileDragHandler>();
        flight = GetComponent<TileFlyIn>();
        hoverScale = Mathf.Max(1f, hoverMultiplier);
        smoothTime = Mathf.Max(0.01f, hoverSmoothTime);
        playableOutline.effectColor = outlineColor;
        playableOutline.effectDistance = outlineSize;
        playableOutline.useGraphicAlpha = true;
    }

    public void SetPlayable(bool value) { playable = value; }
    public void SetBaseScale(Vector3 scale) { baseScale = scale; }

    public void OnPointerEnter(PointerEventData eventData) { hovered = true; }
    public void OnPointerExit(PointerEventData eventData) { hovered = false; }

    private void LateUpdate()
    {
        bool interacting = drag != null && drag.IsInteracting;
        bool flying = flight != null && flight.IsFlying;
        playableOutline.enabled = playable && networkManager != null && networkManager.IsLocalTurn
            && !interacting && !flying;
        if (interacting || flying) return;

        float target = hovered && !TileDragHandler.HasActiveDrag ? hoverScale : 1f;
        scaleFactor = Mathf.SmoothDamp(scaleFactor, target, ref velocity, smoothTime,
            Mathf.Infinity, Time.unscaledDeltaTime);
        rect.localScale = new Vector3(baseScale.x * scaleFactor, baseScale.y * scaleFactor, baseScale.z);
    }

    public void PrepareForDrag()
    {
        hovered = false;
        scaleFactor = 1f;
        velocity = 0f;
        rect.localScale = baseScale;
        playableOutline.enabled = false;
    }

    private void OnDisable()
    {
        hovered = false;
        if (playableOutline != null) playableOutline.enabled = false;
    }
}
