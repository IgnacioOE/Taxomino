using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(TextMeshProUGUI))]
public class RoundView : MonoBehaviour
{
    [SerializeField] private GameNetworkManager networkManager;
    private TextMeshProUGUI label;

    private void Awake()
    {
        label = GetComponent<TextMeshProUGUI>();
        if (networkManager == null) networkManager = FindFirstObjectByType<GameNetworkManager>();
        if (networkManager == null)
            Debug.LogError("Asigna el GameNetworkManager al texto de la ronda.", this);

    }

    private void OnEnable()
    {
        if (networkManager != null) networkManager.StateUpdated += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (networkManager != null) networkManager.StateUpdated -= Refresh;
    }

    private void Refresh()
    {
        label.text = networkManager != null && networkManager.HasReceivedState
            ? "Ronda " + networkManager.State.RoundNumber : string.Empty;
    }
}
