using UnityEngine;

// Gestiona el espacio logico del tablero; no es un componente de escena.
public static class BoardGridLayout
{
    public const int MaxGridDimension = 128;
    private const int EdgeMargin = 2;
    private const int GrowthStep = 4;

    public static Vector2Int DefaultGridSize { get { return new Vector2Int(24, 12); } }

    public static Vector2Int GetInitialSize(int columns, int rows, float zoomOut)
    {
        float factor = Mathf.Clamp(zoomOut, 1f, 4f);
        // El zoom admite decimales; la cuadricula siempre conserva celdas enteras.
        return new Vector2Int(Mathf.CeilToInt(Mathf.Clamp(columns, 2, 32) * factor),
            Mathf.CeilToInt(Mathf.Clamp(rows, 2, 32) * factor));
    }

    public static void ExpandIfNeeded(GameState state)
    {
        if (!state.IsAuthoritative || state.boardPlacements.Count == 0) return;

        Vector2Int minimum = state.boardPlacements[0].FirstCell;
        Vector2Int maximum = minimum;
        foreach (BoardTilePlacement placement in state.boardPlacements)
        {
            minimum = Vector2Int.Min(minimum, Vector2Int.Min(placement.FirstCell, placement.SecondCell));
            maximum = Vector2Int.Max(maximum, Vector2Int.Max(placement.FirstCell, placement.SecondCell));
        }

        Vector2Int size = state.BoardGridSize;
        bool expandX = minimum.x < EdgeMargin || maximum.x >= size.x - EdgeMargin;
        bool expandY = minimum.y < EdgeMargin || maximum.y >= size.y - EdgeMargin;
        if (!expandX && !expandY) return;

        Vector2Int occupiedSize = maximum - minimum + Vector2Int.one;
        Vector2Int offset = Vector2Int.zero;
        if (expandX)
        {
            size.x = Mathf.Min(MaxGridDimension, Mathf.Max(size.x + GrowthStep, occupiedSize.x + EdgeMargin * 2));
            offset.x = (size.x - occupiedSize.x) / 2 - minimum.x;
        }
        if (expandY)
        {
            size.y = Mathf.Min(MaxGridDimension, Mathf.Max(size.y + GrowthStep, occupiedSize.y + EdgeMargin * 2));
            offset.y = (size.y - occupiedSize.y) / 2 - minimum.y;
        }

        // Traslada todas las fichas por igual: conserva las conexiones, orientaciones y celdas relativas.
        // Las 28 fichas ocupan como maximo 56 celdas por eje, incluso en una cadena recta.
        for (int i = 0; i < state.boardPlacements.Count; i++)
        {
            BoardTilePlacement placement = state.boardPlacements[i];
            state.boardPlacements[i] = new BoardTilePlacement(placement.TileId,
                placement.FirstCell + offset, placement.QuarterTurns, placement.ReversedInChain);
        }
        state.BoardGridSize = size;
    }
}
