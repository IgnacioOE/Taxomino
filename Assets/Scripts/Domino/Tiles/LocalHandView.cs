using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(GameNetworkManager))]
public class LocalHandView : MonoBehaviour
{
    [SerializeField] private TileView tilePrefab;
    [SerializeField] private TileSpriteCatalog spriteCatalog;
    [Tooltip("Contenedor UI de la mano, dentro de un Canvas.")]
    [SerializeField] private RectTransform handRoot;
    [Tooltip("Distancia entre centros de fichas en pixeles de referencia del Canvas.")]
    [Min(1f)] [SerializeField] private float tileSpacingPixels = 170f;
    [Tooltip("Margen interior de la mano en pixeles de referencia del Canvas.")]
    [Min(0f)] [SerializeField] private float paddingPixels = 12f;
    [Tooltip("Separacion entre las dos filas antes de ajustar su escala.")]
    [Min(0f)] [SerializeField] private float rowGapPixels = 16f;
    [Header("Efectos de la mano")]
    [SerializeField] private Color playableOutlineColor = Color.green;
    [SerializeField] private Vector2 playableOutlineSize = new Vector2(3f, -3f);
    [Range(1f, 1.2f)] [SerializeField] private float hoverScale = 1.08f;
    [Min(0.01f)] [SerializeField] private float hoverSmoothTime = 0.12f;
    [Tooltip("Boton de pescar dentro del Canvas. Si queda vacio, busca el componente Fishing.")]
    [SerializeField] private Transform drawOrigin;
    [Min(0f)] [SerializeField] private float drawAnimationDuration = 0.35f;

    private readonly Dictionary<int, TileView> tileViews = new Dictionary<int, TileView>();
    private readonly List<int> removedTiles = new List<int>();
    private readonly List<TileView> orderedViews = new List<TileView>();
    private readonly List<Vector2> tileBounds = new List<Vector2>();
    private readonly List<TileFlyIn> drawnTiles = new List<TileFlyIn>();
    private GameNetworkManager networkManager;
    private Vector2 lastHandSize;
    private bool layoutDirty;
    private bool hasPreviousHand;
    private int previousLocalPlayer, previousVisualSeed, previousDrawPileCount;

    private void OnEnable()
    {
        networkManager = GetComponent<GameNetworkManager>();
        if (drawOrigin == null)
        {
            Fishing fishing = FindFirstObjectByType<Fishing>();
            if (fishing != null) drawOrigin = fishing.transform;
        }
        networkManager.StateUpdated += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (networkManager != null)
        {
            networkManager.StateUpdated -= Refresh;
        }
        ClearTiles();
    }

    private void ClearTiles()
    {
        foreach (TileView view in tileViews.Values)
        {
            if (view == null) continue;
            TileDragHandler drag = view.GetComponent<TileDragHandler>();
            if (drag != null)
            {
                drag.HandLayoutChanged -= MarkLayoutDirty;
                drag.RemoveFromHand();
            }
            Destroy(view.gameObject);
        }
        tileViews.Clear();
        orderedViews.Clear();
        tileBounds.Clear();
        drawnTiles.Clear();
        hasPreviousHand = false;
    }

    private void LateUpdate()
    {
        if (handRoot == null) return;
        if (handRoot.rect.size != lastHandSize) layoutDirty = true;
        if (layoutDirty) ApplyLayout();
    }

    private void MarkLayoutDirty()
    {
        layoutDirty = true;
    }

    private void Refresh()
    {
        if (!networkManager.HasReceivedState)
        {
            return;
        }
        if (tilePrefab == null || spriteCatalog == null || handRoot == null
            || !(tilePrefab.transform is RectTransform) || handRoot.GetComponentInParent<Canvas>() == null)
        {
            Debug.LogError("Asigna un prefab UI con TileView, su catalogo y un Hand Root dentro de un Canvas.", this);
            enabled = false;
            return;
        }
        if (!spriteCatalog.TryValidate(out string error))
        {
            Debug.LogError(error, this);
            enabled = false;
            return;
        }

        if (hasPreviousHand && previousVisualSeed != networkManager.State.VisualSeed) ClearTiles();
        IReadOnlyList<int> hand = networkManager.LocalHand;
        bool animateDraw = hasPreviousHand && previousLocalPlayer == networkManager.LocalPlayerIndex
            && previousVisualSeed == networkManager.State.VisualSeed
            && networkManager.State.DrawPileCount < previousDrawPileCount;
        drawnTiles.Clear();
        HashSet<int> currentIds = new HashSet<int>(hand);
        removedTiles.Clear();
        foreach (int tileId in tileViews.Keys)
        {
            if (!currentIds.Contains(tileId)) removedTiles.Add(tileId);
        }
        foreach (int tileId in removedTiles)
        {
            if (tileViews[tileId] != null)
            {
                TileDragHandler drag = tileViews[tileId].GetComponent<TileDragHandler>();
                if (drag != null)
                {
                    drag.HandLayoutChanged -= MarkLayoutDirty;
                    drag.RemoveFromHand();
                }
                Destroy(tileViews[tileId].gameObject);
            }
            tileViews.Remove(tileId);
        }

        orderedViews.Clear();
        for (int i = 0; i < hand.Count; i++)
        {
            int tileId = hand[i];
            bool created = false;
            if (!tileViews.TryGetValue(tileId, out TileView view) || view == null)
            {
                // Representación local
                view = Instantiate(tilePrefab, handRoot, false);
                tileViews[tileId] = view;
                created = true;
            }
            TileDragHandler drag = view.GetComponent<TileDragHandler>();
            if (drag == null) drag = view.gameObject.AddComponent<TileDragHandler>();
            TileFlyIn flight = view.GetComponent<TileFlyIn>();
            if (flight == null) flight = view.gameObject.AddComponent<TileFlyIn>();
            HandTileFeedback feedback = view.GetComponent<HandTileFeedback>();
            if (feedback == null) feedback = view.gameObject.AddComponent<HandTileFeedback>();
            feedback.Configure(networkManager, playableOutlineColor, playableOutlineSize, hoverScale, hoverSmoothTime);
            feedback.SetPlayable(!networkManager.State.IsGameOver
                && GameRules.FitsOnBoard(networkManager.State, tileId)
                && GridPlacementRules.HasPlacement(networkManager.State, tileId));
            if (created && animateDraw) drawnTiles.Add(flight);
            drag.Bind(networkManager, networkManager.BoardGrid);
            drag.HandLayoutChanged -= MarkLayoutDirty;
            drag.HandLayoutChanged += MarkLayoutDirty;
            orderedViews.Add(view);
            if (drag.IsInteracting) continue;
            if (!view.SetTile(networkManager.State, tileId, spriteCatalog))
            {
                enabled = false;
                return;
            }
        }
        MarkLayoutDirty();
        ApplyLayout();
        foreach (TileFlyIn flight in drawnTiles) flight.StartFrom(drawOrigin, drawAnimationDuration);
        hasPreviousHand = true;
        previousLocalPlayer = networkManager.LocalPlayerIndex;
        previousVisualSeed = networkManager.State.VisualSeed;
        previousDrawPileCount = networkManager.State.DrawPileCount;
    }

