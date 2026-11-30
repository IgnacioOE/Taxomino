using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using TMPro;
using UnityEngine.UI;

public partial class MenuController : MonoBehaviourPunCallbacks, ILobbyCallbacks
{
    [Header("Views")]
    public GameObject MainView;
    public GameObject CreateRoomView;
    public GameObject LobbyRoomView;
    public GameObject GeneralLobbyView;


    private void Start()
    {
        ResolveMainMenuPanels();
        RefreshMenuButtons();

        if (PhotonNetwork.InRoom)
        {
            SetScreen(LobbyRoomView);
            UpdatePlayerList();
            if (PhotonNetwork.IsMasterClient)
            {
                PhotonNetwork.CurrentRoom.IsVisible = true;
                PhotonNetwork.CurrentRoom.IsOpen = true;
            }
        }
        else
        {
            ShowMainMenu();
        }
    }

    public override void OnConnectedToMaster()
    {
        RefreshMenuButtons();
    }

    void SetScreen(GameObject _screen)
    {
        if (_screen == null)
        {
            Debug.LogError("Asigna el panel correspondiente en MenuController.", this);
            return;
        }

        GameObject[] views = { MainMenuView, InstructionsView, CreditsView, MainView,
            CreateRoomView, LobbyRoomView, GeneralLobbyView };
        foreach (GameObject view in views)
            if (view != null) view.SetActive(view == _screen);

        if(_screen == GeneralLobbyView)
        {
            updateLobbyBrowserUI();
        }
    }

    public void BackMainView()
    {
        if (MainView != null && MainView.activeSelf) ShowMainMenu();
        else ShowMainView();
    }
}
