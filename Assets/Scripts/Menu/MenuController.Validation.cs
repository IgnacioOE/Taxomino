using Photon.Pun;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public partial class MenuController
{
    [Header("Validacion de nombres")]
    [Tooltip("Si queda vacio, busca el campo dentro de Main View.")]
    [SerializeField] private TMP_InputField playerNameInput;
    [Tooltip("Si queda vacio, busca el campo dentro de Create Room View.")]
    [SerializeField] private TMP_InputField roomNameInput;
    [Tooltip("Boton que confirma la creacion. Si queda vacio, busca su On Click existente.")]
    [SerializeField] private Button confirmCreateRoomButton;

    private string CurrentPlayerName
    {
        get { return playerNameInput != null ? playerNameInput.text : PhotonNetwork.NickName; }
    }

    private bool CanUseMatchmaking
    {
        get { return NetworkManager.instance != null && PhotonNetwork.IsConnectedAndReady && !PhotonNetwork.InRoom; }
    }

    private void Awake()
    {
        if (playerNameInput == null && MainView != null)
            playerNameInput = MainView.GetComponentInChildren<TMP_InputField>(true);
        if (roomNameInput == null && CreateRoomView != null)
            roomNameInput = CreateRoomView.GetComponentInChildren<TMP_InputField>(true);

        if (confirmCreateRoomButton == null && CreateRoomView != null)
        {
            foreach (Button candidate in CreateRoomView.GetComponentsInChildren<Button>(true))
            {
                for (int i = 0; i < candidate.onClick.GetPersistentEventCount(); i++)
                {
                    if (candidate.onClick.GetPersistentTarget(i) == this
                        && candidate.onClick.GetPersistentMethodName(i) == nameof(CreateNewRoom))
                    {
                        confirmCreateRoomButton = candidate;
                        break;
                    }
                }
                if (confirmCreateRoomButton != null) break;
            }
        }
        RefreshMenuButtons();
    }

    private void Update()
    {
        // Responde mientras se escribe, sin depender de que el usuario termine de editar el campo.
        RefreshMenuButtons();
    }

    private void RefreshMenuButtons()
    {
        bool hasPlayerName = !string.IsNullOrWhiteSpace(CurrentPlayerName);
        bool canOpenRooms = CanUseMatchmaking && hasPlayerName;
        if (createRoomButton != null) createRoomButton.interactable = canOpenRooms;
        if (joinRoomButton != null) joinRoomButton.interactable = canOpenRooms;
        if (confirmCreateRoomButton != null)
            confirmCreateRoomButton.interactable = canOpenRooms && roomNameInput != null
                && !string.IsNullOrWhiteSpace(roomNameInput.text);
    }

    private bool TryUsePlayerName()
    {
        string playerName = CurrentPlayerName;
        if (!CanUseMatchmaking || string.IsNullOrWhiteSpace(playerName)) return false;
        playerName = playerName.Trim();
        if (PhotonNetwork.NickName != playerName) PhotonNetwork.NickName = playerName;
        return true;
    }
}
