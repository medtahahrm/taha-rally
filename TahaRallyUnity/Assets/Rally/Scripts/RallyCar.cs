using UnityEngine;
using UnityEngine.InputSystem;

// Four-wheel-drive rally car: ray-cast suspension and a friction-circle tyre on each wheel.
[RequireComponent(typeof(Rigidbody))]
public class RallyCar : MonoBehaviour
{
    [System.Serializable] public class Wheel
    {
        public Transform mount, visual, caliper; public bool front;
        [System.NonSerialized] public float compression, spin, slip, side; [System.NonSerialized] public bool grounded; [System.NonSerialized] public Vector3 contact;
    }
    public Wheel[] wheels; public ParticleSystem[] dust; public float dustAmount = 1; public ParticleSystem[] flames; public Transform steeringWheel; public MeshRenderer[] painted; public string driver = "You";
    public float radius = 0.361f, travel = 0.26f, spring = 38000f, damper = 3900f;
    public float gripRoad = 0.95f, gripGrass = 0.62f, power = 310000f, maxDrive = 11200f, brakeForce = 15500f, maxSteer = 34f, slipPeak = .16f;
    public Collider roadCollider;
    // set by upgrades and damage
    [System.NonSerialized] public float powerMul = 1, gripMul = 1, brakeMul = 1, nitroMul = 1, damage; [System.NonSerialized] public float nitro; [System.NonSerialized] public bool nitroOn, wantNitro;
    [System.NonSerialized] public float throttle, brake, steer; [System.NonSerialized] public bool handbrake, useInput = true, locked = true;
    public float Speed { get; private set; }
    public int Gear { get; private set; } = 1;
    public float Rpm { get; private set; } = 1100; public float Load { get; private set; } public float Shift { get; private set; } public float SlideAngle { get; private set; } public float Skid { get; private set; } public float OnGravel { get; private set; } public int Grounded { get; private set; } public float AirTime { get; private set; } public const float RedLine = 8600;
    public event System.Action<float, Vector3, Collider> Hit; public event System.Action Shifted;
    public Rigidbody Body { get; private set; }
    float steerNow;
    static readonly float[] GearTop = { 0, 13, 21, 29.5f, 38.5f, 48, 58, 70 };

    void Awake()
    {
        Body = GetComponent<Rigidbody>(); Body.centerOfMass = new Vector3(0, 0.10f, 0.02f);
        Body.interpolation = RigidbodyInterpolation.Interpolate; Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; Body.maxAngularVelocity = 8;
    }

    void Update()
    {
        if (useInput) ReadInput();
        foreach (var w in wheels)
        {
            w.spin += w.slip * Mathf.Rad2Deg * Time.deltaTime / radius;
            w.visual.localPosition = w.mount.localPosition + Vector3.down * (travel - w.compression);
            var turn = Quaternion.Euler(0, w.front ? steerNow : 0, 0); w.visual.localRotation = turn * Quaternion.Euler(w.spin % 360f, 0, 0); if (w.caliper) { w.caliper.localPosition = w.visual.localPosition; w.caliper.localRotation = turn; }
        }
        if (steeringWheel) steeringWheel.localRotation = Quaternion.AngleAxis(-steerNow * 3.2f, new Vector3(0, .36f, -.93f));
        if (flames != null) foreach (var f in flames) if (f) { var e = f.emission; e.rateOverTimeMultiplier = nitroOn ? 90 : 0; }
    }

