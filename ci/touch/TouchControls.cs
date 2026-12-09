// Touch controls for the iPhone port: round, see-through buttons named after the game's own actions.
// The game reads keys and the mouse through UnityEngine.Input. ci/touch/patch.py points
// those calls in the game's own scripts at TInput, which passes the real input through
// unchanged and adds the on-screen controls on top, so the game logic stays 1:1:
//   joystick (appears under the thumb, left side) -> "Horizontal" / "Vertical"
//   drag right side  -> "Mouse X" / "Mouse Y"
//   USE   -> Space and the left mouse button     TAKE  -> E
//   SHAKE -> right mouse button (shake the soda)  RUN   -> LeftShift while held
//   ITEM  -> scroll wheel up (next item)          MENU  -> Escape (back to the menu, as on PC)
// Also, on the main menu: a GRAPHICS HIGH/LOW switch (on by default: full resolution, anti-aliasing,
// shadows, ambient occlusion, bloom) and a 120 FPS switch (off by default: 60 fps keeps the phone cool),
// both saved between launches. The game's PC key hints are reworded for the touch buttons.
// The controls show only while the game has the cursor locked (gameplay). In menus a tap is
// a mouse click, as Unity already does with touches. Using a controller hides them; a touch
// brings them back.
// Lab: launch argument -labAutoKeys "sec:Key:hold,sec:move:x:y:dur,sec:look:dx:dy:dur,sec:tap:fx:fy".
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class TInput
{
    internal static readonly HashSet<KeyCode> held = new HashSet<KeyCode>(), down = new HashSet<KeyCode>(), up = new HashSet<KeyCode>();
    internal static Vector2 move, look;
    internal static float scroll;
    internal static bool active;   // controls on screen (gameplay)

    static bool Locked => Cursor.lockState == CursorLockMode.Locked;

    public static float GetAxis(string name) => Axis(name, UnityEngine.Input.GetAxis(name));
    public static float GetAxisRaw(string name) => Axis(name, UnityEngine.Input.GetAxisRaw(name));

    static float Axis(string name, float real)
    {
        switch (name)
        {
            case "Horizontal": return Mathf.Clamp(real + move.x, -1f, 1f);
            case "Vertical": return Mathf.Clamp(real + move.y, -1f, 1f);
            // while playing, touches must not turn into mouse movement; only the look area does
            case "Mouse X": return (Locked && Input.touchCount > 0 ? 0f : real) + look.x;
            case "Mouse Y": return (Locked && Input.touchCount > 0 ? 0f : real) + look.y;
            default: return real;
        }
    }

    public static bool GetKey(KeyCode k) => UnityEngine.Input.GetKey(k) || held.Contains(k);
    public static bool GetKeyDown(KeyCode k) => UnityEngine.Input.GetKeyDown(k) || down.Contains(k);
    public static bool GetKeyUp(KeyCode k) => UnityEngine.Input.GetKeyUp(k) || up.Contains(k);

    // A touch is also a left click (Unity's mouse emulation). While playing, that would fire the
    // "use" action whenever the joystick is touched, so then only the SPACE button clicks.
    static bool RealMouse => !(Locked && Input.touchCount > 0);
    public static bool GetMouseButton(int b) => (RealMouse && UnityEngine.Input.GetMouseButton(b)) || held.Contains(KeyCode.Mouse0 + b);
    public static bool GetMouseButtonDown(int b) => (RealMouse && UnityEngine.Input.GetMouseButtonDown(b)) || down.Contains(KeyCode.Mouse0 + b);
    public static bool GetMouseButtonUp(int b) => (RealMouse && UnityEngine.Input.GetMouseButtonUp(b)) || up.Contains(KeyCode.Mouse0 + b);
    public static bool anyKeyDown => UnityEngine.Input.anyKeyDown || down.Count > 0;
    public static Vector3 mousePosition => UnityEngine.Input.mousePosition;
    public static Vector2 mouseScrollDelta => UnityEngine.Input.mouseScrollDelta + new Vector2(0f, scroll);
    public static int touchCount => UnityEngine.Input.touchCount;
    public static Touch[] touches => UnityEngine.Input.touches;
}

