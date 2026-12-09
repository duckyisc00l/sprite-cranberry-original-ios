// Touch controls for the iPhone port of Thirstiest Time of the Year (the original game jam build).
// The game reads keys and the mouse through UnityEngine.Input (its own scripts) and
// CrossPlatformInputManager (the Standard Assets first-person controller). ci/touch/patch.py points
// those calls at TInput, which passes the real input through unchanged and adds the on-screen
// controls on top, so the game logic stays 1:1:
//   joystick (appears under the thumb, left side) -> "Horizontal" / "Vertical"
//   drag right side -> "Mouse X" / "Mouse Y"
//   THROW -> left mouse button (throw a Fanta)   USE  -> E (doors, the TV, the front door)
//   JUMP  -> Space ("Jump")                       RUN  -> LeftShift while held
//   MENU  -> Escape (open and close the pause menu)
// This file lives in Assembly-CSharp-firstpass so the first-person controller can see TInput too.
// The controls show only while the game has the cursor locked (gameplay); while the pause menu is
// open only MENU shows, so it can be closed again. In menus a tap is a mouse click, as Unity already
// does with touches.
// Lab (Simulator tests only; nothing here runs in normal play): launch argument -labAutoKeys, or the
// environment variable LAB_AUTO (times counted from when the House scene loads), holds a script of
// "sec:Key:hold", "sec:move:x:y:dur", "sec:look:dx:dy:dur", "sec:near:Object:dist[:dx:dz]" (stand that far
// from an object with a clear view of it and face it), "sec:aim:Object", "sec:tpto:Object" (stand in
// it). LAB_TRACE=1 logs the game's state every second and each button press.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public static class TInput
{
    internal static readonly HashSet<KeyCode> held = new HashSet<KeyCode>(), down = new HashSet<KeyCode>(), up = new HashSet<KeyCode>();
    internal static Vector2 move, look;
    internal static bool active;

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
            case "Mouse X": return (Locked && UnityEngine.Input.touchCount > 0 ? 0f : real) + look.x;
            case "Mouse Y": return (Locked && UnityEngine.Input.touchCount > 0 ? 0f : real) + look.y;
            default: return real;
        }
    }

    static KeyCode ButtonKey(string name)
    {
        switch (name)
        {
            case "Jump": return KeyCode.Space;
            case "Fire1": return KeyCode.Mouse0;
            case "Submit": return KeyCode.Return;
            case "Cancel": return KeyCode.Escape;
            default: return KeyCode.None;
        }
    }
    static bool Safe(System.Func<bool> f) { try { return f(); } catch (System.ArgumentException) { return false; } }
    public static bool GetButton(string n) => Safe(() => UnityEngine.Input.GetButton(n)) || held.Contains(ButtonKey(n));
    public static bool GetButtonDown(string n) => Safe(() => UnityEngine.Input.GetButtonDown(n)) || down.Contains(ButtonKey(n));
    public static bool GetButtonUp(string n) => Safe(() => UnityEngine.Input.GetButtonUp(n)) || up.Contains(ButtonKey(n));

    public static bool GetKey(KeyCode k) => UnityEngine.Input.GetKey(k) || held.Contains(k);
    public static bool GetKeyDown(KeyCode k) => UnityEngine.Input.GetKeyDown(k) || down.Contains(k);
    public static bool GetKeyUp(KeyCode k) => UnityEngine.Input.GetKeyUp(k) || up.Contains(k);
    static KeyCode Key(string s) { try { return (KeyCode)System.Enum.Parse(typeof(KeyCode), s, true); } catch { return KeyCode.None; } }
    public static bool GetKey(string s) => UnityEngine.Input.GetKey(s) || held.Contains(Key(s));
    public static bool GetKeyDown(string s) => UnityEngine.Input.GetKeyDown(s) || down.Contains(Key(s));
    public static bool GetKeyUp(string s) => UnityEngine.Input.GetKeyUp(s) || up.Contains(Key(s));

    // A touch is also a left click (Unity's mouse emulation). While playing, that would throw a
    // Fanta whenever the joystick is touched, so then only the THROW button clicks.
    static bool RealMouse => !(Locked && UnityEngine.Input.touchCount > 0);
    public static bool GetMouseButton(int b) => (RealMouse && UnityEngine.Input.GetMouseButton(b)) || held.Contains(KeyCode.Mouse0 + b);
    public static bool GetMouseButtonDown(int b) => (RealMouse && UnityEngine.Input.GetMouseButtonDown(b)) || down.Contains(KeyCode.Mouse0 + b);
    public static bool GetMouseButtonUp(int b) => (RealMouse && UnityEngine.Input.GetMouseButtonUp(b)) || up.Contains(KeyCode.Mouse0 + b);
    public static bool anyKeyDown => UnityEngine.Input.anyKeyDown || down.Count > 0;
    public static Vector3 mousePosition => UnityEngine.Input.mousePosition;
    public static Vector3 acceleration => UnityEngine.Input.acceleration;
    public static int touchCount => UnityEngine.Input.touchCount;
    public static Touch[] touches => UnityEngine.Input.touches;
    public static Touch GetTouch(int i) => UnityEngine.Input.GetTouch(i);
}

