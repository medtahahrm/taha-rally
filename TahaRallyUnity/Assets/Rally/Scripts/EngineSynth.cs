using System;

// A ten-cylinder engine made from its firing pulses: each bank's bursts ring through two exhaust pipes, then a soft clip.
public class EngineSynth
{
    readonly float sr; readonly Random rnd = new(5); double cyc; int last = -1; float env, env2, lp, dc, dcOut, whine, pop, popLp; readonly float[] pipeA, pipeB; int ia, ib; float la, lb; readonly float[] cyl = { 1f, .86f, 1.08f, .92f, 1.02f, .88f, 1.1f, .95f, .9f, 1.04f }; Band f1, f2, f3; float rpmS = 1100, loadS;
    public struct Band { float lo, bp; public float Run(float x, float f, float q) { lo += f * bp; float hi = x - lo - q * bp; bp += f * hi; return bp; } public float Low => lo; }
    public static float F(float hz, float sr) => 2 * MathF.Sin(MathF.PI * MathF.Min(hz, sr * .16f) / sr);
    public EngineSynth(float sampleRate) { sr = sampleRate; pipeA = new float[(int)(sr * .0041f)]; pipeB = new float[(int)(sr * .0057f)]; }
    float N() => (float)rnd.NextDouble() * 2 - 1;
    public void Pop() => pop = MathF.Max(pop, .7f + .5f * (float)rnd.NextDouble());
    public float Sample(float rpm, float load)
    {
        rpmS += (rpm - rpmS) * .0022f; loadS += (load - loadS) * .0016f; cyc += rpmS / 120.0 / sr * 10; if (cyc >= 10) cyc -= 10; int c = (int)cyc; float k = rpmS / 8600f, hit = 0;
        if (c != last) { last = c; float a = cyl[c] * (.94f + .12f * (float)rnd.NextDouble()); if ((c & 1) == 0) env += a; else env2 += a; hit = a * .5f; }
        float dec = MathF.Exp(-1f / (sr * (.0021f - .0011f * k))); env *= dec; env2 *= dec; float rough = N() * (.10f + .35f * loadS);
        float xa = env * (1 + rough) + hit, xb = env2 * (1 + rough); // the two banks, each into its own pipe
        float oa = pipeA[ia], ob = pipeB[ib]; la += (oa - la) * .42f; lb += (ob - lb) * .36f; pipeA[ia] = xa - la * .52f; pipeB[ib] = xb - lb * .50f; ia = (ia + 1) % pipeA.Length; ib = (ib + 1) % pipeB.Length;
        float s = xa * .55f + xb * .5f + oa * .5f + ob * .45f; dcOut = s - dc + .9965f * dcOut; dc = s; s = dcOut;
        float body = f1.Run(s, F(170 + 130 * k, sr), .55f) * .9f + f2.Run(s, F(520 + 420 * k, sr), .6f) * (.55f + .4f * loadS) + f3.Run(s, F(1500 + 1500 * k, sr), .7f) * (.12f + .42f * loadS * k);
        float open = .10f + .55f * (.25f + .75f * loadS) * (.4f + .6f * k); lp += (body + s * .22f - lp) * open; whine += rpmS / 60f * 7.3f / sr; if (whine > 1) whine -= 1;
        float w = MathF.Sin(whine * 6.2832f) * .035f * k * (.35f + .65f * loadS); if (pop > .001f) { popLp += (N() * pop - popLp) * .35f; pop *= .9984f; } else popLp *= .99f;
        return MathF.Tanh(lp * (1.0f + 1.5f * loadS)) * (.42f + .58f * loadS) * (.60f + .40f * k) + w + popLp * 1.2f;
    }
}
