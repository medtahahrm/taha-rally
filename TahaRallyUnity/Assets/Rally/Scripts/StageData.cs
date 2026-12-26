using System;
using UnityEngine;

// The stage exported from the browser game (unity-data/export.js). Metres, Unity axes.
[Serializable] public class RoadPoint { public float x, y, z, halfWidth; public string surface; }
[Serializable] public class StageObject { public string model; public float x, y, z; }
[Serializable] public class PaceNote { public int i, i1, dir, sev; public string kind; public bool hp, sq; }
[Serializable] public class StageMark { public string t; public int i; }
[Serializable] public class StageFile
{
    public string id, name, country;
    public float par, lengthM;
    public int startIndex, finishIndex;
    public RoadPoint[] road; public StageObject[] objects; public PaceNote[] notes; public StageMark[] marks;
}
