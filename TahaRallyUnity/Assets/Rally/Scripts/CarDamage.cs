using System.Collections.Generic; using UnityEngine;

// Bends the bodywork where the car is hit, and puts it back for the next run.
public class CarDamage : MonoBehaviour
{
    public RallyCar car; public MeshFilter[] panels; public ParticleSystem smoke, sparks; class P { public MeshFilter f; public Mesh orig, copy; public List<Vector3> v = new(), n = new(); }
    readonly List<P> parts = new();
    void OnEnable() { if (car) car.Hit += Crash; }
    void OnDisable() { if (car) car.Hit -= Crash; }
    void Crash(float hard, Vector3 at, Collider c)
    {
        car.damage = Mathf.Clamp01(car.damage + Mathf.Clamp(hard - 2f, 0, 14) * .022f); if (sparks) { sparks.transform.position = at; sparks.Emit((int)Mathf.Clamp(hard * 6, 6, 60)); }
        if (hard < 2.5f || panels == null) return;
        if (parts.Count == 0) foreach (var f in panels) if (f) parts.Add(new P { f = f, orig = f.sharedMesh });
        float rad = Mathf.Lerp(.35f, .85f, Mathf.InverseLerp(2, 14, hard)), depth = Mathf.Lerp(.03f, .20f, Mathf.InverseLerp(2, 14, hard));
        foreach (var p in parts)
        {
            Vector3 l = p.f.transform.InverseTransformPoint(at); if (p.orig.bounds.SqrDistance(l) > rad * rad) continue;
            if (!p.copy) { p.copy = Instantiate(p.orig); p.copy.MarkDynamic(); p.f.sharedMesh = p.copy; p.copy.GetVertices(p.v); p.copy.GetNormals(p.n); }
            Vector3 inward = (p.f.transform.InverseTransformPoint(car.transform.TransformPoint(0, .45f, .1f)) - l).normalized; float r2 = rad * rad; bool any = false;
            for (int i = 0; i < p.v.Count; i++)
            {
                Vector3 q = p.v[i]; float d = (q - l).sqrMagnitude; if (d > r2) continue; float k = 1 - Mathf.Sqrt(d) / rad; k *= k; float crumple = Mathf.PerlinNoise(q.x * 9 + q.y * 7, q.z * 9 + 5); float moved = depth * k * (.45f + 1.1f * crumple);
                if ((q - p.orig.bounds.center).sqrMagnitude < .01f) continue; p.v[i] = q + inward * moved; p.n[i] = (p.n[i] + new Vector3(crumple - .5f, Mathf.PerlinNoise(q.z * 11, q.x * 11) - .5f, .5f - crumple) * k * 1.3f).normalized; any = true;
            }
            if (any) { p.copy.SetVertices(p.v); p.copy.SetNormals(p.n); p.copy.UploadMeshData(false); }
        }
    }
    void Update() { if (smoke) { var e = smoke.emission; e.rateOverTimeMultiplier = car.damage > .5f ? (car.damage - .4f) * 40 : 0; } }
    public void Repair() { foreach (var p in parts) if (p.copy) { p.f.sharedMesh = p.orig; Destroy(p.copy); p.copy = null; p.v.Clear(); p.n.Clear(); } car.damage = 0; }
}
