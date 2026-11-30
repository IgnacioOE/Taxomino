using System;
using UnityEngine;

// Ejecuta cambios de estado despues de validarlos con GameRules.
// GameSetup crea esta clase; no es un componente que se agregue a la escena.
public class GameActions
{
    public enum DrawResult
    {
        NotAllowed,
        CanPlay,
        TurnPassed
    }

    private readonly GameState game;

    public GameActions(GameState game)
    {
        if (game == null)
        {
            throw new ArgumentNullException(nameof(game));
        }

        this.game = game;
    }

    public bool TryPlayTile(int playerIndex, int tileId, bool placeOnLeft)
    {
        Vector2Int placedTile;
        if (!game.IsAuthoritative
            || !GameRules.TryGetPlacement(game, playerIndex, tileId, placeOnLeft, out placedTile))
        {
            return false;
        }

        // Conserva la orientacion colocada sin modificar la ficha original.
        if (placeOnLeft)
        {
            game.board.Insert(0, placedTile);
        }
        else
        {
            game.board.Add(placedTile);
        }

        game.hands[playerIndex].Remove(tileId);
        game.ConsecutivePasses = 0;

        if (GameRules.HasWon(game, playerIndex))
        {
            game.CompletedTurnCount++;
            game.IsGameOver = true;
            game.WinnerIndex = playerIndex;
        }
        else
        {
            AdvanceTurn();
        }

        return true;
    }

    public DrawResult DrawTile(int playerIndex)
    {
        if (!game.IsAuthoritative || !GameRules.CanDraw(game, playerIndex))
        {
            return DrawResult.NotAllowed;
        }

        if (game.drawPile.Count > 0)
        {
            int tileId = TakeFromDrawPile();
            game.hands[playerIndex].Add(tileId);
            game.telemetry.RecordDraw();

            if (GameRules.HasPlayableTile(game, playerIndex))
            {
                return DrawResult.CanPlay;
            }
        }

        // Una sola pesca por turno; si no sirve o no hay pozo, se pasa.
        game.telemetry.RecordPass(true);
        PassTurn();
        return DrawResult.TurnPassed;
    }

    public bool TrySkipTurn(int playerIndex)
    {
        if (!game.IsAuthoritative || !GameRules.CanSkipTurn(game, playerIndex))
        {
            return false;
        }

        game.telemetry.RecordPass(false);
        PassTurn();
        return true;
    }

    internal int TakeFromDrawPile()
    {
        int lastIndex = game.drawPile.Count - 1;
        int tileId = game.drawPile[lastIndex];
        game.drawPile.RemoveAt(lastIndex);
        return tileId;
    }

    private void PassTurn()
    {
        game.ConsecutivePasses++;
        if (FinishIfBlocked())
        {
            game.CompletedTurnCount++;
        }
        else
        {
            AdvanceTurn();
        }
    }

    private void AdvanceTurn()
    {
        // Una ronda completa incluye un turno de cada jugador, sin importar quien empezo.
        game.CompletedTurnCount++;
        game.CurrentPlayerIndex = (game.CurrentPlayerIndex + 1) % game.PlayerCount;
    }

    // Al colocar, se consulta despues de registrar y ampliar la cuadricula.
    internal bool FinishIfBlocked()
    {
        if (!game.IsAuthoritative || game.IsGameOver || !GameRules.IsBlocked(game))
            return false;

        game.IsGameOver = true;
        game.IsBlocked = true;
        game.WinnerIndex = -1;
        return true;
    }
}