[DefaultExecutionOrder(-10000)]
public class TouchControls : MonoBehaviour
{
    class Btn { public string label; public KeyCode[] keys; public Vector2 pos; public float r; public bool hold; public RectTransform rt; public Image fill, ring; public int finger = -1; public bool scroll, on; }

    // look speed: canvas units of drag -> "Mouse X" units (a PC mouse gives about 0.1 per pixel)
    const float LookSpeed = 0.3f;

    readonly List<Btn> btns = new List<Btn>();
    Canvas menuCanvas;
    Text gfxText, fpsText;
    RectTransform gfxRt, fpsRt;
    RectTransform root, stickBase, stickKnob;
    Image stickRing, knobFill;
    Canvas canvas;
    int stickFinger = -1, lookFinger = -1;
    Vector2 stickHome, stickCenter, lastLook;
    float stickRadius;
    bool hiddenByPad;
    readonly List<(float t, string a)> lab = new List<(float, string)>();
    readonly List<(float end, KeyCode k)> labHeld = new List<(float, KeyCode)>();
    Vector2 labMove, labLook; float labMoveEnd, labLookEnd;

    static readonly Color FillIdle = new Color(0.06f, 0.07f, 0.1f, 0.38f), FillOn = new Color(0.85f, 0.15f, 0.3f, 0.55f);
    static readonly Color RingIdle = new Color(1f, 1f, 1f, 0.55f), RingOn = new Color(1f, 1f, 1f, 0.95f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        FrameRate();
        ApplyGraphics();
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => { FrameRate(); ApplyGraphics(); };
        if (!Application.isMobilePlatform && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-labTouch") < 0) return;
        var go = new GameObject("TouchControls");
        DontDestroyOnLoad(go);
        go.AddComponent<TouchControls>();
    }

    // The game locks 60 fps (or none, which is 30 on a phone) in each scene's Awake; after that,
    // run at the screen's own rate: 120 on ProMotion iPhones, 60 elsewhere.
    public static bool HighGraphics { get => PlayerPrefs.GetInt("ci_gfx_high", 1) == 1; set { PlayerPrefs.SetInt("ci_gfx_high", value ? 1 : 0); PlayerPrefs.Save(); ApplyGraphics(); } }
    public static bool Fps120 { get => PlayerPrefs.GetInt("ci_fps120", 0) == 1; set { PlayerPrefs.SetInt("ci_fps120", value ? 1 : 0); PlayerPrefs.Save(); FrameRate(); } }

    // HIGH is the look of the PC game; LOW drops the costly parts so the phone stays cool.
    static void ApplyGraphics()
    {
        if (!Application.isMobilePlatform) return;
        bool hi = HighGraphics;
        if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset a)
        {
            a.renderScale = hi ? 1f : 0.7f;
            a.msaaSampleCount = hi ? 2 : 1;
            a.shadowDistance = hi ? 40f : 0f;   // 0: no shadow maps at all
            var feats = typeof(ScriptableRenderer).GetProperty("rendererFeatures", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(a.scriptableRenderer) as List<ScriptableRendererFeature>;
            if (feats != null) foreach (var f in feats) if (f != null && f.GetType().Name.Contains("AmbientOcclusion")) f.SetActive(hi);
        }
        foreach (var v in Object.FindObjectsOfType<Volume>(true))
            if (v.sharedProfile != null && v.sharedProfile.TryGet<Bloom>(out var b)) b.active = hi;
        foreach (var c in Object.FindObjectsOfType<Camera>(true))
        {
            var d = c.GetComponent<UniversalAdditionalCameraData>();
            if (d != null && d.renderType == CameraRenderType.Base) d.antialiasing = hi ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.None;
        }
    }

    // Shown on the main menu only (the cans menu), top right.
    static bool InMenu() => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.ToLower().Contains("menu");

    // The game's hints name PC keys; on a phone, name the touch buttons instead.
    public static string Touchify(string s)
    {
        if (!Application.isMobilePlatform || string.IsNullOrEmpty(s) || PlayerPrefs.GetInt("usingGamepad", 0) == 1) return s;
        s = s.Replace("<i>[ 1 ]</i> AND <i>[ 2 ]</i> OR <i>[ WHEEL ]</i>", "<i>[ ITEM ]</i>")
             .Replace("<i>[ SPACE ]</i> OR <i>[ LMB ]</i>", "<i>[ USE ]</i>")
             .Replace("[ SPACE ] OR [ LMB ]", "[ USE ]");
        foreach (var (k, b) in new[] { ("SPACE", "USE"), ("LMB", "USE"), ("RMB", "SHAKE"), ("E", "TAKE"), ("L SHIFT", "RUN"), ("ESC", "MENU") })
            s = s.Replace("[ " + k + " ]", "[ " + b + " ]").Replace("[" + k + "]", "[ " + b + " ]").Replace("[ " + k + "]", "[ " + b + " ]");
        return s;
    }
    public const string MenuControlsText = "Here's The  Controls:  <b>LEFT THUMB</b> MOVE,  <b>DRAG RIGHT SIDE</b> LOOK,  [ USE ] <b>USE</b>,  [ SHAKE ] <b>SHAKE SODA</b>,<br>[ TAKE ] <b>TAKE/USE</b>,  [ ITEM ] <b>SELECT ITEMS</b>,  HOLD [ RUN ] <b>RUN</b>";

    static void FrameRate()
    {
        if (!Application.isMobilePlatform) return;
#if UNITY_2022_2_OR_NEWER
        int hz = Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);
#else
        int hz = Screen.currentResolution.refreshRate;
#endif
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = Fps120 ? Mathf.Max(60, hz) : 60;
    }

