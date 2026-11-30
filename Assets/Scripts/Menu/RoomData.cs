using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class RoomData : MonoBehaviour
{
    public TextMeshProUGUI NameRoom;
    public TextMeshProUGUI CurrentTotalPlayers;

    public Button joinButton;

    public void UpdateData(string _RoomName, int _CurrentPlayers)
    {
        NameRoom.text = _RoomName;
        CurrentTotalPlayers.text = _CurrentPlayers.ToString() + "/" + NetworkManager.instance.maxPlayers.ToString();
        AddListenerToButton(_RoomName);
    }

    public void AddListenerToButton(string _RoomName)
    {
        joinButton.onClick.RemoveAllListeners();
        joinButton.onClick.AddListener(() => {JoinRoomOnClick(_RoomName); });

    }

    public void JoinRoomOnClick(string _roomName)
    {
        NetworkManager.instance.JoinRoom(_roomName);
    }
}
