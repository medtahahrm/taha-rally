using UnityEngine; using UnityEngine.InputSystem;

// Driving cameras (chase, far, bonnet, cockpit) and the slow orbit used in menus and after the finish.
public class ChaseCamera : MonoBehaviour
{
    public RallyCar car; public CarAudio sound; public int mode; [System.NonSerialized] public bool orbit; [System.NonSerialized] public float side = 0, near = 5.6f, orbitAngle = 205, height = 1.15f; [System.NonSerialized] public bool allowInput = true;
    Vector3 dir = Vector3.forward; Camera cam; float y, shake, angle = 205, dist = 6, sideNow, hNow = 1.2f;
    void Start() { cam = GetComponent<Camera>(); Snap(); car.Hit += (h, p, c) => shake = Mathf.Min(1, shake + h * .07f); }
    public void Snap() { dir = car.transform.forward; y = car.transform.position.y; }
    void LateUpdate()
    {
        bool next = Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame || Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame; if (allowInput && next && !orbit && Time.timeScale > 0) mode = (mode + 1) % 4;
        Transform t = car.transform; float sp = car.Speed, dt = Time.deltaTime; if (sound) sound.inside = mode == 3 && !orbit; shake = Mathf.MoveTowards(shake, 0, dt * 1.6f);
        if (orbit)
        {
            float u = Time.unscaledDeltaTime; angle = Mathf.LerpAngle(angle, orbitAngle + Mathf.Sin(Time.unscaledTime * .16f) * 22, 1 - Mathf.Exp(-2.2f * u)); dist = Mathf.Lerp(dist, near, 1 - Mathf.Exp(-2.5f * u)); sideNow = Mathf.Lerp(sideNow, side, 1 - Mathf.Exp(-3 * u)); hNow = Mathf.Lerp(hNow, height, 1 - Mathf.Exp(-3 * u));
            Vector3 c = t.position + Vector3.up * .55f, p = c + Quaternion.Euler(0, t.eulerAngles.y + angle, 0) * Vector3.back * dist + Vector3.up * hNow; if (Physics.Raycast(p + Vector3.up * 5, Vector3.down, out var gh, 8, ~(1 << 2)) && p.y < gh.point.y + .35f) p.y = gh.point.y + .35f; var look = Quaternion.LookRotation(c - p); transform.SetPositionAndRotation(p, look * Quaternion.Euler(0, -sideNow, 0)); cam.fieldOfView = 42; cam.nearClipPlane = .1f; return;
        }
        float hit = shake * shake * (Save.Shake > 0 ? 1 : 0), rough = Save.Shake > 0 ? Mathf.Clamp01(sp / 60) * car.OnGravel : 0; float N(float s) => Mathf.PerlinNoise(Time.time * 21, s) - .5f; Quaternion jolt = Quaternion.Euler(N(1) * (hit * 9 + rough * .5f), N(4) * (hit * 9 + rough * .35f), N(8) * hit * 8);
        if (mode >= 2)
        {
            bool cockpit = mode == 3; cam.nearClipPlane = cockpit ? .04f : .1f; Vector3 up = Vector3.Slerp(Vector3.up, t.up, cockpit ? .85f : .6f), f = t.forward; if (cockpit && sp > 6) f = Vector3.Slerp(f, Vector3.ProjectOnPlane(car.Body.linearVelocity.normalized, t.up), .22f);
            transform.SetPositionAndRotation(cockpit ? t.TransformPoint(0, .892f, .22f) : t.TransformPoint(0, .98f, 1.98f), Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(f, up), 1 - Mathf.Exp(-24 * dt)) * jolt); cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, (cockpit ? 66 : 68) + (car.nitroOn ? 8 : 0), 1 - Mathf.Exp(-5 * dt)); return;
        }
        cam.nearClipPlane = .12f; Vector3 want = sp > 4 && Vector3.Dot(car.Body.linearVelocity, t.forward) > 0 ? Vector3.Slerp(t.forward, car.Body.linearVelocity.normalized, .55f) : t.forward; want.y = 0;
        dir = Vector3.Slerp(dir, want.normalized, 1 - Mathf.Exp(-5.5f * dt)); y = Mathf.Lerp(y, t.position.y, 1 - Mathf.Exp(-9 * dt));
        float back = mode == 1 ? 8.8f : 5.7f, h = mode == 1 ? 3.0f : 1.72f; Vector3 focus = new Vector3(t.position.x, y + .75f, t.position.z), pos = focus - dir * (back + sp * .018f + (car.nitroOn ? .5f : 0)) + Vector3.up * (h - .75f);
        if (Physics.Raycast(pos + Vector3.up * 6, Vector3.down, out var hit2, 7f, ~(1 << 2)) && pos.y < hit2.point.y + .5f && hit2.collider is not CapsuleCollider) pos.y = hit2.point.y + .5f;
        transform.SetPositionAndRotation(pos, Quaternion.LookRotation(focus + dir * 4f + Vector3.up * .15f - pos) * jolt); cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 52 + Mathf.Min(sp, 65) * .26f + (car.nitroOn ? 9 : 0), 1 - Mathf.Exp(-4 * dt));
    }
}
