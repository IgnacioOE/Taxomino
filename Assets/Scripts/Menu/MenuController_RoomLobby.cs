using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using TMPro;
using UnityEngine.UI;

public partial class MenuController : MonoBehaviourPunCallbacks, ILobbyCallbacks
{
    [Header("Lobby Room")]
    public TextMeshProUGUI playerNames;
    public TextMeshProUGUI roomName;
    public Button startButton;

    public override void OnJoinedRoom()
    {
        Debug.Log("Joined room");
        SetScreen(LobbyRoomView);
        photonView.RPC("UpdatePlayerList", RpcTarget.All);
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        UpdatePlayerList();
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        UpdatePlayerList();
    }

    public override void OnPlayerPropertiesUpdate(Player targetPlayer, ExitGames.Client.Photon.Hashtable changedProps)
    {
        if (PhotonNetwork.InRoom) UpdatePlayerList();
    }

    [PunRPC]
    public void UpdatePlayerList()
    {
        startButton.interactable = PhotonNetwork.IsMasterClient
            && GameRules.IsValidPlayerCount(PhotonNetwork.CurrentRoom.PlayerCount);
        playerNames.text = "";

        foreach (Player player in PhotonNetwork.PlayerList)
        {
            playerNames.text += player.NickName + "\n";
        }
        roomName.text = PhotonNetwork.CurrentRoom.Name.ToString();
    }

    public void StartGame()
    {
        if (!PhotonNetwork.InRoom || !PhotonNetwork.IsMasterClient
            || !GameRules.IsValidPlayerCount(PhotonNetwork.CurrentRoom.PlayerCount))
        {
            Debug.LogWarning("Se necesitan de 2 a 4 jugadores y solo el MasterClient puede iniciar.");
            return;
        }

        PhotonNetwork.CurrentRoom.IsOpen = false;
        PhotonNetwork.CurrentRoom.IsVisible = false;

        PhotonNetwork.LoadLevel("GameScene");
    }

    public void LeaveCurrentLobby()
    {
        PhotonNetwork.LeaveRoom();
        SetScreen(MainView);
    }
}
