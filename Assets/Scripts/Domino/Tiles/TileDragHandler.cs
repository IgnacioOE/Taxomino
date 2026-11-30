using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[DisallowMultipleComponent]
[RequireComponent(typeof(TileView), typeof(CanvasGroup))]
public class TileDragHandler : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private static TileDragHandler activeDrag;
    private GameNetworkManager networkManager;
    private DominoBoardView board;
    private TileView view;
    private RectTransform rect;
    private RectTransform dragLayer;
    private CanvasGroup group;
    private Transform originalParent;
    private int originalSibling;
    private Vector2 originalAnchorMin, originalAnchorMax, originalPivot, originalSize;
    private Vector3 originalPosition, originalScale;
    private Quaternion originalRotation;
    private bool originalBlocksRaycasts, originalInteractable;
    private float originalAlpha;
    private Vector2 pointerOffset, lastPointer;
    private Camera eventCamera;
    private int pointerId, quarterTurns, handQuarterTurns;
    private bool dragging, awaitingReply;

    public bool IsInteracting { get { return dragging || awaitingReply; } }
    public static bool HasActiveDrag { get { return activeDrag != null; } }
    public Quaternion HandRotation { get { return Quaternion.Euler(0f, 0f, handQuarterTurns * 90f); } }
    public event System.Action HandLayoutChanged;

    private void Awake()
    {
        rect = (RectTransform)transform;
        view = GetComponent<TileView>();
        group = GetComponent<CanvasGroup>();
    }

    public void Bind(GameNetworkManager manager, DominoBoardView boardView)
    {
        Unsubscribe();
        networkManager = manager;
        board = boardView;
        if (isActiveAndEnabled) Subscribe();
    }

    private void OnEnable() { Subscribe(); }
    private void OnDisable()
    {
        Unsubscribe();
        if (IsInteracting) ReturnToHand();
    }

    private void Subscribe()
    {
        if (networkManager == null) return;
        Unsubscribe();
        networkManager.StateUpdated += OnStateUpdated;
        networkManager.ActionRejected += OnRejected;
        networkManager.MatchInterrupted += OnRejected;
    }

    private void Unsubscribe()
    {
        if (networkManager == null) return;
        networkManager.StateUpdated -= OnStateUpdated;
        networkManager.ActionRejected -= OnRejected;
        networkManager.MatchInterrupted -= OnRejected;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        // Durante un arrastre, el clic derecho pertenece solo a la ficha arrastrada.
        if (eventData.button == PointerEventData.InputButton.Right && activeDrag == null)
            RotateClockwise();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left || IsInteracting || activeDrag != null
            || networkManager == null || !networkManager.IsLocalTurn || !OwnsTile()
            || board == null || !board.isActiveAndEnabled || !group.interactable) return;

        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return;
        dragLayer = (RectTransform)canvas.rootCanvas.transform;
        eventCamera = eventData.pressEventCamera;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(dragLayer, eventData.position,
            eventCamera, out Vector2 pointer)) return;

        HandTileFeedback feedback = GetComponent<HandTileFeedback>();
        if (feedback != null) feedback.PrepareForDrag();
        originalParent = rect.parent;
        originalSibling = rect.GetSiblingIndex();
        originalAnchorMin = rect.anchorMin;
        originalAnchorMax = rect.anchorMax;
        originalPivot = rect.pivot;
        originalSize = rect.sizeDelta;
        originalPosition = rect.anchoredPosition3D;
        originalScale = rect.localScale;
        originalRotation = rect.localRotation;
        originalAlpha = group.alpha;
        originalBlocksRaycasts = group.blocksRaycasts;
        originalInteractable = group.interactable;
        pointerOffset = (Vector2)dragLayer.InverseTransformPoint(rect.position) - pointer;
        lastPointer = eventData.position;
        pointerId = eventData.pointerId;
        quarterTurns = handQuarterTurns;
        dragging = true;
        activeDrag = this;

        // Sale del contenedor de la mano para evitar recortes y dibujarse encima de la UI.
        rect.SetParent(dragLayer, true);
        rect.SetAsLastSibling();
        group.blocksRaycasts = false;
        group.alpha = originalAlpha * 0.85f;
        FollowPointer();
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!dragging || eventData.button != PointerEventData.InputButton.Left
            || eventData.pointerId != pointerId) return;
        lastPointer = eventData.position;
        FollowPointer();
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!dragging || eventData.button != PointerEventData.InputButton.Left
            || eventData.pointerId != pointerId) return;
        lastPointer = eventData.position;
        FollowPointer();
        dragging = false;
        // La mano tiene prioridad aunque su rectangulo se superponga al tablero.
        if (originalParent is RectTransform handRect
            && RectTransformUtility.RectangleContainsScreenPoint(handRect, eventData.position, eventCamera))
        {
            ReturnToHand();
            return;
        }
        if (!networkManager.IsLocalTurn)
        {
            ReturnToHand();
            return;
        }
        if (!board.TrySnap(rect.position, view.TileId, quarterTurns, out BoardTilePlacement placement))
        {
            networkManager.ReportInvalidPlacement(view.TileId);
            ReturnToHand();
            return;
        }

        board.ApplyPlacement(rect, placement);
        awaitingReply = true;
        group.interactable = false;
        // Se marca antes de enviar: el MasterClient y la vista local responden en esta misma llamada.
        bool sent = networkManager.RequestPlaceTile(view.TileId, placement.FirstCell, placement.QuarterTurns);
        if (!sent && awaitingReply) ReturnToHand();
    }

    private void Update()
    {
        if (!dragging) return;
        if (networkManager == null || !networkManager.IsLocalTurn)
        {
            ReturnToHand();
            return;
        }
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame) RotateClockwise();
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetMouseButtonDown(1)) RotateClockwise();
#endif
    }

    public void RotateClockwise()
    {
        if (!isActiveAndEnabled || awaitingReply || networkManager == null || networkManager.IsInterrupted
            || !OwnsTile() || networkManager.State.IsGameOver || !group.interactable) return;
        if (dragging)
        {
            quarterTurns = (quarterTurns + 3) % 4;
            rect.localRotation = Quaternion.Euler(0f, 0f, quarterTurns * 90f);
        }
        else if (activeDrag == null)
        {
            // Preparar la orientacion en la mano no consume el turno.
            handQuarterTurns = (handQuarterTurns + 3) % 4;
            rect.localRotation = HandRotation;
            HandLayoutChanged?.Invoke();
        }
    }

    private void FollowPointer()
    {
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(dragLayer, lastPointer, eventCamera,
            out Vector2 pointer))
        {
            Vector2 position = pointer + pointerOffset;
            rect.localPosition = new Vector3(position.x, position.y, 0f);
        }
    }

    private void OnStateUpdated()
    {
        if (!IsInteracting) return;
        if (!OwnsTile())
        {
            // La vista del tablero reemplaza esta representacion de la mano.
            ClearInteraction();
            gameObject.SetActive(false);
        }
        else if (awaitingReply || !networkManager.IsLocalTurn) ReturnToHand();
    }

    private void OnRejected(string reason)
    {
        if (IsInteracting) ReturnToHand();
    }

    internal void RemoveFromHand()
    {
        // Evita regresar a la mano cuando Destroy desactive una ficha ya aceptada.
        ClearInteraction();
        gameObject.SetActive(false);
    }

    private bool OwnsTile()
    {
        if (networkManager == null || !networkManager.HasReceivedState) return false;
        foreach (int id in networkManager.LocalHand)
            if (id == view.TileId) return true;
        return false;
    }

    private void ReturnToHand()
    {
        ClearInteraction();
        group.alpha = originalAlpha;
        group.blocksRaycasts = originalBlocksRaycasts;
        group.interactable = originalInteractable;
        if (originalParent == null) return;
        rect.SetParent(originalParent, false);
        rect.SetSiblingIndex(originalSibling);
        rect.anchorMin = originalAnchorMin;
        rect.anchorMax = originalAnchorMax;
        rect.pivot = originalPivot;
        rect.sizeDelta = originalSize;
        rect.anchoredPosition3D = originalPosition;
        rect.localScale = originalScale;
        rect.localRotation = originalRotation;
        HandLayoutChanged?.Invoke();
    }

    private void ClearInteraction()
    {
        dragging = awaitingReply = false;
        if (activeDrag == this) activeDrag = null;
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus && dragging) ReturnToHand();
    }
}
