using UnityEngine;
using UnityEngine.UI;

namespace Project.UI
{
    // adds a quad to a UI mesh
    public static class UiMesh
    {
        public static void AddQuad(VertexHelper vh, Vector2 bottomLeft, Vector2 topLeft, Vector2 topRight, Vector2 bottomRight, Color32 color)
        {
            int start = vh.currentVertCount;
            vh.AddVert(bottomLeft, color, new Vector2(0f, 0f));
            vh.AddVert(topLeft, color, new Vector2(0f, 1f));
            vh.AddVert(topRight, color, new Vector2(1f, 1f));
            vh.AddVert(bottomRight, color, new Vector2(1f, 0f));
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start + 2, start + 3, start);
        }
    }
}
