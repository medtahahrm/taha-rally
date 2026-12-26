using System; using UnityEditor; using UnityEngine;

// Spruces and pines made of branch cards rendered from Poly Haven tree scans (each picture holds two branches side by side).
public static class Conifers
{
    static Material Leaf(string name, string file, Color tint)
    {
        var tex = NatureArt.Tex(file + ".png", false, true); var im = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(tex)); im.alphaTestReferenceValue = .55f; im.SaveAndReimport();
        var m = Art.Lit(name, tint, .04f, 0, tex, NatureArt.Tex(file + "_n.png", true), true, true, .6f); m.SetFloat("_Cutoff", .5f); return Birches.Windy(m, .010f);
    }
    // returns 3 spruces, then 2 pines
    public static GameObject[] All()
    {
        var bark = Art.Lit("bark_conifer", new Color(.80f, .76f, .72f), .12f, 0, NatureArt.Tex("pine_bark_Diffuse.jpg", false), NatureArt.Tex("pine_bark_nor_gl.jpg", true)); Birches.Windy(bark, 0);
        var fir = Leaf("spruce_leaf", "fir_branch", new Color(.86f, .84f, .56f)); var pine = Leaf("pine_leaf", "pine_branch", new Color(.96f, .94f, .68f));
        return new[] { Tree("spruce_a", false, 1, bark, fir), Tree("spruce_b", false, 2, bark, fir), Tree("spruce_c", false, 3, bark, fir), Tree("pine_a", true, 4, bark, pine), Tree("pine_b", true, 5, bark, pine) };
    }
    // two-segment card, drooping outwards and rolled about its own axis so it never vanishes edge-on
    static void Card(Art.MB b, Vector3 root, Vector3 dir, float len, float width, float droop, float roll, int half, Vector3 centre)
    {
        dir.Normalize(); Vector3 side = Quaternion.AngleAxis(roll, dir) * Vector3.Cross(Vector3.up, dir).normalized * width * .5f; int i0 = b.v.Count; float u0 = half * .5f + .004f, u1 = half * .5f + .496f;
        for (int i = 0; i < 3; i++) { float t = i * .5f; Vector3 c = root + dir * len * t + Vector3.down * droop * t * t, n = ((c - centre).normalized + Vector3.up * .7f).normalized; b.V(c - side, n, new(u0, t)); b.V(c + side, n, new(u1, t)); }
        for (int i = 0; i < 2; i++) { int k = i0 + i * 2; b.t[1].AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 }); }
    }
    static Mesh Shape(string name, bool pine, int seed, int lod)
    {
        var r = new System.Random(seed); float R() => (float)r.NextDouble(); var b = new Art.MB(2); float h = pine ? 17 : 15, wide = lod == 0 ? 1 : 1.35f;
        b.Tube(0, Vector3.down * .4f, Vector3.up * h * .97f, .21f, .02f, lod == 0 ? 10 : 5, 10);
        if (pine)
        {
            int n = lod == 0 ? 74 : 26; float start = .46f + R() * .08f;
            for (int i = 0; i < n; i++) { float t = (i + R()) / n, y = h * Mathf.Lerp(start, .95f, t), a = i * 2.4f + R() * .8f, len = Mathf.Lerp(2.7f, 1.1f, t * t) * (.7f + .5f * R()); Card(b, Vector3.up * y, new Vector3(Mathf.Cos(a), .15f + .6f * t, Mathf.Sin(a)), len, len * .95f * wide, len * .12f, R() * 120 - 60, r.Next(2), Vector3.up * h * .68f); }
            Card(b, Vector3.up * h * .90f, Vector3.up + Vector3.right * .02f, 1.8f, 1.6f * wide, 0, 0, 0, Vector3.up * h * .68f); Card(b, Vector3.up * h * .90f, Vector3.up + Vector3.right * .02f, 1.8f, 1.6f * wide, 0, 90, 1, Vector3.up * h * .68f);
        }
        else
        {
            int rows = lod == 0 ? 36 : 15, per = lod == 0 ? 7 : 5;
            for (int i = 0; i < rows; i++) { float t = (i + R() * .5f) / rows, y = h * (.05f + .92f * t), full = Mathf.Lerp(2.7f, .45f, Mathf.Pow(t, .9f)); for (int j = 0; j < per; j++) { float a = (j + R() * .6f) * 6.283f / per + i * 2.4f, len = full * (.75f + .45f * R()); Card(b, Vector3.up * y, new Vector3(Mathf.Cos(a), .10f + .5f * t * t, Mathf.Sin(a)), len, len * 1.05f * wide, len * .34f * (1 - t), ((j & 1) * 2 - 1) * (18 + 30 * R()), r.Next(2), Vector3.up * (y - .7f)); } }
            Card(b, Vector3.up * h * .93f, Vector3.up + Vector3.right * .02f, 1.5f, .9f * wide, 0, 0, 0, Vector3.up * h * .8f); Card(b, Vector3.up * h * .93f, Vector3.up + Vector3.right * .02f, 1.5f, .9f * wide, 0, 90, 1, Vector3.up * h * .8f);
        }
        return b.Save(name);
    }
    static GameObject Tree(string name, bool pine, int seed, Material bark, Material leaf)
    {
        var go = new GameObject(name); var lods = new LOD[2];
        for (int l = 0; l < 2; l++) { var c = new GameObject("LOD" + l); c.transform.SetParent(go.transform, false); c.AddComponent<MeshFilter>().sharedMesh = Shape(name + "_" + l, pine, seed, l); var mr = c.AddComponent<MeshRenderer>(); mr.sharedMaterials = new[] { bark, leaf }; lods[l] = new LOD(l == 0 ? .20f : .012f, new Renderer[] { mr }); }
        var g = go.AddComponent<LODGroup>(); g.SetLODs(lods); g.RecalculateBounds(); var col = go.AddComponent<CapsuleCollider>(); col.radius = .24f; col.height = 6; col.center = Vector3.up * 3; return Art.Prefab(go, name);
    }
}
