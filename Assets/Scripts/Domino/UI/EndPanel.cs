using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
public class EndPanel : MonoBehaviour
{
    [SerializeField] private GameNetworkManager networkManager;
    [Header("Textos")]
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text winnerText;
    [SerializeField] private TMP_Text roundsText;
    [Header("Botones (conectar On Click manualmente)")]
    [SerializeField] private Button playAgainButton;
    [SerializeField] private Button returnToRoomButton;
    [Header("Entrada desde arriba")]
    [Min(0f)] [SerializeField] private float entranceDuration = 0.8f;
    [Min(0f)] [SerializeField] private float offscreenPadding = 24f;

    private readonly Vector3[] corners = new Vector3[4];
    private RectTransform rect;
    private CanvasGroup group;
    private Vector3 restingPosition, entrancePosition;
    private string winnerTitle;
    private float elapsed;
    private bool shown, animating;

    private void Awake()
    {
        rect = (RectTransform)transform;
        group = GetComponent<CanvasGroup>();
        restingPosition = rect.anchoredPosition3D;
        winnerTitle = statusText != null ? statusText.text : "GANADOR";
        if (networkManager == null) networkManager = FindFirstObjectByType<GameNetworkManager>();
        if (networkManager == null || statusText == null || winnerText == null || roundsText == null
            || playAgainButton == null || returnToRoomButton == null)
            Debug.LogError("Asigna el GameNetworkManager, los tres textos y los dos botones de EndPanel.", this);

        Hide();
    }

    private void OnEnable()
    {
        if (networkManager != null)
        {
            networkManager.StateUpdated += Refresh;
            networkManager.MatchInterrupted += OnMatchInterrupted;
        }
        Refresh();
    }

    private void OnDisable()
    {
        if (networkManager != null)
        {
            networkManager.StateUpdated -= Refresh;
            networkManager.MatchInterrupted -= OnMatchInterrupted;
        }
        Hide();
    }

    private void Update()
    {
        if (animating)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = entranceDuration > 0f ? Mathf.Clamp01(elapsed / entranceDuration) : 1f;
            rect.anchoredPosition3D = Vector3.LerpUnclamped(entrancePosition, restingPosition, BounceOut(progress));
            if (progress >= 1f)
            {
                animating = false;
                rect.anchoredPosition3D = restingPosition;
            }
        }
        RefreshButtons();
    }

    private void Refresh()
    {
        if (networkManager == null || !networkManager.HasReceivedState || networkManager.IsInterrupted
            || !networkManager.State.IsGameOver)
        {
            Hide();
            return;
        }

        GameState state = networkManager.State;
        if (statusText != null) statusText.text = state.IsBlocked ? "Empate" : winnerTitle;
        if (winnerText != null)
        {
            winnerText.richText = false;
            winnerText.text = state.IsBlocked ? "No hay m\u00e1s movimientos disponibles"
                : networkManager.GetPlayerName(state.WinnerIndex);
        }
        if (roundsText != null) roundsText.text = "Rondas: " + state.RoundNumber;

        if (!shown) Show();
        RefreshButtons();
    }

    private void Show()
    {
        shown = true;
        transform.SetAsLastSibling();
        rect.anchoredPosition3D = restingPosition;
        entrancePosition = GetEntrancePosition();
        elapsed = 0f;
        animating = entranceDuration > 0f;
        rect.anchoredPosition3D = animating ? entrancePosition : restingPosition;
        group.alpha = 1f;
        group.blocksRaycasts = true;
        group.interactable = true;
    }

    private Vector3 GetEntrancePosition()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null || rect.parent == null)
            return restingPosition + Vector3.up * (rect.rect.height + offscreenPadding);

        RectTransform canvasRect = (RectTransform)canvas.rootCanvas.transform;
        rect.GetWorldCorners(corners);
        float bottom = float.PositiveInfinity;
        foreach (Vector3 corner in corners)
            bottom = Mathf.Min(bottom, canvasRect.InverseTransformPoint(corner).y);
        float distance = Mathf.Max(0f, canvasRect.rect.yMax - bottom) + offscreenPadding;
        Vector3 offset = canvasRect.TransformVector(Vector3.up * distance);
        return restingPosition + rect.parent.InverseTransformVector(offset);
    }

    private void Hide()
    {
        shown = animating = false;
        if (rect != null) rect.anchoredPosition3D = restingPosition;
        if (group != null)
        {
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
        }
        RefreshButtons();
    }

    private void RefreshButtons()
    {
        bool canClick = shown && !animating && networkManager != null && networkManager.CanManageFinishedGame;
        if (playAgainButton != null) playAgainButton.interactable = canClick;
        if (returnToRoomButton != null) returnToRoomButton.interactable = canClick;
    }

    public void PlayAgain()
    {
        if (shown && !animating && networkManager != null) networkManager.PlayAgain();
    }

    public void ReturnToRoom()
    {
        if (shown && !animating && networkManager != null) networkManager.ReturnToRoom();
    }

    private void OnMatchInterrupted(string reason) { Hide(); }

    private static float BounceOut(float progress)
    {
        const float strength = 7.5625f;
        const float segment = 2.75f;
        if (progress < 1f / segment) return strength * progress * progress;
        if (progress < 2f / segment)
        {
            progress -= 1.5f / segment;
            return strength * progress * progress + 0.75f;
        }
        if (progress < 2.5f / segment)
        {
            progress -= 2.25f / segment;
            return strength * progress * progress + 0.9375f;
        }
        progress -= 2.625f / segment;
        return strength * progress * progress + 0.984375f;
    }
}
