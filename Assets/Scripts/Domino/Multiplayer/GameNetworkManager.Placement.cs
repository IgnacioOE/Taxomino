using System.Collections.Generic;
using UnityEngine;

public partial class GameNetworkManager
{
    private bool TryCommitPlacement(int playerIndex, int tileId, Vector2Int firstCell, int quarterTurns,
        out string error)
    {
        if (!GameRules.CanAct(State, playerIndex) || !State.hands[playerIndex].Contains(tileId))
        {
            error = "No es tu turno o la ficha no pertenece a tu mano.";
            return false;
        }
        if (!GridPlacementRules.TryPlace(State, tileId, firstCell, quarterTurns,
            out BoardTilePlacement placement, out bool placeOnLeft, out error))
            return false;

        if (!gameSetup.TryPlayTile(playerIndex, tileId, placeOnLeft))
        {
            error = "La jugada no cumple las reglas del domino.";
            return false;
        }

        if (placeOnLeft) State.boardPlacements.Insert(0, placement);
        else State.boardPlacements.Add(placement);
        BoardGridLayout.ExpandIfNeeded(State);
        gameSetup.Actions.FinishIfBlocked();
        return true;
    }

    // Compatibilidad con los botones que solo elegian el extremo del tablero.
    private bool TryFindPlacement(int tileId, bool placeOnLeft, out BoardTilePlacement placement)
    {
        placement = default(BoardTilePlacement);
        if (!HasReceivedState) return false;
        for (int y = 0; y < State.BoardGridSize.y; y++)
        for (int x = 0; x < State.BoardGridSize.x; x++)
        for (int turns = 0; turns < 4; turns++)
        {
            if (GridPlacementRules.TryPlace(State, tileId, new Vector2Int(x, y), turns,
                out placement, out bool left, out _) && (State.board.Count == 0 || left == placeOnLeft))
                return true;
        }
        return false;
    }

    private int[] CreatePlacementSnapshot()
    {
        int[] result = new int[State.boardPlacements.Count * 5];
        for (int i = 0; i < State.boardPlacements.Count; i++)
        {
            BoardTilePlacement placement = State.boardPlacements[i];
            result[i * 5] = placement.TileId;
            result[i * 5 + 1] = placement.FirstCell.x;
            result[i * 5 + 2] = placement.FirstCell.y;
            result[i * 5 + 3] = placement.QuarterTurns;
            result[i * 5 + 4] = placement.ReversedInChain ? 1 : 0;
        }
        return result;
    }

    private bool ValidatePlacementSnapshot(int[] placements, Vector2Int gridSize, int[] boardValues,
        HashSet<int> knownIds)
    {
        if (gridSize.x < 2 || gridSize.y < 2
            || gridSize.x > BoardGridLayout.MaxGridDimension || gridSize.y > BoardGridLayout.MaxGridDimension
            || placements.Length != boardValues.Length / 2 * 5) return false;

        HashSet<Vector2Int> occupied = new HashSet<Vector2Int>();
        for (int i = 0; i < placements.Length; i += 5)
        {
            int id = placements[i];
            int turns = placements[i + 3];
            int reverse = placements[i + 4];
            if (id < 0 || id >= State.Tiles.GetLength(0) || turns < 0 || turns > 3
                || (reverse != 0 && reverse != 1) || !knownIds.Add(id)) return false;

            BoardTilePlacement placement = new BoardTilePlacement(id,
                new Vector2Int(placements[i + 1], placements[i + 2]), turns, reverse != 0);
            if (!GridPlacementRules.IsInside(placement.FirstCell, gridSize)
                || !GridPlacementRules.IsInside(placement.SecondCell, gridSize)
                || !occupied.Add(placement.FirstCell) || !occupied.Add(placement.SecondCell)) return false;

            int boardIndex = i / 5 * 2;
            if (boardValues[boardIndex] != State.Tiles[id, reverse != 0 ? 1 : 0]
                || boardValues[boardIndex + 1] != State.Tiles[id, reverse != 0 ? 0 : 1]) return false;
        }
        return true;
    }
}
