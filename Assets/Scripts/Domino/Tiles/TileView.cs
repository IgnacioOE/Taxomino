using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform), typeof(Image))]
public class TileView : MonoBehaviour
{
    [SerializeField] private Image upImage;
    [SerializeField] private Image downImage;
    [Tooltip("Prefab UI de la etiqueta que muestra el nombre de cada imagen.")]
    [SerializeField] private TileNameTooltip tooltipPrefab;
    [Min(0f)] [SerializeField] private float hoverDelay = 0.35f;
    [SerializeField] private Vector2 tooltipOffsetPixels = new Vector2(16f, 18f);

    public int TileId { get; private set; } = -1;
    public int FirstValue { get; private set; }
    public int SecondValue { get; private set; }

    private void Reset()
    {
        FindImages();
    }

    private void Awake()
    {
        FindImages();
    }

    public bool SetTile(GameState state, int tileId, TileSpriteCatalog catalog, bool reverse = false)
    {
        FindImages();
        if (state == null || state.Tiles == null || tileId < 0 || tileId >= state.Tiles.GetLength(0)
            || catalog == null || upImage == null || downImage == null)
        {
            Debug.LogError("Configura TileView con los Image de upTile y downTile y un catalogo valido.", this);
            return false;
        }

        TileId = tileId;
        int firstSide = reverse ? 1 : 0;
        int secondSide = reverse ? 0 : 1;
        FirstValue = state.Tiles[tileId, firstSide];
        SecondValue = state.Tiles[tileId, secondSide];

        // Al invertir una ficha se intercambian sus imagenes; no se vuelven a elegir.
        ApplySprite(upImage, catalog.GetSprite(FirstValue, tileId, firstSide, state.VisualSeed));
        ApplySprite(downImage, catalog.GetSprite(SecondValue, tileId, secondSide, state.VisualSeed));
        return true;
    }

    private void FindImages()
    {
        if (upImage == null)
        {
            Transform child = transform.Find("upTile");
            if (child != null) upImage = child.GetComponent<Image>();
        }
        if (downImage == null)
        {
            Transform child = transform.Find("downTile");
            if (child != null) downImage = child.GetComponent<Image>();
        }
    }

    private void ApplySprite(Image image, Sprite sprite)
    {
        image.sprite = sprite;
        image.type = Image.Type.Simple;
        image.preserveAspect = true;
        // Los eventos de clic y arrastre siguen llegando al controlador del objeto padre.
        image.raycastTarget = tooltipPrefab != null;
        TileImageHover hover = image.GetComponent<TileImageHover>();
        if (tooltipPrefab != null)
        {
            if (hover == null) hover = image.gameObject.AddComponent<TileImageHover>();
            hover.Configure(image, tooltipPrefab, hoverDelay, tooltipOffsetPixels);
            hover.enabled = true;
        }
        else if (hover != null)
        {
            hover.Configure(image, null, hoverDelay, tooltipOffsetPixels);
            hover.enabled = false;
        }
    }
}
