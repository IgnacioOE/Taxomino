using UnityEngine;
using Photon.Pun;

// Se suscribe antes que las vistas para seleccionar la mano antes de que se dibuje.
[DefaultExecutionOrder(-1000)]
[DisallowMultipleComponent]
public class OfflineTwoPlayerController : MonoBehaviour
{
    // Se conserva en builds para identificar el manager real y desactivar duplicados.
    [SerializeField] private GameNetworkManager networkManager;

    private void Awake()
    {
        if (networkManager == null)
        {
            LocalHandView hand = FindFirstObjectByType<LocalHandView>();
            networkManager = hand != null ? hand.GetComponent<GameNetworkManager>()
                : FindFirstObjectByType<GameNetworkManager>();
        }

        // El objeto de pruebas no debe iniciar una segunda partida ni volver a enlazar el tablero.
        GameNetworkManager attachedManager = GetComponent<GameNetworkManager>();
        if (attachedManager != null && attachedManager != networkManager)
            attachedManager.enabled = false;

        if (!Application.isEditor || PhotonNetwork.IsConnected)
        {
            enabled = false;
            return;
        }

        if (networkManager == null)
        {
            Debug.LogError("Asigna el GameNetworkManager de la escena al componente de pruebas offline.", this);
            enabled = false;
        }
    }

#if UNITY_EDITOR
    [SerializeField] private string firstPlayerName = "Jugador 1";
    [SerializeField] private string secondPlayerName = "Jugador 2";

    private string previousNickname;
    private bool nicknameChanged;

    private void OnEnable()
    {
        if (networkManager != null) networkManager.StateUpdated += SelectCurrentPlayer;
    }

    private void Start()
    {
        // IsLocalPreview ya se configuro en Awake del manager, antes de cualquier Start.
        if (networkManager == null || !networkManager.IsLocalPreview || PhotonNetwork.IsConnected)
        {
            Debug.LogWarning("Para controlar ambos jugadores, activa Local Preview en GameNetworkManager "
                + "y abre GameScene directamente, sin conexion a Photon.", this);
            enabled = false;
            return;
        }

        SelectCurrentPlayer();
        Debug.Log("Modo offline para dos jugadores: cada turno muestra la mano del jugador que controlas. "
            + "Se usan las reglas y los botones habituales.", this);
    }

    private void OnDisable()
    {
        if (networkManager != null) networkManager.StateUpdated -= SelectCurrentPlayer;
        if (nicknameChanged && !PhotonNetwork.IsConnected)
            PhotonNetwork.NickName = previousNickname;
        nicknameChanged = false;
    }

    private void SelectCurrentPlayer()
    {
        if (networkManager == null || !networkManager.IsLocalPreview
            || PhotonNetwork.IsConnected || !networkManager.HasReceivedState)
            return;

        GameState state = networkManager.State;
        if (!state.IsAuthoritative || !state.IsGameStarted || state.IsGameOver || state.PlayerCount != 2)
            return;

        // Solo cambia la perspectiva local; las acciones mantienen la validacion normal del turno.
        state.LocalPlayerIndex = state.CurrentPlayerIndex;

        if (!nicknameChanged)
        {
            previousNickname = PhotonNetwork.NickName;
            nicknameChanged = true;
        }
        string playerName = state.CurrentPlayerIndex == 0 ? firstPlayerName : secondPlayerName;
        PhotonNetwork.NickName = string.IsNullOrWhiteSpace(playerName)
            ? "Jugador " + (state.CurrentPlayerIndex + 1) : playerName.Trim();
    }
#endif
}
