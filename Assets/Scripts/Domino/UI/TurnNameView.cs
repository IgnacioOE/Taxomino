using System.Collections.Generic;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(TextMeshProUGUI))]
public class TurnNameView : MonoBehaviourPunCallbacks
{
    [SerializeField] private GameNetworkManager networkManager;
    private TextMeshProUGUI label;

    private void Awake()
    {
        label = GetComponent<TextMeshProUGUI>();
        if (networkManager == null) networkManager = FindFirstObjectByType<GameNetworkManager>();
        if (networkManager == null)
            Debug.LogError("Asigna el GameNetworkManager al texto del turno.", this);

        float maximumSize = label.enableAutoSizing ? label.fontSizeMax : label.fontSize;
        label.fontSizeMax = Mathf.Max(1f, maximumSize);
        label.fontSizeMin = 1f;
        label.enableAutoSizing = true;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Truncate;
        label.richText = false;
    }

    public override void OnEnable()
    {
        base.OnEnable();
        if (networkManager != null)
        {
            networkManager.StateUpdated += Refresh;
            networkManager.MatchInterrupted += OnMatchInterrupted;
        }
        Refresh();
    }

    public override void OnDisable()
    {
        if (networkManager != null)
        {
            networkManager.StateUpdated -= Refresh;
            networkManager.MatchInterrupted -= OnMatchInterrupted;
        }
        base.OnDisable();
    }

    public override void OnPlayerPropertiesUpdate(Player targetPlayer, Hashtable changedProps)
    {
        Refresh();
    }

    private void OnMatchInterrupted(string reason)
    {
        Refresh();
    }

    private void Refresh()
    {
        if (networkManager == null || !networkManager.HasReceivedState || networkManager.IsInterrupted
            || networkManager.State.IsGameOver)
        {
            label.text = string.Empty;
            return;
        }

        int playerIndex = networkManager.State.CurrentPlayerIndex;
        string playerName = null;
        if (networkManager.IsLocalPreview)
        {
            if (playerIndex == networkManager.LocalPlayerIndex) playerName = PhotonNetwork.NickName;
        }
        else if (PhotonNetwork.InRoom)
        {
            IReadOnlyList<int> actors = networkManager.PlayerActorNumbers;
            if (playerIndex >= 0 && playerIndex < actors.Count)
            {
                Player player = PhotonNetwork.CurrentRoom.GetPlayer(actors[playerIndex]);
                if (player != null) playerName = player.NickName;
            }
        }

        label.text = string.IsNullOrWhiteSpace(playerName) ? "Jugador " + (playerIndex + 1)
            : playerName.Replace('\r', ' ').Replace('\n', ' ');
    }
}
