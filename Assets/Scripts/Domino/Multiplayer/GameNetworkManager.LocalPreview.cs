using Photon.Pun;
using UnityEngine;

public partial class GameNetworkManager
{
    [Header("Vista local (solo Editor)")]
    [Tooltip("Reparte para dos jugadores ficticios al abrir la escena directamente, sin sala de Photon.")]
    [SerializeField] private bool localPreview;

    public bool IsLocalPreview { get; private set; }

    private void ConfigureLocalPreview()
    {
        // Se decide una vez al cargar. En builds siempre se usa el flujo multijugador.
        IsLocalPreview = Application.isEditor && localPreview && !PhotonNetwork.InRoom;
        if (Application.isEditor && localPreview && PhotonNetwork.InRoom)
        {
            Debug.LogWarning("La vista local se ignora dentro de una sala. Abre la escena directamente para usarla.", this);
        }
    }

    private void StartLocalPreview()
    {
        if (!gameSetup.StartGame(GameRules.MinPlayers))
        {
            Debug.LogError("No se pudo inicializar la vista local.", this);
            return;
        }

        State.LocalPlayerIndex = 0;
        PublishLocalPreview();
        Debug.Log("Vista local: 7 fichas para ti, 7 para el jugador ficticio y 14 en el pozo.", this);
    }

    private void PublishLocalPreview()
    {
        SaveCompletedTelemetry();
        authoritativeRevision++;
        receivedRevision = authoritativeRevision;
        StateUpdated?.Invoke();
    }

    private bool PlayLocalPreview(int tileId, Vector2Int firstCell, int quarterTurns)
    {
        if (!TryCommitPlacement(LocalPlayerIndex, tileId, firstCell, quarterTurns, out string error))
        {
            if (GameRules.CanAct(State, LocalPlayerIndex)) State.telemetry.RecordInvalidPlay();
            RejectLocal(error);
            return false;
        }

        PublishLocalPreview();
        return true;
    }

    private bool SkipLocalPreview()
    {
        if (!gameSetup.TrySkipTurn(LocalPlayerIndex))
        {
            RejectLocal("Solo puedes pasar durante tu turno.");
            return false;
        }

        PublishLocalPreview();
        return true;
    }

    private bool DrawLocalPreview()
    {
        if (gameSetup.DrawTile(LocalPlayerIndex) == GameActions.DrawResult.NotAllowed)
        {
            RejectLocal("No puedes pescar si tienes una ficha compatible.");
            return false;
        }

        PublishLocalPreview();
        return true;
    }
}
