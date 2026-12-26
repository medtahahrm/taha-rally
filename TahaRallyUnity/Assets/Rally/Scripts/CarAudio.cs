using System; using UnityEngine;

// Everything you hear from your own car, made live: engine, turbo, gravel under the tyres, sliding, wind and nitro.
[RequireComponent(typeof(AudioSource))]
public class CarAudio : MonoBehaviour
{
    public RallyCar car; public float soft = 1; /* below 1 = snow: fewer stones, duller */ [NonSerialized] public bool inside, quiet; volatile float rpm = 1100, load, speed, skid, gravel, nitro, muffle, gain; float g = 0, sSkid, sGrav, sNit, sWind, turbo, turboPh, prevLoad; EngineSynth eng; float sr; System.Random rnd; EngineSynth.Band bG, bS, bW, bN, bP, bM; float ping, out1; int popWait; float popTime;
    void Awake() { sr = AudioSettings.outputSampleRate; eng = new EngineSynth(sr); rnd = new System.Random(3); var a = GetComponent<AudioSource>(); var c = AudioClip.Create("carrier", (int)sr, 1, (int)sr, false); var ones = new float[(int)sr]; Array.Fill(ones, 1f); c.SetData(ones, 0); a.clip = c; a.loop = true; a.spatialBlend = 0; a.priority = 0; a.Play(); }
    void OnEnable() { if (car) car.Shifted += Shifted; }
    void OnDisable() { if (car) car.Shifted -= Shifted; }
    void Shifted() { if (car.Rpm > 6200 && car.throttle > .7f) popWait = 1; }
    void Update()
    {
        rpm = car.Rpm; load = car.Load; speed = car.Speed; skid = Mathf.Clamp01((car.Skid - 1.2f) / 7) * (car.Grounded > 0 ? 1 : 0); gravel = car.Grounded / 4f * Mathf.Lerp(.35f, 1, car.OnGravel); nitro = car.nitroOn ? 1 : 0; muffle = inside ? 1 : 0; gain = quiet ? 0 : 1;
        if (prevLoad > .6f && car.Load < .3f && car.Rpm > 5200) popTime = .55f; prevLoad = Mathf.MoveTowards(prevLoad, car.Load, Time.deltaTime * 6); if (popTime > 0) { popTime -= Time.deltaTime; if (UnityEngine.Random.value < Time.deltaTime * 15) popWait = 1; }
    }
    void OnAudioFilterRead(float[] d, int ch)
    {
        if (eng == null) return; float R() => (float)rnd.NextDouble(); if (popWait > 0) { popWait = 0; eng.Pop(); }
        float v = speed, wind = Mathf.Clamp01(v / 62), grainRate = v * 7 * gravel * soft * soft / sr, fG = EngineSynth.F((260 + v * 13) * soft, sr), fS = EngineSynth.F((620 + v * 16) * Mathf.Lerp(.5f, 1, soft), sr), fW = EngineSynth.F(240 + v * 9, sr), fN = EngineSynth.F(4200, sr), fP = EngineSynth.F(2300, sr), fM = EngineSynth.F(900, sr);
        for (int i = 0; i < d.Length; i += ch)
        {
            g += (gain - g) * .0004f; sSkid += (skid - sSkid) * .0006f; sGrav += (gravel * Mathf.Clamp01(v / 30) - sGrav) * .0008f; sNit += (nitro - sNit) * .0005f; sWind += (wind * wind - sWind) * .0003f; turbo += (load * rpm / 8600f - turbo) * .00006f; turboPh += (2600 + 5200 * turbo) / sr; if (turboPh > 1) turboPh -= 1;
            float n = R() * 2 - 1, e = eng.Sample(rpm, load) * .50f + MathF.Sin(turboPh * 6.2832f) * turbo * turbo * .012f; if (R() < grainRate) ping = .5f + .5f * R(); ping *= .985f;
            float road = bG.Run(n, fG, 1.2f) * sGrav * .13f + bP.Run(n * ping, fP, .5f) * .10f + bS.Run(n, fS, .8f) * sSkid * .20f, air = bW.Run(n, fW, 1.4f) * sWind * .16f, nit = (bN.Run(n, fN, .6f) * .11f + bW.Low * .10f) * sNit;
            float s = e + road + air + nit; if (muffle > 0) { bM.Run(s, fM, 1.1f); s = s * .28f + bM.Low * .72f; } s = MathF.Tanh(s * 1.05f) * .82f * g; for (int c = 0; c < ch; c++) d[i + c] = s;
        }
    }
}
