using UnityEditor; using UnityEngine;

// Birches from leafy branch pictures (modelled leaf by leaf in Blender), plus the wind settings shared by all plants.
public static class Birches
{
    // gives a plant or bark material the wind shader; flutter = leaf movement, bend = how far low plants lean
    public static float Snow = 0; // 0 in summer, about 1 in winter
    public static Material Windy(Material m, float flutter, float bend = 0) { m.shader = Shader.Find("Rally/Leaves"); m.SetFloat("_DetailAlbedoMapScale", flutter); m.SetFloat("_DetailNormalMapScale", bend); m.SetFloat("_Parallax", Snow); m.enableInstancing = true; EditorUtility.SetDirty(m); return m; }

    public static GameObject[] All()
    {
        var bark = Windy(Art.Lit("bark_birch", Color.white, .2f, 0, Art.Bark("bark_birch_t", true)), 0); var twig = Windy(Art.Lit("birch_limb", new Color(.42f, .36f, .32f), .15f), 0);
        var tex = NatureArt.Tex(Snow > 0 ? "birch_twig.png" : "birch_branch.png", false, true); var leaf = Windy(Art.Lit("birch_leaf", Snow > 0 ? new Color(3.4f, 3.7f, 4.1f) : new Color(.92f, .95f, .82f), .10f, 0, tex, NatureArt.Tex(Snow > 0 ? "birch_twig_n.png" : "birch_branch_n.png", true), true, true, .55f), .020f);
        if (Snow > 0) leaf.SetFloat("_Cutoff", .52f); return new[] { Tree("birch_a", 6, bark, twig, leaf), Tree("birch_b", 7, bark, twig, leaf), Tree("birch_c", 9, bark, twig, leaf) };
    }
    static void Card(Art.MB b, Vector3 root, Vector3 dir, float len, float width, float droop, float roll, int half, Vector3 centre)
    {
        dir.Normalize(); Vector3 side = Quaternion.AngleAxis(roll, dir) * Vector3.Cross(Mathf.Abs(dir.y) > .95f ? Vector3.right : Vector3.up, dir).normalized * width * .5f; int i0 = b.v.Count; float u0 = half * .5f + .004f, u1 = half * .5f + .496f;
        for (int i = 0; i < 4; i++) { float t = i / 3f; Vector3 c = root + dir * len * t + Vector3.down * droop * t * t, n = ((c - centre).normalized + Vector3.up * .55f).normalized; b.V(c - side, n, new(u0, t)); b.V(c + side, n, new(u1, t)); }
        for (int i = 0; i < 3; i++) { int k = i0 + i * 2; b.t[2].AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 }); }
    }
    static Mesh Shape(string name, int seed, int lod)
    {
        var r = new System.Random(seed); float R() => (float)r.NextDouble(); var b = new Art.MB(3); float h = 13.5f, wide = lod == 0 ? 1 : 1.15f; Vector3 ctr = Vector3.up * h * .62f; var p = Vector3.down * .4f; var top = p; float lean = R() * 6.28f;
        Vector3 Trunk(float t) => new Vector3(Mathf.Cos(lean) * Mathf.Sin(t * 2.6f), 0, Mathf.Sin(lean) * Mathf.Sin(t * 3.4f)) * .28f * t + Vector3.up * (h * t - .4f * (1 - t)); int segs = lod == 0 ? 7 : 3;
        for (int i = 0; i < segs; i++) { float t0 = i / (float)segs, t1 = (i + 1) / (float)segs; b.Tube(0, Trunk(t0), Trunk(t1), Mathf.Lerp(.155f, .02f, Mathf.Pow(t0, .85f)), Mathf.Lerp(.155f, .02f, Mathf.Pow(t1, .85f)), lod == 0 ? 9 : 5, 7f / segs); }
        int limbs = 26;
        for (int i = 0; i < limbs; i++)
        {
            float t = Mathf.Lerp(.26f, .96f, (i + R() * .6f) / limbs), a = i * 2.4f + R() * .7f, len = Mathf.Lerp(2.7f, .8f, t) * (.75f + .45f * R()); Vector3 at = Trunk(t), d = new Vector3(Mathf.Cos(a), .75f + .5f * t, Mathf.Sin(a)).normalized, end = at + d * len;
            if (lod == 0) b.Tube(1, at, end, .038f * (1.2f - t), .010f, 5, 2);
            int cards = lod == 0 ? 9 : 4; for (int c = 0; c < cards; c++) { float s = .22f + .78f * c / (cards - 1f), L = Mathf.Lerp(1.45f, .95f, t) * (.75f + .5f * R()) * (lod == 0 ? 1 : 1.2f), aa = a + (R() - .5f) * 2.4f; Card(b, at + d * len * s, new Vector3(Mathf.Cos(aa), .35f - .5f * R(), Mathf.Sin(aa)), L, L * wide, L * (.35f + .45f * R()), R() * 140 - 70, r.Next(2), ctr); }
        }
        for (int q = 0; q < 2; q++) Card(b, Trunk(.92f), Vector3.up + Vector3.right * .05f, 1.6f, 1.3f * wide, 0, q * 90, q, ctr); return b.Save(name);
    }
    static GameObject Tree(string name, int seed, Material bark, Material limb, Material leaf)
    {
        var go = new GameObject(name); var lods = new LOD[2];
        for (int l = 0; l < 2; l++) { var c = new GameObject("LOD" + l); c.transform.SetParent(go.transform, false); c.AddComponent<MeshFilter>().sharedMesh = Shape(name + "_" + l, seed, l); c.AddComponent<MeshRenderer>().sharedMaterials = new[] { bark, limb, leaf }; lods[l] = new LOD(l == 0 ? .20f : .012f, new Renderer[] { c.GetComponent<MeshRenderer>() }); }
        var g = go.AddComponent<LODGroup>(); g.SetLODs(lods); g.RecalculateBounds(); var col = go.AddComponent<CapsuleCollider>(); col.radius = .18f; col.height = 6; col.center = Vector3.up * 3; return Art.Prefab(go, name);
    }
}
