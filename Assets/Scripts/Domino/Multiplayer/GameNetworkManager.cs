using System;
using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(GameSetup))]
public partial class GameNetworkManager : MonoBehaviourPunCallbacks, IOnEventCallback
{
    private readonly List<int> playerActorNumbers = new List<int>();
    private GameSetup gameSetup;
    [SerializeField] private DominoBoardView boardGrid;

    public DominoBoardView BoardGrid { get { return boardGrid; } }
    public bool IsActionPending { get; private set; }

    public GameState State { get { return gameSetup.State; } }
    public int LocalPlayerIndex { get { return State.LocalPlayerIndex; } }
    public bool HasReceivedState { get { return receivedRevision > 0; } }
    public bool IsInterrupted { get; private set; }
    public IReadOnlyList<int> PlayerActorNumbers { get { return playerActorNumbers.AsReadOnly(); } }
    public IReadOnlyList<int> LocalHand
    {
        get { return HasReceivedState ? State.GetHand(LocalPlayerIndex) : Array.Empty<int>(); }
    }
    public bool IsLocalTurn
    {
        get
        {
            return (IsLocalPreview || PhotonNetwork.InRoom) && HasReceivedState && !IsInterrupted && !IsActionPending
                && !State.IsGameOver && LocalPlayerIndex == State.CurrentPlayerIndex;
        }
    }

    // La interfaz visual puede suscribirse para actualizar las fichas y el turno.
    public event Action StateUpdated;
    public event Action<string> ActionRejected;
    public event Action<string> MatchInterrupted;

    private void Awake()
    {
        // Un controlador de pruebas puede desactivar un manager sobrante antes de Awake.
        // Unity tambien ejecuta Awake en componentes deshabilitados de objetos activos.
        if (!enabled) return;
        gameSetup = GetComponent<GameSetup>();
        ConfigureLocalPreview();
        State.IsAuthoritative = IsLocalPreview || (PhotonNetwork.InRoom && PhotonNetwork.IsMasterClient);
        if (boardGrid != null)
        {
            State.InitialBoardGridSize = boardGrid.GridSize;
            State.BoardGridSize = State.InitialBoardGridSize;
            boardGrid.Bind(this);
        }
    }
}
