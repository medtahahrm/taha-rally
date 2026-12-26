using System.Collections.Generic; using System.Linq; using UnityEditor; using UnityEngine; using UnityEngine.Rendering;

// The rally supercar (Models/Supercar). "lite" is the simpler copy for rivals and the ghost.
public static class SuperCar
{
    const string Dir = "Assets/Rally/Models/Supercar/"; public const float WheelRadius = .361f; const float Lift = .07f; // rally suspension: body sits 7 cm higher
    static readonly Dictionary<string, Material> made = new();
    static Texture2D T(string n, bool nrm = false) { var p = Dir + "sc_" + n + ".png"; AssetDatabase.ImportAsset(p); var im = (TextureImporter)AssetImporter.GetAtPath(p); if (im == null) throw new System.Exception("RALLY car texture missing " + p); im.textureType = nrm ? TextureImporterType.NormalMap : TextureImporterType.Default; im.anisoLevel = 8; im.sRGBTexture = !nrm && n is not ("occlusion" or "mechanical_orm"); im.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Texture2D>(p); }
    public static void Forget() => made.Clear();

    public static Material Paint(string key, Color c, float metal, float smooth)
    {
        var m = Art.Lit("paint_" + key, c, smooth, metal); m.shader = Shader.Find("Universal Render Pipeline/Complex Lit"); m.SetFloat("_ClearCoat", 1); m.SetFloat("_ClearCoatMask", 1); m.SetFloat("_ClearCoatSmoothness", .97f); m.EnableKeyword("_CLEARCOAT"); Occ(m); EditorUtility.SetDirty(m); return m;
    }
    static void Occ(Material m, float k = .85f) { m.SetTexture("_OcclusionMap", T("occlusion")); m.SetFloat("_OcclusionStrength", k); m.EnableKeyword("_OCCLUSIONMAP"); }
    static Material Make(string n)
    {
        Material M(float v, float smooth, float metal = 0, bool occ = true) { var m = Art.Lit("sc_" + n, new Color(v, v, v).gamma, smooth, metal); if (occ) Occ(m); return m; }
        Material Glow(Material m, Color e) { m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; m.SetColor("_EmissionColor", e); return m; }
        void Nrm(Material m, string t, float tile, float k) { m.SetTexture("_BumpMap", T(t, true)); m.SetFloat("_BumpScale", k); m.EnableKeyword("_NORMALMAP"); m.SetTextureScale("_BaseMap", Vector2.one * tile); }
        switch (n)
        {
            case "paint": return Paint("carmine", new Color(.80f, .015f, .02f), .55f, .90f);
            case "paint2": return Paint("carbon", new Color(.10f, .10f, .105f), .35f, .72f);
            case "black": return M(.010f, .35f);
            case "leather": return M(.012f, .45f);
            case "trim": return Art.Lit("sc_trim", new Color(.55f, .03f, .02f), .42f);
            case "hardware": return M(.30f, .62f, 1);
            case "floormat": return M(.006f, .2f);
            case "mirror": return M(.92f, .98f, 1, false);
            case "rim1": return M(.012f, .70f, .3f);
            case "rim2": return M(.60f, .85f, 1);
            case "brake": return Art.Lit("sc_brake", new Color(.86f, .62f, .04f), .75f, .2f);
            case "tireside": { var m = M(.020f, .32f, 0, false); Nrm(m, "tireside_n", 1, 1); return m; }
            case "tiretread": { var m = M(.016f, .18f, 0, false); Nrm(m, "tiretread_n", 1, 1); return m; }
            case "disc": { var m = M(.45f, .60f, 1, false); m.SetTexture("_BaseMap", T("dot_c")); return m; }
            case "mechanical": { var m = M(.05f, .4f, 0, false); m.SetTexture("_BumpMap", T("mechanical_n", true)); m.EnableKeyword("_NORMALMAP"); return m; }
            case "dashboard": { var m = Glow(M(.004f, .8f, 0, false), new Color(1.3f, 1.5f, 1.6f)); m.SetTexture("_EmissionMap", T("dash_e")); return m; }
            case "headlight": return Glow(M(.02f, .9f, 0, false), new Color(5.0f, 5.6f, 6.4f));
            case "podlamp": return Glow(M(.5f, .92f, 0, false), new Color(.9f, .85f, .7f));
            case "brakelight": return Glow(M(.02f, .9f, 0, false), new Color(2.4f, .03f, .02f));
            case "signallight": return Glow(M(.02f, .9f, 0, false), new Color(.9f, .32f, .01f));
            case "glass":
                var g = M(.010f, .98f, 0, false); var c = g.GetColor("_BaseColor"); c.a = .42f; g.SetColor("_BaseColor", c); g.SetFloat("_Surface", 1); g.SetFloat("_Blend", 0); g.SetFloat("_SrcBlend", (float)BlendMode.One); g.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); g.SetFloat("_SrcBlendAlpha", 1); g.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha); g.SetFloat("_BlendModePreserveSpecular", 1); g.SetFloat("_ZWrite", 0); g.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); g.EnableKeyword("_ALPHAPREMULTIPLY_ON"); g.SetOverrideTag("RenderType", "Transparent"); g.SetShaderPassEnabled("ShadowCaster", false); g.renderQueue = 3000; return g;
        }
        throw new System.Exception("RALLY supercar material has no look yet: " + n);
    }

    public class Result { public GameObject go; public Transform[] mounts, visuals, calipers; public Transform wheel; public MeshRenderer[] painted; }
    public static Result Create(string name, bool lite, Material paint, bool physical = true)
    {
        string path = Dir + (lite ? "supercar_lite.fbx" : "supercar.fbx"); AssetDatabase.ImportAsset(path); var mi = (ModelImporter)AssetImporter.GetAtPath(path); if (!mi.isReadable || mi.importTangents != ModelImporterTangents.CalculateMikk) { mi.isReadable = true; mi.importTangents = ModelImporterTangents.CalculateMikk; mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; mi.SaveAndReimport(); }
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (!src) throw new System.Exception("RALLY supercar missing"); var parts = new Dictionary<string, Transform>(); var go = new GameObject(name); int tris = 0; var painted = new List<MeshRenderer>();
        foreach (var mf in src.GetComponentsInChildren<MeshFilter>())
        {
            Transform t = mf.transform; if (Quaternion.Angle(t.rotation, Quaternion.identity) > .1f || (t.lossyScale - Vector3.one).magnitude > .001f) throw new System.Exception($"RALLY supercar part {t.name} is rotated or scaled: {t.eulerAngles} {t.lossyScale}");
            var g = new GameObject(t.name).transform; g.SetParent(go.transform, false); g.localPosition = t.position; g.gameObject.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh; tris += (int)(mf.sharedMesh.triangles.LongLength / 3); var mr = g.gameObject.AddComponent<MeshRenderer>(); bool has = false;
            mr.sharedMaterials = mf.GetComponent<MeshRenderer>().sharedMaterials.Select(m => { string n = m.name.Replace("sc_", ""); if (n == "paint") { has = true; return paint; } if (!made.TryGetValue(n, out var q)) made[n] = q = Make(n); return q; }).ToArray(); if (has) painted.Add(mr); parts[t.name] = g;
        }
        string[] k = { "FL", "FR", "RL", "RR" }; var o = new Result { go = go, mounts = new Transform[4], visuals = new Transform[4], calipers = new Transform[4], wheel = parts["steering_wheel"], painted = painted.ToArray() };
        for (int i = 0; i < 4; i++)
        {
            var v = parts["wheel_" + k[i]]; Vector3 at = v.localPosition; if (at.x > 0 != (i % 2 == 1) || at.z > 0 != i < 2) throw new System.Exception($"RALLY wheel {k[i]} is on the wrong corner: {at}");
            var mo = new GameObject("Mount" + i).transform; mo.SetParent(go.transform, false); mo.localPosition = new Vector3(at.x, at.y - Lift + .26f - .088f, at.z); o.mounts[i] = mo; o.visuals[i] = v; o.calipers[i] = parts["caliper_" + k[i]]; if (!physical) { v.localPosition += Vector3.down * Lift; o.calipers[i].localPosition += Vector3.down * Lift; }
        }
        if (physical) { var c1 = go.AddComponent<BoxCollider>(); c1.center = new(0, .50f, .22f); c1.size = new(1.94f, .48f, 4.0f); var c2 = go.AddComponent<BoxCollider>(); c2.center = new(0, .88f, -.1f); c2.size = new(1.3f, .36f, 1.9f); string pp = Art.Dir + "/car_physics.physicMaterial"; var pm = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(pp); if (!pm) { pm = new PhysicsMaterial("car") { dynamicFriction = .22f, staticFriction = .22f, bounciness = .08f, frictionCombine = PhysicsMaterialCombine.Minimum }; AssetDatabase.CreateAsset(pm, pp); } c1.sharedMaterial = c2.sharedMaterial = pm; }
        foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.layer = 2;
        Debug.Log($"RALLY {name}: {parts.Count} parts, {tris} triangles, front left wheel at {parts["wheel_FL"].localPosition}"); return o;
    }
}
