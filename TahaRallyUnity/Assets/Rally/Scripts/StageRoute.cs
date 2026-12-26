using UnityEngine;

// The finished road as the game uses it: evenly indexed centre line in world space. Can be driven both ways.
public class StageRoute : MonoBehaviour
{
    public string stageName; public float halfWidth = 3.6f, grip = 1; public int startIndex, finishIndex, reverseFinish = 130;
    public Vector3[] points; public PaceNote[] notes; public GameObject startGate, reverseGate; Vector3[] p0; PaceNote[] n0; int s0, f0; public bool Reversed { get; private set; } public float Length { get; private set; }

    public void Use(bool reverse)
    {
        if (p0 == null) { p0 = points; n0 = notes; s0 = startIndex; f0 = finishIndex; } int n = p0.Length; Reversed = reverse;
        if (!reverse) { points = p0; notes = n0; startIndex = s0; finishIndex = f0; }
        else
        {
            points = (Vector3[])p0.Clone(); System.Array.Reverse(points); startIndex = n - 1 - f0; finishIndex = n - 1 - reverseFinish; notes = new PaceNote[n0.Length];
            for (int i = 0; i < n0.Length; i++) { var a = n0[n0.Length - 1 - i]; notes[i] = new PaceNote { i = n - 1 - Mathf.Max(a.i, a.i1), i1 = n - 1 - a.i, dir = -a.dir, sev = a.sev, kind = a.kind, hp = a.hp, sq = a.sq }; }
        }
        if (startGate) startGate.SetActive(!reverse); if (reverseGate) reverseGate.SetActive(reverse); Length = 0; for (int i = startIndex; i < finishIndex; i++) Length += Vector3.Distance(points[i], points[i + 1]);
    }
    public int Nearest(Vector3 p, int around, int span)
    {
        int best = Mathf.Clamp(around, 0, points.Length - 1); float bd = float.MaxValue;
        for (int i = Mathf.Max(0, around - span); i <= Mathf.Min(points.Length - 1, around + span); i++)
        { float dx = points[i].x - p.x, dz = points[i].z - p.z, d = dx * dx + dz * dz; if (d < bd) { bd = d; best = i; } }
        return best;
    }
    public Vector3 Forward(int i) { int a = Mathf.Clamp(i, 0, points.Length - 2); return (points[a + 1] - points[a]).normalized; }
}
