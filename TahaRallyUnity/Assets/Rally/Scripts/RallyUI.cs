using System; using System.Collections.Generic; using System.Globalization; using System.Linq; using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.UI;

// All menus and the driving display, built in code. Look: Finnish road signs - sign yellow, spruce black, birch white.
public class RallyUI : MonoBehaviour
{
    public RallyGame game; public Font heavy, semi, medium;
    static readonly Color Ink = new(.045f, .062f, .055f), Birch = new(.95f, .94f, .89f), Yellow = new(1, .78f, .02f), Red = new(.87f, .12f, .09f), Moss = new(.66f, .71f, .63f);
    class Row { public RectTransform rt; public Text label, value; public Image bar, back; public Action choose; public Action<int> change; public Func<string> read; public Func<int> level; public Image[] pips; }
    readonly List<Row> rows = new(); int focus; Canvas canvas; RectTransform root, menu, hud; string screen = ""; Sprite round, fade, disc; float held; int heldDir; bool stickUp; Vector2 lastMouse; CanvasGroup group; float shown;
    // display parts
    Text clock, under, speed, gear, unit, call, callDist, next, chain, chainSub, flash, tip; Image sign, nitroIcon, dmg; UiLine rpmBack, rpmFront, nitroBack, nitroFront, callArrow, map; RectTransform signRt; Image[] dots; float flashAge = 9; bool flashGood; int noteShown = -1, bankShown; Vector2 mapC; float mapK;

