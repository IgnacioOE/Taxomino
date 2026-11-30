using System.Collections.Generic;
using UnityEngine;

public class GameSetup : MonoBehaviour
{
    // La misma instancia se comparte con las reglas y acciones, incluso al reiniciar.
    public GameState State { get; } = new GameState();
    public GameActions Actions { get; private set; }

    // Se conservan los accesos existentes; todos consultan el estado compartido.
    public int[,] Tiles { get { return State.Tiles; } }
    public int PlayerCount { get { return State.PlayerCount; } }
    public int CurrentPlayerIndex { get { return State.CurrentPlayerIndex; } }
    public int DrawPileCount { get { return State.DrawPileCount; } }
    public bool IsGameStarted { get { return State.IsGameStarted; } }
    public bool IsGameOver { get { return State.IsGameOver; } }
    public bool IsBlocked { get { return State.IsBlocked; } }
    public int WinnerIndex { get { return State.WinnerIndex; } }
    public IReadOnlyList<Vector2Int> Board { get { return State.Board; } }

    private void Awake()
    {
        Initialize();
    }

    private void Initialize()
    {
        if (Tiles == null)
        {
            InitializeTiles();
        }

        if (Actions == null)
        {
            Actions = new GameActions(State);
        }
    }

    private void InitializeTiles()
    {
        int maxValue = GameRules.MaxValue;
        int tileCount = (maxValue + 1) * (maxValue + 2) / 2;
        State.Tiles = new int[tileCount, 2];
        int tileIndex = 0;

        for (int firstValue = 0; firstValue <= maxValue; firstValue++)
        {
            // Empezar en firstValue incluye dobles y evita parejas invertidas.
            for (int secondValue = firstValue; secondValue <= maxValue; secondValue++)
            {
                Tiles[tileIndex, 0] = firstValue;
                Tiles[tileIndex, 1] = secondValue;
                tileIndex++;
            }
        }
    }

    // Se llamara desde el inicio de partida; no reparte automaticamente en Awake.
    public bool StartGame(int playerCount)
    {
        if (!State.IsAuthoritative || !GameRules.IsValidPlayerCount(playerCount))
        {
            return false;
        }

        Initialize();

        State.hands.Clear();
        State.drawPile.Clear();
        State.board.Clear();
        State.boardPlacements.Clear();
        State.BoardGridSize = State.InitialBoardGridSize;
        State.ConsecutivePasses = 0;
        State.CompletedTurnCount = 0;
        // La autoridad sortea quien empieza; los siguientes turnos conservan el orden registrado.
        State.CurrentPlayerIndex = UnityEngine.Random.Range(0, playerCount);
        State.WinnerIndex = -1;
        State.IsGameOver = false;
        State.IsBlocked = false;
        // La apariencia usa su propia semilla y no cambia los valores de las fichas.
        int previousVisualSeed = State.VisualSeed;
        do
        {
            State.VisualSeed = UnityEngine.Random.Range(1, int.MaxValue);
        }
        while (State.VisualSeed == previousVisualSeed);

        for (int tileId = 0; tileId < Tiles.GetLength(0); tileId++)
        {
            State.drawPile.Add(tileId);
        }

        // Fisher-Yates: baraja los identificadores sin repetir fichas.
        for (int i = State.drawPile.Count - 1; i > 0; i--)
        {
            int randomIndex = UnityEngine.Random.Range(0, i + 1);
            int tileId = State.drawPile[i];
            State.drawPile[i] = State.drawPile[randomIndex];
            State.drawPile[randomIndex] = tileId;
        }

        for (int player = 0; player < playerCount; player++)
        {
            State.hands.Add(new List<int>());
        }

        for (int round = 0; round < GameRules.TilesPerPlayer; round++)
        {
            for (int player = 0; player < playerCount; player++)
            {
                State.hands[player].Add(Actions.TakeFromDrawPile());
            }
        }

        State.IsGameStarted = true;
        State.telemetry.Begin();
        return true;
    }

    public IReadOnlyList<int> GetHand(int playerIndex)
    {
        return State.GetHand(playerIndex);
    }

    public bool HasPlayableTile(int playerIndex)
    {
        return GameRules.HasPlayableTile(State, playerIndex);
    }

    // Se conservan estos accesos para quienes ya usan GameSetup.
    public bool TryPlayTile(int playerIndex, int tileId, bool placeOnLeft)
    {
        Initialize();
        return Actions.TryPlayTile(playerIndex, tileId, placeOnLeft);
    }

    public GameActions.DrawResult DrawTile(int playerIndex)
    {
        Initialize();
        return Actions.DrawTile(playerIndex);
    }

    public bool TrySkipTurn(int playerIndex)
    {
        Initialize();
        return Actions.TrySkipTurn(playerIndex);
    }
}
