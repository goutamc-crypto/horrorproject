using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Builds all UI from code, following Kuldhara_The_Last_Silence_UI_UX_Guidelines.md:
// dark charcoal panels, warm off-white text, ochre accent, text-first buttons, contextual HUD (fades in only when relevant).
//   Tools/Kuldhara/Build UI        -> GameScene: _Gameplay/GameUI (HUD + pause/settings/objectives/confirm/lose/win) and mobile controls
//   Tools/Kuldhara/Build Main Menu -> creates Scenes/MainMenu.unity (separate scene, build index 0)
// Fonts: IBM Plex Sans (UI) and Cinzel (title), both OFL, in UI/Fonts; TMP font assets are generated on first build.
public static class KuldharaUIBuilder
{
    const string SP = "Assets/ThirdParty/Layer Lab/GUI Pro-CasualGame/ResourcesData/Sprites/Components/";
    const string FontDir = "Assets/_Kuldhara/UI/Fonts/";
    const string MenuScenePath = "Assets/_Kuldhara/Scenes/MainMenu.unity", GameScenePath = "Assets/_Kuldhara/Scenes/GameScene.unity";
    const string MenuBackground = "Assets/_Kuldhara/UI/MenuBackground.png";

    // Neutral shapes only (rounded rect, circle, slider parts); all colour comes from the palette below.
    const string SprCard = "Frame/BasicFrame_Round20", SprCircle = "Button/Button_Circle128_White",
        SprTrack = "Slider/Slider_Basic03_Bg", SprFill = "Slider/Slider_Basic03_Fill_White";

    static readonly Color Charcoal = Hex("121110"), Raised = Hex("24211E"), OffWhite = Hex("EDE6DA"), Grey = Hex("8E8A84"),
        Ochre = Hex("B8935A"), Amber = Hex("C9922E"), Crimson = Hex("8A2A22");
    static readonly Color Dim = new Color(0, 0, 0, .62f);

    static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
    static Color A(Color c, float a) { c.a = a; return c; }

    static TMP_FontAsset Body => LoadFont("IBMPlexSans");
    static TMP_FontAsset Display => LoadFont("Cinzel");

