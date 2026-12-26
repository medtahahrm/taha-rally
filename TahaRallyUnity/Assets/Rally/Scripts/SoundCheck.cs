using System; using System.IO; using UnityEngine;

// Test only: records what the game is playing so the sound can be measured.
public class SoundCheck : MonoBehaviour
{
    float[] buf; int n; int rate; readonly object gate = new();
    public void Begin(float seconds) { rate = AudioSettings.outputSampleRate; lock (gate) { buf = new float[(int)(seconds * rate)]; n = 0; } }
    void OnAudioFilterRead(float[] d, int ch) { lock (gate) { if (buf == null) return; for (int i = 0; i < d.Length && n < buf.Length; i += ch) buf[n++] = d[i]; } }
    public void Write(string path) { lock (gate) { using var w = new BinaryWriter(File.Create(path)); int b = n * 2; w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + b); w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(b); for (int i = 0; i < n; i++) w.Write((short)(Math.Clamp(buf[i], -1, 1) * 32767)); } }
}
