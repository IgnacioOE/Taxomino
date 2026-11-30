using UnityEngine;

// Anima la vista entre dos puntos UI; el estado de la partida ya esta confirmado.
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
public class TileFlyIn : MonoBehaviour
{
    private RectTransform rect, destination, flightLayer;
    private CanvasGroup group;
    private Vector3 targetPosition, targetScale, startPosition, startScale;
    private Quaternion targetRotation, startRotation;
    private float elapsed, duration;
    private bool previousBlocksRaycasts, previousInteractable;

    public bool IsFlying { get; private set; }

    private void Awake()
    {
        rect = (RectTransform)transform;
        group = GetComponent<CanvasGroup>();
    }

    public void SetDestination(RectTransform parent, Vector3 position, Quaternion rotation, Vector3 scale)
    {
        destination = parent;
        targetPosition = position;
        targetRotation = rotation;
        targetScale = scale;
        if (!IsFlying) ApplyDestination();
    }

    public void StartFrom(Transform origin, float seconds)
    {
        if (origin == null || destination == null || seconds <= 0f || IsFlying) return;
        Canvas canvas = destination.GetComponentInParent<Canvas>();
        if (canvas == null) return;

        flightLayer = (RectTransform)canvas.rootCanvas.transform;
        startPosition = origin.position;
        startRotation = origin.rotation;
        duration = seconds;
        elapsed = 0f;
        previousBlocksRaycasts = group.blocksRaycasts;
        previousInteractable = group.interactable;
        group.blocksRaycasts = group.interactable = false;
        IsFlying = true;

        // Sale del contenedor para que una mascara de la mano no recorte el trayecto.
        rect.SetParent(flightLayer, true);
        rect.SetAsLastSibling();
        startScale = GetFlightScale() * 0.85f;
        rect.position = startPosition;
        rect.rotation = startRotation;
        rect.localScale = startScale;
    }

    private void LateUpdate()
    {
        if (!IsFlying) return;
        if (destination == null || flightLayer == null)
        {
            Cancel();
            return;
        }
        elapsed += Time.unscaledDeltaTime;
        float progress = Mathf.Clamp01(elapsed / duration);
        float smooth = progress * progress * (3f - 2f * progress);
        Vector3 center = destination.rect.center;
        rect.position = Vector3.Lerp(startPosition, destination.TransformPoint(center + targetPosition), smooth);
        rect.rotation = Quaternion.Slerp(startRotation, destination.rotation * targetRotation, smooth);
        rect.localScale = Vector3.Lerp(startScale, GetFlightScale(), smooth);
        if (progress >= 1f)
        {
            Cancel();
            ApplyDestination();
        }
    }

    private Vector3 GetFlightScale()
    {
        Vector3 parentScale = destination.lossyScale;
        Vector3 canvasScale = flightLayer.lossyScale;
        return new Vector3(targetScale.x * parentScale.x / Mathf.Max(0.0001f, Mathf.Abs(canvasScale.x)),
            targetScale.y * parentScale.y / Mathf.Max(0.0001f, Mathf.Abs(canvasScale.y)), targetScale.z);
    }

    private void ApplyDestination()
    {
        if (destination == null) return;
        rect.SetParent(destination, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition3D = targetPosition;
        rect.localRotation = targetRotation;
        rect.localScale = targetScale;
    }

    public void Cancel()
    {
        if (!IsFlying) return;
        IsFlying = false;
        group.blocksRaycasts = previousBlocksRaycasts;
        group.interactable = previousInteractable;
    }

    private void OnDisable()
    {
        Cancel();
    }
}
