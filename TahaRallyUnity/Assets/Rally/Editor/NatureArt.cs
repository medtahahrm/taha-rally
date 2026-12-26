using System; using System.IO; using System.Linq; using System.Threading.Tasks;
using UnityEditor; using UnityEngine;

// Turns the Poly Haven photos and scans in Assets/Rally/Nature into the game's ground, rocks and plants.
public static class NatureArt
{
    const string Src = "Assets/Rally/Nature/";
    class Img { public int n; public Color32[] px; public Color At(float u, float v) { int x = (int)((u - Mathf.Floor(u)) * n) % n, y = (int)((v - Mathf.Floor(v)) * n) % n; return px[y * n + x]; } }
    static Img Load(string f) { var t = new Texture2D(2, 2, TextureFormat.RGBA32, false); t.LoadImage(File.ReadAllBytes(Src + f)); var i = new Img { n = t.width, px = t.GetPixels32() }; UnityEngine.Object.DestroyImmediate(t); return i; }
    static float Lum(Color c) => c.r * .30f + c.g * .59f + c.b * .11f;
    static Color Grade(Color c, float sat, Color tint) { float l = Lum(c); return new Color((l + (c.r - l) * sat) * tint.r, (l + (c.g - l) * sat) * tint.g, (l + (c.b - l) * sat) * tint.b, 1); }

    public static Texture2D Tex(string file, bool normal, bool cutout = false)
    {
        string p = Src + file; AssetDatabase.ImportAsset(p); var im = (TextureImporter)AssetImporter.GetAtPath(p); im.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; im.anisoLevel = 8; im.maxTextureSize = 2048;
        if (cutout) { im.alphaIsTransparency = true; im.mipMapsPreserveCoverage = true; im.alphaTestReferenceValue = .4f; im.wrapMode = TextureWrapMode.Clamp; } im.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
    }
    static Texture2D Save(string name, int n, Color[] px, bool normal, bool alpha = false)
    {
        var t = Art.SaveTex(name, n, px, normal, alpha); if (n <= 2048) return t; string p = AssetDatabase.GetAssetPath(t); var im = (TextureImporter)AssetImporter.GetAtPath(p); im.maxTextureSize = n; im.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
    }

    // 9.4 m square: packed gravel in the wheel tracks, loose stones between them and at the edges
    public static (Texture2D, Texture2D) Road()
    {
        const int n = 4096; var g = Load("gravel_road_Diffuse.jpg"); var gn = Load("gravel_road_nor_gl.jpg"); var s = Load("forest_ground_04_Diffuse.jpg"); var sn = Load("forest_ground_04_nor_gl.jpg"); var px = new Color[n * n]; var nm = new Color[n * n];
        Parallel.For(0, n, y => { for (int x = 0; x < n; x++) {
            float u = (x + .5f) / n, v = (y + .5f) / n, wob = (Art.Fbm(u, v, 3, 2, 91) - .5f) * .03f, a = Mathf.Abs(Mathf.Abs(u + wob - .5f) - .115f), rut = Mathf.Clamp01(1.25f - a / .06f), big = Art.Fbm(u, v, 4, 5, 7);
            float loose = Mathf.Clamp01((1 - rut) * (.35f + 1.5f * (big - .35f)) + Mathf.SmoothStep(0, 1, (Mathf.Abs(u - .5f) - .27f) / .10f) * .8f); loose = Mathf.SmoothStep(0, 1, loose);
            Color packed = Grade(g.At(u * 4, v * 4), .34f, new Color(1.30f, 1.31f, 1.29f)), stones = Grade(s.At(u * 3, v * 3), .65f, new Color(1.18f, 1.17f, 1.13f)); Color c = Color.Lerp(packed, stones, loose) * (.86f + .30f * big); c = Color.Lerp(c, c * new Color(.80f, .76f, .72f), rut * .55f);
            float edge = Mathf.Min(u, 1 - u), rag = (Art.Fbm(u, v, 7, 7, 61) - .5f) * .10f + (Art.Noise(u, v, 210, 62) - .5f) * .05f; c.a = Mathf.Clamp01((edge - .075f + rag) / .03f); px[y * n + x] = c;
            Color m = Color.Lerp(gn.At(u * 4, v * 4), sn.At(u * 3, v * 3), loose); m.a = 1; nm[y * n + x] = m; } });
        return (Save("road", n, px, false, true), Save("road_n", n, nm, true));
    }

