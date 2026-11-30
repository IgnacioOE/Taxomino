using Photon.Pun;
using UnityEngine;

public partial class GameNetworkManager
{
    // En clientes remotos, true significa que la solicitud se envio; el MasterClient la valida.
    public bool RequestPlayTile(int tileId, bool placeOnLeft)
    {
        if (IsActionPending) return false;
        if (!TryFindPlacement(tileId, placeOnLeft, out BoardTilePlacement placement))
        {
            ReportInvalidPlacement(tileId);
            RejectLocal("No hay una posicion disponible para esa ficha en el extremo elegido.");
            return false;
        }
        return RequestPlaceTile(tileId, placement.FirstCell, placement.QuarterTurns);
    }

    public bool RequestPlaceTile(int tileId, Vector2Int firstCell, int quarterTurns)
    {
        if (IsActionPending) return false;
        if (!IsLocalTurn)
        {
            RejectLocal("No puedes jugar fuera de tu turno.");
            return false;
        }

        if (IsLocalPreview)
        {
            return PlayLocalPreview(tileId, firstCell, quarterTurns);
        }

        if (PhotonNetwork.IsMasterClient)
        {
            return HandlePlay(PhotonNetwork.LocalPlayer.ActorNumber, receivedRevision, tileId, firstCell, quarterTurns);
        }

        IsActionPending = true;
        return SendToActor(PlayEvent, new object[] { receivedRevision, tileId, firstCell.x, firstCell.y, quarterTurns },
            PhotonNetwork.MasterClient.ActorNumber);
    }

    public bool RequestDrawTile()
    {
        if (IsActionPending) return false;
        if (!IsLocalTurn)
        {
            RejectLocal("No puedes pescar fuera de tu turno o con la partida detenida.");
            return false;
        }

        if (IsLocalPreview)
        {
            return DrawLocalPreview();
        }

        if (PhotonNetwork.IsMasterClient)
        {
            return HandleDraw(PhotonNetwork.LocalPlayer.ActorNumber, receivedRevision);
        }

        IsActionPending = true;
        return SendToActor(DrawEvent, receivedRevision, PhotonNetwork.MasterClient.ActorNumber);
    }

    public bool RequestSkipTurn()
    {
        if (IsActionPending) return false;
        if (!IsLocalTurn)
        {
            RejectLocal("No puedes pasar fuera de tu turno o con la partida detenida.");
            return false;
        }

        if (IsLocalPreview)
        {
            return SkipLocalPreview();
        }

        if (PhotonNetwork.IsMasterClient)
        {
            return HandleSkip(PhotonNetwork.LocalPlayer.ActorNumber, receivedRevision);
        }

        IsActionPending = true;
        return SendToActor(SkipEvent, receivedRevision, PhotonNetwork.MasterClient.ActorNumber);
    }

    private bool HandlePlay(int actorNumber, int revision, int tileId, Vector2Int firstCell, int quarterTurns)
    {
        int playerIndex = playerActorNumbers.IndexOf(actorNumber);
        if (!HasReceivedState || revision != authoritativeRevision)
        {
            RejectActor(actorNumber, "La partida cambio. Espera la actualizacion antes de jugar.");
            return false;
        }
        if (!TryCommitPlacement(playerIndex, tileId, firstCell, quarterTurns, out string error))
        {
            if (GameRules.CanAct(State, playerIndex)) State.telemetry.RecordInvalidPlay();
            RejectActor(actorNumber, error);
            return false;
        }

        PublishState();
        return true;
    }

    private bool HandleDraw(int actorNumber, int revision)
    {
        int playerIndex = playerActorNumbers.IndexOf(actorNumber);
        if (!HasReceivedState || revision != authoritativeRevision
            || gameSetup.DrawTile(playerIndex) == GameActions.DrawResult.NotAllowed)
        {
            RejectActor(actorNumber, "Pesca rechazada: debe ser tu turno y no debes tener fichas compatibles.");
            return false;
        }

        PublishState();
        return true;
    }

    private bool HandleSkip(int actorNumber, int revision)
    {
        int playerIndex = playerActorNumbers.IndexOf(actorNumber);
        if (!HasReceivedState || revision != authoritativeRevision
            || !gameSetup.TrySkipTurn(playerIndex))
        {
            RejectActor(actorNumber, "Pase rechazado: espera la actualizacion y pasa solo durante tu turno.");
            return false;
        }

        PublishState();
        return true;
    }

    private void RejectActor(int actorNumber, string reason)
    {
        if (actorNumber == PhotonNetwork.LocalPlayer.ActorNumber)
        {
            RejectLocal(reason);
        }
        else if (PhotonNetwork.CurrentRoom.GetPlayer(actorNumber) != null)
        {
            SendToActor(RejectedEvent, reason, actorNumber);
        }
    }

    private void RejectLocal(string reason)
    {
        IsActionPending = false;
        Debug.LogWarning(reason, this);
        ActionRejected?.Invoke(reason);
    }
}
