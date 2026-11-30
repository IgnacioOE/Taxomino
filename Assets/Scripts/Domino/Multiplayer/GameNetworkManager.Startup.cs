using System;
using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

public partial class GameNetworkManager
{
    private readonly HashSet<int> readyActors = new HashSet<int>();
    private int[] expectedActors;
    private bool sceneReady;

    private IEnumerator Start()
    {
        if (IsLocalPreview)
        {
            StartLocalPreview();
            yield break;
        }

        if (!PhotonNetwork.InRoom || !GameRules.IsValidPlayerCount(PhotonNetwork.CurrentRoom.PlayerCount))
        {
            InterruptMatch("La partida necesita una sala de Photon con 2 a 4 jugadores.");
            ReturnRemainingPlayersToRoom();
            yield break;
        }

        Player[] players = PhotonNetwork.PlayerList;
        Array.Sort(players, (first, second) => first.ActorNumber.CompareTo(second.ActorNumber));
        expectedActors = new int[players.Length];
        for (int i = 0; i < players.Length; i++)
        {
            expectedActors[i] = players[i].ActorNumber;
        }
        sceneReady = true;

        // Se repite el aviso por si el MasterClient todavia estaba cargando la escena.
        while (PhotonNetwork.InRoom && !HasReceivedState && !IsInterrupted)
        {
            if (PhotonNetwork.IsMasterClient)
            {
                HandleReady(PhotonNetwork.LocalPlayer.ActorNumber);
            }
            else
            {
                SendToActor(ReadyEvent, null, PhotonNetwork.MasterClient.ActorNumber);
            }

            yield return new WaitForSecondsRealtime(1f);
        }
    }

    private void HandleReady(int actorNumber)
    {
        if (Array.IndexOf(expectedActors, actorNumber) < 0)
        {
            return;
        }

        readyActors.Add(actorNumber);
        if (authoritativeRevision > 0)
        {
            if (actorNumber != PhotonNetwork.LocalPlayer.ActorNumber)
            {
                SendSnapshot(actorNumber);
            }
            return;
        }

        foreach (int actor in expectedActors)
        {
            Player player = PhotonNetwork.CurrentRoom.GetPlayer(actor);
            if (player == null || player.IsInactive || !readyActors.Contains(actor))
            {
                return;
            }
        }

        if (!gameSetup.StartGame(expectedActors.Length))
        {
            InterruptMatch("No se pudo inicializar la partida.");
            return;
        }

        playerActorNumbers.AddRange(expectedActors);
        State.LocalPlayerIndex = playerActorNumbers.IndexOf(PhotonNetwork.LocalPlayer.ActorNumber);
        PhotonNetwork.CurrentRoom.IsOpen = false;
        PhotonNetwork.CurrentRoom.IsVisible = false;
        PublishState();
    }
}
