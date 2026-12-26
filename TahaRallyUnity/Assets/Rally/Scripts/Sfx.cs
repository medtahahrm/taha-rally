using System; using UnityEngine;

// Short sounds, all generated: countdown, menu, crashes, points, medals. Also the rivals' engines and the forest air.
public class Sfx : MonoBehaviour
{
    public RallyCar car; public RallyCar[] rivals; public Transform ear; static Sfx me; AudioSource one, forest; AudioSource[] eng; AudioClip beep, go, tick, choose, bank, lost, win; AudioClip[] crash; float sr; System.Random rnd = new(8);
    AudioClip Make(string n, float sec, Func<float, float> f) { int c = (int)(sec * sr); var d = new float[c]; for (int i = 0; i < c; i++) d[i] = Mathf.Clamp(f(i / sr) * Mathf.Clamp01((c - i) / (sr * .01f)), -1, 1); var a = AudioClip.Create(n, c, 1, (int)sr, false); a.SetData(d, 0); return a; }
    static float S(float f, float t) => Mathf.Sin(6.2832f * f * t); static float D(float t, float r) => Mathf.Exp(-t * r); float N() => (float)rnd.NextDouble() * 2 - 1;
    static float Bell(float f, float t) => (S(f, t) + .45f * S(f * 2.01f, t) * D(t, 5) + .2f * S(f * 3.9f, t) * D(t, 12)) * D(t, 5);
    void Awake()
    {
        me = this; sr = AudioSettings.outputSampleRate; one = gameObject.AddComponent<AudioSource>(); one.ignoreListenerPause = true; one.spatialBlend = 0;
        beep = Make("beep", .22f, t => (S(620, t) + .25f * S(1240, t)) * .30f * Mathf.Clamp01(t * 200)); go = Make("go", .6f, t => (S(1240, t) + .3f * S(2480, t)) * .30f * D(t, 2.5f) * Mathf.Clamp01(t * 200)); tick = Make("tick", .05f, t => (S(1500, t) * .10f + N() * .05f) * D(t, 90)); choose = Make("choose", .16f, t => (S(700 + 900 * Mathf.Min(t * 9, 1), t) * .16f + N() * .10f * D(t, 70)) * D(t, 22));
        bank = Make("bank", .5f, t => .16f * (Bell(1175, t) + (t > .07f ? Bell(1760, t - .07f) : 0))); lost = Make("lost", .35f, t => .20f * S(300 - 260 * t, t) * D(t, 8)); win = Make("win", 2.2f, t => { float s = 0; float[] f = { 392, 494, 587, 784 }; for (int i = 0; i < 4; i++) if (t > i * .13f) s += Bell(f[i], (t - i * .13f) * .55f); return s * .12f; });
        crash = new AudioClip[3]; for (int k = 0; k < 3; k++) { float lp = 0, f = 62 + k * 17, m1 = 510 + k * 130, m2 = 1270 + k * 210; crash[k] = Make("crash" + k, .8f, t => { lp += (N() - lp) * .28f; return lp * 1.1f * D(t, 13) + S(f - 22 * t, t) * .7f * D(t, 11) + (S(m1, t) + S(m2, t) * .7f) * .10f * D(t, 9) + (t > .07f && t < .5f && N() > .985f ? N() * .5f * D(t, 5) : 0); }); }
        float a = 0, b = 0; int L = (int)(sr * 8); var air = new float[L]; for (int i = 0; i < L; i++) { float t = i / sr; a += (N() - a) * .035f; b += (N() - b) * .006f; float x = a * .28f * (.6f + .4f * S(.125f, t)) + b * .5f; foreach (var (at, fr, len) in new[] { (.9f, 3400f, .5f), (1.55f, 3900f, .3f), (4.2f, 2900f, .7f), (6.3f, 4300f, .4f) }) { float q = t - at; if (q > 0 && q < len) x += S(fr + 420 * Mathf.Sin(q * 75), q) * .014f * Mathf.Sin(q / len * Mathf.PI) * (Mathf.Repeat(q * 11, 1) < .6f ? 1 : 0); } air[i] = x * Mathf.Min(1, Mathf.Min(i, L - i) / (sr * .2f)); }
        var fc = AudioClip.Create("forest", L, 1, (int)sr, false); fc.SetData(air, 0); forest = gameObject.AddComponent<AudioSource>(); forest.clip = fc; forest.loop = true; forest.volume = .55f; forest.Play();
        // one long engine loop; each rival plays it at the pitch of its own revs
        var syn = new EngineSynth(sr); int warm = (int)(sr * .8f), n = (int)(sr * 2), x0 = (int)(sr * .1f); var e = new float[n + x0]; for (int i = 0; i < warm; i++) syn.Sample(5000, .8f); for (int i = 0; i < e.Length; i++) e[i] = syn.Sample(5000, .8f) * .8f; var loop = new float[n]; for (int i = 0; i < n; i++) loop[i] = i < x0 ? Mathf.Lerp(e[n + i], e[i], i / (float)x0) : e[i]; var ec = AudioClip.Create("rival", n, 1, (int)sr, false); ec.SetData(loop, 0);
        eng = new AudioSource[rivals.Length]; for (int i = 0; i < rivals.Length; i++) { var s = eng[i] = rivals[i].gameObject.AddComponent<AudioSource>(); s.clip = ec; s.loop = true; s.spatialBlend = 1; s.dopplerLevel = .6f; s.minDistance = 5; s.maxDistance = 160; s.rolloffMode = AudioRolloffMode.Logarithmic; s.volume = .55f; s.playOnAwake = false; }
    }
    void OnEnable() { car.Hit += Crash; } void OnDisable() { car.Hit -= Crash; }
    void Crash(float hard, Vector3 at, Collider c) => one.PlayOneShot(crash[rnd.Next(3)], Mathf.Clamp01(.18f + hard / 12));
    void Update() { for (int i = 0; i < eng.Length; i++) if (rivals[i].gameObject.activeInHierarchy) { if (!eng[i].isPlaying) { eng[i].time = i * .4f; eng[i].Play(); } eng[i].pitch = rivals[i].Rpm / 5000f; eng[i].volume = .28f + .32f * rivals[i].Load; } forest.volume = Mathf.Lerp(.55f, .1f, car.Speed / 25); }
    static void P(AudioClip c, float v = 1) { if (me) me.one.PlayOneShot(c, v); }
    public static void Beep() => P(me ? me.beep : null); public static void Go() => P(me ? me.go : null); public static void Tick() => P(me ? me.tick : null); public static void Choose() => P(me ? me.choose : null); public static void Bank() => P(me ? me.bank : null); public static void Lost() => P(me ? me.lost : null); public static void Win() => P(me ? me.win : null);
}
