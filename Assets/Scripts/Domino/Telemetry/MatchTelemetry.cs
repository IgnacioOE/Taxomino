using System;
using System.IO;
using System.Text;
using UnityEngine;

internal sealed class MatchTelemetry
{
    private string matchId;
    private DateTime startedUtc;
    private long startedTimestamp;
    private bool saveAttempted;
    private int invalidPlays;
    private int manualPasses;
    private int automaticPasses;
    private int draws;

    internal void Begin()
    {
        matchId = Guid.NewGuid().ToString("N");
        startedUtc = DateTime.UtcNow;
        startedTimestamp = System.Diagnostics.Stopwatch.GetTimestamp();
        saveAttempted = false;
        invalidPlays = manualPasses = automaticPasses = draws = 0;
    }

    internal void RecordInvalidPlay()
    {
        if (matchId != null && !saveAttempted) invalidPlays++;
    }

    internal void RecordDraw()
    {
        if (matchId != null && !saveAttempted) draws++;
    }

    internal void RecordPass(bool automatic)
    {
        if (matchId == null || saveAttempted) return;
        if (automatic) automaticPasses++;
        else manualPasses++;
    }

    internal void SaveCompletedGame(GameState state, string winner, string[] players, bool localPreview)
    {
        if (matchId == null || saveAttempted || !state.IsAuthoritative || !state.IsGameOver) return;
        saveAttempted = true;
        DateTime endedUtc = DateTime.UtcNow;
        double duration = (double)(System.Diagnostics.Stopwatch.GetTimestamp() - startedTimestamp)
            / System.Diagnostics.Stopwatch.Frequency;
        MatchRecord record = new MatchRecord
        {
            idPartida = matchId,
            inicioUtc = startedUtc.ToString("O"),
            finUtc = endedUtc.ToString("O"),
            duracionSegundos = Math.Round(duration, 3),
            jugadasInvalidas = invalidPlays,
            turnosPasados = manualPasses + automaticPasses,
            pasesManuales = manualPasses,
            pasesAutomaticos = automaticPasses,
            vecesPesco = draws,
            ganador = state.IsBlocked ? "Empate" : winner,
            indiceGanador = state.WinnerIndex,
            empate = state.IsBlocked,
            jugadores = players,
            rondas = state.RoundNumber,
            modo = localPreview ? "VistaLocal" : "Multijugador"
        };

        try
        {
            string gameFolder = Path.GetDirectoryName(Application.dataPath);
            string folder = Path.Combine(gameFolder, "Telemetry");
            Directory.CreateDirectory(folder);
            string filename = "partida_" + endedUtc.ToString("yyyyMMdd_HHmmss_fff") + "_" + matchId + ".json";
            string path = Path.Combine(folder, filename);
            File.WriteAllText(path, JsonUtility.ToJson(record, true), new UTF8Encoding(false));
            Debug.Log("Telemetria de la partida guardada en: " + path);
        }
        catch (IOException exception)
        {
            Debug.LogError("No se pudo guardar la telemetria: " + exception.Message);
        }
        catch (UnauthorizedAccessException exception)
        {
            Debug.LogError("No tienes permiso de escritura en la carpeta de telemetria: " + exception.Message);
        }
        catch (System.Security.SecurityException exception)
        {
            Debug.LogError("Se denego el acceso a la carpeta de telemetria: " + exception.Message);
        }
    }

    [Serializable]
    private sealed class MatchRecord
    {
        public string idPartida;
        public string inicioUtc;
        public string finUtc;
        public double duracionSegundos;
        public int jugadasInvalidas;
        public int turnosPasados;
        public int pasesManuales;
        public int pasesAutomaticos;
        public int vecesPesco;
        public string ganador;
        public int indiceGanador;
        public bool empate;
        public string[] jugadores;
        public int rondas;
        public string modo;
    }
}
