using System;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

public partial class GameNetworkManager
{
    private int authoritativeRevision;
    private int receivedRevision;

    private void PublishState()
    {
        SaveCompletedTelemetry();
        authoritativeRevision++;
        int localActor = PhotonNetwork.LocalPlayer.ActorNumber;
        foreach (int actor in playerActorNumbers)
        {
            if (actor != localActor)
            {
                SendSnapshot(actor);
            }
        }

        // Notifica a la interfaz local despues de enviar los datos a los demas.
        ReceiveSnapshot(CreateSnapshot(State.LocalPlayerIndex));
    }

    private void SendSnapshot(int actorNumber)
    {
        int playerIndex = playerActorNumbers.IndexOf(actorNumber);
        if (playerIndex >= 0)
        {
            SendToActor(SnapshotEvent, CreateSnapshot(playerIndex), actorNumber);
        }
    }

    private object[] CreateSnapshot(int playerIndex)
    {
        int[] handCounts = new int[State.PlayerCount];
        for (int player = 0; player < handCounts.Length; player++)
        {
            handCounts[player] = State.GetHandCount(player);
        }

        int[] boardValues = new int[State.board.Count * 2];
        for (int i = 0; i < State.board.Count; i++)
        {
            boardValues[i * 2] = State.board[i].x;
            boardValues[i * 2 + 1] = State.board[i].y;
        }

        return new object[]
        {
            authoritativeRevision, playerActorNumbers.ToArray(),
            new List<int>(State.GetHand(playerIndex)).ToArray(), handCounts,
            State.DrawPileCount, State.CurrentPlayerIndex, boardValues,
            State.ConsecutivePasses, State.IsGameOver, State.IsBlocked, State.WinnerIndex,
            State.VisualSeed, CreatePlacementSnapshot(), new[] { State.BoardGridSize.x, State.BoardGridSize.y },
            State.CompletedTurnCount
        };
    }

    private void ReceiveSnapshot(object content)
    {
        if (!(content is object[] data) || data.Length != 15
            || !(data[0] is int revision) || revision <= receivedRevision
            || !(data[1] is int[] actors) || !(data[2] is int[] localHand)
            || !(data[3] is int[] handCounts) || !(data[4] is int drawPileCount)
            || !(data[5] is int currentPlayerIndex) || !(data[6] is int[] boardValues)
            || !(data[7] is int consecutivePasses) || !(data[8] is bool isGameOver)
            || !(data[9] is bool isBlocked) || !(data[10] is int winnerIndex)
            || !(data[11] is int visualSeed) || !(data[12] is int[] placementValues)
            || !(data[13] is int[] gridSize) || gridSize.Length != 2
            || !(data[14] is int completedTurnCount) || completedTurnCount < 0)
        {
            return;
        }

        if (actors.Length != expectedActors.Length || actors.Length != handCounts.Length
            || currentPlayerIndex < 0 || currentPlayerIndex >= actors.Length
            || boardValues.Length % 2 != 0 || drawPileCount < 0 || consecutivePasses < 0
            || winnerIndex < -1 || winnerIndex >= actors.Length)
        {
            return;
        }

        for (int i = 0; i < actors.Length; i++)
        {
            if (actors[i] != expectedActors[i] || handCounts[i] < 0)
            {
                return;
            }
        }

        int localPlayerIndex = Array.IndexOf(actors, PhotonNetwork.LocalPlayer.ActorNumber);
        if (localPlayerIndex < 0 || localHand.Length != handCounts[localPlayerIndex])
        {
            return;
        }

        int totalTiles = drawPileCount + boardValues.Length / 2;
        foreach (int count in handCounts)
        {
            totalTiles += count;
        }
        if (totalTiles != State.Tiles.GetLength(0))
        {
            return;
        }

        HashSet<int> handIds = new HashSet<int>();
        foreach (int tileId in localHand)
        {
            if (tileId < 0 || tileId >= State.Tiles.GetLength(0) || !handIds.Add(tileId))
            {
                return;
            }
        }
        foreach (int value in boardValues)
        {
            if (value < 0 || value > GameRules.MaxValue)
            {
                return;
            }
        }
        Vector2Int boardGridSize = new Vector2Int(gridSize[0], gridSize[1]);
        if (!ValidatePlacementSnapshot(placementValues, boardGridSize, boardValues, handIds)) return;

        if (!PhotonNetwork.IsMasterClient)
        {
            State.ApplyNetworkSnapshot(localPlayerIndex, localHand, handCounts, drawPileCount,
                currentPlayerIndex, boardValues, consecutivePasses, isGameOver, isBlocked,
                winnerIndex, visualSeed, placementValues, boardGridSize, completedTurnCount);
        }

        playerActorNumbers.Clear();
        playerActorNumbers.AddRange(actors);
        receivedRevision = revision;
        IsActionPending = false;
        StateUpdated?.Invoke();
    }
}
