using System.Collections.Generic; using UnityEngine;

// Points for drifting, jumping and near misses. A chain builds a multiplier; hitting something loses it. Points also fill the nitro.
public class StyleScore : MonoBehaviour
{
    public RallyCar car; public bool on; public float Banked { get; private set; } public float Chain { get; private set; } public int Mult { get; private set; } = 1; public string Label { get; private set; } = ""; public float LabelAge { get; private set; } = 9; public float BestDrift { get; private set; } public int NearMisses { get; private set; } public float BestJump { get; private set; }
    public event System.Action<string, bool> Say; float quiet, driftTime, air, scan; readonly Dictionary<Collider, float> close = new(); readonly Collider[] near = new Collider[24]; readonly List<Collider> gone = new();
    void OnEnable() { if (car) car.Hit += Lost; }
    void OnDisable() { if (car) car.Hit -= Lost; }
    public void Clear() { Banked = Chain = BestDrift = BestJump = 0; Mult = 1; NearMisses = 0; quiet = driftTime = air = 0; Label = ""; LabelAge = 9; close.Clear(); }
    void Lost(float hard, Vector3 at, Collider c) { if (c) close[c] = -1; if (!on || hard < 2.2f) return; if (Chain > 50) Say?.Invoke("CHAIN LOST", false); Chain = 0; Mult = 1; driftTime = 0; }
    void Add(float p, string label) { Chain += p; quiet = 0; Label = label; LabelAge = 0; car.nitro = Mathf.Min(1, car.nitro + p / 1500f * car.nitroMul); }
    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime; LabelAge += dt; if (!on) return; quiet += dt; float v = car.Speed, ang = Mathf.Abs(car.SlideAngle);
        if (ang > 11 && ang < 100 && v > 9 && car.Grounded >= 2) { driftTime += dt; if (driftTime > .25f) Add(Mathf.Min(ang, 50) * v * dt * .55f, "DRIFT"); BestDrift = Mathf.Max(BestDrift, driftTime); if (driftTime > 1.6f && Mult < 5) { Mult++; driftTime = .3f; Say?.Invoke("x" + Mult, true); } }
        else if (ang < 7) driftTime = 0;
        if (car.Grounded == 0) air += dt; else { if (air > .32f && v > 8) { float m = air * v; BestJump = Mathf.Max(BestJump, m); Add(air * 420, "JUMP " + m.ToString("0") + " m"); Mult = Mathf.Min(5, Mult + 1); } air = 0; }
        scan -= dt; if (scan <= 0)
        {
            scan = .04f; int n = v > 17 ? Physics.OverlapCapsuleNonAlloc(car.transform.TransformPoint(0, .6f, 1.8f), car.transform.TransformPoint(0, .6f, -1.4f), 1.95f, near, ~0, QueryTriggerInteraction.Ignore) : 0; float now = Time.time;
            for (int i = 0; i < n; i++) if ((near[i] is CapsuleCollider || near[i].attachedRigidbody && near[i].attachedRigidbody != car.Body) && !(close.TryGetValue(near[i], out var q) && q < 0)) close[near[i]] = now;
            gone.Clear(); foreach (var k in close) if (k.Value > 0 && now - k.Value > .25f) gone.Add(k.Key); foreach (var c in gone) { close[c] = -1; NearMisses++; Add(140, "NEAR MISS"); }
        }
        if (Chain > 0 && quiet > 1.5f) { float got = Chain * Mult; Banked += got; if (got > 150) Say?.Invoke("+" + got.ToString("N0", System.Globalization.CultureInfo.InvariantCulture), true); Chain = 0; Mult = 1; }
    }
    public void Finish() { Banked += Chain * Mult; Chain = 0; Mult = 1; on = false; }
}
