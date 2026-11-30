using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Button))]
public class SkipTurn : MonoBehaviour
{
    [SerializeField] private GameNetworkManager networkManager;
    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();
        if (networkManager == null) networkManager = FindFirstObjectByType<GameNetworkManager>();
        if (networkManager == null)
            Debug.LogError("Asigna el GameNetworkManager de la partida al boton de pasar turno.", this);
    }

    private void OnEnable()
    {
        Refresh();
    }

    private void OnDisable()
    {
        button.interactable = false;
    }

    private void Update()
    {
        Refresh();
    }

    private void Refresh()
    {
        // No depende de tener jugadas ni de poder pescar.
        // Una solicitud pendiente no desactiva el boton; el manager evita envios duplicados.
        button.interactable = networkManager != null && networkManager.HasReceivedState
            && !networkManager.IsInterrupted
            && GameRules.CanSkipTurn(networkManager.State, networkManager.LocalPlayerIndex);
    }

    public void Skip()
    {
        if (!isActiveAndEnabled) return;
        Refresh();
        if (!button.interactable) return;
        networkManager.RequestSkipTurn();
        Refresh();
    }
}
