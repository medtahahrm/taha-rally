using System; using System.Collections.Generic; using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.Rendering; using UnityEngine.SceneManagement; using UnityEngine.Rendering.Universal;

// The game itself: menu, countdown, running, finish. Modes: 0 race against rivals, 1 time attack with ghost and medals.
public class RallyGame : MonoBehaviour
{
    public int stage; public static readonly string[] Stages = { "Koivula, Finland", "Frostviken, Sweden" }; public int Track => stage * 2 + (reverse ? 1 : 0); static int[] keep; // choices carried over when another stage loads
    public void GoStage(int d) { Save.Stage = ((stage + d) % Stages.Length + Stages.Length) % Stages.Length; keep = new[] { mode, sky, level, reverse ? 1 : 0 }; SceneManager.LoadScene(Save.Stage); }
    public enum State { Menu, Count, Run, Finish }
    public StageRoute route; public RallyCar car; public ChaseCamera chase; public RallyCar[] rivals; public StyleScore style; public CarDamage damage; public CarAudio sound; public Ghost ghost; public Atmosphere air; public RallyUI ui; public Material[] paints; public TrailRenderer[] tracks; public AutoDriver auto;
    [NonSerialized] public int mode, sky, level; [NonSerialized] public bool reverse; public State Now { get; private set; } public bool Paused { get; private set; } public float Clock { get; private set; } public float CountDown { get; private set; } public int At => at; public int Resets { get; private set; } public float MaxOff { get; private set; } public float Top { get; private set; }
    public struct Result { public float time, best; public int place, medal, style, earned; public bool record; } public Result Last { get; private set; } public AutoDriver[] Drivers { get; private set; }
    public static readonly string[] Modes = { "Race rivals", "Time attack" }, Levels = { "Rookie", "Pro", "Legend" }, PaintNames = { "Carmine", "Midnight blue", "Signal lime", "Birch white", "Copper", "Graphite" }, Medals = { "", "Bronze", "Silver", "Gold" };
    public static readonly float[,] Par = { { 80, 87, 96 }, { 77, 84, 93 }, { 95, 103, 114 }, { 95, 103, 114 } }; // gold, silver, bronze for each stage and direction
    int at, lastBeep, finished; bool test; [NonSerialized] public bool hand; readonly Dictionary<RallyCar, float> doneAt = new();

