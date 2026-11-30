using UnityEngine;

public static class GridPlacementRules
{
    public static bool IsInside(Vector2Int cell, Vector2Int gridSize)
    {
        return cell.x >= 0 && cell.y >= 0 && cell.x < gridSize.x && cell.y < gridSize.y;
    }

    public static bool HasPlacement(GameState state, int tileId)
    {
        if (state.Tiles == null || tileId < 0 || tileId >= state.Tiles.GetLength(0)
            || state.board.Count != state.boardPlacements.Count)
            return false;

        if (state.board.Count == 0)
        {
            // En un tablero vacio basta con que quepan las dos mitades.
            return TryPlace(state, tileId, new Vector2Int(0, 1), 0, out _, out _, out _)
                || TryPlace(state, tileId, Vector2Int.zero, 1, out _, out _, out _);
        }

        // Cualquier jugada conecta una mitad en una celda vecina a un extremo libre.
        // Esto evita recorrer toda la cuadricula para cada ficha de la mano.
        for (int endIndex = 0; endIndex < 2; endIndex++)
        {
            Vector2Int end = endIndex == 0 ? state.boardPlacements[0].ChainStart
                : state.boardPlacements[state.boardPlacements.Count - 1].ChainEnd;
            for (int neighbor = 0; neighbor < 4; neighbor++)
            {
                Vector2Int connectingCell = end + BoardTilePlacement.Direction(neighbor);
                if (!IsInside(connectingCell, state.BoardGridSize)) continue;
                for (int turns = 0; turns < 4; turns++)
                {
                    if (TryPlace(state, tileId, connectingCell, turns, out _, out _, out _)
                        || TryPlace(state, tileId, connectingCell - BoardTilePlacement.Direction(turns),
                            turns, out _, out _, out _))
                        return true;
                }
            }
        }
        return false;
    }

    public static bool TryPlace(GameState state, int tileId, Vector2Int firstCell, int quarterTurns,
        out BoardTilePlacement placement, out bool placeOnLeft, out string error)
    {
        placement = default(BoardTilePlacement);
        placeOnLeft = false;
        if (state.Tiles == null || tileId < 0 || tileId >= state.Tiles.GetLength(0)
            || quarterTurns < 0 || quarterTurns > 3)
        {
            error = "La ficha o su orientacion no son validas.";
            return false;
        }

        Vector2Int secondCell = firstCell + BoardTilePlacement.Direction(quarterTurns);
        if (!IsInside(firstCell, state.BoardGridSize) || !IsInside(secondCell, state.BoardGridSize))
        {
            error = "La ficha debe quedar completamente dentro de la cuadricula.";
            return false;
        }
        if (state.board.Count != state.boardPlacements.Count)
        {
            error = "El tablero todavia no tiene todas sus posiciones sincronizadas.";
            return false;
        }

        int sharedEdges = 0;
        foreach (BoardTilePlacement placed in state.boardPlacements)
        {
            if (placed.FirstCell == firstCell || placed.SecondCell == firstCell
                || placed.FirstCell == secondCell || placed.SecondCell == secondCell)
            {
                error = "Estas celdas ya estan ocupadas.";
                return false;
            }

            if (IsAdjacent(firstCell, placed.FirstCell)) sharedEdges++;
            if (IsAdjacent(firstCell, placed.SecondCell)) sharedEdges++;
            if (IsAdjacent(secondCell, placed.FirstCell)) sharedEdges++;
            if (IsAdjacent(secondCell, placed.SecondCell)) sharedEdges++;
        }

        // Una sola union entre mitades: impide pegar dos fichas en paralelo
        // o tocar otra parte de la cadena ademas del extremo elegido.
        if (sharedEdges > 1)
        {
            error = "La ficha solo puede tocar una mitad de un extremo libre.";
            return false;
        }

        bool reversed = false;
        if (state.board.Count > 0)
        {
            int firstValue = state.Tiles[tileId, 0];
            int secondValue = state.Tiles[tileId, 1];
            Vector2Int leftEnd = state.boardPlacements[0].ChainStart;
            Vector2Int rightEnd = state.boardPlacements[state.boardPlacements.Count - 1].ChainEnd;
            int leftValue = state.board[0].x;
            int rightValue = state.board[state.board.Count - 1].y;

            if (IsAdjacent(firstCell, leftEnd) && firstValue == leftValue)
            {
                placeOnLeft = true;
                reversed = true;
            }
            else if (IsAdjacent(secondCell, leftEnd) && secondValue == leftValue)
            {
                placeOnLeft = true;
            }
            else if (IsAdjacent(firstCell, rightEnd) && firstValue == rightValue)
            {
                reversed = false;
            }
            else if (IsAdjacent(secondCell, rightEnd) && secondValue == rightValue)
            {
                reversed = true;
            }
            else
            {
                error = "Conecta un valor igual junto a uno de los extremos libres.";
                return false;
            }
        }

        placement = new BoardTilePlacement(tileId, firstCell, quarterTurns, reversed);
        error = null;
        return true;
    }

    private static bool IsAdjacent(Vector2Int first, Vector2Int second)
    {
        return Mathf.Abs(first.x - second.x) + Mathf.Abs(first.y - second.y) == 1;
    }
}
