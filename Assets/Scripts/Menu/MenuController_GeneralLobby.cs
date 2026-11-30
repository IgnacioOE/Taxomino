using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using TMPro;
using UnityEngine.UI;

public partial class MenuController : MonoBehaviourPunCallbacks, ILobbyCallbacks
{
    [Header("GeneralRooms")]
    public Transform roomListContainer;

    public RoomData roomPrefab;

    private List<GameObject> roomButtons = new List<GameObject>();

    private List<RoomInfo> roomsInfo = new List<RoomInfo>();

    public Button btnUpdate;

    GameObject CreateRoomButton(string _NameRoom, int _currentUsers)
    {
        GameObject go = Instantiate(roomPrefab.gameObject, roomListContainer);
        go.GetComponent<RoomData>().UpdateData(_NameRoom, _currentUsers);

        roomButtons.Add(go);

        return go;
    }

    public void updateLobbyBrowserUI()
    {
        foreach (Transform child in roomListContainer)
        {
            Destroy(child.gameObject);
        }

        for (int i = 0; i < roomsInfo.Count; i++)
        {
            CreateRoomButton(roomsInfo[i].Name, roomsInfo[i].PlayerCount);
        }
    }

    public void UpdateRoomList()
    {
        roomButtons.Clear();
        updateLobbyBrowserUI();
    }

    public override void OnRoomListUpdate(List<RoomInfo> Activeroom)
    {
        Debug.Log("Room list updated");
        roomsInfo = Activeroom;
    }
}