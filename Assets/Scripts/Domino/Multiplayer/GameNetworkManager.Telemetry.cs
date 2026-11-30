using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;

public partial class GameNetworkManager
{
    private const byte InvalidPlacementEvent = 76;

    public void ReportInvalidPlacement(int tileId)
    {
        if (!IsLocalTurn || !State.HasKnownHand(LocalPlayerIndex)
            || !State.hands[LocalPlayerIndex].Contains(tileId)) return;

        if (State.IsAuthoritative)
        {
            State.telemetry.RecordInvalidPlay();
            return;
        }

        PhotonNetwork.RaiseEvent(InvalidPlacementEvent, new object[] { receivedRevision, tileId },
            new RaiseEventOptions { TargetActors = new[] { PhotonNetwork.MasterClient.ActorNumber } },
            SendOptions.SendReliable);
    }

    private void HandleInvalidPlacement(int actorNumber, int revision, int tileId)
    {
        int playerIndex = playerActorNumbers.IndexOf(actorNumber);
        if (revision != authoritativeRevision || !GameRules.CanAct(State, playerIndex)
            || !State.hands[playerIndex].Contains(tileId)) return;
        State.telemetry.RecordInvalidPlay();
    }

    private void SaveCompletedTelemetry()
    {
        if (!State.IsAuthoritative || !State.IsGameStarted || !State.IsGameOver || IsInterrupted) return;

        string[] players = new string[State.PlayerCount];
        for (int player = 0; player < players.Length; player++)
            players[player] = GetPlayerName(player);
        string winner = State.WinnerIndex >= 0 && State.WinnerIndex < players.Length
            ? players[State.WinnerIndex] : "Empate";
        State.telemetry.SaveCompletedGame(State, winner, players, IsLocalPreview);
    }
}