    // ====================================================================== GAME SCENE
    [MenuItem("Tools/Kuldhara/Build UI")]
    public static void Build()
    {
        var gp = GameObject.Find("_Gameplay");
        var gm = gp.GetComponent<GameManager>();
        var old = gp.transform.Find("GameUI");
        if (old) Object.DestroyImmediate(old.gameObject);
        var R = NewCanvas("GameUI", gp.transform, 10);
        var root = R.gameObject;

        // ---------- HUD: everything contextual, centre kept clear ----------
        var hud = Backdrop("HudPanel", R, Color.clear);

        var objective = Rect("Objective", hud);
        Place(objective, new Vector2(0, 1), new Vector2(48, -44), new Vector2(460, 104));
        var objGroup = Group(objective, 0f);
        var questTitle = Txt("Label", objective, "OBJECTIVE", 22, Ochre, TextAlignmentOptions.TopLeft);
        questTitle.characterSpacing = 12;
        Stretch(questTitle.rectTransform, 0, 64, 0, 0);
        var questBody = Txt("Body", objective, "", 30, OffWhite, TextAlignmentOptions.TopLeft);
        Stretch(questBody.rectTransform, 0, 0, 0, 40);

        var toast = Img("Toast", hud, SprCard, A(Charcoal, .72f));
        Place(toast.rectTransform, new Vector2(.5f, 1), new Vector2(0, -44), new Vector2(760, 92));
        Group(toast.rectTransform, 0f);
        var toastText = Txt("Text", toast.rectTransform, "", 28, OffWhite, TextAlignmentOptions.Center);
        Stretch(toastText.rectTransform, 32, 10, 32, 10);
        toast.gameObject.SetActive(false);

        var prompt = Txt("Prompt", hud, "", 30, OffWhite, TextAlignmentOptions.Center);
        prompt.characterSpacing = 10;
        Place(prompt.rectTransform, new Vector2(.5f, 0), new Vector2(0, 250), new Vector2(700, 50));
        var promptGroup = Group(prompt.rectTransform, 0f);

        var aim = Img("AimDot", hud, SprCircle, A(OffWhite, .8f)); // centre reticle so the player knows where interaction aims
        Place(aim.rectTransform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(8, 8));

        var battery = Rect("Battery", hud);
        Place(battery, new Vector2(1, 0), new Vector2(-48, 390), new Vector2(220, 36));
        var batGroup = Group(battery, 0f);
        var batIcon = Img("Icon", battery, Picto("Pictoicon_Battery_3"), OffWhite);
        Place(batIcon.rectTransform, new Vector2(0, .5f), Vector2.zero, new Vector2(36, 36));
        var batFill = ThinBar("Bar", battery, new Vector2(48, 0), new Vector2(-48, 8), OffWhite);

        var stamina = Rect("Stamina", hud);
        Place(stamina, new Vector2(.5f, 0), new Vector2(0, 40), new Vector2(320, 6));
        var stGroup = Group(stamina, 0f);
        var stFill = ThinBar("Bar", stamina, Vector2.zero, Vector2.zero, A(OffWhite, .8f));

        var hPause = IconBtn("Btn_Pause", hud, "Pictoicon_Control_Pause", new Vector2(1, 1), new Vector2(-44, -44), 64);

        // ---------- Camera viewfinder (shown while the camera is raised) ----------
        var vf = Rect("Viewfinder", hud);
        Stretch(vf, 0, 0, 0, 0);
        var vfGroup = Group(vf, 0f);
        var corners = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
        foreach (var cn in corners)
        {
            var dir = new Vector2(cn.x * 2 - 1, cn.y * 2 - 1); // -1/+1 per axis: which way the bracket opens
            var ch = Img("CornerH", vf, null, A(OffWhite, .7f));
            Place(ch.rectTransform, cn, new Vector2(-dir.x * 120, -dir.y * 96), new Vector2(90, 4));
            var cv = Img("CornerV", vf, null, A(OffWhite, .7f));
            Place(cv.rectTransform, cn, new Vector2(-dir.x * 120, -dir.y * 96), new Vector2(4, 90));
        }
        var rec = Txt("Rec", vf, "<color=#C0392B>\u25CF</color> REC", 30, OffWhite, TextAlignmentOptions.TopRight);
        rec.characterSpacing = 10;
        Place(rec.rectTransform, new Vector2(1, 1), new Vector2(-150, -130), new Vector2(240, 50)); // top-left is the objective
        var ring = Img("FocusRing", vf, SprCircle, A(Ochre, .9f));
        Place(ring.rectTransform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(84, 84));
        ring.type = Image.Type.Filled; ring.fillMethod = Image.FillMethod.Radial360; ring.fillAmount = 0f;
        var dot = Img("Centre", vf, SprCircle, A(OffWhite, .6f));
        Place(dot.rectTransform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(8, 8));
        var flashImg = Img("Flash", hud, null, Color.white);
        Stretch(flashImg.rectTransform, 0, 0, 0, 0);
        var flashGroup = Group(flashImg.rectTransform, 0f);

        // ---------- Overlays (paused) ----------
        var pause = Backdrop("PausePanel", R, Dim);
        var pc = Stack(Panel(pause, new Vector2(620, 560), "Paused"));
        var pResume = TextBtn("Btn_Resume", pc, "RESUME");
        var pObjectives = TextBtn("Btn_Objectives", pc, "OBJECTIVES");
        var pSettings = TextBtn("Btn_Settings", pc, "SETTINGS");
        var pMenu = TextBtn("Btn_MainMenu", pc, "MAIN MENU");

        var confirm = Backdrop("ConfirmPanel", R, Dim);
        var cc = Panel(confirm, new Vector2(720, 400), "Return to main menu?");
        var cMsg = Txt("Message", cc, "Progress since the last checkpoint will be lost.", 28, Grey, TextAlignmentOptions.Center);
        Stretch(cMsg.rectTransform, 0, 110, 0, 0);
        var cRow = ButtonRow(cc);
        var no = TextBtn("Btn_Stay", cRow, "STAY");
        var yes = TextBtn("Btn_Leave", cRow, "LEAVE");

        var settings = BuildSettings(R, Object.FindFirstObjectByType<PlayerController>(), out var sClose, out var setUI, out var qPrev, out var qNext);

        var journal = Backdrop("JournalPanel", R, Dim);
        var jc = Panel(journal, new Vector2(960, 820), "Objectives & Notes", out var jClose);
        var journalText = Txt("Text", jc, "", 28, OffWhite, TextAlignmentOptions.TopLeft);
        journalText.enableAutoSizing = false;
        Stretch(journalText.rectTransform, 8, 0, 8, 0);

        var lose = Backdrop("LosePanel", R, A(Color.black, .8f));
        var lc = Stack(Panel(lose, new Vector2(700, 470), "Caught", Crimson));
        var lRetry = TextBtn("Btn_Retry", lc, "RETRY FROM CHECKPOINT");
        var lMenu = TextBtn("Btn_MainMenu", lc, "MAIN MENU");

        var win = Backdrop("WinPanel", R, A(Color.black, .8f));
        var wc = Stack(Panel(win, new Vector2(700, 470), "Chapter Complete"));
        var wAgain = TextBtn("Btn_PlayAgain", wc, "PLAY AGAIN");
        var wMenu = TextBtn("Btn_MainMenu", wc, "MAIN MENU");

        // Fade from black on scene start (on the root so it covers the HUD and every panel).
        var fade = Backdrop("ScreenFade", R, Color.black);
        var fadeGroup = Group(fade, 1f);
        fadeGroup.blocksRaycasts = false;

        // ---------- Wiring ----------
        On(pResume, gm.Resume); On(pMenu, gm.AskQuit); On(hPause, gm.Pause);
        On(lRetry, gm.Retry); On(lMenu, gm.MainMenu);
        On(wAgain, gm.Restart); On(wMenu, gm.MainMenu);
        On(yes, gm.ConfirmQuit); On(no, gm.ClosePanel);
        foreach (var b in new[] { sClose, jClose }) On(b, gm.ClosePanel);
        OnOpen(pSettings, gm, settings.gameObject); OnOpen(pObjectives, gm, journal.gameObject);

        var mobile = FindInScene<Canvas>("Canvas");
        RestyleMobile(mobile);

        var so = new SerializedObject(gm);
        Set(so, "hudPanel", hud.gameObject); Set(so, "pausePanel", pause.gameObject);
        Set(so, "winPanel", win.gameObject); Set(so, "losePanel", lose.gameObject); Set(so, "confirmPanel", confirm.gameObject);
        Set(so, "mobileControls", mobile ? mobile.gameObject : null); Set(so, "screenFade", fadeGroup);
        Set(so, "questTitle", questTitle); Set(so, "questBody", questBody);
        Set(so, "objectiveGroup", objGroup); Set(so, "batteryGroup", batGroup); Set(so, "staminaGroup", stGroup);
        Set(so, "staminaFill", stFill); Set(so, "batteryFill", batFill);
        Set(so, "toast", toast.gameObject); Set(so, "toastText", toastText);
        Set(so, "journalText", journalText);
        so.ApplyModifiedPropertiesWithoutUndo();
        WirePlayer(mobile, prompt, promptGroup, vfGroup, ring, flashGroup);

        foreach (var p in new[] { hud, pause, confirm, settings, journal, lose, win }) p.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(gp.scene);
        Debug.Log("Kuldhara UI built. Layout problems: " + Check());
    }

