using UnityEngine;

// Progress and settings, kept between sessions.
public static class Save
{
    public static readonly string[] Upgrades = { "Engine", "Tyres", "Brakes", "Nitro" }; public const int MaxLevel = 5; public static bool Test;
    static int Get(string k, int d = 0) => Test ? d : PlayerPrefs.GetInt(k, d); static void Set(string k, int v) { if (Test) return; PlayerPrefs.SetInt(k, v); PlayerPrefs.Save(); }
    public static int Credits { get => Get("credits", 0); set => Set("credits", value); }
    public static int Level(int i) => Get("up" + i); public static int Cost(int i) => 600 + 500 * Level(i);
    public static bool Buy(int i) { if (Level(i) >= MaxLevel || Credits < Cost(i)) return false; int c = Cost(i); Credits -= c; Set("up" + i, Level(i) + 1); return true; }
    public static int Colour { get => Get("colour"); set => Set("colour", value); }
    public static int Volume { get => Get("volume", 8); set => Set("volume", value); } public static int Quality { get => Get("quality", 1); set => Set("quality", value); } public static int Shake { get => Get("shake", 1); set => Set("shake", value); } public static int Full { get => Get("full", 1); set => Set("full", value); }
    static int testStage; public static int Stage { get => Test ? testStage : Get("stage"); set { testStage = value; Set("stage", value); } } public static int Mode { get => Get("mode"); set => Set("mode", value); } public static int Route { get => Get("route"); set => Set("route", value); } public static int Sky { get => Get("sky"); set => Set("sky", value); } public static int Rivals { get => Get("rivals"); set => Set("rivals", value); }
    public static float Best(int route) => Test ? 0 : PlayerPrefs.GetFloat("best" + route, 0); public static void SetBest(int route, float t) { if (Test) return; PlayerPrefs.SetFloat("best" + route, t); PlayerPrefs.Save(); }
    public static void Apply(RallyCar c) { c.powerMul = 1 + .06f * Level(0); c.gripMul = 1 + .025f * Level(1); c.brakeMul = 1 + .07f * Level(2); c.nitroMul = 1 + .15f * Level(3); }
}
