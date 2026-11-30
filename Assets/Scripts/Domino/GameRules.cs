using UnityEngine;

// Valida las reglas sin modificar el estado de la partida.
public static class GameRules
{
    public const int MaxValue = 6;
    public const int TilesPerPlayer = 7;
    public const int MinPlayers = 2;
    public const int MaxPlayers = 4;

    public static bool IsValidPlayerCount(int playerCount)
    {
        return playerCount >= MinPlayers && playerCount <= MaxPlayers;
    }

    public static bool IsValidPlayerIndex(GameState game, int playerIndex)
    {
        return playerIndex >= 0 && playerIndex < game.PlayerCount;
    }

    public static bool CanAct(GameState game, int playerIndex)
    {
        return game.IsGameStarted && !game.IsGameOver
            && IsValidPlayerIndex(game, playerIndex)
            && playerIndex == game.CurrentPlayerIndex;
    }

    public static bool HasPlayableTile(GameState game, int playerIndex)
    {
        if (!game.IsGameStarted || game.IsGameOver || !game.HasKnownHand(playerIndex))
        {
            return false;
        }

        foreach (int tileId in game.hands[playerIndex])
        {
            if (FitsOnBoard(game, tileId) && GridPlacementRules.HasPlacement(game, tileId))
            {
                return true;
            }
        }

        return false;
    }

    public static bool CanDraw(GameState game, int playerIndex)
    {
        // Sin pozo se permite la accion para resolver el pase.
        return CanAct(game, playerIndex) && game.HasKnownHand(playerIndex)
            && !HasPlayableTile(game, playerIndex);
    }

    public static bool CanSkipTurn(GameState game, int playerIndex)
    {
        return CanAct(game, playerIndex);
    }

    public static bool FitsOnBoard(GameState game, int tileId)
    {
        if (!IsValidTileId(game, tileId))
        {
            return false;
        }

        if (game.board.Count == 0)
        {
            return true;
        }

        int firstValue = game.Tiles[tileId, 0];
        int secondValue = game.Tiles[tileId, 1];
        int leftValue = game.board[0].x;
        int rightValue = game.board[game.board.Count - 1].y;
        return firstValue == leftValue || secondValue == leftValue
            || firstValue == rightValue || secondValue == rightValue;
    }

    public static bool TryGetPlacement(GameState game, int playerIndex, int tileId,
        bool placeOnLeft, out Vector2Int placedTile)
    {
        placedTile = default(Vector2Int);
        if (!CanAct(game, playerIndex) || !IsValidTileId(game, tileId)
            || !game.HasKnownHand(playerIndex) || !game.hands[playerIndex].Contains(tileId))
        {
            return false;
        }

        int firstValue = game.Tiles[tileId, 0];
        int secondValue = game.Tiles[tileId, 1];

        if (game.board.Count > 0)
        {
            int requiredValue = placeOnLeft ? game.board[0].x : game.board[game.board.Count - 1].y;
            int connectingValue = placeOnLeft ? secondValue : firstValue;
            int otherValue = placeOnLeft ? firstValue : secondValue;

            if (connectingValue != requiredValue)
            {
                if (otherValue != requiredValue)
                {
                    return false;
                }

                int temporary = firstValue;
                firstValue = secondValue;
                secondValue = temporary;
            }
        }

        placedTile = new Vector2Int(firstValue, secondValue);
        return true;
    }

    public static bool HasWon(GameState game, int playerIndex)
    {
        return game.IsGameStarted && IsValidPlayerIndex(game, playerIndex)
            && game.GetHandCount(playerIndex) == 0;
    }

    public static bool IsBlocked(GameState game)
    {
        if (game.IsGameOver) return game.IsBlocked;
        if (!game.IsAuthoritative || !game.IsGameStarted || game.DrawPileCount > 0)
            return false;

        // Pasar voluntariamente no significa que la partida este bloqueada.
        for (int player = 0; player < game.PlayerCount; player++)
            if (HasPlayableTile(game, player)) return false;
        return true;
    }

    private static bool IsValidTileId(GameState game, int tileId)
    {
        return game.Tiles != null && tileId >= 0 && tileId < game.Tiles.GetLength(0);
    }
}