    // ====================================================================== MAIN MENU SCENE
    [MenuItem("Tools/Kuldhara/Build Main Menu")]
    public static void BuildMainMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Menu Camera", typeof(Camera), typeof(AudioListener));
        var cam = camGo.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.cullingMask = 0;

        var es = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem));
#if ENABLE_INPUT_SYSTEM
        es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
        es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
#endif

        var R = NewCanvas("MenuUI", null, 0);
        var bgTex = AssetDatabase.LoadAssetAtPath<Texture2D>(MenuBackground);
        var bg = Raw("Background", R, bgTex);
        Stretch(bg.rectTransform, -60, -40, -60, -40); // overscan so the slow drift never shows an edge
        bg.color = new Color(.85f, .85f, .85f);
        var shade = Img("LeftShade", R, null, A(Charcoal, .55f)); // keeps the text readable over any background
        shade.rectTransform.anchorMin = Vector2.zero; shade.rectTransform.anchorMax = new Vector2(.42f, 1);
        shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;

        var title = Txt("Title", R, "KULDHARA", 132, OffWhite, TextAlignmentOptions.BottomLeft, Display);
        title.characterSpacing = 8;
        Place(title.rectTransform, new Vector2(0, 1), new Vector2(120, -150), new Vector2(1000, 170));
        var subtitle = Txt("Subtitle", R, "THE LAST SILENCE", 30, Ochre, TextAlignmentOptions.TopLeft);
        subtitle.characterSpacing = 26;
        Place(subtitle.rectTransform, new Vector2(0, 1), new Vector2(126, -330), new Vector2(900, 50));

        var list = Rect("Menu", R);
        Place(list, new Vector2(0, 0), new Vector2(110, 150), new Vector2(520, 420));
        Stack(list, 6);
        var bContinue = TextBtn("Btn_Continue", list, "CONTINUE", 84, TextAlignmentOptions.Left, false);
        var bNew = TextBtn("Btn_NewGame", list, "NEW GAME", 84, TextAlignmentOptions.Left, false);
        var bSettings = TextBtn("Btn_Settings", list, "SETTINGS", 84, TextAlignmentOptions.Left, false);
        var bQuit = TextBtn("Btn_Quit", list, "QUIT", 84, TextAlignmentOptions.Left, false);

        var confirm = Backdrop("ConfirmNewPanel", R, Dim);
        var cc = Panel(confirm, new Vector2(760, 400), "Start a new game?");
        var cMsg = Txt("Message", cc, "Your saved progress will be overwritten.", 28, Grey, TextAlignmentOptions.Center);
        Stretch(cMsg.rectTransform, 0, 110, 0, 0);
        var cRow = ButtonRow(cc);
        var cNo = TextBtn("Btn_Cancel", cRow, "CANCEL");
        var cYes = TextBtn("Btn_Start", cRow, "START");

        var settings = BuildSettings(R, null, out var sClose, out var setUI, out var qPrev, out var qNext);

        var fade = Backdrop("ScreenFade", R, Color.black);
        var fadeGroup = Group(fade, 1f);

        var audio = new GameObject("Ambience");
        foreach (var (clip, vol) in new[] { ("Ambience/amb_wind_loop.wav", .55f), ("Ambience/amb_drone_loop.wav", .25f) })
        {
            var a = audio.AddComponent<AudioSource>();
            a.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Kuldhara/Audio/" + clip);
            a.loop = true; a.playOnAwake = true; a.volume = vol; a.spatialBlend = 0f;
        }

        var menu = R.gameObject.AddComponent<MainMenu>();
        var ms = new SerializedObject(menu);
        Set(ms, "continueButton", bContinue.gameObject); Set(ms, "settingsPanel", settings.gameObject);
        Set(ms, "confirmNewPanel", confirm.gameObject); Set(ms, "fade", fadeGroup); Set(ms, "background", bg.rectTransform);
        ms.ApplyModifiedPropertiesWithoutUndo();
        On(bContinue, menu.Continue); On(bNew, menu.NewGame); On(bSettings, menu.OpenSettings); On(bQuit, menu.Quit);
        On(cYes, menu.StartNewGame); On(cNo, menu.CloseConfirm); On(sClose, menu.CloseSettings);

        confirm.gameObject.SetActive(false); settings.gameObject.SetActive(false);
        EditorSceneManager.SaveScene(scene, MenuScenePath);

        // Menu first, game second.
        var scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(MenuScenePath, true) };
        foreach (var s in EditorBuildSettings.scenes) if (s.path != MenuScenePath) scenes.Add(s);
        EditorBuildSettings.scenes = scenes.ToArray();
        Debug.Log("Main menu built: " + MenuScenePath + " (build index 0)");
    }

    // ====================================================================== SHARED
    // Settings panel used by both scenes (SettingsUI saves to PlayerPrefs, so both read the same values).
    static RectTransform BuildSettings(RectTransform R, PlayerController player, out Button close, out SettingsUI setUI, out Button qPrev, out Button qNext)
    {
        var settings = Backdrop("SettingsPanel", R, Dim);
        var sc = Stack(Panel(settings, new Vector2(860, 600), "Settings", out close), 14);
        var gfx = SettingRow(sc, "Graphics");
        qPrev = ArrowBtn("Prev", gfx, "Pictoicon_Arrow_Prev", 0);
        qNext = ArrowBtn("Next", gfx, "Pictoicon_Arrow_Next", 1);
        var qualityLabel = Txt("Value", gfx, "", 28, OffWhite, TextAlignmentOptions.Center);
        Stretch(qualityLabel.rectTransform, 72, 0, 72, 0);
        var shadows = MakeToggle(SettingRow(sc, "Shadows"));
        var volume = MakeSlider(SettingRow(sc, "Volume"), 0f, 1f);
        var sens = MakeSlider(SettingRow(sc, "Look sensitivity"), .3f, 2.5f);

        setUI = settings.gameObject.AddComponent<SettingsUI>();
        var ss = new SerializedObject(setUI);
        Set(ss, "player", player); Set(ss, "qualityLabel", qualityLabel); Set(ss, "shadowsToggle", shadows);
        Set(ss, "volumeSlider", volume); Set(ss, "sensitivitySlider", sens);
        ss.ApplyModifiedPropertiesWithoutUndo();
        UnityEventTools.AddPersistentListener(qPrev.onClick, setUI.PrevQuality);
        UnityEventTools.AddPersistentListener(qNext.onClick, setUI.NextQuality);
        return settings;
    }

    // Interaction prompt + contextual Use button + Crouch; the buttons also become look blockers so touching them doesn't turn the view.
    static void WirePlayer(Canvas mobile, TMP_Text prompt, CanvasGroup promptGroup, CanvasGroup viewfinder, Image focusRing, CanvasGroup flash)
    {
        var pc = Object.FindFirstObjectByType<PlayerController>();
        if (!pc) { Debug.LogError("No PlayerController in scene"); return; }
        var inter = pc.GetComponent<PlayerInteractor>();
        if (!inter) inter = pc.gameObject.AddComponent<PlayerInteractor>();
        var use = mobile ? mobile.transform.Find("Use Btn")?.GetComponent<MobileButton>() : null;
        var crouch = mobile ? mobile.transform.Find("Crouch Btn")?.GetComponent<MobileButton>() : null;

        var si = new SerializedObject(inter);
        Set(si, "playerCamera", pc.GetComponentInChildren<Camera>()); Set(si, "promptText", prompt);
        Set(si, "promptGroup", promptGroup); Set(si, "useButton", use);
        si.ApplyModifiedPropertiesWithoutUndo();

        var camBtn = mobile ? mobile.transform.Find("Diya Btn")?.GetComponent<MobileButton>() : null;
        var vfc = pc.GetComponent<CameraViewfinder>();
        if (!vfc) vfc = pc.gameObject.AddComponent<CameraViewfinder>();
        var sv = new SerializedObject(vfc);
        Set(sv, "view", pc.GetComponentInChildren<Camera>()); Set(sv, "raiseButton", camBtn);
        Set(sv, "overlay", viewfinder); Set(sv, "focusRing", focusRing); Set(sv, "flash", flash);
        sv.ApplyModifiedPropertiesWithoutUndo();

        var sp = new SerializedObject(pc);
        Set(sp, "crouchButton", crouch);
        var blockers = sp.FindProperty("lookBlockers");
        foreach (var b in new MobileButton[] { use, crouch, camBtn })
        {
            if (!b) continue;
            bool has = false;
            for (int i = 0; i < blockers.arraySize; i++) has |= blockers.GetArrayElementAtIndex(i).objectReferenceValue == b.transform;
            if (has) continue;
            blockers.arraySize++;
            blockers.GetArrayElementAtIndex(blockers.arraySize - 1).objectReferenceValue = b.transform;
        }
        sp.ApplyModifiedPropertiesWithoutUndo();
    }

    // Mobile canvas references 640x360, so these numbers read 3x larger on a 1080p screen.
    // Semi-transparent circles with thin light icons; Jump is hidden (not part of the new story).
    static void RestyleMobile(Canvas mobile)
    {
        if (!mobile) return;
        foreach (var j in mobile.GetComponentsInChildren<MobileJoystick>(true))
        {
            var so = new SerializedObject(j);
            var bg = so.FindProperty("background").objectReferenceValue as RectTransform;
            var knob = so.FindProperty("handle").objectReferenceValue as RectTransform;
            Round(bg, A(OffWhite, .08f));   // faint base: visible on dark ground without covering the view
            Round(knob, A(OffWhite, .28f));
            if (knob) knob.sizeDelta = new Vector2(42, 42);
            so.FindProperty("handleRange").floatValue = 25f; // keeps the knob on the 100-unit base
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        // Thumb arc: contextual Use sits where the right thumb rests; the four actions fan around it on a quarter circle,
        // so every button is one short reach away and none sit in a cramped square. 38 units = ~114 px at 1080p (> 48 dp).
        Vector2 thumb = new Vector2(-64, 62);
        ActionBtn(mobile, "Use Btn", "Pictoicon_Key", thumb, 50);
        string[] arc = { "Torch Btn", "Diya Btn", "Crouch Btn", "Sprint Btn" }; // "Diya Btn" kept as the object name; it is the camera button
        string[] icons = { "Pictoicon_Bulb", "Pictoicon_Camera", "Pictoicon_Arrow_Down", "Pictoicon_Shoes" };
        for (int i = 0; i < arc.Length; i++)
        {
            float a = (98f + 26f * i) * Mathf.Deg2Rad; // 98..176 degrees: up-left of the thumb, clear of the screen edge
            ActionBtn(mobile, arc[i], icons[i], thumb + 95f * new Vector2(Mathf.Cos(a), Mathf.Sin(a)), 38);
        }
        var stick = mobile.GetComponentInChildren<MobileJoystick>(true);
        if (stick) { var sr = (RectTransform)stick.transform; sr.anchoredPosition = new Vector2(100, 90); sr.sizeDelta = new Vector2(90, 90); }
        var jump = mobile.transform.Find("Jump Btn");
        if (jump) jump.gameObject.SetActive(false);
    }

    static void ActionBtn(Canvas mobile, string name, string icon, Vector2 pos, float size)
    {
        var r = mobile.transform.Find(name) as RectTransform;
        if (!r)
        {
            // New buttons are cloned from Jump Btn so they keep its MobileButton + touch setup.
            var src = mobile.transform.Find("Jump Btn");
            if (!src) { Debug.LogError("Missing mobile button: " + name); return; }
            r = (RectTransform)Object.Instantiate(src.gameObject, src.parent).transform;
            r.name = name;
            r.gameObject.SetActive(true);
        }
        r.anchorMin = r.anchorMax = new Vector2(1, 0);
        r.pivot = new Vector2(.5f, .5f); r.anchoredPosition = pos; r.sizeDelta = new Vector2(size, size);
        Round(r, A(OffWhite, .14f)); // light translucent disc reads on night scenes; dark discs vanished
        var child = r.Find("Image")?.GetComponent<Image>();
        if (!child) return;
        child.sprite = Spr(Picto(icon)); child.color = A(OffWhite, .85f); child.preserveAspect = true;
        child.rectTransform.anchorMin = Vector2.zero; child.rectTransform.anchorMax = Vector2.one;
        child.rectTransform.offsetMin = child.rectTransform.offsetMax = Vector2.zero;
        child.rectTransform.sizeDelta = new Vector2(-size * .5f, -size * .5f);
    }

    // ---------- Self-check ----------
    // Every text and control in a screen must not intersect another one, and text must fit its rect. Parent/child pairs are allowed.
    [MenuItem("Tools/Kuldhara/Check UI Layout")]
    public static int Check()
    {
        int problems = 0;
        var ui = GameObject.Find("_Gameplay").transform.Find("GameUI");
        foreach (Transform screen in ui)
        {
            var toast = screen.Find("Toast");
            bool was = screen.gameObject.activeSelf, toastWas = toast && toast.gameObject.activeSelf;
            screen.gameObject.SetActive(true);
            if (toast) toast.gameObject.SetActive(true);
            foreach (var g in screen.GetComponentsInChildren<LayoutGroup>()) LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)g.transform);

            var items = new List<RectTransform>();
            foreach (var t in screen.GetComponentsInChildren<TMP_Text>())
            {
                t.ForceMeshUpdate();
                if (t.isTextOverflowing) { problems++; Debug.LogWarning("UI text overflow: " + screen.name + "/" + t.name, t); }
                items.Add(t.rectTransform);
            }
            foreach (var s in screen.GetComponentsInChildren<Selectable>()) items.Add((RectTransform)s.transform);
            if (screen.name == "HudPanel") foreach (Transform c in screen) if (c.name != "Viewfinder" && c.name != "Flash") items.Add((RectTransform)c); // HUD blocks sit side by side; full-screen camera layers excluded

            for (int a = 0; a < items.Count; a++)
                for (int b = a + 1; b < items.Count; b++)
                {
                    if (items[a].IsChildOf(items[b]) || items[b].IsChildOf(items[a])) continue;
                    if (!World(items[a]).Overlaps(World(items[b]))) continue;
                    problems++;
                    Debug.LogWarning("UI overlap in " + screen.name + ": " + items[a].name + " / " + items[b].name, items[a]);
                }

            if (toast) toast.gameObject.SetActive(toastWas);
            screen.gameObject.SetActive(was);
        }
        return problems;
    }

    static Rect World(RectTransform r)
    {
        var c = new Vector3[4];
        r.GetWorldCorners(c);
        return new Rect(c[0].x, c[0].y, c[2].x - c[0].x, c[2].y - c[0].y);
    }

    // ====================================================================== BUILDERS
    static TMP_FontAsset LoadFont(string name)
    {
        string path = FontDir + name + " SDF.asset";
        var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (fa) return fa;
        var src = AssetDatabase.LoadAssetAtPath<UnityEngine.Font>(FontDir + name + ".ttf");
        fa = TMP_FontAsset.CreateFontAsset(src); // dynamic atlas: glyphs are added as text needs them
        AssetDatabase.CreateAsset(fa, path);
        fa.atlasTextures[0].name = name + " Atlas"; AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
        fa.material.name = name + " Material"; AssetDatabase.AddObjectToAsset(fa.material, fa);
        AssetDatabase.SaveAssets();
        return fa;
    }

    static RectTransform NewCanvas(string name, Transform parent, int order)
    {
        var root = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        if (parent) root.transform.SetParent(parent);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;
        return (RectTransform)root.transform;
    }

    static string Picto(string n) => "Icon_PictoIcons/128/" + n;

    static Sprite Spr(string path)
    {
        if (path == null) return null;
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(SP + path + (path.StartsWith("Icon_PictoIcons") ? ".Png" : ".png"));
        if (!s) Debug.LogError("Missing UI sprite: " + path);
        return s;
    }

    static RectTransform Rect(string name, RectTransform parent)
    {
        var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(parent, false);
        return r;
    }

    static CanvasGroup Group(RectTransform r, float alpha)
    {
        var g = r.gameObject.AddComponent<CanvasGroup>();
        g.alpha = alpha; g.interactable = false; g.blocksRaycasts = false;
        return g;
    }

    // Pivot follows the anchor, so pos is the inset from that screen edge.
    static void Place(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        r.anchorMin = r.anchorMax = r.pivot = anchor; r.anchoredPosition = pos; r.sizeDelta = size;
    }

    static void Stretch(RectTransform r, float left, float bottom, float right, float top)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(left, bottom); r.offsetMax = new Vector2(-right, -top);
    }

    static Image Img(string name, RectTransform parent, string sprite, Color color)
    {
        var img = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        img.rectTransform.SetParent(parent, false);
        img.sprite = Spr(sprite);
        img.color = color;
        img.raycastTarget = false;
        if (img.sprite && img.sprite.border != Vector4.zero) img.type = Image.Type.Sliced;
        else img.preserveAspect = img.sprite;
        return img;
    }

    static RawImage Raw(string name, RectTransform parent, Texture tex)
    {
        var raw = new GameObject(name, typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        raw.rectTransform.SetParent(parent, false);
        raw.texture = tex;
        raw.raycastTarget = false;
        return raw;
    }

    // Full-screen layer; a non-clear colour also blocks clicks to what is behind it.
    static RectTransform Backdrop(string name, RectTransform parent, Color color)
    {
        var r = Rect(name, parent);
        Stretch(r, 0, 0, 0, 0);
        if (color.a > 0) r.gameObject.AddComponent<Image>().color = color;
        return r;
    }

    static RectTransform Panel(RectTransform backdrop, Vector2 size, string title, Color? accent = null) =>
        Panel(backdrop, size, title, false, out _, accent);

    static RectTransform Panel(RectTransform backdrop, Vector2 size, string title, out Button close) =>
        Panel(backdrop, size, title, true, out close, null);

    // Dark panel, display-font title over a thin accent rule; returns the empty content area below it.
    static RectTransform Panel(RectTransform backdrop, Vector2 size, string title, bool closable, out Button close, Color? accent)
    {
        const float head = 104;
        var p = Img("Panel", backdrop, SprCard, A(Charcoal, .94f));
        Place(p.rectTransform, new Vector2(.5f, .5f), Vector2.zero, size);
        var t = Txt("Title", p.rectTransform, title, 42, OffWhite, TextAlignmentOptions.Left, Display);
        Stretch(t.rectTransform, 44, size.y - head + 14, closable ? 200 : 44, 14);
        var rule = Img("Rule", p.rectTransform, null, accent ?? Ochre);
        rule.rectTransform.anchorMin = new Vector2(0, 1); rule.rectTransform.anchorMax = Vector2.one; rule.rectTransform.pivot = new Vector2(.5f, 1);
        rule.rectTransform.anchoredPosition = new Vector2(0, -head); rule.rectTransform.sizeDelta = new Vector2(-88, 2);

        close = null;
        if (closable)
        {
            close = TextBtn("Btn_Close", p.rectTransform, "CLOSE", 64, TextAlignmentOptions.Right, false);
            Object.DestroyImmediate(close.GetComponent<LayoutElement>());
            Place((RectTransform)close.transform, new Vector2(1, 1), new Vector2(-28, -20), new Vector2(170, 64));
        }

        var content = Rect("Content", p.rectTransform);
        Stretch(content, 44, 36, 44, head + 28);
        return content;
    }

    static RectTransform Stack(RectTransform r, float spacing = 12)
    {
        var v = r.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = spacing;
        v.childControlWidth = v.childControlHeight = v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;
        v.childAlignment = TextAnchor.UpperCenter;
        return r;
    }

    static RectTransform ButtonRow(RectTransform content)
    {
        var row = Rect("Buttons", content);
        Stretch(row, 0, 0, 0, 0);
        row.anchorMax = new Vector2(1, 0); row.sizeDelta = new Vector2(0, 84); row.pivot = new Vector2(.5f, 0);
        var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 20; h.childForceExpandHeight = h.childControlWidth = h.childControlHeight = true;
        return row;
    }

    static void Le(GameObject go, float height)
    {
        var le = go.AddComponent<LayoutElement>();
        le.preferredHeight = le.minHeight = height;
    }

    static TMP_Text Txt(string name, RectTransform parent, string text, float size, Color color, TextAlignmentOptions align, TMP_FontAsset font = null)
    {
        var t = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        t.rectTransform.SetParent(parent, false);
        t.font = font ? font : Body;
        t.text = text; t.fontSize = size; t.color = color; t.alignment = align; t.raycastTarget = false;
        t.enableAutoSizing = true; t.fontSizeMin = size * .6f; t.fontSizeMax = size;
        return t;
    }

    // Text-first button: the label is the tinted graphic (off-white -> ochre on press); filled ones get a subtle raised plate.
    static Button TextBtn(string name, RectTransform parent, string label, float height = 80,
        TextAlignmentOptions align = TextAlignmentOptions.Center, bool filled = true)
    {
        var img = Img(name, parent, SprCard, filled ? A(Raised, .9f) : Color.clear);
        img.raycastTarget = true;
        Le(img.gameObject, height);
        var b = img.gameObject.AddComponent<Button>();
        var t = Txt("Label", img.rectTransform, label, 30, Color.white, align);
        t.characterSpacing = 8;
        Stretch(t.rectTransform, 28, 0, 28, 0);
        b.targetGraphic = t;
        var c = b.colors;
        c.normalColor = OffWhite; c.highlightedColor = Color.Lerp(OffWhite, Ochre, .5f); c.pressedColor = Ochre;
        c.selectedColor = OffWhite; c.disabledColor = Grey; c.fadeDuration = .12f;
        b.colors = c;
        return b;
    }

    static Button IconBtn(string name, RectTransform parent, string icon, Vector2 anchor, Vector2 pos, float size)
    {
        var img = Img(name, parent, SprCircle, A(Charcoal, .4f));
        Place(img.rectTransform, anchor, pos, new Vector2(size, size));
        img.raycastTarget = true;
        var b = img.gameObject.AddComponent<Button>();
        var i = Img("Icon", img.rectTransform, Picto(icon), A(OffWhite, .85f));
        Stretch(i.rectTransform, size * .28f, size * .28f, size * .28f, size * .28f);
        return b;
    }

    static Button ArrowBtn(string name, RectTransform parent, string icon, float side)
    {
        var img = Img(name, parent, SprCircle, Raised);
        Place(img.rectTransform, new Vector2(side, .5f), Vector2.zero, new Vector2(56, 56));
        img.raycastTarget = true;
        var b = img.gameObject.AddComponent<Button>();
        var i = Img("Icon", img.rectTransform, Picto(icon), OffWhite);
        Stretch(i.rectTransform, 16, 16, 16, 16);
        b.targetGraphic = i;
        var c = b.colors; c.pressedColor = Ochre; b.colors = c;
        return b;
    }

    // Thin flat bar (no track art): faint track + filled foreground; returns the fill.
    static Image ThinBar(string name, RectTransform parent, Vector2 offsetMin, Vector2 offsetMax, Color color)
    {
        var track = Img(name + "Track", parent, null, A(OffWhite, .18f));
        track.rectTransform.anchorMin = new Vector2(0, .5f); track.rectTransform.anchorMax = new Vector2(1, .5f);
        track.rectTransform.offsetMin = new Vector2(offsetMin.x, -Mathf.Max(3, offsetMax.y * .5f));
        track.rectTransform.offsetMax = new Vector2(offsetMax.x, Mathf.Max(3, offsetMax.y * .5f));
        var fill = Img(name + "Fill", track.rectTransform, null, color);
        Stretch(fill.rectTransform, 0, 0, 0, 0);
        fill.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"); // Filled type needs a sprite
        fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal; fill.fillOrigin = 0;
        return fill;
    }

    static void Round(RectTransform r, Color color)
    {
        var img = r ? r.GetComponent<Image>() : null;
        if (!img) return;
        img.sprite = Spr(SprCircle); img.color = color; img.type = Image.Type.Simple; img.preserveAspect = true;
    }

    // One row of a settings list; returns the empty right-hand area for its control.
    static RectTransform SettingRow(RectTransform list, string label)
    {
        var bg = Img("Row_" + label, list, SprCard, A(Raised, .6f));
        Le(bg.gameObject, 84);
        var t = Txt("Label", bg.rectTransform, label, 28, OffWhite, TextAlignmentOptions.Left);
        Stretch(t.rectTransform, 28, 8, 0, 8);
        t.rectTransform.anchorMax = new Vector2(.42f, 1);
        var area = Rect("Control", bg.rectTransform);
        area.anchorMin = new Vector2(.42f, 0); area.anchorMax = Vector2.one;
        area.offsetMin = new Vector2(12, 12); area.offsetMax = new Vector2(-24, -12);
        return area;
    }

    static Toggle MakeToggle(RectTransform area)
    {
        var bg = Img("Toggle", area, "UI_Etc/Toggle02_CheckBox_White_bg", Raised);
        Place(bg.rectTransform, new Vector2(1, .5f), Vector2.zero, new Vector2(56, 56));
        bg.raycastTarget = true;
        var check = Img("Check", bg.rectTransform, "UI_Etc/Toggle02_CheckBox_Icon_White", Ochre);
        Stretch(check.rectTransform, 10, 10, 10, 10);
        var t = bg.gameObject.AddComponent<Toggle>();
        t.targetGraphic = bg; t.graphic = check; t.isOn = true;
        return t;
    }

    static Slider MakeSlider(RectTransform area, float min, float max)
    {
        const float inset = 22; // half the handle, so it stays inside the track at both ends
        var root = Rect("Slider", area);
        Stretch(root, 0, 0, 0, 0);
        var track = Img("Track", root, SprTrack, Raised);
        track.rectTransform.anchorMin = new Vector2(0, .5f); track.rectTransform.anchorMax = new Vector2(1, .5f);
        track.rectTransform.sizeDelta = new Vector2(0, 12);
        track.raycastTarget = true;

        var fillArea = Rect("Fill Area", root);
        fillArea.anchorMin = new Vector2(0, .5f); fillArea.anchorMax = new Vector2(1, .5f); fillArea.sizeDelta = new Vector2(-inset * 2, 12);
        var fill = Img("Fill", fillArea, SprFill, Ochre);
        fill.pixelsPerUnitMultiplier = fill.sprite.rect.height / 12f;
        fill.rectTransform.sizeDelta = new Vector2(inset * 2, 0);

        var handleArea = Rect("Handle Area", root);
        Stretch(handleArea, inset, 0, inset, 0);
        var handle = Img("Handle", handleArea, SprCircle, OffWhite);
        handle.rectTransform.sizeDelta = new Vector2(inset * 2, inset * 2);
        handle.raycastTarget = true;

        var s = root.gameObject.AddComponent<Slider>();
        s.fillRect = fill.rectTransform; s.handleRect = handle.rectTransform; s.targetGraphic = handle;
        s.minValue = min; s.maxValue = max; s.value = 1f;
        return s;
    }

    // ---------- Wiring helpers ----------
    static void On(Button b, UnityAction a) => UnityEventTools.AddPersistentListener(b.onClick, a);
    static void OnOpen(Button b, GameManager gm, GameObject panel) => UnityEventTools.AddObjectPersistentListener(b.onClick, gm.OpenPanel, panel);
    static void Set(SerializedObject so, string prop, Object v) => so.FindProperty(prop).objectReferenceValue = v;
    static void SetArray(SerializedObject so, string prop, Object[] v)
    {
        var p = so.FindProperty(prop); p.arraySize = v.Length;
        for (int i = 0; i < v.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = v[i];
    }
    static T FindInScene<T>(string name) where T : Component
    {
        foreach (var c in Resources.FindObjectsOfTypeAll<T>()) if (c.name == name && c.gameObject.scene.IsValid()) return c;
        return null;
    }
}
