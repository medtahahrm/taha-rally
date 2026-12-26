using System.Collections.Generic; using UnityEngine; using UnityEngine.UI;

// Draws a thick line through points: dials, the stage map and the co-driver's arrows.
[RequireComponent(typeof(CanvasRenderer))]
public class UiLine : MaskableGraphic
{
    public readonly List<Vector2> pts = new(); public float width = 6; public bool arrow;
    public void Set(IEnumerable<Vector2> p) { pts.Clear(); pts.AddRange(p); SetVerticesDirty(); }
    public void Arc(float r, float from, float to, int seg = 48) { pts.Clear(); int n = Mathf.Max(1, Mathf.CeilToInt(seg * Mathf.Abs(to - from) / 360f)); for (int i = 0; i <= n; i++) { float a = Mathf.Lerp(from, to, i / (float)n) * Mathf.Deg2Rad; pts.Add(new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * r); } SetVerticesDirty(); }
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear(); int n = pts.Count; if (n < 2) return; Color32 c = color, clear = new(c.r, c.g, c.b, 0); float w = width * .5f; const float soft = 1f;
        for (int i = 0; i < n; i++) { Vector2 d = (pts[Mathf.Min(n - 1, i + 1)] - pts[Mathf.Max(0, i - 1)]).normalized, s = new(-d.y, d.x); vh.AddVert(pts[i] - s * (w + soft), clear, Vector4.zero); vh.AddVert(pts[i] - s * w, c, Vector4.zero); vh.AddVert(pts[i] + s * w, c, Vector4.zero); vh.AddVert(pts[i] + s * (w + soft), clear, Vector4.zero); }
        for (int i = 0; i < n - 1; i++) for (int k = 0; k < 3; k++) { int a = i * 4 + k; vh.AddTriangle(a, a + 4, a + 1); vh.AddTriangle(a + 1, a + 4, a + 5); }
        if (arrow) { Vector2 e = pts[n - 1], d = (e - pts[n - 2]).normalized, s = new(-d.y, d.x); int b = vh.currentVertCount; vh.AddVert(e + d * width * 1.9f, c, Vector4.zero); vh.AddVert(e + s * width * 1.45f - d * width * .1f, c, Vector4.zero); vh.AddVert(e - s * width * 1.45f - d * width * .1f, c, Vector4.zero); vh.AddTriangle(b, b + 1, b + 2); }
    }
}