    void ReadInput()
    {
        float t = 0, b = 0, s = 0; bool h = false, n = false; var k = Keyboard.current; var g = Gamepad.current;
        if (k != null)
        {
            if (k.wKey.isPressed || k.upArrowKey.isPressed) t = 1; if (k.sKey.isPressed || k.downArrowKey.isPressed) b = 1;
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) s -= 1; if (k.dKey.isPressed || k.rightArrowKey.isPressed) s += 1; h = k.spaceKey.isPressed; n = k.leftShiftKey.isPressed || k.rightShiftKey.isPressed;
        }
        if (g != null) { t = Mathf.Max(t, g.rightTrigger.ReadValue()); b = Mathf.Max(b, g.leftTrigger.ReadValue()); float gs = g.leftStick.x.ReadValue(); if (Mathf.Abs(gs) > 0.08f) s = gs; h |= g.buttonSouth.isPressed; n |= g.buttonEast.isPressed; }
        throttle = t; brake = b; steer = s; handbrake = h; wantNitro = n;
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime; Vector3 up = transform.up; float fwd = Vector3.Dot(Body.linearVelocity, transform.forward); Speed = Body.linearVelocity.magnitude;
        float v = Mathf.Abs(fwd); Shift = Mathf.Max(0, Shift - dt);
        if (fwd < -0.5f) Gear = -1; else { if (Gear < 1) Gear = 1; if (Gear < 7 && v > GearTop[Gear] * .97f) { Gear++; Shift = .13f; Shifted?.Invoke(); } else if (Gear > 1 && v < GearTop[Gear - 1] * .74f) { Gear--; Shift = .08f; } }
        float wheelspin = 0; foreach (var w in wheels) wheelspin = Mathf.Max(wheelspin, w.slip - v); float rev = locked ? Mathf.Lerp(1100, 6200, throttle) : Mathf.Clamp((v + Mathf.Clamp(wheelspin, 0, 7) * throttle) / GearTop[Mathf.Abs(Gear)] * RedLine, 1100 + 2600 * throttle * Mathf.InverseLerp(9, 0, v), RedLine);
        Rpm = Mathf.Lerp(Rpm, rev, 1 - Mathf.Exp(-dt * (Shift > 0 ? 26 : 14))); Load = Mathf.MoveTowards(Load, Shift > 0 ? 0 : throttle, dt * 12);
        nitroOn = wantNitro && nitro > 0.01f && !locked && throttle > .3f; if (nitroOn) nitro = Mathf.Max(0, nitro - dt * .38f / nitroMul);
        // less lock at speed, and the wheels take a moment to turn; counter-steer is quicker
        float lockNow = Mathf.Lerp(maxSteer, 11f, Mathf.InverseLerp(4f, 40f, v)), slide = v > 4 ? Vector3.SignedAngle(transform.forward, Vector3.ProjectOnPlane(Body.linearVelocity, up), up) : 0;
        if (fwd < 0) slide = 0; SlideAngle = slide;
        float target = Mathf.Clamp(steer * lockNow + Mathf.Clamp(slide, -28, 28) * 0.55f, -maxSteer, maxSteer);
        steerNow = Mathf.MoveTowards(steerNow, target, dt * 150f);
        bool reverse = brake > 0.1f && fwd < 1.0f && throttle < 0.1f;
        float drive = locked ? 0 : reverse ? -5200f * brake : throttle * Mathf.Min(maxDrive, power * powerMul * (1 - .35f * damage) / Mathf.Max(v, 6f)) * (v > (nitroOn ? 76 : 69) ? 0 : 1) * (Shift > 0 ? .25f : 1); if (nitroOn) drive += 6200;
        float brakes = locked ? brakeForce : reverse ? 0 : brake * brakeForce * brakeMul; int down = 0, gravel = 0; float skid = 0;

