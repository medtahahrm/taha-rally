using System.Collections.Generic; using System.IO; using UnityEngine;

// Records your run and shows your best one as a see-through car in Time Attack.
public class Ghost : MonoBehaviour
{
    public RallyCar car; public GameObject body; const float Step = .1f; readonly List<float> rec = new(); float[] best; int route; bool recording, showing;
    static string File_(int r) => Path.Combine(Application.persistentDataPath, (Save.Test ? "test-ghost" : "ghost") + r + ".bin"); public static void ForgetTest() { if (Save.Test) for (int r = 0; r < 8; r++) File.Delete(File_(r)); }
    public void Begin(int r, bool show) { route = r; rec.Clear(); recording = true; best = null; if (show) try { if (File.Exists(File_(r))) { var b = File.ReadAllBytes(File_(r)); if (b.Length % 28 == 0) { best = new float[b.Length / 4]; System.Buffer.BlockCopy(b, 0, best, 0, b.Length); } } } catch (IOException e) { Debug.LogWarning("Ghost not loaded: " + e.Message); } showing = best != null && best.Length >= 14; body.SetActive(false); }
    public void Tick(float time)
    {
        if (recording && rec.Count / 7 <= time / Step) { var p = car.transform.position; var q = car.transform.rotation; rec.Add(p.x); rec.Add(p.y); rec.Add(p.z); rec.Add(q.x); rec.Add(q.y); rec.Add(q.z); rec.Add(q.w); }
        if (!showing) return; float f = time / Step; int i = (int)f * 7; if (i + 14 > best.Length) { body.SetActive(false); return; } f -= (int)f; Vector3 P(int k) => new(best[k], best[k + 1], best[k + 2]); Quaternion Q(int k) => new(best[k + 3], best[k + 4], best[k + 5], best[k + 6]);
        Vector3 at = Vector3.Lerp(P(i), P(i + 7), f); body.transform.SetPositionAndRotation(at, Quaternion.Slerp(Q(i), Q(i + 7), f)); body.SetActive((at - car.transform.position).sqrMagnitude > 20);
    }
    public void End(bool keep) { recording = showing = false; body.SetActive(false); if (!keep) return; try { var b = new byte[rec.Count * 4]; System.Buffer.BlockCopy(rec.ToArray(), 0, b, 0, b.Length); File.WriteAllBytes(File_(route), b); } catch (IOException e) { Debug.LogWarning("Ghost not saved: " + e.Message); } }
}
