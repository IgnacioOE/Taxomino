using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;
using Photon.Realtime;

public class NetworkManager : MonoBehaviourPunCallbacks
{
    public const string RoomCreatorProperty = "creatorActor";
    public int maxPlayers = 4;

    public static NetworkManager instance;

    public static bool IsRoomCreator
    {
        get
        {
            return PhotonNetwork.InRoom
                && PhotonNetwork.CurrentRoom.CustomProperties[RoomCreatorProperty] is int creator
                && creator == PhotonNetwork.LocalPlayer.ActorNumber;
        }
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        PhotonNetwork.AutomaticallySyncScene = true;

    }

    void Start()
    {
        if (instance == this && !PhotonNetwork.IsConnected) PhotonNetwork.ConnectUsingSettings();
    }
    
    public override void OnConnectedToMaster()
    {
        Debug.Log("connection stablished");
        PhotonNetwork.JoinLobby();
    }

    public override void OnCreatedRoom()
    {
        PhotonNetwork.CurrentRoom.SetCustomProperties(new ExitGames.Client.Photon.Hashtable
        {
            { RoomCreatorProperty, PhotonNetwork.LocalPlayer.ActorNumber }
        });
        Debug.Log("Room created successfully");
    }

    public void CreateRoom(string _RoomName)
    {
        if (!PhotonNetwork.IsConnectedAndReady || PhotonNetwork.InRoom
            || string.IsNullOrWhiteSpace(PhotonNetwork.NickName) || string.IsNullOrWhiteSpace(_RoomName))
            return;
        RoomOptions options = new RoomOptions();
        options.MaxPlayers = (byte)maxPlayers;
        PhotonNetwork.CreateRoom(_RoomName.Trim(), options);
    }

    public void JoinRoom(string _RoomName)
    {
        if (!PhotonNetwork.IsConnectedAndReady || PhotonNetwork.InRoom
            || string.IsNullOrWhiteSpace(PhotonNetwork.NickName) || string.IsNullOrWhiteSpace(_RoomName))
            return;
        PhotonNetwork.JoinRoom(_RoomName);
    }

    [PunRPC]
    public void ChangeScene(string _sceneName, PhotonMessageInfo info)
    {
        if (PhotonNetwork.InRoom && info.Sender == PhotonNetwork.MasterClient
            && PhotonNetwork.CurrentRoom.CustomProperties[RoomCreatorProperty] is int creator
            && info.Sender.ActorNumber == creator)
            PhotonNetwork.LoadLevel(_sceneName);
    }

}
