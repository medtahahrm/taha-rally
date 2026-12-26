using System; using System.Collections.Generic; using System.IO; using System.Threading.Tasks;
using UnityEditor; using UnityEngine; using UnityEngine.Rendering;

// Procedural stand-in art: textures, trees, rocks and the car. Replace piece by piece with real assets.
public static class Art
{
    public const string Root = "Assets/Rally/Generated"; public static string Dir = Root; // each stage has its own folder in Root
    static float H(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1274126177); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xffffff) / 16777215f; } }
    // tileable value noise: u,v in 0..1, p cells per tile
    public static float Noise(float u, float v, int p, int s)
    {
        float x = u * p, y = v * p; int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y); float fx = x - xi, fy = y - yi; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        int x0 = ((xi % p) + p) % p, y0 = ((yi % p) + p) % p, x1 = (x0 + 1) % p, y1 = (y0 + 1) % p;
        float a = H(x0, y0, s), b = H(x1, y0, s), c = H(x0, y1, s), d = H(x1, y1, s); return a + (b - a) * fx + (c + (d - c) * fx - a - (b - a) * fx) * fy;
    }
    public static float Fbm(float u, float v, int p, int oct, int s) { float r = 0, a = 0.5f, t = 0; for (int i = 0; i < oct; i++) { r += Noise(u, v, p, s + i) * a; t += a; a *= 0.55f; p *= 2; } return r / t; }

    public static Texture2D SaveTex(string name, int size, Color[] px, bool normal = false, bool alpha = false, bool clamp = false)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false); t.SetPixels(px); string path = Dir + "/" + name + ".png"; File.WriteAllBytes(path, t.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(path); var im = (TextureImporter)AssetImporter.GetAtPath(path); im.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; im.anisoLevel = 8; im.maxTextureSize = 2048; im.wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        if (alpha) { im.alphaIsTransparency = true; im.mipMapsPreserveCoverage = true; im.alphaTestReferenceValue = 0.4f; } im.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static Color[] Fill(int n, Func<float, float, Color> f) { var px = new Color[n * n]; Parallel.For(0, n, y => { for (int x = 0; x < n; x++) px[y * n + x] = f((x + 0.5f) / n, (y + 0.5f) / n); }); return px; }
    static Color[] Normals(int n, float[] h, float k)
    {
        var px = new Color[n * n]; Parallel.For(0, n, y => { for (int x = 0; x < n; x++) { float dx = (h[y * n + (x + 1) % n] - h[y * n + (x + n - 1) % n]) * k, dy = (h[(y + 1) % n * n + x] - h[(y + n - 1) % n * n + x]) * k; float l = 1 / Mathf.Sqrt(dx * dx + dy * dy + 1); px[y * n + x] = new Color(-dx * l * 0.5f + 0.5f, -dy * l * 0.5f + 0.5f, l * 0.5f + 0.5f, 1); } }); return px;
    }
    static float Stones(float u, float v, int p, int s) // rounded pebbles: distance to the nearest jittered point
    {
        float x = u * p, y = v * p; int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y); float best = 9, h = 0;
        for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { int cx = ((xi + i) % p + p) % p, cy = ((yi + j) % p + p) % p; float px = xi + i + H(cx, cy, s), py = yi + j + H(cx, cy, s + 1), r = 0.25f + 0.45f * H(cx, cy, s + 2), d = Mathf.Sqrt((x - px) * (x - px) + (y - py) * (y - py)) / r; if (d < best) { best = d; h = r; } }
        return best < 1 ? Mathf.Sqrt(1 - best * best) * h : 0;
    }

    public static (Texture2D, Texture2D) Road()
    {
        const int n = 2048; var h = new float[n * n];
        float Rut(float u) { float a = Mathf.Abs(Mathf.Abs(u - 0.5f) - 0.115f); return Mathf.Clamp01(1 - a / 0.06f); }
        Parallel.For(0, n, y => { for (int x = 0; x < n; x++) { float u = (x + .5f) / n, v = (y + .5f) / n, rut = Rut(u + (Fbm(u, v, 3, 2, 91) - 0.5f) * 0.03f); h[y * n + x] = Mathf.Max(Stones(u, v, 170, 5) * (Noise(u, v, 60, 77) > 0.45f ? 0.8f : 0.3f), Stones(u, v, 340, 15) * 0.55f) * (1 - rut * 0.75f) + Fbm(u, v, 24, 4, 33) * 0.35f - rut * 0.25f; } });
        var px = Fill(n, (u, v) => {
            float rut = Rut(u + (Fbm(u, v, 3, 2, 91) - 0.5f) * 0.03f), s = h[Mathf.Min(n - 1, (int)(v * n)) * n + Mathf.Min(n - 1, (int)(u * n))], big = Fbm(u, v, 4, 5, 7), tint = Noise(u, v, 190, 44);
            Color c = Color.Lerp(new Color(0.36f, 0.31f, 0.25f), new Color(0.56f, 0.50f, 0.42f), big); c = Color.Lerp(c, new Color(0.60f, 0.57f, 0.52f), Mathf.Clamp01(s - 0.2f) * (0.4f + 0.6f * tint)); c = Color.Lerp(c, new Color(0.34f, 0.28f, 0.22f), rut * 0.55f);
            float edge = Mathf.Min(u, 1 - u), rag = (Fbm(u, v, 7, 7, 61) - 0.5f) * 0.10f + (Noise(u, v, 210, 62) - 0.5f) * 0.05f; c.a = Mathf.Clamp01((edge - 0.075f + rag) / 0.03f); return c; });
        return (SaveTex("road", n, px, false, true), SaveTex("road_n", n, Normals(n, h, 1.9f), true));
    }
    public static (Texture2D, Texture2D) Ground(string name, Color a, Color b, Color c, int seed, float bump)
    {
        const int n = 1024; var h = new float[n * n]; Parallel.For(0, n, y => { for (int x = 0; x < n; x++) h[y * n + x] = Fbm((x + .5f) / n, (y + .5f) / n, 16, 6, seed); });
        var px = Fill(n, (u, v) => { float f = Fbm(u, v, 5, 6, seed + 20), g = Noise(u, v, 256, seed + 9), k = Fbm(u, v, 40, 3, seed + 40); Color q = Color.Lerp(a, b, Mathf.SmoothStep(0, 1, (f - 0.3f) * 2.4f)); q = Color.Lerp(q, c, Mathf.Clamp01((k - 0.56f) * 5)); q *= 0.72f + 0.5f * g; q.a = 0; return q; });
        return (SaveTex(name, n, px), SaveTex(name + "_n", n, Normals(n, h, bump), true));
    }

    // ---------- foliage cards ----------
    static void Line(Color[] px, int n, Vector2 a, Vector2 b, float w0, float w1, Color c)
    {
        float len = (b - a).magnitude; int st = Mathf.Max(1, (int)(len * 1.5f)); for (int i = 0; i <= st; i++) { float t = i / (float)st, w = Mathf.Lerp(w0, w1, t); Vector2 p = Vector2.Lerp(a, b, t); int r = Mathf.CeilToInt(w); for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++) { if (x * x + y * y > w * w + 0.3f) continue; int X = (int)p.x + x, Y = (int)p.y + y; if (X >= 0 && Y >= 0 && X < n && Y < n) px[Y * n + X] = c; } }
    }
    static Color[] Blank(int n, Color c) { c.a = 0; var p = new Color[n * n]; Array.Fill(p, c); return p; }
    public static Texture2D Needles(string name, Color dark, Color light, float density, int seed)
    {
        const int n = 1024; var r = new System.Random(seed); float R() => (float)r.NextDouble(); var px = Blank(n, Color.Lerp(dark, light, 0.4f)); Color wood = new Color(0.20f, 0.14f, 0.09f, 1);
        void Twig(Vector2 a, Vector2 d, float len, float needle) { Vector2 s = new Vector2(-d.y, d.x); Line(px, n, a, a + d * len, 2.4f, 1f, wood); for (float t = 0; t < len; t += 2.6f / density) { Vector2 p = a + d * t; float k = needle * (1 - 0.55f * t / len) * (0.75f + 0.5f * R()); Color c = Color.Lerp(dark, light, R() * 0.6f + 0.4f * t / len); c.a = 1; Line(px, n, p, p + (d * 0.75f + s) * k, 1.5f, 0.6f, c); Line(px, n, p, p + (d * 0.75f - s) * k, 1.5f, 0.6f, c); } }
        for (int i = 0; i < 26; i++) { float t = 0.03f + 0.9f * i / 26f, w = Mathf.Sin(Mathf.Min(1, t * 2.4f + 0.25f) * 1.571f) * (1 - t * 0.82f); int sd = i % 2 * 2 - 1; Vector2 a = new Vector2(n * 0.5f, n * t); float an = Mathf.Deg2Rad * (38 + 14 * R()); Vector2 d = new Vector2(Mathf.Sin(an) * sd, Mathf.Cos(an)); float len = n * 0.60f * w; Twig(a, d, len, 26); for (int j = 1; j < 5; j++) { float q = j / 5f; float a2 = an + (j % 2 * 2 - 1) * 0.65f; Twig(a + d * len * q, new Vector2(Mathf.Sin(a2) * sd, Mathf.Cos(a2)), len * 0.36f * (1 - q * 0.5f), 20); } }
        Twig(new Vector2(n * 0.5f, 0), Vector2.up, n * 0.97f, 28); return SaveTex(name, n, px, false, true, true);
    }
    public static Texture2D Leaves(string name, Color dark, Color light, int count, float size, int seed)
    {
        const int n = 1024; var r = new System.Random(seed); float R() => (float)r.NextDouble(); var px = Blank(n, Color.Lerp(dark, light, 0.4f)); Color wood = new Color(0.22f, 0.17f, 0.13f, 1);
        for (int i = 0; i < 16; i++) { float a = R() * 6.283f; Line(px, n, new Vector2(n / 2f, n / 2f), new Vector2(n / 2f, n / 2f) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * n * 0.42f, 2.5f, 1, wood); }
        for (int i = 0; i < count; i++) { float a = R() * 6.283f, d = Mathf.Pow(R(), 0.6f) * n * 0.45f * (0.8f + 0.2f * Mathf.Sin(a * 5)); Vector2 p = new Vector2(n / 2f + Mathf.Cos(a) * d, n / 2f + Mathf.Sin(a) * d); float an = R() * 6.283f, L = size * (0.7f + 0.6f * R()); Vector2 u = new Vector2(Mathf.Cos(an), Mathf.Sin(an)); Color c = Color.Lerp(dark, light, R()); c.a = 1; Line(px, n, p - u * L, p, 0.6f, L * 0.5f, c); Line(px, n, p, p + u * L, L * 0.5f, 0.4f, c); }
        return SaveTex(name, n, px, false, true, true);
    }
    public static Texture2D GrassTex()
    {
        const int n = 512; var r = new System.Random(4); float R() => (float)r.NextDouble(); var px = Blank(n, new Color(0.24f, 0.30f, 0.10f));
        for (int i = 0; i < 130; i++) { float x = n * (0.08f + 0.84f * R()), h = n * (0.35f + 0.6f * R()), b = (R() - 0.5f) * n * 0.3f; Color c = Color.Lerp(new Color(0.16f, 0.23f, 0.06f), new Color(0.46f, 0.47f, 0.20f), R()); c.a = 1; Vector2 a = new Vector2(x, 0), m = new Vector2(x + b * 0.25f, h * 0.55f), e = new Vector2(x + b, h); Line(px, n, a, m, 3.4f, 2.4f, c * new Color(0.75f, 0.75f, 0.75f, 1)); Line(px, n, m, e, 2.4f, 0.5f, c); }
        return SaveTex("grass", n, px, false, true, true);
    }
    public static Texture2D Bark(string name, bool birch)
    {
        const int n = 512; return SaveTex(name, n, Fill(n, (u, v) => { float f = Fbm(u, v * 0.25f, 16, 5, 71); if (!birch) return Color.Lerp(new Color(0.15f, 0.11f, 0.08f), new Color(0.40f, 0.29f, 0.21f), f); float m = Noise(u, v, 4, 5) * 0.4f + Noise(u * 0.2f, v, 40, 8) * 0.6f; return m > 0.66f ? new Color(0.12f, 0.11f, 0.10f) : Color.Lerp(new Color(0.62f, 0.60f, 0.56f), new Color(0.86f, 0.85f, 0.81f), f); }));
    }
    public static Texture2D Puff()
    {
        const int n = 256; return SaveTex("puff", n, Fill(n, (u, v) => { float d = Mathf.Sqrt((u - .5f) * (u - .5f) + (v - .5f) * (v - .5f)) * 2, a = Mathf.Clamp01(1 - d); a = a * a * (0.45f + 1.0f * Fbm(u, v, 5, 5, 3)); return new Color(1, 1, 1, Mathf.Clamp01(a)); }), false, false, true);
    }

    // ---------- materials ----------
    public static Material Lit(string name, Color c, float smooth, float metal = 0, Texture2D tex = null, Texture2D nrm = null, bool clip = false, bool twoSided = false, float bump = 1)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name, enableInstancing = true }; m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal); if (tex) m.SetTexture("_BaseMap", tex);
        if (nrm) { m.SetTexture("_BumpMap", nrm); m.SetFloat("_BumpScale", bump); m.EnableKeyword("_NORMALMAP"); }
        if (clip) { m.SetFloat("_AlphaClip", 1); m.SetFloat("_Cutoff", 0.4f); m.EnableKeyword("_ALPHATEST_ON"); m.renderQueue = (int)RenderQueue.AlphaTest; m.SetOverrideTag("RenderType", "TransparentCutout"); }
        if (twoSided) { m.SetFloat("_Cull", 0); m.doubleSidedGI = true; } AssetDatabase.CreateAsset(m, Dir + "/" + name + ".mat"); return m;
    }

    // ---------- meshes ----------
    public class MB
    {
        public List<Vector3> v = new(), n = new(); public List<Vector2> uv = new(); public List<int>[] t; public MB(int subs) { t = new List<int>[subs]; for (int i = 0; i < subs; i++) t[i] = new(); }
        public int V(Vector3 p, Vector3 nn, Vector2 u) { v.Add(p); n.Add(nn); uv.Add(u); return v.Count - 1; }
        public void Quad(int s, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3? nn = null) { Vector3 q = nn ?? Vector3.Cross(b - a, c - a).normalized; int i = V(a, q, new(0, 0)); V(b, q, new(0, 1)); V(c, q, new(1, 1)); V(d, q, new(1, 0)); t[s].AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 }); }
        public void Box(int s, Vector3 c, Vector3 e, Quaternion? r = null)
        {
            var q = r ?? Quaternion.identity; Vector3 P(float x, float y, float z) => c + q * new Vector3(x * e.x, y * e.y, z * e.z) * 0.5f;
            Quad(s, P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1)); Quad(s, P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), P(-1, -1, 1)); Quad(s, P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), P(-1, -1, -1)); Quad(s, P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1)); Quad(s, P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1)); Quad(s, P(-1, -1, 1), P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1));
        }
        public void Tube(int s, Vector3 a, Vector3 b, float r0, float r1, int seg, float vRep)
        {
            Vector3 d = (b - a).normalized, x = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.forward : Vector3.up).normalized, y = Vector3.Cross(x, d); int i0 = v.Count;
            for (int i = 0; i <= seg; i++) { float an = i * 6.28318f / seg; Vector3 o = x * Mathf.Cos(an) + y * Mathf.Sin(an); V(a + o * r0, o, new(i / (float)seg, 0)); V(b + o * r1, o, new(i / (float)seg, vRep)); }
            for (int i = 0; i < seg; i++) { int k = i0 + i * 2; t[s].AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 }); }
        }
        public Mesh Save(string name) { foreach (var q in t) for (int i = 0; i < q.Count; i += 3) if (Vector3.Dot(Vector3.Cross(v[q[i + 1]] - v[q[i]], v[q[i + 2]] - v[q[i]]), n[q[i]] + n[q[i + 1]] + n[q[i + 2]]) < 0) (q[i + 1], q[i + 2]) = (q[i + 2], q[i + 1]); var m = new Mesh { name = name, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.subMeshCount = t.Length; for (int i = 0; i < t.Length; i++) m.SetTriangles(t[i], i); m.RecalculateBounds(); m.RecalculateTangents(); AssetDatabase.CreateAsset(m, Dir + "/" + name + ".asset"); return m; }
    }

    // a bent branch card: two segments, drooping outwards; normals point out from the crown for soft light
    static void Card(MB b, Vector3 root, Vector3 dir, float len, float width, float droop, Vector3 centre)
    {
        Vector3 side = Vector3.Cross(Vector3.up, dir).normalized * width * 0.5f, mid = root + dir * len * 0.5f + Vector3.down * droop * 0.25f, end = root + dir * len + Vector3.down * droop; Vector3[] c = { root, mid, end }; int i0 = b.v.Count;
        for (int i = 0; i < 3; i++) { Vector3 nn = ((c[i] - centre).normalized + Vector3.up * 0.7f).normalized; b.V(c[i] - side, nn, new(0, i * 0.5f)); b.V(c[i] + side, nn, new(1, i * 0.5f)); }
        for (int i = 0; i < 2; i++) { int k = i0 + i * 2; b.t[1].AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 }); }
    }
    static Mesh TreeMesh(string name, int kind, int seed, bool low)
    {
        var r = new System.Random(seed); float R() => (float)r.NextDouble(); var b = new MB(2); float h = kind == 0 ? 15 : kind == 1 ? 17 : 13;
        b.Tube(0, Vector3.down * 0.4f, Vector3.up * h * 0.97f, kind == 2 ? 0.15f : 0.21f, 0.02f, low ? 5 : 9, 7);
        if (kind == 0) { int rows = low ? 9 : 24; for (int i = 0; i < rows; i++) { float t = (i + R() * 0.4f) / rows, y = h * (0.07f + 0.91f * t), len = Mathf.Lerp(2.7f, 0.35f, Mathf.Pow(t, 0.9f)) * (0.85f + 0.3f * R()); int c = low ? 4 : 6; for (int j = 0; j < c; j++) { float a = (j + R() * 0.5f + i * 0.4f) * 6.283f / c; Vector3 d = new Vector3(Mathf.Cos(a), 0.12f, Mathf.Sin(a)); Card(b, Vector3.up * y, d, len, len * (low ? 1.5f : 0.95f), len * 0.38f, Vector3.up * (y - 0.6f)); } } }
        else if (kind == 1) { int n = low ? 16 : 52; for (int i = 0; i < n; i++) { float t = R(), y = h * (0.52f + 0.46f * t), a = R() * 6.283f, len = Mathf.Lerp(2.6f, 0.9f, t) * (0.7f + 0.5f * R()); Card(b, Vector3.up * y, new Vector3(Mathf.Cos(a), 0.35f, Mathf.Sin(a)), len, len * (low ? 1.5f : 1.05f), len * 0.2f, Vector3.up * h * 0.7f); } }
        else { int n = low ? 14 : 46; Vector3 ctr = Vector3.up * h * 0.62f; for (int i = 0; i < n; i++) { float a = R() * 6.283f, t = R(), y = h * (0.28f + 0.7f * t), rad = Mathf.Sin(Mathf.Clamp01(t * 0.85f + 0.15f) * 3.1416f) * 2.0f * Mathf.Sqrt(R()); Vector3 p = new Vector3(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * rad); float s = low ? 2.6f : 1.7f; Vector3 d = Quaternion.Euler(R() * 80 - 40, R() * 360, 0) * Vector3.forward; Card(b, p - d * s * 0.5f, d, s, s, 0.3f, ctr); } }
        return b.Save(name);
    }
    public static GameObject Tree(string name, int kind, int seed, Material bark, Material leaf)
    {
        var go = new GameObject(name); var lods = new LOD[2];
        for (int l = 0; l < 2; l++) { var c = new GameObject("LOD" + l); c.transform.SetParent(go.transform, false); c.AddComponent<MeshFilter>().sharedMesh = TreeMesh(name + "_" + l, kind, seed, l == 1); var mr = c.AddComponent<MeshRenderer>(); mr.sharedMaterials = new[] { bark, leaf }; lods[l] = new LOD(l == 0 ? 0.22f : 0.012f, new Renderer[] { mr }); }
        var g = go.AddComponent<LODGroup>(); g.SetLODs(lods); g.RecalculateBounds(); var col = go.AddComponent<CapsuleCollider>(); col.radius = 0.24f; col.height = 6; col.center = Vector3.up * 3; return Prefab(go, name);
    }
    public static GameObject Rock(string name, int seed, Material m)
    {
        var tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere); var src = tmp.GetComponent<MeshFilter>().sharedMesh; var v = src.vertices; UnityEngine.Object.DestroyImmediate(tmp);
        for (int i = 0; i < v.Length; i++) { Vector3 p = v[i].normalized; float k = 0.62f + 0.55f * Mathf.PerlinNoise(p.x * 1.3f + seed * 7.1f + 9, p.y * 1.3f + p.z * 1.7f + 20) + 0.12f * Mathf.PerlinNoise(p.x * 5 + 30, p.z * 5 + p.y * 4 + seed); v[i] = Vector3.Scale(p * k, new Vector3(0.7f, 0.5f, 0.6f)); }
        var mesh = new Mesh { name = name, vertices = v, uv = src.uv, triangles = src.triangles }; mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds(); AssetDatabase.CreateAsset(mesh, Dir + "/" + name + ".asset");
        var go = new GameObject(name); go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = m; var mc = go.AddComponent<MeshCollider>(); mc.convex = true; mc.sharedMesh = mesh; return Prefab(go, name);
    }
    public static GameObject Prefab(GameObject go, string name) { var p = PrefabUtility.SaveAsPrefabAsset(go, Dir + "/" + name + ".prefab"); UnityEngine.Object.DestroyImmediate(go); return p; }

    // ---------- stand-in rally hatchback ----------
    public static GameObject Car(out Transform[] mounts, out Transform[] visuals)
    {
        var paint = Lit("car_paint", new Color(0.03f, 0.13f, 0.42f), 0.86f, 0.35f); var white = Lit("car_white", new Color(0.86f, 0.86f, 0.84f), 0.8f, 0.05f); var glass = Lit("car_glass", new Color(0.015f, 0.02f, 0.025f), 0.95f, 0.2f); var black = Lit("car_black", new Color(0.025f, 0.025f, 0.028f), 0.35f);
        var lamp = Lit("car_lamp", new Color(0.9f, 0.92f, 0.95f), 0.95f, 0.4f); var tail = Lit("car_tail", new Color(0.55f, 0.01f, 0.01f), 0.9f); tail.EnableKeyword("_EMISSION"); tail.SetColor("_EmissionColor", new Color(0.5f, 0.012f, 0.008f)); var rubber = Lit("car_rubber", new Color(0.03f, 0.03f, 0.03f), 0.15f); var rim = Lit("car_rim", new Color(0.82f, 0.66f, 0.28f), 0.7f, 0.7f);
        var b = new MB(6); // paint, white, glass, black, lamp, tail
        // lower body: rings along z, rounded across
        float[,] s = { { 2.02f, .70f, .34f, .56f }, { 1.93f, .82f, .24f, .66f }, { 1.6f, .89f, .20f, .74f }, { 1.0f, .91f, .20f, .84f }, { .55f, .91f, .20f, .90f }, { -.6f, .91f, .20f, .92f }, { -1.3f, .91f, .20f, .95f }, { -1.75f, .88f, .24f, .95f }, { -1.92f, .80f, .32f, .88f } };
        int rings = s.GetLength(0), P = 13; var ring = new int[rings, P];
        for (int i = 0; i < rings; i++) { float z = s[i, 0], w = s[i, 1], lo = s[i, 2], hi = s[i, 3]; Vector2[] c = { new(-w * .86f, lo), new(-w * .97f, lo + .07f), new(-w, Mathf.Lerp(lo, hi, .42f)), new(-w * .99f, Mathf.Lerp(lo, hi, .72f)), new(-w * .95f, hi - .04f), new(-w * .86f, hi + .005f), new(0, hi + .035f), new(w * .86f, hi + .005f), new(w * .95f, hi - .04f), new(w * .99f, Mathf.Lerp(lo, hi, .72f)), new(w, Mathf.Lerp(lo, hi, .42f)), new(w * .97f, lo + .07f), new(w * .86f, lo) }; for (int j = 0; j < P; j++) ring[i, j] = b.V(new Vector3(c[j].x, c[j].y, z), Vector3.zero, new(j / 12f, i / 8f)); }
        for (int i = 0; i < rings - 1; i++) for (int j = 0; j < P - 1; j++) b.t[0].AddRange(new[] { ring[i, j], ring[i, j + 1], ring[i + 1, j], ring[i, j + 1], ring[i + 1, j + 1], ring[i + 1, j] });
        for (int j = 1; j < P - 1; j++) { b.t[0].AddRange(new[] { ring[0, 0], ring[0, j + 1], ring[0, j] }); b.t[0].AddRange(new[] { ring[rings - 1, 0], ring[rings - 1, j], ring[rings - 1, j + 1] }); }
        var acc = new Vector3[b.v.Count]; for (int i = 0; i < b.t[0].Count; i += 3) { int x = b.t[0][i], y = b.t[0][i + 1], z = b.t[0][i + 2]; Vector3 q = Vector3.Cross(b.v[y] - b.v[x], b.v[z] - b.v[x]); acc[x] += q; acc[y] += q; acc[z] += q; } for (int i = 0; i < acc.Length; i++) b.n[i] = acc[i].normalized;
        // cabin
        Vector3 a0 = new(.76f, .90f, .78f), a1 = new(.60f, 1.36f, .08f), a2 = new(.60f, 1.37f, -1.12f), a3 = new(.76f, .95f, -1.78f); Vector3 M(Vector3 p) => new(-p.x, p.y, p.z);
        b.Quad(2, a0, a1, M(a1), M(a0)); b.Quad(2, M(a3), M(a2), a2, a3); b.Quad(2, a3, a2, a1, a0); b.Quad(2, M(a0), M(a1), M(a2), M(a3)); b.Quad(1, a1 + Vector3.up * .012f, a2 + Vector3.up * .012f, M(a2) + Vector3.up * .012f, M(a1) + Vector3.up * .012f);
        void Pillar(Vector3 p, Vector3 q, float w, int m) { Vector3 d = q - p; b.Box(m, (p + q) / 2, new Vector3(w, w, d.magnitude + .02f), Quaternion.LookRotation(d)); }
        foreach (int k in new[] { 1, -1 })
        {
            Vector3 K(Vector3 p) => new(p.x * k, p.y, p.z); Pillar(K(a0), K(a1), .06f, 0); Pillar(K(a1), K(a2), .055f, 1); Pillar(K(a2), K(a3), .1f, 0); Pillar(K(new(.77f, .92f, -.42f)), K(new(.605f, 1.36f, -.42f)), .07f, 3);
            b.Box(4, new(.60f * k, .60f, 1.93f), new(.36f, .13f, .10f), Quaternion.Euler(-14, 12 * k, 0)); b.Box(5, new(.68f * k, .78f, -1.86f), new(.22f, .22f, .09f), Quaternion.Euler(8, -8 * k, 0)); b.Box(0, new(.97f * k, .99f, .52f), new(.17f, .12f, .10f)); b.Box(3, new(.90f * k, .24f, 0), new(.08f, .10f, 1.75f)); b.Box(1, new(.915f * k, .52f, -.1f), new(.012f, .16f, 1.6f)); b.Box(1, new(.40f * k, .80f, 1.35f), new(.16f, .012f, .86f), Quaternion.Euler(5.5f, 0, 0));
            b.Box(3, new(.68f * k, 1.28f, -1.76f), new(.03f, .30f, .26f)); foreach (float z in new[] { 1.28f, -1.27f }) { for (int i = 0; i < 9; i++) { float an = Mathf.PI * (i + .5f) / 9; b.Box(0, new(.90f * k, .33f + Mathf.Sin(an) * .40f, z + Mathf.Cos(an) * .40f), new(.12f, .05f, .16f), Quaternion.Euler(-(an * Mathf.Rad2Deg - 90), 0, 0)); } for (int i = 0; i < 16; i++) { float p0 = Mathf.PI * i / 16, p1 = Mathf.PI * (i + 1) / 16; Vector3 o = new(.925f * k, .33f, z), u0 = o + new Vector3(0, Mathf.Sin(p0), Mathf.Cos(p0)) * .385f, u1 = o + new Vector3(0, Mathf.Sin(p1), Mathf.Cos(p1)) * .385f; int q = b.V(o, Vector3.right * k, default); b.V(u0, Vector3.right * k, default); b.V(u1, Vector3.right * k, default); b.t[3].AddRange(k > 0 ? new[] { q, q + 2, q + 1 } : new[] { q, q + 1, q + 2 }); } b.Box(3, new(.86f * k, .20f, z - .45f), new(.26f, .30f, .015f)); }
        }
        b.Box(3, new(0, .37f, 1.99f), new(1.2f, .15f, .10f)); b.Box(3, new(0, .57f, 2.0f), new(.72f, .09f, .06f)); b.Box(3, new(0, .24f, 1.9f), new(1.62f, .05f, .30f)); b.Box(3, new(0, .33f, -1.90f), new(1.4f, .17f, .10f)); b.Box(1, new(0, 1.44f, -1.78f), new(1.42f, .03f, .30f), Quaternion.Euler(-7, 0, 0)); b.Box(3, new(0, 1.43f, -.35f), new(.42f, .10f, .46f)); b.Box(3, new(0, .905f, 1.1f), new(.46f, .04f, .30f), Quaternion.Euler(5, 0, 0)); for (int i = 0; i < 4; i++) b.Tube(4, new(-.42f + .28f * i, .66f, 1.98f), new(-.42f + .28f * i, .66f, 2.07f), .10f, .10f, 14, 1); for (int i = 0; i < 4; i++) { Vector3 o = new(-.42f + .28f * i, .66f, 2.07f); for (int j = 0; j < 14; j++) { float p0 = j * 6.2832f / 14, p1 = (j + 1) * 6.2832f / 14; int q = b.V(o, Vector3.forward, default); b.V(o + new Vector3(Mathf.Cos(p0), Mathf.Sin(p0)) * .10f, Vector3.forward, default); b.V(o + new Vector3(Mathf.Cos(p1), Mathf.Sin(p1)) * .10f, Vector3.forward, default); b.t[4].AddRange(new[] { q, q + 1, q + 2 }); } } b.Tube(3, new(.45f, .27f, -1.8f), new(.45f, .27f, -2.0f), .05f, .05f, 10, 1);
        var go = new GameObject("RallyCar"); var body = new GameObject("Body"); body.transform.SetParent(go.transform, false); body.AddComponent<MeshFilter>().sharedMesh = b.Save("car_body"); body.AddComponent<MeshRenderer>().sharedMaterials = new[] { paint, white, glass, black, lamp, tail };
        var wb = new MB(2); float rad = .33f, hw = .115f; float[,] prof = { { -hw, .21f }, { -hw, .29f }, { -hw * .8f, rad }, { hw * .8f, rad }, { hw, .29f }, { hw, .21f } };
        for (int p = 0; p < 5; p++) wb.Tube(0, new(prof[p, 0], 0, 0), new(prof[p + 1, 0] + 0.0001f * (prof[p, 0] == prof[p + 1, 0] ? 1 : 0), 0, 0), prof[p, 1], prof[p + 1, 1], 28, 1);
        for (int i = 0; i < 28; i++) { float an = i * 6.2832f / 28; wb.Box(0, new(0, Mathf.Sin(an) * rad, Mathf.Cos(an) * rad), new(.19f, .022f, .035f), Quaternion.Euler(-an * Mathf.Rad2Deg + 90, 0, 0)); } wb.Tube(1, new(-hw * .95f, 0, 0), new(hw * .95f, 0, 0), .21f, .21f, 28, 1); for (int i = 0; i < 7; i++) foreach (int k in new[] { 1, -1 }) wb.Box(1, Quaternion.Euler(i * 360f / 7, 0, 0) * new Vector3(hw * .6f * k, .11f, 0), new(.03f, .20f, .05f), Quaternion.Euler(i * 360f / 7, 0, 0)); wb.Tube(1, new(-hw * .8f, 0, 0), new(hw * .8f, 0, 0), .05f, .05f, 12, 1); var wm = wb.Save("car_wheel");
        mounts = new Transform[4]; visuals = new Transform[4]; for (int i = 0; i < 4; i++) { Vector3 at = new(i % 2 == 0 ? -.80f : .80f, .52f, i < 2 ? 1.28f : -1.27f); var mo = new GameObject("Mount" + i).transform; mo.SetParent(go.transform, false); mo.localPosition = at; var vi = new GameObject("Wheel" + i).transform; vi.SetParent(go.transform, false); vi.localPosition = at + Vector3.down * .16f; vi.gameObject.AddComponent<MeshFilter>().sharedMesh = wm; vi.gameObject.AddComponent<MeshRenderer>().sharedMaterials = new[] { rubber, rim }; mounts[i] = mo; visuals[i] = vi; }
        var c1 = go.AddComponent<BoxCollider>(); c1.center = new(0, .60f, 0); c1.size = new(1.74f, .52f, 3.9f); var c2 = go.AddComponent<BoxCollider>(); c2.center = new(0, 1.12f, -.5f); c2.size = new(1.25f, .5f, 1.7f); var pm = new PhysicsMaterial("car") { dynamicFriction = .25f, staticFriction = .25f, bounciness = .1f, frictionCombine = PhysicsMaterialCombine.Minimum }; AssetDatabase.CreateAsset(pm, Dir + "/car_physics.physicMaterial"); c1.sharedMaterial = c2.sharedMaterial = pm;
        foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.layer = 2; return go;
    }
}