[DefaultExecutionOrder(-10000)]
public class TouchControls : MonoBehaviour
{
    class Btn { public string label; public KeyCode[] keys; public Vector2 pos; public float r; public RectTransform rt; public Image fill, ring; public int finger = -1; public bool on; }

    // look speed: canvas units of drag -> "Mouse X" units (a PC mouse gives about 0.1 per pixel)
    const float LookSpeed = 0.25f;

    readonly List<Btn> btns = new List<Btn>();
    Btn menuBtn;
    RectTransform root, stickBase, stickKnob;
    Image stickRing, knobFill;
    Canvas canvas;
    int stickFinger = -1, lookFinger = -1;
    Vector2 stickHome, stickCenter, lastLook;
    float stickRadius;
    bool menuOnly;
    readonly List<(float t, string a)> lab = new List<(float, string)>();
    readonly List<(float end, KeyCode k)> labHeld = new List<(float, KeyCode)>();
    Vector2 labMove, labLook; float labMoveEnd, labLookEnd;

    static readonly Color FillIdle = new Color(0.06f, 0.07f, 0.1f, 0.38f), FillOn = new Color(0.85f, 0.15f, 0.3f, 0.55f);
    static readonly Color RingIdle = new Color(1f, 1f, 1f, 0.55f), RingOn = new Color(1f, 1f, 1f, 0.95f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        FrameRate();
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => FrameRate();
        if (!Application.isMobilePlatform && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-labTouch") < 0) return;
        var go = new GameObject("TouchControls");
        DontDestroyOnLoad(go);
        go.AddComponent<TouchControls>();
    }

    static void FrameRate()
    {
        if (!Application.isMobilePlatform) return;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
    }

    static bool InMainMenu() => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.ToLower().Contains("menu");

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
                float a = Mathf.Clamp01(outer - d + 0.5f);
                if (hollow) a *= Mathf.Clamp01(d - inner + 0.5f);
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
        AddButton("THROW", new Vector2(-205, 205), 120, KeyCode.Mouse0);
        AddButton("USE", new Vector2(-440, 150), 86, KeyCode.E);
        AddButton("JUMP", new Vector2(-400, 390), 74, KeyCode.Space);
        AddButton("RUN", new Vector2(-170, 460), 74, KeyCode.LeftShift);
        menuBtn = AddButton("MENU", Vector2.zero, 56, KeyCode.Escape);   // top-left, placed in Layout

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

    Btn AddButton(string label, Vector2 pos, float r, params KeyCode[] keys)
    {
        var b = new Btn { label = label, keys = keys, pos = pos, r = r };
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
        stickHome = new Vector2(left + stickRadius + 70f, bottom + stickRadius + 90f);
        if (stickFinger < 0) { stickCenter = stickHome; Place(stickBase, stickCenter); }
        foreach (var b in btns)
        {
            // MENU sits below the to-do list in the top-left corner
            if (b == menuBtn) Place(b.rt, new Vector2(left + b.r + 10f, size.y - top - b.r - 300f));
            else Place(b.rt, new Vector2(size.x - right + b.pos.x, bottom + b.pos.y));
        }
    }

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
        TInput.look = Vector2.zero;

        bool playing = Cursor.lockState == CursorLockMode.Locked;
        bool inGame = !InMainMenu();
        bool show = playing && inGame;
        bool onlyMenu = !playing && inGame && PauseMenuOpen();
        if (onlyMenu != menuOnly || canvas.enabled != (show || onlyMenu))
        {
            ReleaseAll();
            menuOnly = onlyMenu;
            canvas.enabled = show || onlyMenu;
            stickBase.gameObject.SetActive(!onlyMenu);
            foreach (var b in btns) b.rt.gameObject.SetActive(!onlyMenu || b == menuBtn);
        }
        TInput.active = show;

        if (canvas.enabled)
        {
            Layout();
            foreach (var t in Input.touches) OnTouch(t);
            foreach (var b in btns)
                if (b.finger >= 0 && !FingerDown(b.finger)) { b.finger = -1; Press(b, false); }
            if (stickFinger >= 0 && !FingerDown(stickFinger)) StickUp();
            if (lookFinger >= 0 && !FingerDown(lookFinger)) lookFinger = -1;
        }
        RunLab();
        Trace();
    }

