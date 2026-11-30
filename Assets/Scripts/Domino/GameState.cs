using System;
using System.Collections.Generic;
using UnityEngine;

public class GameState
{
    internal readonly List<List<int>> hands = new List<List<int>>();
    internal readonly List<int> drawPile = new List<int>();
    internal readonly List<Vector2Int> board = new List<Vector2Int>();
    internal readonly List<BoardTilePlacement> boardPlacements = new List<BoardTilePlacement>();
    internal readonly MatchTelemetry telemetry = new MatchTelemetry();
    private int[] remoteHandCounts;
    private int remoteDrawPileCount;

    public int[,] Tiles { get; internal set; }
    public int PlayerCount { get { return hands.Count; } }
    public int CurrentPlayerIndex { get; internal set; }
    public int CompletedTurnCount { get; internal set; }
    public int RoundNumber
    {
        get
        {
            if (!IsGameStarted || PlayerCount == 0) return 0;
            return IsGameOver ? Mathf.Max(1, Mathf.CeilToInt((float)CompletedTurnCount / PlayerCount))
                : 1 + CompletedTurnCount / PlayerCount;
        }
    }
    public int DrawPileCount { get { return IsAuthoritative ? drawPile.Count : remoteDrawPileCount; } }
    // Solo el MasterClient conserva todas las manos y el orden del pozo.
    public bool IsAuthoritative { get; internal set; } = true;
    public int LocalPlayerIndex { get; internal set; } = -1;
    public int VisualSeed { get; internal set; }
    public Vector2Int InitialBoardGridSize { get; internal set; } = BoardGridLayout.DefaultGridSize;
    public Vector2Int BoardGridSize { get; internal set; } = BoardGridLayout.DefaultGridSize;
    public int ConsecutivePasses { get; internal set; }
    public bool IsGameStarted { get; internal set; }
    public bool IsGameOver { get; internal set; }
    public bool IsBlocked { get; internal set; }
    public int WinnerIndex { get; internal set; } = -1;
    public IReadOnlyList<Vector2Int> Board { get { return board.AsReadOnly(); } }
    public IReadOnlyList<BoardTilePlacement> BoardPlacements { get { return boardPlacements.AsReadOnly(); } }

    public IReadOnlyList<int> GetHand(int playerIndex)
    {
        if (playerIndex < 0 || playerIndex >= PlayerCount)
        {
            throw new ArgumentOutOfRangeException(nameof(playerIndex));
        }

        if (!HasKnownHand(playerIndex))
        {
            throw new InvalidOperationException("La mano de otro jugador es privada. Usa GetHandCount.");
        }

        return hands[playerIndex].AsReadOnly();
    }

    public bool HasKnownHand(int playerIndex)
    {
        return playerIndex >= 0 && playerIndex < PlayerCount
            && (IsAuthoritative || playerIndex == LocalPlayerIndex);
    }

    public int GetHandCount(int playerIndex)
    {
        if (playerIndex < 0 || playerIndex >= PlayerCount)
        {
            throw new ArgumentOutOfRangeException(nameof(playerIndex));
        }

        return IsAuthoritative ? hands[playerIndex].Count : remoteHandCounts[playerIndex];
    }

    // El cliente recibe su mano y datos publicos; nunca las fichas rivales ni el pozo.
    internal void ApplyNetworkSnapshot(int localPlayerIndex, int[] localHand, int[] handCounts,
        int drawPileCount, int currentPlayerIndex, int[] boardValues, int consecutivePasses,
        bool isGameOver, bool isBlocked, int winnerIndex, int visualSeed,
        int[] placementValues, Vector2Int boardGridSize, int completedTurnCount)
    {
        IsAuthoritative = false;
        LocalPlayerIndex = localPlayerIndex;
        remoteHandCounts = (int[])handCounts.Clone();
        remoteDrawPileCount = drawPileCount;
        hands.Clear();
        for (int player = 0; player < handCounts.Length; player++)
        {
            hands.Add(new List<int>());
        }
        hands[localPlayerIndex].AddRange(localHand);
        drawPile.Clear();
        board.Clear();
        for (int i = 0; i < boardValues.Length; i += 2)
        {
            board.Add(new Vector2Int(boardValues[i], boardValues[i + 1]));
        }
        boardPlacements.Clear();
        for (int i = 0; i < placementValues.Length; i += 5)
        {
            boardPlacements.Add(new BoardTilePlacement(placementValues[i],
                new Vector2Int(placementValues[i + 1], placementValues[i + 2]),
                placementValues[i + 3], placementValues[i + 4] != 0));
        }
        BoardGridSize = boardGridSize;

        CurrentPlayerIndex = currentPlayerIndex;
        CompletedTurnCount = completedTurnCount;
        ConsecutivePasses = consecutivePasses;
        IsGameStarted = true;
        IsGameOver = isGameOver;
        IsBlocked = isBlocked;
        WinnerIndex = winnerIndex;
        VisualSeed = visualSeed;
    }
}