    void Awake()
    {
        round = Shape(64, (x, y) => { float r = 14, dx = Mathf.Max(Mathf.Abs(x - 32) - 32 + r, 0), dy = Mathf.Max(Mathf.Abs(y - 32) - 32 + r, 0); return Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy)); }, 18); disc = Shape(64, (x, y) => Mathf.Clamp01(31 - Mathf.Sqrt((x - 32) * (x - 32) + (y - 32) * (y - 32))), 0); fade = Shape(64, (x, y) => Mathf.SmoothStep(1, 0, (x / 63f - .30f) / .70f), 0);
        var g = new GameObject("Canvas"); g.transform.SetParent(transform); canvas = g.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; var s = g.AddComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new(1920, 1080); s.matchWidthOrHeight = 1; root = (RectTransform)g.transform; menu = Holder("Menu"); hud = Holder("Hud"); group = menu.gameObject.AddComponent<CanvasGroup>(); game.style.Say += (t, good) => { Flash(t, good); if (good) Sfx.Bank(); else Sfx.Lost(); };
    }
    Sprite Shape(int n, Func<float, float, float> a, float border) { var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var p = new Color[n * n]; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) p[y * n + x] = new Color(1, 1, 1, a(x + .5f, y + .5f)); t.SetPixels(p); t.Apply(); return Sprite.Create(t, new Rect(0, 0, n, n), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect, Vector4.one * border); }
    RectTransform Holder(string n) { var r = new GameObject(n, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(root, false); r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; return r; }
    // corner: 0..1 anchor and pivot; at: offset from it; size in 1080p pixels
    RectTransform Place(GameObject g, Transform p, Vector2 corner, Vector2 at, Vector2 size) { var r = g.GetComponent<RectTransform>(); r.SetParent(p, false); r.anchorMin = r.anchorMax = r.pivot = corner; r.anchoredPosition = at; r.sizeDelta = size; return r; }
    Image Img(Transform p, Vector2 corner, Vector2 at, Vector2 size, Color c, Sprite s = null) { var g = new GameObject("i", typeof(RectTransform)); var i = g.AddComponent<Image>(); i.color = c; i.raycastTarget = false; if (s) { i.sprite = s; if (s == round) i.type = Image.Type.Sliced; } Place(g, p, corner, at, size); return i; }
    Text Txt(Transform p, Vector2 corner, Vector2 at, Vector2 size, string t, int px, Font f, Color c, TextAnchor al = TextAnchor.MiddleLeft, bool shadow = false) { var g = new GameObject("t", typeof(RectTransform)); var x = g.AddComponent<Text>(); x.font = f; x.fontSize = px; x.color = c; x.text = t; x.alignment = al; x.raycastTarget = false; x.horizontalOverflow = HorizontalWrapMode.Overflow; x.verticalOverflow = VerticalWrapMode.Overflow; if (shadow) { var sh = g.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, .55f); sh.effectDistance = new Vector2(2, -2); } Place(g, p, corner, at, size); return x; }
    UiLine Line(Transform p, Vector2 corner, Vector2 at, Vector2 size, float w, Color c) { var g = new GameObject("l", typeof(RectTransform)); var l = g.AddComponent<UiLine>(); l.width = w; l.color = c; l.raycastTarget = false; Place(g, p, corner, at, size).pivot = Vector2.one * .5f; return l; }
    static string T(float t) => t <= 0 ? "-" : TimeSpan.FromSeconds(t).ToString(@"m\:ss\.ff"); static string N(int v) => v.ToString("N0", CultureInfo.InvariantCulture);

    // ---------- menus ----------
    public void Menu() => Open("main");
    public void Finish() { Open("finish"); }
    void Clear() { rows.Clear(); foreach (Transform c in menu) Destroy(c.gameObject); focus = 0; shown = 0; }
    float top;
    void Head(string title, string sub = null, int px = 92) { top = -110; var t = Txt(menu, new(0, 1), new(110, top), new(900, 100), title, px, heavy, Birch, TextAnchor.UpperLeft); top -= px + 18; if (sub != null) { Txt(menu, new(0, 1), new(114, top), new(760, 40), sub, 30, medium, Moss, TextAnchor.UpperLeft); top -= 62; } top -= 26; }
    Row Add(string label, Action choose = null, Func<string> read = null, Action<int> change = null, Func<int> level = null)
    {
        var back = Img(menu, new(0, 1), new(90, top), new(660, 66), Color.clear, round); var r = new Row { rt = back.rectTransform, back = back, choose = choose, change = change, read = read, level = level }; r.bar = Img(back.transform, new(0, .5f), new(0, 0), new(8, 42), Color.clear, round); r.label = Txt(back.transform, new(0, .5f), new(30, 0), new(320, 60), label, 42, semi, Birch);
        if (level != null) { r.pips = new Image[Save.MaxLevel]; for (int i = 0; i < Save.MaxLevel; i++) r.pips[i] = Img(back.transform, new(0, .5f), new(230 + i * 40, 0), new(32, 14), Moss, round); }
        if (read != null) r.value = Txt(back.transform, new(1, .5f), new(-26, 0), new(360, 60), "", 36, medium, Birch, TextAnchor.MiddleRight); rows.Add(r); top -= 74; return r;
    }
    public void Open(string s, int at) { Open(s); focus = at; Paint(); }
    public void Open(string s)
    {
        screen = s; Clear(); hud.gameObject.SetActive(false); var scrim = Img(menu, new(0, .5f), Vector2.zero, new(s == "credits" ? 1700 : 1150, 3000), new Color(Ink.r, Ink.g, Ink.b, .93f), fade); game.chase.side = s == "pause" ? 0 : s == "credits" ? 21 : s == "garage" ? 12 : 10.5f; if (game.Now == RallyGame.State.Menu) { game.chase.near = s == "garage" ? 6.4f : 6.2f; game.chase.orbitAngle = s == "garage" ? 212 : s == "drive" ? 128 : 148; game.chase.height = s == "garage" ? .55f : .95f; }
        switch (s)
        {
            case "main":
                Head("TAHA RALLY", RallyGame.Stages[game.stage], 128); Add("Drive", () => Open("drive")); Add("Garage", () => Open("garage")); Add("Settings", () => Open("settings")); Add("Credits", () => Open("credits")); Add("Quit", Application.Quit); break;
            case "drive":
                Head("Drive"); void Cycle(ref int v, int d, int n) => v = ((v + d) % n + n) % n;
                Add("Stage", null, () => RallyGame.Stages[game.stage].Split(',')[0], d => game.GoStage(d)); Add("Mode", null, () => RallyGame.Modes[game.mode], d => { Cycle(ref game.mode, d, 2); Open("drive", 1); }); Add("Direction", null, () => game.reverse ? "Reversed" : "Forward", d => { game.reverse = !game.reverse; game.Refresh(); Info(); }); Add("Time of day", null, () => Atmosphere.Names[game.sky], d => { Cycle(ref game.sky, d, 3); game.Refresh(); }); if (game.mode == 0) Add("Rivals", null, () => RallyGame.Levels[game.level], d => Cycle(ref game.level, d, 3));
                top -= 20; Add("Start", game.Begin); Add("Back", () => Open("main")); infoText = Txt(menu, new(0, 1), new(118, top - 20), new(800, 160), "", 28, medium, Moss, TextAnchor.UpperLeft); infoText.lineSpacing = 1.15f; Info(); focus = rows.Count - 2; break;
            case "garage":
                Head("Garage"); purse = Txt(menu, new(0, 1), new(114, top + 14), new(600, 40), "", 34, semi, Yellow, TextAnchor.UpperLeft); top -= 46; int col = Save.Colour; Add("Paint", null, () => RallyGame.PaintNames[col], d => { Cycle(ref col, d, game.paints.Length); Save.Colour = col; game.Paint(col); });
                for (int i = 0; i < 4; i++) { int k = i; Add(Save.Upgrades[i], () => { if (Save.Buy(k)) Sfx.Bank(); else Sfx.Lost(); }, () => Save.Level(k) >= Save.MaxLevel ? "Full" : N(Save.Cost(k)), null, () => Save.Level(k)); } top -= 20; Add("Back", () => Open("main")); Txt(menu, new(0, 1), new(118, top - 16), new(700, 80), "Finish stages, win medals and drift to earn credits.", 28, medium, Moss, TextAnchor.UpperLeft); break;
            case "settings":
                Head("Settings"); Add("Volume", null, () => Save.Volume * 10 + "%", d => { Save.Volume = Mathf.Clamp(Save.Volume + d, 0, 10); game.Options(); }); Add("Graphics", null, () => Save.Quality == 0 ? "Fast" : "Best", d => { Save.Quality = 1 - Save.Quality; game.Options(); }); Add("Fullscreen", null, () => Save.Full == 1 ? "On" : "Off", d => { Save.Full = 1 - Save.Full; game.Options(); }); Add("Camera shake", null, () => Save.Shake == 1 ? "On" : "Off", d => Save.Shake = 1 - Save.Shake); top -= 20; Add("Back", () => Open("main"));
                Txt(menu, new(0, 1), new(118, top - 16), new(900, 260), "Drive  arrows or WASD\nHandbrake  Space\nNitro  Shift\nCamera  C\nBack on the road  R\nPause  Esc", 28, medium, Moss, TextAnchor.UpperLeft).lineSpacing = 1.15f; break;
            case "credits":
                Head("Credits"); var ct = Txt(menu, new(0, 1), new(114, top), new(1050, 560), "Car: \"Car Concept\" by Eric Chadwick, Darmstadt Graphics Group GmbH.\nLicence CC BY 4.0 (creativecommons.org/licenses/by/4.0). Changed: logos removed,\nrally lights, wing, light bar and exhausts added, parts joined and resized.\nBased on \"Free Concept Car 004\" by Unity Fan (public domain).\n\nGround, rocks, plants, bark and needles: Poly Haven (CC0).\n\nFont: Barlow Condensed by The Barlow Project Authors (SIL Open Font Licence 1.1).\n\nMade with Unity.", 30, medium, Birch, TextAnchor.UpperLeft); ct.lineSpacing = 1.18f; top -= 500; Add("Back", () => Open("main")); break;
            case "pause": Head("Paused"); Add("Continue", Resume); Add("Restart", () => { game.Pause(false); game.Begin(); }); Add("Main menu", () => { game.Pause(false); game.ToMenu(); }); break;
            case "finish":
                var x = game.Last; bool race = game.mode == 0; string[] pl = { "", "1st", "2nd", "3rd", "4th" }; Head(race ? pl[Mathf.Clamp(x.place, 1, 4)] + " place" : x.medal > 0 ? RallyGame.Medals[x.medal] + " medal" : "Stage done", x.record ? "New best time" : null, 112);
                void Fact(string a, string b, Color c) { Txt(menu, new(0, 1), new(118, top), new(300, 50), a, 34, medium, Moss, TextAnchor.UpperLeft); Txt(menu, new(0, 1), new(118, top), new(600, 50), b, 38, semi, c, TextAnchor.UpperRight); Img(menu, new(0, 1), new(118, top - 52), new(600, 2), new Color(1, 1, 1, .10f)); top -= 62; }
                Fact("Time", T(x.time), Birch); Fact("Best", T(x.best), Birch); if (race && x.medal > 0) Fact("Medal", RallyGame.Medals[x.medal], Birch); Fact("Style", N(x.style), Birch); Fact("Credits earned", "+" + N(x.earned), Yellow); top -= 30; Add("Drive again", game.Begin); Add("Garage", () => { game.ToMenu(); Open("garage"); }); Add("Main menu", game.ToMenu); break;
        }
        Paint();
    }
    Text infoText, purse; void Info() { if (!infoText) return; int r = game.Track; string km = (game.route.Length / 1000).ToString("0.0", CultureInfo.InvariantCulture); infoText.text = game.mode == 0 ? $"{RallyGame.Stages[game.stage]}, {km} km. Start last, finish first.\nBest time  {T(Save.Best(r))}" : $"{km} km against the clock and your own ghost.\nBest time  {T(Save.Best(r))}\nGold {T(RallyGame.Par[r, 0])}   Silver {T(RallyGame.Par[r, 1])}   Bronze {T(RallyGame.Par[r, 2])}"; }
    void Resume() { game.Pause(false); screen = ""; Clear(); hud.gameObject.SetActive(true); }
    void Paint()
    {
        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i]; bool on = i == focus; r.back.color = on ? new Color(Yellow.r, Yellow.g, Yellow.b, 1) : Color.clear; r.label.color = on ? Ink : Birch; if (r.value) { r.value.text = r.change != null && on ? "‹  " + r.read() + "  ›" : r.read(); r.value.color = on ? Ink : r.level != null ? Yellow : Moss; }
            if (r.pips != null) { int l = r.level(); for (int k = 0; k < r.pips.Length; k++) r.pips[k].color = k < l ? (on ? Ink : Yellow) : on ? new Color(0, 0, 0, .22f) : new Color(1, 1, 1, .16f); }
        }
        if (screen == "garage" && purse) purse.text = N(Save.Credits) + " credits"; if (screen == "drive") Info();
    }
    void Navigate()
    {
        var k = Keyboard.current; var g = Gamepad.current; var m = Mouse.current; int v = 0, h = 0; bool ok = false, back = false;
        if (k != null) { if (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame) v = -1; if (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) v = 1; if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) h = -1; if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) h = 1; ok = k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame; back = k.escapeKey.wasPressedThisFrame; }
        if (g != null) { Vector2 s = g.leftStick.ReadValue() + g.dpad.ReadValue(); if (s.magnitude < .4f) stickUp = false; else if (!stickUp && s.magnitude > .6f) { stickUp = true; if (Mathf.Abs(s.y) > Mathf.Abs(s.x)) v = s.y > 0 ? -1 : 1; else h = s.x > 0 ? 1 : -1; } ok |= g.buttonSouth.wasPressedThisFrame; back |= g.buttonEast.wasPressedThisFrame; }
        int was = focus; if (v != 0) focus = (focus + v + rows.Count) % rows.Count;
        if (m != null) { Vector2 p = m.position.ReadValue(); bool moved = (p - lastMouse).sqrMagnitude > 4; lastMouse = p; for (int i = 0; i < rows.Count; i++) if (RectTransformUtility.RectangleContainsScreenPoint(rows[i].rt, p)) { if (moved) focus = i; if (m.leftButton.wasPressedThisFrame) { focus = i; if (rows[i].change != null) { RectTransformUtility.ScreenPointToLocalPointInRectangle(rows[i].rt, p, null, out var l); h = l.x < rows[i].rt.rect.center.x + 60 ? -1 : 1; } else ok = true; } } }
        if (focus != was) { Sfx.Tick(); Paint(); } var r = rows[focus]; if (ok && r.change != null) { ok = false; h = 1; }
        if (h != 0 && r.change != null) { Sfx.Tick(); r.change(h); Paint(); } else if (ok && r.choose != null) { Sfx.Choose(); r.choose(); if (rows.Count > 0 && menu.gameObject.activeSelf) Paint(); } else if (back) { Sfx.Choose(); if (screen == "pause") Resume(); else if (screen == "finish") game.ToMenu(); else if (screen != "main") Open("main"); }
    }

    // ---------- driving display ----------
    public void Hud()
    {
        screen = ""; Clear(); hud.gameObject.SetActive(true); foreach (Transform c in hud) Destroy(c.gameObject); noteShown = -1; flashAge = 9; Vector2 tl = new(0, 1), tr = new(1, 1), br = new(1, 0), bl = new(0, 0), tc = new(.5f, 1), bc = new(.5f, 0), mid = new(.5f, .5f);
        clock = Txt(hud, tl, new(48, -34), new(400, 80), "", 76, heavy, Birch, TextAnchor.UpperLeft, true); under = Txt(hud, tl, new(50, -118), new(500, 40), "", 34, semi, Yellow, TextAnchor.UpperLeft, true);
        // co-driver's sign
        sign = Img(hud, tc, new(0, -34), new(236, 148), Yellow, round); signRt = sign.rectTransform; var inner = Img(sign.transform, mid, Vector2.zero, new(222, 134), Ink, round); Img(inner.transform, mid, Vector2.zero, new(212, 124), Yellow, round); callArrow = Line(sign.transform, mid, new(-52, -4), new(10, 10), 15, Ink); callArrow.arrow = true; call = Txt(sign.transform, mid, new(50, 2), new(110, 120), "", 104, heavy, Ink, TextAnchor.MiddleCenter); callDist = Txt(hud, tc, new(0, -188), new(300, 40), "", 32, semi, Birch, TextAnchor.UpperCenter, true); next = Txt(hud, tc, new(210, -80), new(170, 50), "", 34, semi, Birch, TextAnchor.UpperLeft, true);
        // dial
        var dial = new Vector2(-190, 180); Vector2 cc = br; Img(hud, br, dial + new Vector2(160, -160), new(320, 320), new Color(Ink.r, Ink.g, Ink.b, .55f), disc); rpmBack = Line(hud, br, dial, new(10, 10), 16, new Color(1, 1, 1, .16f)); rpmBack.Arc(140, -130, 130); var red = Line(hud, br, dial, new(10, 10), 16, new Color(Red.r, Red.g, Red.b, .75f)); red.Arc(140, 102, 130); rpmFront = Line(hud, br, dial, new(10, 10), 16, Birch); nitroBack = Line(hud, br, dial, new(10, 10), 8, new Color(1, 1, 1, .16f)); nitroBack.Arc(120, -130, 130); nitroFront = Line(hud, br, dial, new(10, 10), 8, Yellow);
        speed = Txt(hud, br, dial + new Vector2(120, -46), new(240, 100), "", 104, heavy, Birch, TextAnchor.MiddleCenter); unit = Txt(hud, br, dial + new Vector2(100, -84), new(200, 34), "km/h", 28, medium, Moss, TextAnchor.MiddleCenter); gear = Txt(hud, br, dial + new Vector2(60, -152), new(120, 60), "", 56, heavy, Yellow, TextAnchor.MiddleCenter);
        // stage map
        var pts = game.route.points; int s = game.route.startIndex, f = game.route.finishIndex; float x0 = 1e9f, x1 = -1e9f, z0 = 1e9f, z1 = -1e9f; for (int i = s; i <= f; i++) { x0 = Mathf.Min(x0, pts[i].x); x1 = Mathf.Max(x1, pts[i].x); z0 = Mathf.Min(z0, pts[i].z); z1 = Mathf.Max(z1, pts[i].z); } mapC = new((x0 + x1) / 2, (z0 + z1) / 2); mapK = 230 / Mathf.Max(x1 - x0, z1 - z0); var list = new List<Vector2>(); for (int i = s; i <= f; i += 8) list.Add(M(pts[i])); var centre = new Vector2(175, 170); var shade = Line(hud, bl, centre, new(10, 10), 11, new Color(Ink.r, Ink.g, Ink.b, .6f)); shade.Set(list); map = Line(hud, bl, centre, new(10, 10), 5, new Color(Birch.r, Birch.g, Birch.b, .85f)); map.Set(list);
        dots = new Image[game.rivals.Length + 1]; for (int i = 0; i < dots.Length; i++) { bool me = i == dots.Length - 1; dots[i] = Img(map.transform, mid, Vector2.zero, me ? new(22, 22) : new(16, 16), me ? Yellow : Red, disc); dots[i].gameObject.SetActive(me || game.mode == 0); }
        chain = Txt(hud, bc, new(0, 208), new(700, 70), "", 62, heavy, Yellow, TextAnchor.MiddleCenter, true); chainSub = Txt(hud, bc, new(0, 168), new(700, 40), "", 32, semi, Birch, TextAnchor.MiddleCenter, true); flash = Txt(hud, mid, new(0, 210), new(1200, 160), "", 120, heavy, Birch, TextAnchor.MiddleCenter, true); tip = Txt(hud, bc, new(0, 60), new(1400, 40), "Arrows or WASD drive   Space handbrake   Shift nitro   C camera   R back on the road   Esc pause", 28, medium, Birch, TextAnchor.MiddleCenter, true); LateUpdate();
    }
    Vector2 M(Vector3 p) => new Vector2(p.x - mapC.x, p.z - mapC.y) * mapK;
    public void Flash(string t, bool good) { if (!flash) return; flash.text = t; flash.color = good ? Birch : Red; flashGood = good; flashAge = 0; flash.fontSize = t == "GO" ? 170 : 92; }
    void Turn(PaceNote n)
    {
        float bend = n.hp ? 175 : n.sq ? 92 : Mathf.Lerp(82, 16, Mathf.InverseLerp(1, 6, n.sev)); var p = new List<Vector2> { new(0, -44), new(0, -18) }; Vector2 at = p[1]; float rad = n.hp ? 20 : n.sq ? 12 : 34, a = 0, step = 8; int c = Mathf.CeilToInt(bend / step); for (int i = 0; i < c; i++) { a += bend / c; float r = a * Mathf.Deg2Rad; at += new Vector2(Mathf.Sin(r), Mathf.Cos(r)) * rad * bend / c * Mathf.Deg2Rad; p.Add(at); } float e = a * Mathf.Deg2Rad; p.Add(at + new Vector2(Mathf.Sin(e), Mathf.Cos(e)) * (n.hp ? 14 : 20)); float cx = (p.Min(q => q.x) + p.Max(q => q.x)) / 2, cy = (p.Min(q => q.y) + p.Max(q => q.y)) / 2; callArrow.Set(p.Select(q => new Vector2((q.x - cx) * n.dir, q.y - cy)).ToList()); call.text = n.hp ? "H" : n.sq ? "S" : n.sev.ToString();
    }
    void Update()
    {
        bool esc = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame || Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame; if (screen == "" && esc && (game.Now == RallyGame.State.Run || game.Now == RallyGame.State.Count)) { game.Pause(true); Open("pause"); return; }
        if (screen != "" && rows.Count > 0) { shown += Time.unscaledDeltaTime; group.alpha = Mathf.Clamp01(shown * 6); menu.anchoredPosition = new Vector2(-40 * (1 - Mathf.SmoothStep(0, 1, shown * 4)), 0); if (shown > .08f) Navigate(); }
    }
    void LateUpdate()
    {
        if (!clock || !hud.gameObject.activeSelf) return; var c = game.car; float dt = Time.deltaTime; clock.text = TimeSpan.FromSeconds(game.Clock).ToString(@"m\:ss\.ff"); int r = game.Track; under.text = game.mode == 0 ? game.Place() + " / " + (game.rivals.Length + 1) : "Gold " + T(RallyGame.Par[r, 0]);
        speed.text = (c.Speed * 3.6f).ToString("0"); gear.text = c.Gear < 0 ? "R" : game.Now == RallyGame.State.Count ? "N" : c.Gear.ToString(); float q = Mathf.Clamp01(c.Rpm / 9000); rpmFront.Arc(140, -130, -130 + 260 * q); rpmFront.color = c.Rpm > 8000 ? Red : Birch; nitroFront.Arc(120, -130, -130 + 260 * Mathf.Max(.002f, c.nitro)); nitroFront.color = c.nitroOn ? Birch : Yellow; if (c.damage > .5f) unit.text = "damaged"; else unit.text = "km/h";
        for (int i = 0; i < dots.Length; i++) { bool me = i == dots.Length - 1; dots[i].rectTransform.anchoredPosition = M((me ? c : game.rivals[i]).transform.position); }
        PaceNote a = null, b = null; int ai = -1; if (game.Now != RallyGame.State.Finish) for (int i = 0; i < game.route.notes.Length; i++) { var n = game.route.notes[i]; if (n.kind != "turn" || n.i1 <= game.At) continue; if (a == null) { a = n; ai = i; } else { b = n; break; } }
        bool show = a != null && a.i - game.At < 190; sign.gameObject.SetActive(show); callDist.gameObject.SetActive(show); next.gameObject.SetActive(show && b != null && b.i - a.i1 < 70);
        if (show) { if (ai != noteShown) { noteShown = ai; Turn(a); signRt.localScale = Vector3.one * 1.18f; if (b != null) next.text = "then " + (b.hp ? "hairpin" : b.sq ? "square" : b.sev.ToString()) + (b.dir > 0 ? " right" : " left"); } int m = a.i - game.At; callDist.text = m > 4 ? (m / 10 * 10 + 10) + " m" : "now"; signRt.localScale = Vector3.Lerp(signRt.localScale, Vector3.one, 1 - Mathf.Exp(-9 * dt)); }
        var s = game.style; if (s.Chain > 20) { chain.text = N(Mathf.RoundToInt(s.Chain)) + (s.Mult > 1 ? "  x" + s.Mult : ""); chainSub.text = s.LabelAge < 1.4f ? s.Label : ""; } else { chain.text = ""; chainSub.text = ""; }
        flashAge += dt; if (game.Now == RallyGame.State.Count) { int n = Mathf.CeilToInt(game.CountDown); flash.text = n <= 3 && n > 0 ? n.ToString() : ""; flash.fontSize = 170; flash.color = Birch; flash.rectTransform.localScale = Vector3.one * (1 + .25f * Mathf.Repeat(game.CountDown, 1)); } else { flash.rectTransform.localScale = Vector3.one * (1 + .2f * Mathf.Exp(-flashAge * 12)); var k = flash.color; k.a = Mathf.Clamp01((1.3f - flashAge) * 3); flash.color = k; } tip.gameObject.SetActive(game.Clock < 6 && game.Now != RallyGame.State.Finish);
    }
}