    // The game's pause menu is a CanvasGroup that FPSInteractions shows (menuop). Without a resume
    // button on it, MENU stays on screen while it is open so it can be closed again.
    static System.Reflection.FieldInfo menuField;
    static Component fps;
    static bool PauseMenuOpen()
    {
        if (fps == null)
        {
            foreach (var mb in Object.FindObjectsOfType<MonoBehaviour>())
                if (mb.GetType().Name == "FPSInteractions") { fps = mb; menuField = mb.GetType().GetField("menuop"); break; }
            if (fps == null) return false;
        }
        return menuField != null && (bool)menuField.GetValue(fps);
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
                if (b.finger < 0 && b.rt.gameObject.activeSelf && Vector2.Distance(p, b.rt.anchoredPosition) <= b.r * 1.2f)
                {
                    b.finger = t.fingerId;
                    Press(b, true);
                    return;
                }
            if (menuOnly) return;
            if (stickFinger < 0 && p.x < width * 0.4f)
            {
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
        foreach (var k in b.keys)
        {
            if (on) { if (TInput.held.Add(k)) TInput.down.Add(k); }
            // no Escape "up": on PC the first-person controller frees the mouse on Escape-up and a click
            // takes it back; the pause menu already handles the cursor, so on a phone leave it locked.
            else if (TInput.held.Remove(k) && k != KeyCode.Escape) TInput.up.Add(k);
        }
    }

    void ReleaseAll()
    {
        foreach (var b in btns) if (b.finger >= 0) { b.finger = -1; Press(b, false); }
        lookFinger = -1;
        if (stickFinger >= 0) StickUp();
        TInput.move = Vector2.zero;
    }

    // ---- lab hooks (Simulator tests only) ----
    float labZero = -1f;     // lab clock start: launch for -labAutoKeys, House load for LAB_AUTO
    bool labFromScene, trace;
    float nextTrace, yProbeEnd;

    void ParseLab()
    {
        string script = null;
        var args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, "-labAutoKeys");
        if (i >= 0 && i + 1 < args.Length) { script = args[i + 1]; labZero = 0f; }
        else
        {
            script = System.Environment.GetEnvironmentVariable("LAB_AUTO");
            labFromScene = !string.IsNullOrEmpty(script);
        }
        trace = System.Environment.GetEnvironmentVariable("LAB_TRACE") == "1";
        if (trace || labFromScene)
        {
            Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (sc, m) =>
            {
                Debug.Log("lab: scene " + sc.name + " at " + Time.realtimeSinceStartup.ToString("0.0"));
                if (labFromScene && labZero < 0f && !sc.name.ToLower().Contains("menu")) labZero = Time.realtimeSinceStartup;
                if (!sc.name.ToLower().Contains("menu")) StartCoroutine(NavCheck());
            };
            Debug.Log("lab: quality " + QualitySettings.names[QualitySettings.GetQualityLevel()] + " pixel lights " + QualitySettings.pixelLightCount + " aa " + QualitySettings.antiAliasing);
        }
        if (string.IsNullOrEmpty(script)) return;
        foreach (var part in script.Split(','))
        {
            int c = part.IndexOf(':');
            float t;
            if (c > 0 && float.TryParse(part.Substring(0, c), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out t))
                lab.Add((t, part.Substring(c + 1)));
        }
        Debug.Log("lab: " + lab.Count + " scripted inputs");
    }

