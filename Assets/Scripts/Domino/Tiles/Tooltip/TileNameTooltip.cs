using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
public class TileNameTooltip : MonoBehaviour
{
    [SerializeField] private TMP_Text label;
    [Tooltip("Margen a cada lado del texto, en pixeles de referencia del Canvas.")]
    [Min(0f)] [SerializeField] private float horizontalPadding = 12f;
    [Min(0f)] [SerializeField] private float minimumWidth = 40f;
    private RectTransform rect;
    private readonly Vector3[] corners = new Vector3[4];

    private void Awake()
    {
        rect = (RectTransform)transform;
        if (label == null) label = GetComponentInChildren<TMP_Text>(true);
        CanvasGroup group = GetComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;
        foreach (Graphic graphic in GetComponentsInChildren<Graphic>(true))
            graphic.raycastTarget = false;
    }

    public bool SetName(string imageName)
    {
        if (label == null)
        {
            Debug.LogError("Asigna un texto TextMeshPro al prefab de la etiqueta.", this);
            return false;
        }

        label.richText = false;
        label.enableAutoSizing = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.text = imageName;
        rect.localRotation = Quaternion.identity;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.SetAsLastSibling();
        ResizeToText();
        LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
        return true;
    }

    private void ResizeToText()
    {
        float padding = Mathf.Max(0f, horizontalPadding);
        RectTransform textRect = label.rectTransform;
        float extraWidth = padding * 2f;
        if (textRect == rect)
        {
            // TextMeshPro incluye sus margenes al calcular el ancho preferido.
            Vector4 margin = label.margin;
            margin.x = margin.z = padding;
            label.margin = margin;
            extraWidth = 0f;
        }
        else if (textRect.parent == rect)
        {
            // El texto acompana el ancho del fondo sin cambiar la altura elegida en el prefab.
            Vector2 anchorMin = textRect.anchorMin;
            Vector2 anchorMax = textRect.anchorMax;
            anchorMin.x = 0f;
            anchorMax.x = 1f;
            textRect.anchorMin = anchorMin;
            textRect.anchorMax = anchorMax;
            Vector2 offsetMin = textRect.offsetMin;
            Vector2 offsetMax = textRect.offsetMax;
            offsetMin.x = padding;
            offsetMax.x = -padding;
            textRect.offsetMin = offsetMin;
            textRect.offsetMax = offsetMax;
        }

        float width = label.GetPreferredValues(label.text).x + extraWidth;
        rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
            Mathf.Max(minimumWidth, Mathf.Ceil(width)));
    }

    public void FollowPointer(Vector2 screenPosition, Camera eventCamera, Vector2 offset)
    {
        RectTransform canvasRect = rect.parent as RectTransform;
        if (canvasRect == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect, screenPosition, eventCamera, out Vector2 localPosition)) return;

        rect.localPosition = new Vector3(localPosition.x + offset.x, localPosition.y + offset.y, 0f);
        rect.GetWorldCorners(corners);
        Vector2 minimum = canvasRect.InverseTransformPoint(corners[0]);
        Vector2 maximum = minimum;
        for (int i = 1; i < corners.Length; i++)
        {
            Vector2 point = canvasRect.InverseTransformPoint(corners[i]);
            minimum = Vector2.Min(minimum, point);
            maximum = Vector2.Max(maximum, point);
        }

        // Evita que la etiqueta salga de la pantalla al pasar sobre fichas cerca de un borde.
        Rect area = canvasRect.rect;
        float x = minimum.x < area.xMin ? area.xMin - minimum.x
            : maximum.x > area.xMax ? area.xMax - maximum.x : 0f;
        float y = minimum.y < area.yMin ? area.yMin - minimum.y
            : maximum.y > area.yMax ? area.yMax - maximum.y : 0f;
        rect.localPosition += new Vector3(x, y, 0f);
    }
}
