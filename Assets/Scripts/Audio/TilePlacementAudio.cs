using UnityEngine;

[DisallowMultipleComponent]
public class TilePlacementAudio : MonoBehaviour
{
    [SerializeField] private GameNetworkManager networkManager;
    [SerializeField] private AudioClip placementClip;
    [Range(0f, 1f)] [SerializeField] private float volume = 0.8f;
    [Tooltip("Reproduce tambien las colocaciones aceptadas de los otros jugadores.")]
    [SerializeField] private bool includeOtherPlayers = true;

    private AudioSource effectsSource;
    private bool hasPreviousBoard;
    private int previousSeed, previousCount, previousPlayer, previousLocalPlayer;

    private void Awake()
    {
        effectsSource = gameObject.AddComponent<AudioSource>();
        effectsSource.playOnAwake = false;
        effectsSource.loop = false;
        effectsSource.spatialBlend = 0f;

        if (networkManager == null) networkManager = GetComponent<GameNetworkManager>();
        if (networkManager == null || !networkManager.isActiveAndEnabled)
        {
            foreach (GameNetworkManager candidate in FindObjectsByType<GameNetworkManager>(FindObjectsSortMode.None))
            {
                if (!candidate.isActiveAndEnabled) continue;
                networkManager = candidate;
                break;
            }
        }
        if (networkManager == null || !networkManager.isActiveAndEnabled)
        {
            Debug.LogError("Asigna el GameNetworkManager principal a TilePlacementAudio.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        hasPreviousBoard = false;
        if (networkManager == null) return;
        networkManager.StateUpdated += OnStateUpdated;
        OnStateUpdated();
    }

    private void OnDisable()
    {
        if (networkManager != null) networkManager.StateUpdated -= OnStateUpdated;
        if (effectsSource != null) effectsSource.Stop();
        hasPreviousBoard = false;
    }

    private void OnStateUpdated()
    {
        if (networkManager == null || !networkManager.HasReceivedState) return;
        GameState state = networkManager.State;
        int count = state.BoardPlacements.Count;
        bool placedTile = hasPreviousBoard && previousSeed == state.VisualSeed && count > previousCount
            && (includeOtherPlayers || previousPlayer == previousLocalPlayer);

        hasPreviousBoard = true;
        previousSeed = state.VisualSeed;
        previousCount = count;
        previousPlayer = state.CurrentPlayerIndex;
        previousLocalPlayer = networkManager.LocalPlayerIndex;

        if (placedTile && !networkManager.IsInterrupted && placementClip != null)
            effectsSource.PlayOneShot(placementClip, volume);
    }
}