    // ---------- winter ----------
    static Color Bump(float[] h, int n, int x, int y, float k) { float dx = (h[y * n + (x + 1) % n] - h[y * n + (x + n - 1) % n]) * k, dy = (h[(y + 1) % n * n + x] - h[(y + n - 1) % n * n + x]) * k; var v = new Vector3(-dx, -dy, 1).normalized; return new Color(v.x * .5f + .5f, v.y * .5f + .5f, v.z * .5f + .5f, 1); }
    // packed snow with two polished ice tracks; the third picture holds the shine
    public static (Texture2D, Texture2D, Texture2D) IceRoad()
    {
        const int n = 2048; var px = new Color[n * n]; var sh = new Color[n * n]; var h = new float[n * n]; var nm = new Color[n * n];
        Parallel.For(0, n, y => { for (int x = 0; x < n; x++) {
            float u = (x + .5f) / n, v = (y + .5f) / n, wob = (Art.Fbm(u, v, 3, 2, 91) - .5f) * .035f, a = Mathf.Abs(Mathf.Abs(u + wob - .5f) - .115f), rut = Mathf.Clamp01(1.3f - a / .058f), big = Art.Fbm(u, v, 4, 5, 7), fine = Art.Fbm(u, v, 48, 4, 13), grain = Art.Noise(u, v, 700, 5), line = Art.Fbm(u * 1f, v, 90, 2, 19);
            float ice = Mathf.SmoothStep(0, 1, rut * (.35f + 1.3f * big)), loose = Mathf.SmoothStep(0, 1, Mathf.Clamp01((1 - rut) * (fine * 1.9f - .55f) + Mathf.SmoothStep(0, 1, (Mathf.Abs(u - .5f) - .28f) / .10f)));
            Color c = Color.Lerp(new Color(.60f, .66f, .73f), new Color(.36f, .45f, .54f), ice * .8f) * (.86f + .28f * big); c = Color.Lerp(c, new Color(.80f, .85f, .91f), loose * .85f) * (.95f + .08f * grain); float dirt = Mathf.Clamp01((line - .60f) * 4) * (1 - loose) * .22f; c = Color.Lerp(c, new Color(.30f, .27f, .24f), dirt);
            float edge = Mathf.Min(u, 1 - u), rag = (Art.Fbm(u, v, 7, 7, 61) - .5f) * .10f; c.a = Mathf.Clamp01((edge - .065f + rag) / .04f); px[y * n + x] = c;
            sh[y * n + x] = new Color(0, 0, 0, Mathf.Lerp(Mathf.Lerp(.42f, .86f, ice), .14f, loose)); h[y * n + x] = (fine * .7f + grain * .10f) * (1 - ice * .85f) + loose * .5f + big * .4f; } });
        Parallel.For(0, n, y => { for (int x = 0; x < n; x++) nm[y * n + x] = Bump(h, n, x, y, 5.5f); });
        return (Save("road", n, px, false, true), Save("road_n", n, nm, true), Save("road_s", n, sh, false, true));
    }
    // rough 0 = smooth deep snow, 1 = lumps thrown up by the plough; litter = forest floor showing through
    public static (Texture2D, Texture2D) SnowGround(string name, float rough, float litter)
    {
        const int n = 2048; var f = Load("forest_floor_Diffuse.jpg"); var px = new Color[n * n]; var h = new float[n * n]; var nm = new Color[n * n];
        Parallel.For(0, n, y => { for (int x = 0; x < n; x++) {
            float u = (x + .5f) / n, v = (y + .5f) / n, big = Art.Fbm(u, v, 3, 5, 31), lump = Art.Fbm(u, v, 22, 5, 37), grain = Art.Noise(u, v, 900, 41), show = litter * Mathf.SmoothStep(0, 1, (Art.Fbm(u, v, 9, 5, 53) - .57f) * 7);
            Color c = Color.Lerp(new Color(.72f, .78f, .86f), new Color(.88f, .91f, .95f), big * .6f + lump * .5f) * (.965f + .05f * grain); c = Color.Lerp(c, c * new Color(.90f, .89f, .87f), rough * (1 - lump)); Color l = Grade(f.At(u * 2, v * 2), .6f, new Color(.62f, .56f, .50f)); c = Color.Lerp(c, l, show * .85f); c.a = 0; px[y * n + x] = c;
            h[y * n + x] = big * .9f + lump * (.25f + 1.1f * rough) + grain * .03f - show * .35f; } });
        Parallel.For(0, n, y => { for (int x = 0; x < n; x++) nm[y * n + x] = Bump(h, n, x, y, 6); });
        return (Save(name, n, px, false), Save(name + "_n", n, nm, true));
    }
    // red wooden cottage with snow on the roof and light in the windows
    public static GameObject Cottage(string name, Color wall)
    {
        var b = new Art.MB(5); const float W = 8.4f, D = 5.8f, H = 2.9f, R = 2.5f; b.Box(3, new(0, .1f, 0), new(W + .15f, .9f, D + .15f)); b.Box(0, new(0, H / 2 + .4f, 0), new(W, H, D)); float e = H + .4f;
        foreach (int s in new[] { -1, 1 }) { Vector3 a = new(s * W / 2, e, -D / 2), c = new(s * W / 2, e, D / 2), t = new(s * W / 2, e + R, 0); int i = b.V(a, Vector3.right * s, new(0, 0)); b.V(t, Vector3.right * s, new(.5f, .5f)); b.V(c, Vector3.right * s, new(1, 0)); b.t[0].AddRange(new[] { i, i + 1, i + 2 }); }
        float ang = Mathf.Atan2(R, D / 2) * Mathf.Rad2Deg, len = Mathf.Sqrt(R * R + D * D / 4) + .7f; foreach (int s in new[] { -1, 1 }) { var q = Quaternion.Euler(s * ang, 0, 0); Vector3 mid = new Vector3(0, e + R / 2, s * D / 4) + q * new Vector3(0, 0, s * .3f); b.Box(3, mid + q * Vector3.up * .06f, new(W + .9f, .12f, len), q); b.Box(2, mid + q * Vector3.up * .27f, new(W + 1.05f, .34f, len + .1f), q); }
        foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) b.Box(1, new(x * W / 2, H / 2 + .4f, z * D / 2), new(.24f, H, .24f)); foreach (int z in new[] { -1, 1 }) b.Box(1, new(0, e - .06f, z * (D / 2 + .02f)), new(W, .18f, .08f));
        void Window(Vector3 at, Vector3 size, bool side) { b.Box(1, at, size + (side ? new Vector3(0, .26f, .26f) : new Vector3(.26f, .26f, 0))); Vector3 off = side ? new(Mathf.Sign(at.x) * .03f, 0, 0) : new(0, 0, Mathf.Sign(at.z) * .03f); b.Box(4, at + off, size); b.Box(1, at + off * 1.7f, side ? new(size.x, size.y, .07f) : new(.07f, size.y, size.z)); b.Box(1, at + off * 1.7f, side ? new(size.x, .07f, size.z) : new(size.x, .07f, size.z)); }
        foreach (int z in new[] { -1, 1 }) foreach (float x in new[] { -2.7f, 2.7f }) Window(new(x, 2.0f, z * (D / 2 + .02f)), new(1.05f, 1.15f, .08f), false); foreach (int x in new[] { -1, 1 }) Window(new(x * (W / 2 + .02f), 2.0f, 0), new(.08f, 1.15f, 1.05f), true);
        b.Box(1, new(0, 1.45f, D / 2 + .02f), new(1.15f, 2.15f, .10f)); b.Box(3, new(0, 1.42f, D / 2 + .05f), new(.95f, 2.0f, .10f)); b.Box(3, new(0, .25f, D / 2 + .6f), new(1.8f, .3f, 1.1f)); b.Box(3, new(1.9f, e + R + .1f, .5f), new(.65f, 1.3f, .65f)); b.Box(2, new(1.9f, e + R + .82f, .5f), new(.75f, .16f, .75f));
        var glass = Art.Lit(name + "_glass", new Color(.10f, .09f, .07f), .9f); glass.EnableKeyword("_EMISSION"); glass.SetColor("_EmissionColor", new Color(1.5f, .85f, .34f)); glass.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        var go = new GameObject(name); go.AddComponent<MeshFilter>().sharedMesh = b.Save(name); go.AddComponent<MeshRenderer>().sharedMaterials = new[] { Art.Lit(name + "_wall", wall, .15f), Art.Lit(name + "_trim", new Color(.82f, .82f, .78f), .2f), Art.Lit(name + "_snow", new Color(.86f, .90f, .95f), .2f), Art.Lit(name + "_dark", new Color(.16f, .14f, .13f), .2f), glass };
        var bc = go.AddComponent<BoxCollider>(); bc.center = new(0, 1.9f, 0); bc.size = new(W, 3.8f, D); return Art.Prefab(go, name);
    }

    public enum Kind { Moss, Litter, Verge }
    public static (Texture2D, Texture2D) Ground(string name, Kind kind)
    {
        const int n = 2048; var f = Load("forest_floor_Diffuse.jpg"); var fn = Load("forest_floor_nor_gl.jpg"); var s = Load("forest_ground_04_Diffuse.jpg"); var sn = Load("forest_ground_04_nor_gl.jpg"); var px = new Color[n * n]; var nm = new Color[n * n];
        Parallel.For(0, n, y => { for (int x = 0; x < n; x++) {
            float u = (x + .5f) / n, v = (y + .5f) / n, big = Art.Fbm(u, v, 4, 5, 31), mid = Art.Fbm(u, v, 18, 4, 37), fine = Art.Noise(u, v, 512, 41); Color leaf = f.At(u * 2, v * 2), stone = s.At(u * 2, v * 2), c, m;
            if (kind == Kind.Verge) { float green = Mathf.SmoothStep(0, 1, (mid - .42f) * 5); Color moss = Color.Lerp(new Color(.25f, .28f, .11f), new Color(.40f, .40f, .18f), fine) * (.55f + 1.1f * Lum(stone)); c = Color.Lerp(Grade(stone, .9f, new Color(.95f, .92f, .86f)), moss, green * .85f); m = sn.At(u * 2, v * 2); }
            else { Color dark = Grade(leaf, .62f, new Color(.60f, .55f, .48f)); float green = Mathf.SmoothStep(0, 1, (kind == Kind.Moss ? big * .5f + mid * .5f - .34f : mid - .56f) * 5); Color moss = Color.Lerp(new Color(.17f, .22f, .06f), new Color(.34f, .38f, .13f), fine * .6f + mid * .4f) * (.60f + .75f * Lum(leaf)); c = Color.Lerp(dark, moss, green * .92f); m = fn.At(u * 2, v * 2); }
            c.a = 0; px[y * n + x] = c; m.a = 1; nm[y * n + x] = m; } });
        return (Save(name, n, px, false), Save(name + "_n", n, nm, true));
    }

    static Mesh Part(string name) { var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(Src + "nature.fbx"); var mf = fbx.GetComponentsInChildren<MeshFilter>().FirstOrDefault(q => q.name == name) ?? throw new Exception("RALLY nature.fbx has no " + name); if (Quaternion.Angle(mf.transform.rotation, Quaternion.identity) > .1f || (mf.transform.lossyScale - Vector3.one).magnitude > .001f) throw new Exception("RALLY rotated model " + name); return mf.sharedMesh; }
    static GameObject Solid(string name, Material m, float cull)
    {
        var go = new GameObject(name); var lods = new LOD[2]; for (int l = 0; l < 2; l++) { var c = new GameObject("LOD" + l); c.transform.SetParent(go.transform, false); c.AddComponent<MeshFilter>().sharedMesh = Part(name + "_" + l); var r = c.AddComponent<MeshRenderer>(); r.sharedMaterial = m; lods[l] = new LOD(l == 0 ? .12f : cull, new Renderer[] { r }); }
        var g = go.AddComponent<LODGroup>(); g.SetLODs(lods); g.RecalculateBounds(); var mc = go.AddComponent<MeshCollider>(); mc.convex = true; mc.sharedMesh = Part(name + "_1"); return Art.Prefab(go, name);
    }
    public static (GameObject[] big, GameObject[] small, GameObject stump) Rocks()
    {
        AssetDatabase.ImportAsset(Src + "nature.fbx"); var a = Art.Lit("rock_1", new Color(1.08f, 1.22f, 1.42f), .15f, 0, Tex("rock_moss_set_01_diff_1k.jpg", false), Tex("rock_moss_set_01_nor_gl_1k.jpg", true)); var b = Art.Lit("rock_2", new Color(1.08f, 1.22f, 1.42f), .15f, 0, Tex("rock_moss_set_02_diff_1k.jpg", false), Tex("rock_moss_set_02_nor_gl_1k.jpg", true)); if (Birches.Snow > 0) { Birches.Windy(a, 0); Birches.Windy(b, 0); } var s = Art.Lit("stump_mat", Color.white, .1f, 0, Tex("tree_stump_02_diff_1k.jpg", false), Tex("tree_stump_02_nor_gl_1k.jpg", true));
        if (Birches.Snow > 0) Birches.Windy(s, 0); return (new[] { "rock01", "rock03", "rock04", "rock05" }.Select(q => Solid(q, a, .01f)).ToArray(), new[] { "rock08", "rock09", "rock11", "rock12" }.Select(q => Solid(q, b, .012f)).ToArray(), Solid("stump", s, .015f));
    }
    public static GameObject[] Ferns()
    {
        var m = Art.Lit("fern_mat", Color.white, .12f, 0, Tex("fern.png", false, true), Tex("fern_02_nor_gl_1k.jpg", true), true, true); Birches.Windy(m, .05f, .03f); return new[] { "fern_a", "fern_d" }.Select(q => { var go = new GameObject(q); go.AddComponent<MeshFilter>().sharedMesh = Part(q + "_0"); go.AddComponent<MeshRenderer>().sharedMaterial = m; return Art.Prefab(go, q); }).ToArray();
    }
    public static Material Grass() => Birches.Windy(Art.Lit("grass_mat", Birches.Snow > 0 ? new Color(1.5f, 1.05f, .85f) : Color.white, .08f, 0, Tex("grass_card.png", false, true), null, true, true), .06f, .10f);
}