    private void ApplyLayout()
    {
        if (tilePrefab == null || handRoot == null) return;
        Vector2 available = handRoot.rect.size - Vector2.one * (Mathf.Max(0f, paddingPixels) * 2f);
        if (available.x <= 0f || available.y <= 0f) return;

        lastHandSize = handRoot.rect.size;
        layoutDirty = false;
        int count = orderedViews.Count;
        if (count == 0) return;

        Vector3 baseScale = tilePrefab.transform.localScale;
        Vector2 size = ((RectTransform)tilePrefab.transform).rect.size;
        float width = size.x * Mathf.Abs(baseScale.x);
        float height = size.y * Mathf.Abs(baseScale.y);
        if (width <= 0f || height <= 0f) return;

        tileBounds.Clear();
        foreach (TileView view in orderedViews)
        {
            Quaternion rotation = view.GetComponent<TileDragHandler>().HandRotation;
            Vector3 right = rotation * Vector3.right;
            tileBounds.Add(new Vector2(Mathf.Abs(right.x) * width + Mathf.Abs(right.y) * height,
                Mathf.Abs(right.y) * width + Mathf.Abs(right.x) * height));
        }

        // Conserva la separacion configurada entre fichas verticales y reserva el ancho de las rotadas.
        float gap = Mathf.Max(0f, tileSpacingPixels - width);
        Vector2 singleRow = MeasureRow(0, count, gap);
        int firstRowCount = singleRow.x > available.x && count > 1 ? (count + 1) / 2 : count;
        int secondRowCount = count - firstRowCount;
        Vector2 firstRow = MeasureRow(0, firstRowCount, gap);
        Vector2 secondRow = MeasureRow(firstRowCount, secondRowCount, gap);
        float rowGap = secondRowCount > 0 ? Mathf.Max(0f, rowGapPixels) : 0f;
        float totalHeight = firstRow.y + secondRow.y + rowGap;
        float scale = Mathf.Min(1f, available.x / Mathf.Max(firstRow.x, secondRow.x),
            available.y / totalHeight);

        PlaceRow(0, firstRowCount, firstRow, (totalHeight - firstRow.y) * 0.5f, gap, scale, baseScale);
        if (secondRowCount > 0)
            PlaceRow(firstRowCount, secondRowCount, secondRow, -(totalHeight - secondRow.y) * 0.5f,
                gap, scale, baseScale);
    }

    private Vector2 MeasureRow(int start, int count, float gap)
    {
        Vector2 size = Vector2.zero;
        for (int i = start; i < start + count; i++)
        {
            size.x += tileBounds[i].x;
            size.y = Mathf.Max(size.y, tileBounds[i].y);
        }
        if (count > 1) size.x += (count - 1) * gap;
        return size;
    }

    private void PlaceRow(int start, int count, Vector2 size, float centerY, float gap,
        float scale, Vector3 baseScale)
    {
        float cursor = -size.x * 0.5f;
        for (int i = start; i < start + count; i++)
        {
            TileView view = orderedViews[i];
            TileDragHandler drag = view.GetComponent<TileDragHandler>();
            float centerX = cursor + tileBounds[i].x * 0.5f;
            cursor += tileBounds[i].x + gap;
            // Mantiene su espacio en la mano, sin interferir con la ficha que sigue al mouse.
            if (drag.IsInteracting) continue;

            Vector3 fittedScale = new Vector3(baseScale.x * scale, baseScale.y * scale, baseScale.z);
            view.GetComponent<HandTileFeedback>().SetBaseScale(fittedScale);
            view.GetComponent<TileFlyIn>().SetDestination(handRoot,
                new Vector3(centerX * scale, centerY * scale, 0f), drag.HandRotation, fittedScale);
        }
    }
}
