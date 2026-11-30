using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.SceneManagement;

public partial class GameNetworkManager
{
    [Header("Fin de partida")]
    [SerializeField] private string roomSceneName = "MenuScene";
    private bool returningToRoom;

    public bool CanManageFinishedGame
    {
        get
        {
            return HasReceivedState && State.IsGameOver && !IsInterrupted && !returningToRoom
                && (IsLocalPreview || (PhotonNetwork.IsMasterClient && NetworkManager.IsRoomCreator));
        }
    }

    public string GetPlayerName(int playerIndex)
    {
        string playerName = null;
        if (IsLocalPreview)
        {
            if (playerIndex == LocalPlayerIndex) playerName = PhotonNetwork.NickName;
        }
        else if (PhotonNetwork.InRoom)
        {
            IReadOnlyList<int> actors = PlayerActorNumbers;
            if (playerIndex >= 0 && playerIndex < actors.Count)
            {
                Player player = PhotonNetwork.CurrentRoom.GetPlayer(actors[playerIndex]);
                if (player != null) playerName = player.NickName;
            }
        }
        return string.IsNullOrWhiteSpace(playerName) ? "Jugador " + (playerIndex + 1)
            : playerName.Replace('\r', ' ').Replace('\n', ' ');
    }

    // La autoridad comprueba el permiso incluso si se llama sin usar los botones.
    public void PlayAgain()
    {
        if (!CanManageFinishedGame) return;
        if (!gameSetup.StartGame(State.PlayerCount))
        {
            Debug.LogWarning("No se pudo reiniciar la partida.", this);
            return;
        }

        IsActionPending = false;
        if (IsLocalPreview) PublishLocalPreview();
        else PublishState();
    }

    public void ReturnToRoom()
    {
        if (!CanManageFinishedGame) return;
        LoadRoomScene();
    }

    private void ReturnRemainingPlayersToRoom()
    {
        if (!isActiveAndEnabled || IsLocalPreview || !PhotonNetwork.InRoom || !PhotonNetwork.IsMasterClient)
            return;
        LoadRoomScene();
    }

    private void LoadRoomScene()
    {
        if (returningToRoom) return;
        if (string.IsNullOrWhiteSpace(roomSceneName) || !Application.CanStreamedLevelBeLoaded(roomSceneName))
        {
            Debug.LogError("Asigna la escena del menu y agregala a las escenas de la build.", this);
            return;
        }

        returningToRoom = true;
        if (IsLocalPreview) SceneManager.LoadScene(roomSceneName);
        else PhotonNetwork.LoadLevel(roomSceneName);
    }
}