    void Awake() { Drivers = new AutoDriver[rivals.Length]; for (int i = 0; i < rivals.Length; i++) { Drivers[i] = rivals[i].GetComponent<AutoDriver>(); int k = i; Drivers[i].Reset = idx => Put(rivals[k], idx, 0); } auto.Reset = idx => { Resets++; Put(car, idx, 0); at = idx; }; }
    void Start()
    {
        var a = Environment.GetCommandLineArgs(); string shots = null; int Num(string k, int d) { int i = Array.IndexOf(a, k); return i >= 0 && i + 1 < a.Length && int.TryParse(a[i + 1], out var v) ? v : d; } int s = Array.IndexOf(a, "-shots"); if (s >= 0 && s + 1 < a.Length) shots = a[s + 1]; test = shots != null; Save.Test = test;
        if (keep == null) { int want = Num("-stage", Save.Stage); if (want != stage && want >= 0 && want < Stages.Length) { Save.Stage = want; enabled = false; keep = new int[0]; SceneManager.LoadScene(want); return; } }
        mode = Num("-mode", Save.Mode); sky = Num("-sky", Save.Sky); level = Num("-level", Save.Rivals); reverse = Num("-route", Save.Route) == 1; bool back = keep != null && keep.Length == 4; if (back) { mode = keep[0]; sky = keep[1]; level = keep[2]; reverse = keep[3] == 1; } Options(); Paint(test ? Num("-paint", 0) : Save.Colour); ToMenu(); if (back) ui.Open("drive", 0);
        if (test) { Ghost.ForgetTest(); var t = gameObject.AddComponent<AutoTest>(); t.game = this; t.folder = shots; t.tour = Array.IndexOf(a, "-tour") >= 0; t.bench = Array.IndexOf(a, "-bench") >= 0; t.keys = Array.IndexOf(a, "-keys") >= 0; t.again = Array.IndexOf(a, "-again") >= 0; }
    }
    public void Options()
    {
        AudioListener.volume = Save.Volume / 10f; QualitySettings.vSyncCount = test ? 0 : 1; if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset u) { u.renderScale = Save.Quality == 0 ? .75f : 1; u.shadowDistance = Save.Quality == 0 ? 100 : 170; }
        if (!test) { bool full = Save.Full == 1; if (full != Screen.fullScreen) { var r = Screen.currentResolution; Screen.SetResolution(full ? r.width : r.width * 3 / 4, full ? r.height : r.height * 3 / 4, full ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed); } }
    }
    public void Paint(int k) { k = Mathf.Clamp(k, 0, paints.Length - 1); Repaint(car, paints[k]); for (int i = 0; i < rivals.Length; i++) Repaint(rivals[i], paints[(k + 1 + i) % paints.Length]); }
    void Repaint(RallyCar c, Material to) { foreach (var r in c.painted) { var m = r.sharedMaterials; for (int i = 0; i < m.Length; i++) if (Array.IndexOf(paints, m[i]) >= 0) m[i] = to; r.sharedMaterials = m; } }

    void Put(RallyCar c, int i, float lane) { i = Mathf.Clamp(i, 0, route.points.Length - 2); Vector3 f = route.Forward(i), s = Vector3.Cross(Vector3.up, f).normalized; c.Place(route.points[i] + s * lane + Vector3.up * .45f, Quaternion.LookRotation(f)); if (c == car) { at = i; chase.Snap(); foreach (var t in tracks) t.Clear(); } }
    void Setup(bool race) { route.Use(reverse); air.Set(sky); damage.Repair(); Save.Apply(car); car.Fresh(); car.locked = true; car.useInput = false; auto.enabled = false; auto.stop = false; style.Clear(); style.on = false; ghost.End(false); doneAt.Clear(); finished = 0; Clock = 0; Resets = 0; MaxOff = Top = 0; Pause(false); foreach (var r in rivals) r.gameObject.SetActive(race); }
    public void ToMenu() { Setup(false); Put(car, route.startIndex + 34, 0); Now = State.Menu; chase.orbit = true; chase.near = 6.2f; chase.orbitAngle = 148; chase.height = .95f; sound.quiet = true; Cursor.visible = true; ui.Menu(); }
    public void Refresh() { route.Use(reverse); air.Set(sky); Put(car, route.startIndex + 34, 0); }
    public void Begin()
    {
        if (!test) { Save.Mode = mode; Save.Sky = sky; Save.Rivals = level; Save.Route = reverse ? 1 : 0; } bool race = mode == 0; Setup(race); int s = route.startIndex; Put(car, race ? s - 30 : s - 6, race ? 1.3f : 0);
        var all = new RallyCar[rivals.Length + 1]; rivals.CopyTo(all, 0); all[^1] = car; float[] g = { 5.4f, 6.6f, 7.9f }, v = { 38, 48, 60 };
        for (int i = 0; i < rivals.Length && race; i++) { rivals[i].locked = true; rivals[i].useInput = false; rivals[i].Fresh(); Put(rivals[i], s - 6 - i * 8, i % 2 == 0 ? 1.3f : -1.3f); var d = Drivers[i]; d.at = s - 6 - i * 8; d.stop = false; d.others = all; d.lane = i % 2 == 0 ? .5f : -.5f; d.resets = 0; d.stopAfter = 36 - i * 15; }
        for (int i = 0; i < rivals.Length; i++) { Drivers[i].cornerG = route.grip * g[level] * (1.04f - .05f * i); Drivers[i].topSpeed = v[level] * (1.02f - .03f * i); }
        CountDown = 3.4f; lastBeep = 4; Now = State.Count; chase.orbit = false; chase.Snap(); sound.quiet = false; car.useInput = !test || hand; auto.others = all; auto.at = at; if (test && !hand) auto.enabled = true; if (!race) ghost.Begin(Track, true); Cursor.visible = false; ui.Hud();
    }
    public void Pause(bool on) { if (on && Now != State.Run && Now != State.Count) return; Paused = on; Time.timeScale = on ? 0 : 1; AudioListener.pause = on; if (Now != State.Menu) Cursor.visible = on; }
    public int Place() { int p = 1; foreach (var d in Drivers) if (d.isActiveAndEnabled && (doneAt.ContainsKey(d.car) || d.at > at)) p++; return p; }

    void Update()
    {
        var k = Keyboard.current; var pad = Gamepad.current; bool Key(Func<Keyboard, bool> f) => k != null && f(k);
        if ((!test || hand) && !Paused && (Now == State.Run || Now == State.Count)) { if (Key(q => q.rKey.wasPressedThisFrame) || pad != null && pad.buttonWest.wasPressedThisFrame) { if (Now == State.Run) { Put(car, at, 0); Resets++; } } if (Key(q => q.backspaceKey.wasPressedThisFrame)) Begin(); }
        if (Paused) return;
        if (Now == State.Count) { CountDown -= Time.deltaTime; int c = Mathf.CeilToInt(CountDown); if (c < lastBeep && c > 0 && c <= 3) { lastBeep = c; Sfx.Beep(); } if (CountDown <= 0) { Now = State.Run; car.locked = false; foreach (var r in rivals) r.locked = false; style.on = true; Sfx.Go(); ui.Flash("GO", true); } }
        else if (Now == State.Run) { Clock += Time.deltaTime; ghost.Tick(Clock); if (at >= route.finishIndex) End(); }
        bool ground = car.Grounded > 0 && car.Speed > 5; for (int i = 0; i < tracks.Length; i++) { var w = car.wheels[i]; tracks[i].emitting = ground && w.grounded && w.side + (car.brake > .6f ? 2 : 0) > 1.4f; if (w.grounded) tracks[i].transform.position = w.contact + Vector3.up * .025f; }
    }
    void FixedUpdate()
    {
        at = route.Nearest(car.transform.position, at, 40); Top = Mathf.Max(Top, car.Speed); Vector3 off = car.transform.position - route.points[at]; if (Now == State.Run) MaxOff = Mathf.Max(MaxOff, new Vector2(off.x, off.z).magnitude); if (car.transform.position.y < route.points[at].y - 25) Put(car, at, 0);
        if (Now != State.Run && Now != State.Finish) return;
        for (int i = 0; i < Drivers.Length; i++) { var d = Drivers[i]; if (!d.isActiveAndEnabled) continue; if (d.at >= route.finishIndex && !doneAt.ContainsKey(d.car)) { doneAt[d.car] = Clock; d.lane = (doneAt.Count % 2 == 0 ? 2.1f : -2.1f) * (route.grip < 1 ? .6f : 1); if (Now == State.Run) finished++; } if (doneAt.ContainsKey(d.car) && d.at >= route.finishIndex + d.stopAfter || Now == State.Finish && !doneAt.ContainsKey(d.car) && d.at >= route.finishIndex - 45 + d.stopAfter / 3) d.stop = true; float gap = d.at - at; d.car.powerMul = Mathf.Lerp(1.10f, .84f, Mathf.InverseLerp(-90, 110, gap)); d.car.gripMul = Mathf.Lerp(1.05f, .97f, Mathf.InverseLerp(-90, 110, gap)); } // keeps the pack close
    }
    public float DoneAt(RallyCar c) => doneAt.TryGetValue(c, out var t) ? t : 0;
    void End()
    {
        Now = State.Finish; style.Finish(); int r = Track; float old = Save.Best(r); var x = new Result { time = Clock, best = old, place = finished + 1, style = Mathf.RoundToInt(style.Banked), record = old <= 0 || Clock < old }; if (x.record) { Save.SetBest(r, Clock); x.best = Clock; }
        for (int m = 0; m < 3; m++) if (Clock <= Par[r, m]) { x.medal = 3 - m; break; } int[] prize = { 1500, 900, 500, 250 }, med = { 150, 400, 800, 1200 }; x.earned = (mode == 0 ? Mathf.RoundToInt(prize[Mathf.Clamp(x.place - 1, 0, 3)] * (1 + level * .5f)) : med[x.medal]) + x.style / 10; Save.Credits += x.earned; Last = x; ghost.End(mode == 1 && x.record);
        car.useInput = false; auto.at = at; auto.enabled = true; auto.stop = true; chase.orbit = true; chase.near = 6.5f; chase.orbitAngle = mode == 0 && x.place > 1 ? 32 : 150; chase.height = 1.0f; Sfx.Win(); Cursor.visible = true; ui.Finish();
    }
    void OnDestroy() { Time.timeScale = 1; AudioListener.pause = false; }
}
