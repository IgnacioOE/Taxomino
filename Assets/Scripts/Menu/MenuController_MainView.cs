using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using TMPro;
using UnityEngine.UI;

public partial class MenuController : MonoBehaviourPunCallbacks, ILobbyCallbacks
{
    [Header("MainScreen")]
    public Button createRoomButton;
    public Button joinRoomButton;

    public void UpdateNickName(TMP_InputField _playerName)
    {
        if (_playerName == null) return;
        playerNameInput = _playerName;
        PhotonNetwork.NickName = _playerName.text.Trim();
        RefreshMenuButtons();
    }
    public void ShowCreateRoom()
    {
        if (!TryUsePlayerName()) return;
        SetScreen(CreateRoomView);
    }

    public void ShowFindRoom()
    {
        if (!TryUsePlayerName()) return;
        SetScreen(GeneralLobbyView);
    }
}
