using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public class DominoBoardView : MonoBehaviour
{
    [SerializeField] private TileView tilePrefab;
    [SerializeField] private TileSpriteCatalog spriteCatalog;
    [Range(2, 32)] [SerializeField] private int columns = 12;
    [Range(2, 32)] [SerializeField] private int rows = 6;
    [Tooltip("Alejamiento inicial: 2 permite el doble de celdas por eje y fichas mas pequenas que 1.")]
    [Range(1f, 4f)] [SerializeField] private float initialZoomOut = 1.5f;
    [Tooltip("Radio de atraccion hacia posiciones validas cercanas, medido en celdas. 0 conserva solo el snap normal.")]
    [Range(0f, 4f)] [SerializeField] private float snapRadiusInCells = 2f;
    [Tooltip("Objeto UI desde donde salen las fichas colocadas por los otros jugadores.")]
    [SerializeField] private Transform opponentTileOrigin;
    [Min(0f)] [SerializeField] private float placementAnimationDuration = 0.35f;

    private readonly Dictionary<int, TileView> views = new Dictionary<int, TileView>();
    private readonly List<int> removedIds = new List<int>();
    private GameNetworkManager networkManager;
    private bool hasPreviousBoard;
    private int previousCurrentPlayer, previousLocalPlayer, previousVisualSeed, previousBoardCount;

    public Vector2Int GridSize { get { return BoardGridLayout.GetInitialSize(columns, rows, initialZoomOut); } }
    public Vector2Int DisplayGridSize
    {
        get { return networkManager != null && networkManager.HasReceivedState ? networkManager.State.BoardGridSize : GridSize; }
    }
    public RectTransform Rect { get { return (RectTransform)transform; } }
    public float CellSize
    {
        get { return Mathf.Min(Rect.rect.width / DisplayGridSize.x, Rect.rect.height / DisplayGridSize.y); }
    }

    public void Bind(GameNetworkManager manager)
    {
        if (networkManager != null) networkManager.StateUpdated -= Refresh;
        networkManager = manager;
        if (isActiveAndEnabled)
        {
            networkManager.StateUpdated += Refresh;
            Refresh();
        }
    }

    private void OnEnable()
    {
        if (networkManager == null) return;
        networkManager.StateUpdated -= Refresh;
        networkManager.StateUpdated += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (networkManager != null) networkManager.StateUpdated -= Refresh;
        ClearTiles();
    }

    private void ClearTiles()
    {
        foreach (TileView view in views.Values)
        {
            if (view == null) continue;
            view.gameObject.SetActive(false);
            Destroy(view.gameObject);
        }
        views.Clear();
        hasPreviousBoard = false;
    }

    private void OnRectTransformDimensionsChange()
    {
        if (networkManager != null && isActiveAndEnabled) Refresh();
    }

    public bool TrySnap(Vector3 worldCenter, int tileId, int quarterTurns, out BoardTilePlacement placement)
    {
        placement = default(BoardTilePlacement);
        if (!isActiveAndEnabled || networkManager == null || !networkManager.HasReceivedState
            || tilePrefab == null || spriteCatalog == null || CellSize <= 0f
            || quarterTurns < 0 || quarterTurns > 3)
            return false;

        Vector2 localCenter = Rect.InverseTransformPoint(worldCenter);
        if (!Rect.rect.Contains(localCenter)) return false;
        Vector2 firstCenter = localCenter - (Vector2)BoardTilePlacement.Direction(quarterTurns) * (CellSize * 0.5f);
        Vector2 origin = CellCenter(Vector2Int.zero);
        Vector2Int firstCell = new Vector2Int(Mathf.RoundToInt((firstCenter.x - origin.x) / CellSize),
            Mathf.RoundToInt((firstCenter.y - origin.y) / CellSize));
        if (GridPlacementRules.TryPlace(networkManager.State, tileId, firstCell, quarterTurns,
            out placement, out _, out _))
            return true;

        return TrySnapNearby(localCenter, firstCenter, origin, tileId, quarterTurns, out placement);
    }

    private bool TrySnapNearby(Vector2 localCenter, Vector2 firstCenter, Vector2 origin,
        int tileId, int quarterTurns, out BoardTilePlacement placement)
    {
        placement = default(BoardTilePlacement);
        float cell = CellSize;
        float radius = Mathf.Clamp(snapRadiusInCells, 0f, 4f) * cell;
        if (radius <= 0f) return false;

        Vector2Int size = DisplayGridSize;
        int minX = Mathf.Max(0, Mathf.CeilToInt((firstCenter.x - radius - origin.x) / cell));
        int maxX = Mathf.Min(size.x - 1, Mathf.FloorToInt((firstCenter.x + radius - origin.x) / cell));
        int minY = Mathf.Max(0, Mathf.CeilToInt((firstCenter.y - radius - origin.y) / cell));
        int maxY = Mathf.Min(size.y - 1, Mathf.FloorToInt((firstCenter.y + radius - origin.y) / cell));
        float radiusSquared = radius * radius;
        float bestDistanceSquared = float.PositiveInfinity;
        Vector2 halfOffset = (Vector2)BoardTilePlacement.Direction(quarterTurns) * (cell * 0.5f);
        bool found = false;

        for (int y = minY; y <= maxY; y++)
        for (int x = minX; x <= maxX; x++)
        {
            Vector2Int candidateCell = new Vector2Int(x, y);
            Vector2 center = CellCenter(candidateCell) + halfOffset;
            float distanceSquared = (center - localCenter).sqrMagnitude;
            if (distanceSquared > radiusSquared || distanceSquared >= bestDistanceSquared) continue;
            if (!GridPlacementRules.TryPlace(networkManager.State, tileId, candidateCell, quarterTurns,
                out BoardTilePlacement candidate, out _, out _)) continue;

            // Elige la posicion legal mas cercana conservando la rotacion del jugador.
            placement = candidate;
            bestDistanceSquared = distanceSquared;
            found = true;
        }
        return found;
    }

    public Vector2 CellCenter(Vector2Int cell)
    {
        Vector2Int size = DisplayGridSize;
        return Rect.rect.center + new Vector2(cell.x - (size.x - 1) * 0.5f,
            cell.y - (size.y - 1) * 0.5f) * CellSize;
    }

    public void ApplyPlacement(RectTransform tile, BoardTilePlacement placement)
    {
        Vector2 center = (CellCenter(placement.FirstCell) + CellCenter(placement.SecondCell)) * 0.5f;
        Vector2 offset = center - Rect.rect.center;

        // Conserva la escala del prefab y solo reduce si no cabe dentro de dos celdas.
        Vector3 scale = tilePrefab.transform.localScale;
        float width = tile.rect.width * Mathf.Abs(scale.x);
        float height = tile.rect.height * Mathf.Abs(scale.y);
        float fit = width > 0f && height > 0f ? Mathf.Min(1f, CellSize / width, CellSize * 2f / height) : 1f;
        TileFlyIn flight = tile.GetComponent<TileFlyIn>();
        if (flight == null) flight = tile.gameObject.AddComponent<TileFlyIn>();
        flight.SetDestination(Rect, new Vector3(offset.x, offset.y, 0f),
            Quaternion.Euler(0f, 0f, placement.QuarterTurns * 90f),
            new Vector3(scale.x * fit, scale.y * fit, scale.z));
    }

    private void Refresh()
    {
        if (networkManager == null || !networkManager.HasReceivedState || CellSize <= 0f) return;
        if (tilePrefab == null || !(tilePrefab.transform is RectTransform)
            || spriteCatalog == null || !spriteCatalog.TryValidate(out _))
        {
            Debug.LogError("Asigna el prefab UI y el catalogo cargado en DominoBoardView.", this);
            return;
        }

        if (hasPreviousBoard && previousVisualSeed != networkManager.State.VisualSeed) ClearTiles();
        bool opponentPlayed = hasPreviousBoard && previousVisualSeed == networkManager.State.VisualSeed
            && networkManager.State.BoardPlacements.Count > previousBoardCount
            && previousCurrentPlayer != previousLocalPlayer;
        HashSet<int> currentIds = new HashSet<int>();
        foreach (BoardTilePlacement placement in networkManager.State.BoardPlacements)
        {
            currentIds.Add(placement.TileId);
            bool created = false;
            if (!views.TryGetValue(placement.TileId, out TileView view) || view == null)
            {
                view = Instantiate(tilePrefab, transform, false);
                TileDragHandler drag = view.GetComponent<TileDragHandler>();
                if (drag != null) drag.enabled = false;
                HandTileFeedback feedback = view.GetComponent<HandTileFeedback>();
                if (feedback != null) feedback.enabled = false;
                views[placement.TileId] = view;
                created = true;
            }
            view.SetTile(networkManager.State, placement.TileId, spriteCatalog);
            ApplyPlacement((RectTransform)view.transform, placement);
            if (created && opponentPlayed)
                view.GetComponent<TileFlyIn>().StartFrom(opponentTileOrigin, placementAnimationDuration);
        }

        removedIds.Clear();
        foreach (int id in views.Keys)
            if (!currentIds.Contains(id)) removedIds.Add(id);
        foreach (int id in removedIds)
        {
            if (views[id] != null) Destroy(views[id].gameObject);
            views.Remove(id);
        }
        hasPreviousBoard = true;
        previousCurrentPlayer = networkManager.State.CurrentPlayerIndex;
        previousLocalPlayer = networkManager.LocalPlayerIndex;
        previousVisualSeed = networkManager.State.VisualSeed;
        previousBoardCount = networkManager.State.BoardPlacements.Count;
    }

}