    static Sprite disc, ring;
    static Sprite Make(bool hollow)
    {
        const int n = 256;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[n * n];
        float c = n / 2f, outer = n / 2f - 2f, inner = outer - 9f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(c, c));
                float a = Mathf.Clamp01(outer - d + 0.5f);                       // anti-aliased outer edge
                if (hollow) a *= Mathf.Clamp01(d - inner + 0.5f);                 // and inner edge
                px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
    }
    static Sprite Disc() => disc ? disc : (disc = Make(false));
    static Sprite Ring() => ring ? ring : (ring = Make(true));

    void Start()
    {
        canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 1f;
        root = (RectTransform)transform;

        stickRadius = 140f;
        stickBase = MakeImage("Stick", stickRadius * 2f, Disc(), new Color(0.06f, 0.07f, 0.1f, 0.3f));
        stickRing = MakeImage("Ring", stickRadius * 2f, Ring(), new Color(1f, 1f, 1f, 0.4f)).GetComponent<Image>();
        stickRing.rectTransform.SetParent(stickBase, false);
        stickKnob = MakeImage("Knob", 112f, Disc(), new Color(1f, 1f, 1f, 0.5f));
        stickKnob.SetParent(stickBase, false);
        knobFill = stickKnob.GetComponent<Image>();

        // right-hand cluster around the thumb's resting place, in canvas units from the bottom-right corner
        AddButton("USE", new Vector2(-205, 205), 120, false, KeyCode.Space, KeyCode.Mouse0);
        AddButton("TAKE", new Vector2(-435, 140), 80, false, KeyCode.E);
        AddButton("RUN", new Vector2(-390, 378), 74, true, KeyCode.LeftShift);
        AddButton("SHAKE", new Vector2(-150, 448), 74, false, KeyCode.Mouse1);
        var item = AddButton("ITEM", new Vector2(-150, 650), 64, false);   // above SHAKE, clear of the item in your hand
        item.scroll = true;
        AddButton("MENU", new Vector2(0, 0), 52, false, KeyCode.Escape);   // top-left, placed in Layout
        BuildMenuSettings();

        ParseLab();
        Layout();
    }

    RectTransform MakeImage(string name, float size, Sprite sprite, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(root, false);
        rt.sizeDelta = new Vector2(size, size);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return rt;
    }

    Btn AddButton(string label, Vector2 pos, float r, bool hold, params KeyCode[] keys)
    {
        var b = new Btn { label = label, keys = keys, pos = pos, r = r, hold = hold };
        b.rt = MakeImage("Btn " + label, r * 2f, Disc(), FillIdle);
        b.fill = b.rt.GetComponent<Image>();
        b.ring = MakeImage("Ring", r * 2f, Ring(), RingIdle).GetComponent<Image>();
        b.ring.rectTransform.SetParent(b.rt, false);
        var t = new GameObject("Label", typeof(RectTransform), typeof(Text), typeof(Shadow)).GetComponent<Text>();
        t.rectTransform.SetParent(b.rt, false);
        t.rectTransform.sizeDelta = b.rt.sizeDelta;
        t.text = label;
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = Mathf.RoundToInt(r * (label.Length >= 5 ? 0.36f : label.Length == 4 ? 0.42f : 0.5f));
        t.fontStyle = FontStyle.Bold;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = new Color(1f, 1f, 1f, 0.92f);
        t.raycastTarget = false;
        var sh = t.GetComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.6f);
        sh.effectDistance = new Vector2(2f, -2f);
        btns.Add(b);
        return b;
    }

    // Keep everything clear of the notch and the home bar (Screen.safeArea), in canvas units.
    void Layout()
    {
        float k = 1080f / Screen.height;
        Rect safe = Screen.safeArea;
        float left = safe.xMin * k + 40f, right = (Screen.width - safe.xMax) * k + 40f, bottom = safe.yMin * k + 30f, top = (Screen.height - safe.yMax) * k + 30f;
        Vector2 size = new Vector2(Screen.width * k, 1080f);
        stickHome = new Vector2(left + stickRadius + 70f, bottom + stickRadius + 200f);   // above the health bar
        if (stickFinger < 0) { stickCenter = stickHome; Place(stickBase, stickCenter); }
        foreach (var b in btns)
        {
            if (b.label == "MENU") Place(b.rt, new Vector2(left + b.r + 10f, size.y - top - b.r));
            else Place(b.rt, new Vector2(size.x - right + b.pos.x, bottom + b.pos.y));
        }
    }

    void BuildMenuSettings()
    {
        var go = new GameObject("MenuSettings", typeof(RectTransform));
        DontDestroyOnLoad(go);
        menuCanvas = go.AddComponent<Canvas>();
        menuCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        menuCanvas.sortingOrder = 32001;
        var sc = go.AddComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920, 1080);
        sc.matchWidthOrHeight = 1f;
        gfxRt = Pill(go.transform, out gfxText);
        fpsRt = Pill(go.transform, out fpsText);
        menuCanvas.enabled = false;
    }

    RectTransform Pill(Transform parent, out Text label)
    {
        var bg = new GameObject("Pill", typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)bg.transform;
        rt.SetParent(parent, false);
        rt.sizeDelta = new Vector2(380, 84);
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        var img = bg.GetComponent<Image>();
        img.color = new Color(0.06f, 0.07f, 0.1f, 0.6f);
        img.raycastTarget = false;
        label = new GameObject("Label", typeof(RectTransform), typeof(Text), typeof(Shadow)).GetComponent<Text>();
        label.rectTransform.SetParent(rt, false);
        label.rectTransform.sizeDelta = rt.sizeDelta;
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = 34;
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;
        label.raycastTarget = false;
        return rt;
    }

    void MenuSettings(bool show)
    {
        if (menuCanvas.enabled != show) menuCanvas.enabled = show;
        if (!show) return;
        float k = 1080f / Screen.height;
        Rect safe = Screen.safeArea;
        float right = (Screen.width - safe.xMax) * k + 40f, top = (Screen.height - safe.yMax) * k + 30f, w = Screen.width * k;
        gfxRt.anchoredPosition = new Vector2(w - right - 190f, 1080f - top - 42f);
        fpsRt.anchoredPosition = new Vector2(w - right - 190f, 1080f - top - 42f - 104f);
        gfxText.text = "GRAPHICS: " + (HighGraphics ? "HIGH" : "LOW");
        fpsText.text = "120 FPS: " + (Fps120 ? "ON" : "OFF");
        foreach (var t in Input.touches)
        {
            if (t.phase != TouchPhase.Began) continue;
            Vector2 p = ToCanvas(t.position);
            if (Hit(gfxRt, p)) HighGraphics = !HighGraphics;
            else if (Hit(fpsRt, p)) Fps120 = !Fps120;
        }
    }

    static bool Hit(RectTransform rt, Vector2 p) => Mathf.Abs(p.x - rt.anchoredPosition.x) <= rt.sizeDelta.x / 2f + 10f && Mathf.Abs(p.y - rt.anchoredPosition.y) <= rt.sizeDelta.y / 2f + 10f;

    static void Place(RectTransform rt, Vector2 p)
    {
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.anchoredPosition = p;
    }

    Vector2 ToCanvas(Vector2 screen) => screen * (1080f / Screen.height);

    void Update()
    {
        TInput.down.Clear();
        TInput.up.Clear();
        TInput.scroll = 0f;
        TInput.look = Vector2.zero;

        bool playing = Cursor.lockState == CursorLockMode.Locked;
        var g = UnityEngine.InputSystem.Gamepad.current;   // a controller in use hides the touch controls (G3)
        if (g != null && (g.leftStick.ReadValue().sqrMagnitude > 0.1f || g.rightStick.ReadValue().sqrMagnitude > 0.1f
            || g.buttonSouth.isPressed || g.buttonEast.isPressed || g.buttonWest.isPressed || g.buttonNorth.isPressed
            || g.startButton.isPressed || g.leftTrigger.isPressed || g.rightTrigger.isPressed)) hiddenByPad = true;
        if (Input.touchCount > 0) hiddenByPad = false;
        bool show = playing && !hiddenByPad;
        if (canvas.enabled != show) { canvas.enabled = show; if (!show) ReleaseAll(); }
        TInput.active = show;
        MenuSettings(!playing && InMenu());

        if (show)
        {
            Layout();
            foreach (var t in Input.touches) OnTouch(t);
            // a finger that left without an "ended" event (app switch, alert) must not leave a key held
            foreach (var b in btns)
                if (b.finger >= 0 && !FingerDown(b.finger)) { b.finger = -1; Press(b, false); }
            if (stickFinger >= 0 && !FingerDown(stickFinger)) StickUp();
            if (lookFinger >= 0 && !FingerDown(lookFinger)) lookFinger = -1;
        }
        RunLab();
    }

    static bool FingerDown(int id)
    {
        for (int i = 0; i < Input.touchCount; i++)
        {
            var t = Input.GetTouch(i);
            if (t.fingerId == id && t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled) return true;
        }
        return false;
    }

    void OnTouch(UnityEngine.Touch t)
    {
        Vector2 p = ToCanvas(t.position);
        float width = Screen.width * (1080f / Screen.height);
        if (t.phase == TouchPhase.Began)
        {
            foreach (var b in btns)
                if (b.finger < 0 && Vector2.Distance(p, b.rt.anchoredPosition) <= b.r * 1.2f)
                {
                    b.finger = t.fingerId;
                    Press(b, true);
                    return;
                }
            if (stickFinger < 0 && p.x < width * 0.4f)
            {
                // the stick comes to the thumb (kept fully on screen), so it never needs aiming
                stickFinger = t.fingerId;
                stickCenter = new Vector2(Mathf.Max(p.x, stickRadius + 20f), Mathf.Clamp(p.y, stickRadius + 20f, 1080f - stickRadius - 20f));
                Place(stickBase, stickCenter);
                stickRing.color = new Color(1f, 1f, 1f, 0.75f);
                knobFill.color = new Color(1f, 1f, 1f, 0.75f);
                Stick(p);
                return;
            }
            if (lookFinger < 0 && p.x >= width * 0.4f) { lookFinger = t.fingerId; lastLook = t.position; return; }
        }
        bool end = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
        if (t.fingerId == stickFinger)
        {
            if (end) StickUp();
            else Stick(p);
        }
        else if (t.fingerId == lookFinger)
        {
            if (end) lookFinger = -1;
            else
            {
                TInput.look += (t.position - lastLook) * (1080f / Screen.height) * LookSpeed;
                lastLook = t.position;
            }
        }
        else
            foreach (var b in btns)
                if (b.finger == t.fingerId && end) { b.finger = -1; Press(b, false); }
    }

    void Stick(Vector2 p)
    {
        Vector2 d = Vector2.ClampMagnitude(p - stickCenter, stickRadius);
        stickKnob.anchoredPosition = d;
        Vector2 v = d / stickRadius;
        TInput.move = v.magnitude < 0.12f ? Vector2.zero : v;
    }

    void StickUp()
    {
        stickFinger = -1;
        TInput.move = Vector2.zero;
        stickKnob.anchoredPosition = Vector2.zero;
        stickCenter = stickHome;
        Place(stickBase, stickCenter);
        stickRing.color = new Color(1f, 1f, 1f, 0.4f);
        knobFill.color = new Color(1f, 1f, 1f, 0.5f);
    }

    void Press(Btn b, bool on)
    {
        b.on = on;
        b.fill.color = on ? FillOn : FillIdle;
        b.ring.color = on ? RingOn : RingIdle;
        b.rt.localScale = Vector3.one * (on ? 0.92f : 1f);
        if (b.scroll) { if (on) TInput.scroll += 1f; return; }
        foreach (var k in b.keys)
        {
            if (on) { if (TInput.held.Add(k)) TInput.down.Add(k); }
            else if (TInput.held.Remove(k)) TInput.up.Add(k);
        }
    }

    void ReleaseAll()
    {
        foreach (var b in btns) if (b.finger >= 0) { b.finger = -1; Press(b, false); }
        lookFinger = -1;
        if (stickFinger >= 0) StickUp();
        TInput.move = Vector2.zero;
    }

    // ---- lab hooks (Simulator tests): -labAutoKeys "sec:Key:hold,sec:move:x:y:dur,sec:look:dx:dy:dur"
    void ParseLab()
    {
        var args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, "-labAutoKeys");
        if (i < 0 || i + 1 >= args.Length) return;
        foreach (var part in args[i + 1].Split(','))
        {
            int c = part.IndexOf(':');
            if (c > 0 && float.TryParse(part.Substring(0, c), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var t))
                lab.Add((t, part.Substring(c + 1)));
        }
        Debug.Log("lab: " + lab.Count + " scripted inputs");
    }

    static float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);

    void RunLab()
    {
        float now = Time.realtimeSinceStartup;
        for (int i = lab.Count - 1; i >= 0; i--)
        {
            if (lab[i].t > now) continue;
            var a = lab[i].a.Split(':');
            lab.RemoveAt(i);
            Debug.Log("lab: " + string.Join(":", a));
            if (a[0] == "move") { labMove = new Vector2(F(a[1]), F(a[2])); labMoveEnd = now + F(a[3]); }
            else if (a[0] == "look") { labLook = new Vector2(F(a[1]), F(a[2])); labLookEnd = now + F(a[3]); }
            else if (System.Enum.TryParse<KeyCode>(a[0], out var k))
            {
                if (TInput.held.Add(k)) TInput.down.Add(k);
                labHeld.Add((now + (a.Length > 1 ? F(a[1]) : 0.15f), k));
            }
        }
        for (int i = labHeld.Count - 1; i >= 0; i--)
            if (labHeld[i].end <= now) { if (TInput.held.Remove(labHeld[i].k)) TInput.up.Add(labHeld[i].k); labHeld.RemoveAt(i); }
        if (now < labMoveEnd) TInput.move = labMove; else if (labMoveEnd > 0) { TInput.move = Vector2.zero; labMoveEnd = 0; }
        if (now < labLookEnd) TInput.look += labLook * Time.deltaTime;
    }
}
