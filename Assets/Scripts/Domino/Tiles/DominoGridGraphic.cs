using UnityEngine;
using UnityEngine.UI;

// Dibuja la cuadricula sin texturas ni objetos por celda.
public class DominoGridGraphic : MaskableGraphic
{
    private DominoBoardView board;

    public void Configure(DominoBoardView boardView, Color lineColor)
    {
        board = boardView;
        color = lineColor;
        raycastTarget = false;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper helper)
    {
        helper.Clear();
        if (board == null || board.CellSize <= 0f) return;
        Vector2Int size = board.DisplayGridSize;
        float cell = board.CellSize;
        Vector2 center = rectTransform.rect.center;
        Vector2 minimum = center - new Vector2(size.x, size.y) * cell * 0.5f;
        Vector2 maximum = center + new Vector2(size.x, size.y) * cell * 0.5f;
        for (int x = 0; x <= size.x; x++)
        {
            float position = minimum.x + x * cell;
            AddLine(helper, position - 0.5f, minimum.y, position + 0.5f, maximum.y);
        }
        for (int y = 0; y <= size.y; y++)
        {
            float position = minimum.y + y * cell;
            AddLine(helper, minimum.x, position - 0.5f, maximum.x, position + 0.5f);
        }
    }

    private void AddLine(VertexHelper helper, float left, float bottom, float right, float top)
    {
        int start = helper.currentVertCount;
        helper.AddVert(new Vector3(left, bottom, 0f), color, Vector4.zero);
        helper.AddVert(new Vector3(left, top, 0f), color, Vector4.zero);
        helper.AddVert(new Vector3(right, top, 0f), color, Vector4.zero);
        helper.AddVert(new Vector3(right, bottom, 0f), color, Vector4.zero);
        helper.AddTriangle(start, start + 1, start + 2);
        helper.AddTriangle(start + 2, start + 3, start);
    }
}
