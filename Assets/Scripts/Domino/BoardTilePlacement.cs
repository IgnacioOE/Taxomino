using UnityEngine;

// FirstCell siempre corresponde al primer valor de la ficha original.
public readonly struct BoardTilePlacement
{
    public int TileId { get; }
    public Vector2Int FirstCell { get; }
    public int QuarterTurns { get; }
    public bool ReversedInChain { get; }

    public BoardTilePlacement(int tileId, Vector2Int firstCell, int quarterTurns, bool reversedInChain)
    {
        TileId = tileId;
        FirstCell = firstCell;
        QuarterTurns = quarterTurns;
        ReversedInChain = reversedInChain;
    }

    public static Vector2Int Direction(int quarterTurns)
    {
        switch (quarterTurns)
        {
            case 1: return Vector2Int.right;
            case 2: return Vector2Int.up;
            case 3: return Vector2Int.left;
            default: return Vector2Int.down;
        }
    }

    public Vector2Int SecondCell { get { return FirstCell + Direction(QuarterTurns); } }
    public Vector2Int ChainStart { get { return ReversedInChain ? SecondCell : FirstCell; } }
    public Vector2Int ChainEnd { get { return ReversedInChain ? FirstCell : SecondCell; } }
}
