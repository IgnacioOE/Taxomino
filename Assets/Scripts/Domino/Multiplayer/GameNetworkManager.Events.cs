using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

public partial class GameNetworkManager
{
    private const byte ReadyEvent = 70;
    private const byte SnapshotEvent = 71;
    private const byte PlayEvent = 72;
    private const byte DrawEvent = 73;
    private const byte RejectedEvent = 74;
    private const byte SkipEvent = 75;

    public void OnEvent(EventData photonEvent)
    {
        if (IsLocalPreview || !sceneReady || IsInterrupted || !PhotonNetwork.InRoom)
        {
            return;
        }

        if (photonEvent.Code == ReadyEvent && PhotonNetwork.IsMasterClient)
        {
            HandleReady(photonEvent.Sender);
        }
        else if (photonEvent.Code == SnapshotEvent
            && photonEvent.Sender == PhotonNetwork.MasterClient.ActorNumber)
        {
            ReceiveSnapshot(photonEvent.CustomData);
        }
        else if (photonEvent.Code == PlayEvent && PhotonNetwork.IsMasterClient
            && photonEvent.CustomData is object[] play && play.Length == 5
            && play[0] is int revision && play[1] is int tileId && play[2] is int cellX
            && play[3] is int cellY && play[4] is int quarterTurns)
        {
            HandlePlay(photonEvent.Sender, revision, tileId, new Vector2Int(cellX, cellY), quarterTurns);
        }
        else if (photonEvent.Code == DrawEvent && PhotonNetwork.IsMasterClient
            && photonEvent.CustomData is int drawRevision)
        {
            HandleDraw(photonEvent.Sender, drawRevision);
        }
        else if (photonEvent.Code == SkipEvent && PhotonNetwork.IsMasterClient
            && photonEvent.CustomData is int skipRevision)
        {
            HandleSkip(photonEvent.Sender, skipRevision);
        }
        else if (photonEvent.Code == InvalidPlacementEvent && PhotonNetwork.IsMasterClient
            && photonEvent.CustomData is object[] invalid && invalid.Length == 2
            && invalid[0] is int invalidRevision && invalid[1] is int invalidTileId)
        {
            HandleInvalidPlacement(photonEvent.Sender, invalidRevision, invalidTileId);
        }
        else if (photonEvent.Code == RejectedEvent
            && photonEvent.Sender == PhotonNetwork.MasterClient.ActorNumber
            && photonEvent.CustomData is string reason)
        {
            RejectLocal(reason);
        }
    }

    private bool SendToActor(byte eventCode, object content, int actorNumber)
    {
        bool sent = PhotonNetwork.RaiseEvent(eventCode, content,
            new RaiseEventOptions { TargetActors = new[] { actorNumber } }, SendOptions.SendReliable);
        if (!sent)
        {
            InterruptMatch("No se pudo enviar un mensaje de la partida a Photon.");
        }
        return sent;
    }

    private void InterruptMatch(string reason)
    {
        if (IsLocalPreview || IsInterrupted)
        {
            return;
        }

        IsInterrupted = true;
        IsActionPending = false;
        State.IsGameOver = true;
        Debug.LogWarning(reason, this);
        MatchInterrupted?.Invoke(reason);
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        InterruptMatch("Cambio la lista de jugadores. Regresa al lobby para iniciar otra partida.");
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        InterruptMatch("Un jugador abandono la partida.");
        ReturnRemainingPlayersToRoom();
    }

    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        InterruptMatch("Cambio el administrador de la partida. Regresando al lobby de la sala.");
        ReturnRemainingPlayersToRoom();
    }

    public override void OnLeftRoom()
    {
        InterruptMatch("Saliste de la sala.");
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        InterruptMatch("Se perdio la conexion con Photon: " + cause);
    }
}