    static float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);

    void RunLab()
    {
        if (labZero < 0f) return;
        float now = Time.realtimeSinceStartup, t = now - labZero;
        for (int i = lab.Count - 1; i >= 0; i--)
        {
            if (lab[i].t > t) continue;
            var a = lab[i].a.Split(':');
            lab.RemoveAt(i);
            Debug.Log("lab: t=" + t.ToString("0.0") + " " + string.Join(":", a));
            try
            {
                if (a[0] == "move") { labMove = new Vector2(F(a[1]), F(a[2])); labMoveEnd = now + F(a[3]); }
                else if (a[0] == "look") { labLook = new Vector2(F(a[1]), F(a[2])); labLookEnd = now + F(a[3]); }
                else if (a[0] == "near") Near(a[1], F(a[2]), a.Length > 4 ? new Vector2(F(a[3]), F(a[4])) : Vector2.zero);
                else if (a[0] == "aim") Aim(a[1]);
                else if (a[0] == "tpto") TpTo(a[1]);
                else
                {
                    KeyCode k = (KeyCode)System.Enum.Parse(typeof(KeyCode), a[0]);
                    if (TInput.held.Add(k)) TInput.down.Add(k);
                    labHeld.Add((now + (a.Length > 1 ? F(a[1]) : 0.15f), k));
                }
            }
            catch (System.Exception e) { Debug.Log("lab: failed " + string.Join(":", a) + " " + e.Message); }
        }
        for (int i = labHeld.Count - 1; i >= 0; i--)
            if (labHeld[i].end <= now) { if (TInput.held.Remove(labHeld[i].k)) TInput.up.Add(labHeld[i].k); labHeld.RemoveAt(i); }
        if (now < labMoveEnd) TInput.move = labMove; else if (labMoveEnd > 0) { TInput.move = Vector2.zero; labMoveEnd = 0; }
        if (now < labLookEnd) TInput.look += labLook * Time.deltaTime;
    }

    static UnityStandardAssets.Characters.FirstPerson.FirstPersonController Player() =>
        Object.FindObjectOfType<UnityStandardAssets.Characters.FirstPerson.FirstPersonController>();

    static GameObject Obj(string name)
    {
        var go = GameObject.Find(name);
        if (go == null) foreach (var t in Resources.FindObjectsOfTypeAll<Transform>()) if (t.name == name && t.gameObject.scene.IsValid()) { go = t.gameObject; break; }
        if (go == null) throw new System.Exception("no object " + name);
        return go;
    }

    static Vector3 Center(GameObject go)
    {
        var r = go.GetComponentInChildren<Renderer>();
        if (r != null) return r.bounds.center;
        var c = go.GetComponentInChildren<Collider>();
        return c != null ? c.bounds.center : go.transform.position;
    }

    static int SolidMask()
    {
        int m = ~0;
        foreach (var n in new[] { "Player", "Ignore Raycast" }) { int l = LayerMask.NameToLayer(n); if (l >= 0) m &= ~(1 << l); }
        return m;
    }

    static bool Ground(Vector3 from, out float y)
    {
        RaycastHit h;
        if (Physics.Raycast(from, Vector3.down, out h, 6f, SolidMask(), QueryTriggerInteraction.Ignore)) { y = h.point.y; return true; }
        y = 0f; return false;
    }

    static void Place(Vector3 feet)
    {
        var p = Player();
        var cc = p.GetComponent<CharacterController>();
        cc.enabled = false;
        p.transform.position = feet + Vector3.up * (cc.height / 2f - cc.center.y + 0.05f);
        cc.enabled = true;
    }

    static void Face(Vector3 target)
    {
        var p = Player();
        var cam = Camera.main.transform;
        Vector3 d = target - cam.position;
        float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        float pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
        p.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        cam.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        p.m_MouseLook.Init(p.transform, cam);
    }

    void Aim(string name) { Face(Center(Obj(name))); }

    void TpTo(string name)
    {
        var go = Obj(name);
        var col = go.GetComponent<Collider>();
        Vector3 c = col != null ? col.bounds.center : go.transform.position;
        float top = col != null ? col.bounds.max.y + 0.5f : c.y + 2f, y;
        if (!Ground(new Vector3(c.x, top, c.z), out y)) y = c.y;
        Place(new Vector3(c.x, y, c.z));
        Debug.Log("lab: stood in " + name + " at " + Player().transform.position);
    }

    // Stand dist metres from an object where the player fits and the eye sees it, then face it.
    void Near(string name, float dist, Vector2 prefer)
    {
        var go = Obj(name);
        Vector3 c = Center(go);
        var p = Player();
        var cc = p.GetComponent<CharacterController>();
        float eye = Camera.main.transform.position.y - (p.transform.position.y - cc.height / 2f + cc.center.y);
        var dirs = new List<Vector2>();
        if (prefer != Vector2.zero) dirs.Add(prefer.normalized);
        for (int k = 0; k < 16; k++) { float a = k * 22.5f * Mathf.Deg2Rad; dirs.Add(new Vector2(Mathf.Sin(a), Mathf.Cos(a))); }
        cc.enabled = false;
        try
        {
            foreach (var d in dirs)
            {
                Vector3 xz = new Vector3(c.x + d.x * dist, 0f, c.z + d.y * dist);
                float y;
                if (!Ground(new Vector3(xz.x, c.y + 1.5f, xz.z), out y)) continue;
                if (Mathf.Abs(y - c.y) > 2.5f) continue;
                float r = cc.radius * 0.9f;
                Vector3 b = new Vector3(xz.x, y + r + 0.1f, xz.z), t = new Vector3(xz.x, y + cc.height - r, xz.z);
                if (Physics.CheckCapsule(b, t, r, SolidMask(), QueryTriggerInteraction.Ignore)) continue;
                Vector3 e = new Vector3(xz.x, y + eye, xz.z);
                RaycastHit h;
                if (Physics.Raycast(e, c - e, out h, (c - e).magnitude + 1f, SolidMask(), QueryTriggerInteraction.Ignore) && !h.transform.IsChildOf(go.transform) && h.transform != go.transform) continue;
                cc.enabled = true;
                Place(new Vector3(xz.x, y, xz.z));
                Face(c);
                Debug.Log("lab: near " + name + " at " + p.transform.position + " looking " + p.transform.eulerAngles.y.ToString("0") + "/" + Camera.main.transform.localEulerAngles.x.ToString("0"));
                return;
            }
        }
        finally { cc.enabled = true; }
        Debug.Log("lab: no spot near " + name);
    }

    // The enemy walks on a baked NavMesh: say whether it is there and the enemy is on it.
    System.Collections.IEnumerator NavCheck()
    {
        yield return new WaitForSeconds(1f);
        var tri = UnityEngine.AI.NavMesh.CalculateTriangulation();
        Debug.Log("lab: navmesh triangles " + tri.indices.Length / 3);
        foreach (var ag in Object.FindObjectsOfType<UnityEngine.AI.NavMeshAgent>())
            Debug.Log("lab: agent " + ag.name + " on navmesh " + ag.isOnNavMesh + " at " + ag.transform.position);
    }

    static object Field(Component c, string f)
    {
        if (c == null) return null;
        var fi = c.GetType().GetField(f, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        return fi != null ? fi.GetValue(c) : null;
    }

    static Component Comp(GameObject go, string type)
    {
        if (go == null) return null;
        foreach (var mb in go.GetComponents<MonoBehaviour>()) if (mb != null && mb.GetType().Name == type) return mb;
        return null;
    }

    void Trace()
    {
        if (!trace) return;
        foreach (var k in TInput.down) Debug.Log("lab: press " + k + " t=" + Time.realtimeSinceStartup.ToString("0.00"));
        if (TInput.down.Contains(KeyCode.Space)) yProbeEnd = Time.realtimeSinceStartup + 1.5f;
        var p = InMainMenu() ? null : Player();
        if (p != null && Time.realtimeSinceStartup < yProbeEnd)
            Debug.Log("lab: jump y " + p.transform.position.y.ToString("0.000") + " grounded " + p.GetComponent<CharacterController>().isGrounded);
        if (Time.realtimeSinceStartup < nextTrace) return;
        nextTrace = Time.realtimeSinceStartup + 1f;
        var sb = new System.Text.StringBuilder("lab: state t=" + Time.realtimeSinceStartup.ToString("0.0") + " scene " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        if (p != null)
        {
            var fi = Comp(p.gameObject, "FPSInteractions");
            sb.Append(" pos " + p.transform.position.ToString("F2") + " fantas " + Field(fi, "fantas") + " dead " + Field(fi, "dead") + " menu " + Field(fi, "menuop"));
            var q = Field(fi, "questLine") as Text; if (q != null) sb.Append(" quest '" + q.text + "'");
            var n = Field(fi, "narratorText") as Text; if (n != null) sb.Append(" says '" + (n.text.Length > 40 ? n.text.Substring(0, 40) : n.text) + "'");
            var door = GameObject.Find("house/Doors/Door0");
            if (door != null) sb.Append(" frontdoor open " + Field(Comp(door, "DoorRotationLite"), "open"));
            var leb = GameObject.Find("Lebron");
            if (leb != null)
            {
                var en = Comp(leb, "Enemy");
                var ag = leb.GetComponent<UnityEngine.AI.NavMeshAgent>();
                sb.Append(" ghost " + leb.transform.position.ToString("F1") + " cinematic " + Field(en, "cinematic") + " locked " + Field(en, "locked") + " stunned " + Field(en, "stunned") + " onmesh " + (ag != null && ag.isOnNavMesh));
            }
            else sb.Append(" ghost gone");
        }
        Debug.Log(sb.ToString());
    }
}
