using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// The player's car. To swap it, replace Models/rally_car.fbx with a model that has the same part names:
// body, bonnet, boot, door_L, door_R, steering_wheel, wheel_FL, wheel_FR, wheel_RL, wheel_RR.
public static class CarModel
{
    const string Path = "Assets/Rally/Models/rally_car.fbx";
    public const float WheelRadius = 0.315f;

    static Material Make(string n)
    {
        Material M(float r, float g, float b, float smooth, float metal = 0) => Art.Lit("rc_" + n, new Color(r, g, b).gamma, smooth, metal);
        Material Glow(Material m, float r, float g, float b) { m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; m.SetColor("_EmissionColor", new Color(r, g, b)); return m; }
        switch (n)
        {
            case "paint_body": return M(.72f, .73f, .74f, .90f);
            case "livery_blue": return M(.012f, .05f, .30f, .90f);
            case "trim_gloss": case "backlight_body": return M(.012f, .012f, .013f, .90f);
            case "trim_matte": return M(.022f, .022f, .024f, .28f);
            case "panel_gap": return M(.004f, .004f, .004f, .2f);
            case "chrome": case "mirror_glass": return M(.85f, .85f, .86f, .94f, 1);
            case "reflector": return M(.8f, .8f, .81f, .88f, 1);
            case "brake_disc": return M(.4f, .4f, .4f, .55f, 1);
            case "cage": return M(.42f, .43f, .44f, .6f, .7f);
            case "rim_paint": case "rim_machined": return M(.72f, .72f, .73f, .75f, .1f);
            case "tire": return M(.035f, .035f, .037f, .2f);
            case "flap": return M(.05f, .05f, .055f, .2f);
            case "mud": return M(.16f, .115f, .075f, .1f);
            case "mud_light_body": return M(.30f, .235f, .165f, .08f);
            case "leather": case "interior": return M(.022f, .022f, .025f, .35f);
            case "screen": return M(.005f, .005f, .006f, .9f);
            case "lamp_red_body": return M(.28f, .012f, .012f, .92f);
            case "lamp_amber_body": return M(.6f, .2f, .01f, .92f);
            case "light_rear_body": return Glow(M(.5f, .02f, .02f, .9f), .9f, .02f, .012f);
            case "light_front": return Glow(M(.9f, .9f, .9f, .9f), 1.5f, 1.4f, 1.2f);
            case "glass":
                var g = M(.02f, .025f, .028f, .97f); var c = g.GetColor("_BaseColor"); c.a = .45f; g.SetColor("_BaseColor", c); g.SetFloat("_Surface", 1); g.SetFloat("_Blend", 0); g.SetFloat("_SrcBlend", (float)BlendMode.One); g.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); g.SetFloat("_SrcBlendAlpha", 1); g.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha); g.SetFloat("_BlendModePreserveSpecular", 1); g.SetFloat("_ZWrite", 0); g.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); g.EnableKeyword("_ALPHAPREMULTIPLY_ON"); g.SetOverrideTag("RenderType", "Transparent"); g.SetShaderPassEnabled("ShadowCaster", false); g.renderQueue = 3000; return g;
        }
        throw new System.Exception("RALLY car material has no look yet: " + n);
    }

    public static GameObject Create(out Transform[] mounts, out Transform[] visuals)
    {
        AssetDatabase.ImportAsset(Path, ImportAssetOptions.ForceUpdate); var src = AssetDatabase.LoadAssetAtPath<GameObject>(Path); if (!src) throw new System.Exception("RALLY car model missing: " + Path);
        var mats = new Dictionary<string, Material>(); var parts = new Dictionary<string, Transform>(); var go = new GameObject("RallyCar"); int tris = 0;
        foreach (var mf in src.GetComponentsInChildren<MeshFilter>())
        {
            Transform t = mf.transform; if (Quaternion.Angle(t.rotation, Quaternion.identity) > .1f || (t.lossyScale - Vector3.one).magnitude > .001f) throw new System.Exception($"RALLY car part {t.name} is rotated or scaled: {t.eulerAngles} {t.lossyScale}");
            var g = new GameObject(t.name).transform; g.SetParent(go.transform, false); g.localPosition = t.position; g.gameObject.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh; tris += (int)(mf.sharedMesh.triangles.LongLength / 3);
            g.gameObject.AddComponent<MeshRenderer>().sharedMaterials = mf.GetComponent<MeshRenderer>().sharedMaterials.Select(m => { if (!mats.TryGetValue(m.name, out var made)) mats[m.name] = made = Make(m.name); return made; }).ToArray(); parts[t.name] = g;
        }
        string[] names = { "wheel_FL", "wheel_FR", "wheel_RL", "wheel_RR" }; mounts = new Transform[4]; visuals = new Transform[4];
        for (int i = 0; i < 4; i++)
        {
            var v = parts[names[i]]; Vector3 at = v.localPosition; if (at.x > 0 != (i % 2 == 1) || at.z > 0 != i < 2) throw new System.Exception($"RALLY {names[i]} is on the wrong corner: {at}");
            var mo = new GameObject("Mount" + i).transform; mo.SetParent(go.transform, false); mo.localPosition = new Vector3(at.x, .47f, at.z); mounts[i] = mo; visuals[i] = v;
        }
        var c1 = go.AddComponent<BoxCollider>(); c1.center = new(0, .60f, 0); c1.size = new(1.74f, .52f, 3.95f); var c2 = go.AddComponent<BoxCollider>(); c2.center = new(0, 1.12f, -.4f); c2.size = new(1.25f, .5f, 1.9f);
        var pm = new PhysicsMaterial("car") { dynamicFriction = .25f, staticFriction = .25f, bounciness = .1f, frictionCombine = PhysicsMaterialCombine.Minimum }; AssetDatabase.CreateAsset(pm, Art.Dir + "/car_physics.physicMaterial"); c1.sharedMaterial = c2.sharedMaterial = pm;
        foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.layer = 2;
        Debug.Log($"RALLY car: {parts.Count} parts, {tris} triangles, {mats.Count} materials, front left wheel at {parts["wheel_FL"].localPosition}"); return go;
    }
}
