using UnityEngine;

// Drives a car along the stage: the rivals, and the player's car in tests and after the finish.
public class AutoDriver : MonoBehaviour
{
    public RallyCar car; public StageRoute route; public float cornerG = 6.2f, brakeG = 5, topSpeed = 45, lane; [System.NonSerialized] public int at; [System.NonSerialized] public bool stop; [System.NonSerialized] public RallyCar[] others; [System.NonSerialized] public int resets, stopAfter;
    float stuck, offset; public System.Action<int> Reset;

    void FixedUpdate()
    {
        at = route.Nearest(car.transform.position, at, 40); float v = car.Speed, dt = Time.fixedDeltaTime; int n = route.points.Length;
        // go round slower cars
        float wantLane = lane, caution = 99;
        if (others != null) foreach (var o in others)
        {
            if (!o || o == car || !o.isActiveAndEnabled) continue; Vector3 l = car.transform.InverseTransformPoint(o.transform.position); if (l.z < -3.5f || l.z > 8 + v * .45f || Mathf.Abs(l.y) > 3) continue;
            if (Mathf.Abs(l.x) < 2.5f) { int j = Mathf.Min(at + 6, n - 2); Vector3 side = Vector3.Cross(Vector3.up, route.Forward(j)); float his = Vector3.Dot(o.transform.position - route.points[route.Nearest(o.transform.position, at, 40)], side); wantLane = his > 0 ? -1.75f : 1.75f; if (l.z > 3.5f && Mathf.Abs(l.x) < 1.9f) caution = Mathf.Min(caution, o.Speed + (l.z - 5) * .9f); }
        }
        offset = Mathf.MoveTowards(offset, wantLane, dt * 2.2f);
        int look = at; float need = 5 + v * 0.55f, run = 0; while (look < n - 2 && run < need) { run += Vector3.Distance(route.points[look], route.points[look + 1]); look++; }
        Vector3 aim = route.points[look] + Vector3.Cross(Vector3.up, route.Forward(look)).normalized * offset, to = car.transform.InverseTransformPoint(aim); car.steer = Mathf.Clamp(Mathf.Atan2(to.x, Mathf.Max(to.z, .5f)) * Mathf.Rad2Deg / 14f, -1, 1);
        float best = topSpeed, dist = 0; const int S = 8;
        for (int i = at; i < n - S * 2 && dist < 170; i += S)
        {
            Vector3 a = route.points[i], b = route.points[i + S], c = route.points[i + S * 2]; a.y = b.y = c.y = 0; float turn = Vector3.Angle(b - a, c - b) * Mathf.Deg2Rad, len = (b - a).magnitude;
            float corner = Mathf.Sqrt(cornerG * len / Mathf.Max(turn, .002f)); best = Mathf.Min(best, Mathf.Sqrt(corner * corner + 2 * brakeG * dist)); dist += len;
        }
        best = Mathf.Min(best, Mathf.Max(caution, 4)); if (stop) best = 0;
        car.throttle = v < best - .5f ? 1 : v < best ? .35f : 0; car.brake = v > best + 1 ? Mathf.Clamp01((v - best) / 5f) : 0; car.handbrake = false; car.wantNitro = false;
        if (!car.locked && !stop && v < 1.5f) stuck += dt; else stuck = 0; if (stuck > 3) { stuck = 0; resets++; Reset?.Invoke(at + 4); }
    }
}