        for (int i = 0; i < wheels.Length; i++)
        {
            var w = wheels[i]; Vector3 top = w.mount.position; w.grounded = false; float prev = w.compression;
            if (!Physics.Raycast(top, -up, out var hit, travel + radius, ~(1 << 2), QueryTriggerInteraction.Ignore)) { w.compression = Mathf.MoveTowards(prev, 0, dt * 2); w.side = 0; w.slip = Mathf.Lerp(w.slip, fwd + throttle * 8, dt * 3); Dust(i, 0, hit.point); continue; }
            w.grounded = true; down++; w.contact = hit.point; w.compression = Mathf.Clamp(travel + radius - hit.distance, 0, travel);
            float load = spring * w.compression + damper * Mathf.Clamp((w.compression - prev) / dt, -3, 3);
            if (w.compression > travel * 0.85f) load += (w.compression - travel * 0.85f) * spring * 6; // bump stop
            load = Mathf.Clamp(load, 0, 22000); Body.AddForceAtPosition(hit.normal * load, top);

            Quaternion rot = transform.rotation * Quaternion.Euler(0, w.front ? steerNow : 0, 0);
            Vector3 f = Vector3.ProjectOnPlane(rot * Vector3.forward, hit.normal).normalized, r = Vector3.Cross(hit.normal, f), pv = Body.GetPointVelocity(hit.point);
            float vf = Vector3.Dot(pv, f), vr = Vector3.Dot(pv, r); bool onRoad = hit.collider == roadCollider; float mu = (onRoad ? gripRoad : gripGrass) * gripMul; if (onRoad) gravel++;
            bool hb = handbrake && !w.front; float max = mu * load, along = drive * (w.front ? 0.22f : 0.28f);
            float bf = brakes * (w.front ? 0.3f : 0.2f) + (hb ? 5200 : 0) + (throttle < 0.05f ? 260 : 60);
            along -= Mathf.Clamp(vf * Body.mass * 0.25f / dt, -bf, bf);
            // gravel tyre: builds to a peak at about 9 degrees of slip, then gives a little as it slides
            float ang = Mathf.Atan2(vr, Mathf.Max(Mathf.Abs(vf), 2.5f)), x = Mathf.Abs(ang) / slipPeak, curve = x < 1 ? x * (2 - x) : Mathf.Lerp(1f, 0.82f, Mathf.Clamp01((x - 1) / 3));
            float side = -Mathf.Sign(ang) * curve * max * (hb ? 0.45f : w.front ? 1f : 1.04f);
            side = Mathf.Clamp(side, -Mathf.Abs(vr) * Body.mass * 0.25f / dt, Mathf.Abs(vr) * Body.mass * 0.25f / dt);
            float total = Mathf.Sqrt(along * along + side * side), over = total / Mathf.Max(max, 1); if (over > 1) { along /= over; side /= over; }
            Body.AddForceAtPosition(f * along + r * side, hit.point + up * 0.12f);
            w.side = Mathf.Abs(vr) + (hb ? Mathf.Abs(vf) * .5f : 0); skid = Mathf.Max(skid, w.side);
            w.slip = hb ? 0 : vf + (over > 1 && throttle > 0.3f ? 5f * throttle : 0);
            Dust(i, v < 3 ? 0 : (Mathf.Clamp01(v / 28f) * 0.45f + Mathf.Clamp01(Mathf.Abs(vr) / 6f) * 0.8f) * (onRoad ? 1 : 0.3f), hit.point);
        }
        Grounded = down; OnGravel = gravel / 4f; Skid = Mathf.Lerp(Skid, skid, dt * 12); AirTime = down == 0 ? AirTime + dt : 0;
        if (down > 1) Body.AddTorque(-up * Vector3.Dot(Body.angularVelocity, up) * 900f); // steadies the slide
        Body.AddForce(-Body.linearVelocity * Speed * 0.58f); Body.AddForce(-up * v * v * 0.7f);
    }

    void Dust(int i, float amount, Vector3 at)
    {
        if (dust == null || i >= dust.Length || !dust[i]) return;
        var e = dust[i].emission; e.rateOverTimeMultiplier = amount * 110f * dustAmount; if (amount > 0) dust[i].transform.position = at + Vector3.up * 0.1f;
    }

    public void Place(Vector3 p, Quaternion q) { Body.position = p; Body.rotation = q; transform.SetPositionAndRotation(p, q); Body.linearVelocity = Vector3.zero; Body.angularVelocity = Vector3.zero; }

    void OnCollisionEnter(Collision c)
    {
        if (c.contactCount == 0) return; var p = c.GetContact(0); if (p.normal.y > .7f && c.rigidbody == null) return; // landing, not a crash
        float hard = c.impulse.magnitude / Body.mass; if (hard > 1.2f) Hit?.Invoke(hard, p.point, c.collider);
    }
    public void Fresh() { damage = 0; nitro = .35f; nitroOn = false; Rpm = 1100; Gear = 1; }
    void TestHit(Vector4 h) => Hit?.Invoke(h.w, transform.TransformPoint(h.x, h.y, h.z), null); // used by AutoTest
}
