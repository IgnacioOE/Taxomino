using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Button))]
public class Fishing : MonoBehaviour
{
    [SerializeField] private GameNetworkManager networkManager;
    private Button button;
    private bool canDraw;

    private void Awake()
    {
        button = GetComponent<Button>();
        if (networkManager == null) networkManager = FindFirstObjectByType<GameNetworkManager>();
        if (networkManager == null)
            Debug.LogError("Asigna el GameNetworkManager de la partida al boton de pescar.", this);
    }

    private void OnEnable()
    {
        if (networkManager != null) networkManager.StateUpdated += RefreshAvailability;
        RefreshAvailability();
    }

    private void OnDisable()
    {
        if (networkManager != null) networkManager.StateUpdated -= RefreshAvailability;
        button.interactable = false;
    }

    private void Update()
    {
        // Tambien se actualiza al enviar una solicitud, antes de recibir la respuesta de Photon.
        Refresh();
    }

    private void Refresh()
    {
        button.interactable = networkManager != null && networkManager.IsLocalTurn
            && canDraw;
    }

    private void RefreshAvailability()
    {
        // La busqueda de posiciones se repite solo al cambiar el estado de la partida.
        canDraw = networkManager != null && networkManager.HasReceivedState
            && networkManager.State.DrawPileCount > 0
            && GameRules.CanDraw(networkManager.State, networkManager.LocalPlayerIndex);
        Refresh();
    }

    public void Draw()
    {
        if (!isActiveAndEnabled) return;
        RefreshAvailability();
        if (!button.interactable) return;
        networkManager.RequestDrawTile();
        Refresh();
    }
}
