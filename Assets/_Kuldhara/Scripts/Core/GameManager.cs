using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Gameplay flow for GameScene (the main menu lives in its own scene, see MainMenu).
// Objectives -> chapter end; caught -> Lose -> retry from the last checkpoint.
// Overlay panels (pause, settings, objectives, quit confirm) pause the game while open.
// HUD is contextual: objective hint fades after an update, battery/stamina show only when they matter.
// Objectives come only from StoryTrigger.SetObjective; chapter progression is rebuilt on the new story.
[DefaultExecutionOrder(-50)] // a loaded save must be in place before triggers, puzzles and doors start
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] private PlayerController player;
    [SerializeField] private GhostChaser chaser;

    [Header("Screens")]
    [SerializeField] private GameObject hudPanel, pausePanel, winPanel, losePanel, confirmPanel;
    [SerializeField] private GameObject mobileControls;
    [SerializeField] private CanvasGroup screenFade;

    [Header("HUD")]
    [SerializeField] private TMP_Text questTitle;
    [SerializeField] private TMP_Text questBody;
    [SerializeField] private CanvasGroup objectiveGroup, batteryGroup, staminaGroup;
    [SerializeField] private Image staminaFill;
    [SerializeField] private Image batteryFill;
    [SerializeField] private GameObject toast;
    [SerializeField] private TMP_Text toastText;
    [SerializeField] private float toastTime = 3f;
    [SerializeField] private float objectiveShowTime = 5f;

    [Header("Story")]
    [SerializeField, TextArea] private string[] introLines = {
        "Kabir went to Kuldhara to film his documentary. He never came back.",
        "His last message said: if I stop answering, come. He stopped answering.",
        "...No. Not now. Not here.",
    };
    [SerializeField, TextArea] private string introNote = "Kabir, my younger brother, went to Kuldhara to film a documentary about the abandoned village. He found something there. His last message asked me to come if he stopped answering. He stopped. I'm bringing him home.";
    [SerializeField] private float lineTime = 3.2f;
    [SerializeField] private IntroDrive introDrive; // FPP opening drive; empty = old subtitle-only intro
    [SerializeField] private AudioClip engineDie, collapseSound;
    [SerializeField] private GameObject[] prologueSeal; // rubble that closes the entrance neck while Aarav is out: no way back to the jeep in Ch1
    [SerializeField] private float chapter1SunDrop = 5f; // the sun sinks while he is unconscious: time has passed

    [Header("Cutscene / Save")]
    [SerializeField] private GameObject skipButton;
    [SerializeField] private Transform[] saveRoots; // world state under these is saved; UI and player are not

    [Header("Inventory / Journal")]
    [SerializeField] private TMP_Text journalText;

    private readonly List<string> stories = new List<string>();
    private readonly HashSet<string> keys = new HashSet<string>();
    private Vector3 checkpoint;
    private bool over;
    private GameObject overlay, overlayBack;
    private string lastObjective;
    private float objectiveTimer, batteryTimer;
    private Coroutine toastRoutine;
    private bool cinematic, inIntro, skipIntro, saveDirty;
    private WorldState world;
    private SaveData loaded;

    private void Awake()
    {
        Instance = this;
        world = new WorldState(saveRoots);
        loaded = global::MainMenu.Resume ? SaveData.Load() : null;
        if (loaded == null) return;
        keys.UnionWith(loaded.keys);
        stories.AddRange(loaded.notes);
        customObjective = loaded.objective;
    }

    private void Start()
    {
        checkpoint = player.transform.position;
        if (loaded != null) { StartCoroutine(ResumeSave(loaded)); return; }
        cinematic = true;
        Play();
        StartCoroutine(Intro());
    }

    private IEnumerator ResumeSave(SaveData d)
    {
        if (screenFade) screenFade.alpha = 1f;
        world.Apply(d);
        if (introDrive) introDrive.gameObject.SetActive(false);
        MovePlayer(d.position);
        player.SetYaw(d.yaw);
        checkpoint = d.checkpoint;
        if (player.TryGetComponent(out CameraViewfinder viewfinder)) viewfinder.enabled = d.viewfinder;
        if (TorchController.Instance) TorchController.Instance.Restore(d.battery, d.torchOn);
        if (RenderSettings.sun) { RenderSettings.sun.enabled = d.sunOn; RenderSettings.sun.transform.eulerAngles = d.sunEuler; }
        RenderSettings.ambientSkyColor = d.sky; RenderSettings.ambientEquatorColor = d.equator; RenderSettings.ambientGroundColor = d.ground;
        RenderSettings.fogColor = d.fog; RenderSettings.fogDensity = d.fogDensity;
        Play();
        saveDirty = false;
        if (screenFade) yield return Fade(screenFade, 1f, 0f, 1.5f);
    }

    // Saved only while nothing scripted is in flight, so a save never holds half of a story beat.
    private bool CanSave => !over && !cinematic && !StoryTrigger.AnyRunning && player.IsGrounded
        && (!screenFade || screenFade.alpha < 0.01f) && (!chaser || !chaser.gameObject.activeInHierarchy);

    private void LateUpdate() { if (saveDirty && CanSave) Save(); }
    private void OnApplicationPause(bool paused) { if (paused && CanSave) Save(); }
    private void OnApplicationQuit() { if (CanSave) Save(); }

    private void Save()
    {
        saveDirty = false;
        var sun = RenderSettings.sun;
        var d = new SaveData
        {
            keys = new List<string>(keys), notes = new List<string>(stories), objective = customObjective,
            position = player.transform.position, yaw = player.transform.eulerAngles.y, checkpoint = checkpoint,
            battery = TorchController.Instance ? TorchController.Instance.Battery01 : 1f,
            torchOn = TorchController.Instance && TorchController.Instance.IsOn,
            viewfinder = player.TryGetComponent(out CameraViewfinder viewfinder) && viewfinder.enabled,
            sunOn = sun && sun.enabled, sunEuler = sun ? sun.transform.eulerAngles : Vector3.zero,
            sky = RenderSettings.ambientSkyColor, equator = RenderSettings.ambientEquatorColor, ground = RenderSettings.ambientGroundColor,
            fog = RenderSettings.fogColor, fogDensity = RenderSettings.fogDensity,
        };
        world.Capture(d);
        d.Write();
    }

    public void SkipIntro()
    {
        if (!inIntro || skipIntro) return;
        skipIntro = true;
        if (skipButton) skipButton.SetActive(false);
        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toast.SetActive(false);
        if (introDrive) introDrive.Skip();
    }

    // Black screen, Aarav's thoughts as subtitles, the jeep dies, fade in on the road. Story context without a text wall.
    private IEnumerator Intro()
    {
        inIntro = true;
        if (skipButton) skipButton.SetActive(true);
        if (screenFade) screenFade.alpha = 1f;
        if (introDrive && introDrive.isActiveAndEnabled) yield return introDrive.Play(screenFade, introLines);
        else
        {
            foreach (var line in introLines) if (!skipIntro) yield return Say(line);
            if (engineDie && HorrorAudio.Instance) HorrorAudio.Instance.Play2D(engineDie, 1f);
        }
        inIntro = false;
        if (skipButton) skipButton.SetActive(false);
        AddNote("Aarav's notes", introNote);
        AddKey("intro:done");
        SetCinematic(false);
        if (screenFade) yield return Fade(screenFade, 1f, 0f, 2.5f);
    }

    // Player control and touch controls follow this flag, so pausing in a cutscene can't hand control back early.
    private void SetCinematic(bool on)
    {
        cinematic = on;
        SetPaused(Time.timeScale == 0f);
    }

    private IEnumerator Say(string line)
    {
        Toast(line, lineTime);
        yield return new WaitForSecondsRealtime(lineTime + 0.9f);
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (staminaFill) staminaFill.fillAmount = player.Stamina01;
        Show(staminaGroup, player.Stamina01 < 0.99f, dt);

        var torch = TorchController.Instance;
        if (torch)
        {
            if (batteryFill) batteryFill.fillAmount = torch.Battery01;
            if (torch.IsOn && Time.time - torch.LastToggleTime < 0.1f) batteryTimer = 3f; // just switched on: show charge briefly
            batteryTimer -= Time.deltaTime;
            Show(batteryGroup, torch.IsOn && (batteryTimer > 0f || torch.Battery01 < 0.3f), dt);
        }

        objectiveTimer -= Time.deltaTime;
        Show(objectiveGroup, objectiveTimer > 0f, dt);

#if ENABLE_INPUT_SYSTEM
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame && !over)
        {
            if (overlay) ClosePanel(); else Pause();
        }
#endif
    }

    private static void Show(CanvasGroup g, bool visible, float dt)
    {
        if (g) g.alpha = Mathf.MoveTowards(g.alpha, visible ? 1f : 0f, dt * 2.5f);
    }

    // ---- Flow ----
    public void Play()
    {
        Show(hudPanel);
        SetPaused(false);
        RefreshUI();
        // The Silent One is driven by StoryTriggers, not started here.
    }

    public void Restart() { global::MainMenu.Resume = false; Time.timeScale = 1f; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
    public void MainMenu() { Time.timeScale = 1f; SceneManager.LoadScene(global::MainMenu.MenuScene); }

    // ---- Pause / overlays ----
    public void Pause() { OpenPanel(pausePanel); }
    public void Resume() { CloseOverlay(); Show(hudPanel); SetPaused(false); }

    public void OpenPanel(GameObject panel)
    {
        var screen = winPanel.activeSelf ? winPanel : losePanel.activeSelf ? losePanel : null;
        overlayBack = overlay != null ? overlay : screen;
        if (overlay) overlay.SetActive(false);
        if (screen) screen.SetActive(false);
        hudPanel.SetActive(false); // Resume() brings it back; keeps HUD and toast from showing around the panel
        overlay = panel;
        panel.SetActive(true);
        SetPaused(true);
    }

    public void ClosePanel()
    {
        var back = overlayBack;
        CloseOverlay();
        if (back == winPanel || back == losePanel) back.SetActive(true);
        else if (back != null) OpenPanel(back); // e.g. back to pause menu
        else Resume();
    }

    public void AskQuit() => OpenPanel(confirmPanel);
    public void ConfirmQuit() => MainMenu(); // in-game "leave" goes back to the menu; Quit lives on the main menu

    // ---- Objectives ----
    private string customObjective;
    // Prologue objectives run in story order whichever pickup the player reaches first; the gate ("prologue:inside") ends the chain.
    public void PrologueBeat(string beat)
    {
        if (HasKey("prologue:inside")) return;
        AddKey("prologue:" + beat);
        SetObjective(!HasKey("prologue:camera") ? "Collect the camera equipment from the jeep."
            : !HasKey("prologue:photo") ? "Photograph the village entrance."
            : !HasKey("prologue:recording") ? "Listen to Kabir's last audio recording."
            : "Find a way into the village.");
    }

    // Silhouette sighted: hard cut to black (canon). No teleport: Aarav comes to where he fell, the sun is lower,
    // and the entrance neck behind him has collapsed, so Chapter 1 continues on the same street with no way back.
    public void EndPrologue()
    {
        if (over || HasKey("prologue:ended")) return;
        AddKey("prologue:ended");
        StartCoroutine(EndPrologueRoutine());
    }

    private IEnumerator EndPrologueRoutine()
    {
        SetCinematic(true);
        if (HorrorAudio.Instance) HorrorAudio.Instance.SetCinematic(true);
        if (screenFade) yield return Fade(screenFade, screenFade.alpha, 1f, 0.1f);
        yield return new WaitForSecondsRealtime(1.5f);
        if (collapseSound && HorrorAudio.Instance) HorrorAudio.Instance.Play2D(collapseSound, 1f);
        foreach (var g in prologueSeal) if (g) g.SetActive(true);
        yield return Say("PROLOGUE - THE ARRIVAL");
        if (RenderSettings.sun) RenderSettings.sun.transform.Rotate(-chapter1SunDrop, 0f, 0f, Space.Self);
        yield return Say("CHAPTER 1 - THE HOUSE OF MEMORIES");
        SetCheckpoint(player.transform.position);
        SetCinematic(false);
        if (HorrorAudio.Instance) HorrorAudio.Instance.SetCinematic(false);
        if (screenFade) yield return Fade(screenFade, 1f, 0f, 3f);
        yield return Say("...How long was I out? The way I came in is buried.");
        SetObjective("Find the Mukhiya's haveli on the west side of the village.");
    }

    // Ending (canon): dawn walk out with Kabir, his last line, cut to black, a sound that shouldn't be there.
    private static readonly string[] endingLines = {
        "Dawn. Kabir leans on my shoulder. We walk out of Kuldhara.",
        "Kabir: \"Bhai, ek baat bata... jab main tujhe andar bula raha tha, tab tu mujhe sun kyun nahi raha tha?\"",
        "Aarav: \"Kya matlab?\"",
        "Kabir: \"Main toh tujhe sirf ek baar bula paya tha...\"",
    };
    [SerializeField] private Vector3 dawnSunEuler = new Vector3(6f, 75f, 0f);

    public void EndGame()
    {
        if (over || HasKey("ending")) return;
        AddKey("ending");
        StartCoroutine(EndGameRoutine());
    }

    private IEnumerator EndGameRoutine()
    {
        yield return new WaitForSecondsRealtime(1f); // let the exit portal's fade finish
        SetCinematic(true);
        if (HorrorAudio.Instance) HorrorAudio.Instance.SetCinematic(true);
        if (RenderSettings.sun) { RenderSettings.sun.enabled = true; RenderSettings.sun.transform.rotation = Quaternion.Euler(dawnSunEuler); }
        foreach (var line in endingLines) yield return Say(line);
        Toast("He smiles. It isn't quite his smile.", 2.5f);
        yield return new WaitForSecondsRealtime(2.5f);
        if (screenFade) screenFade.alpha = 1f; // hard cut
        if (HorrorAudio.Instance && HorrorAudio.Instance.vocals.Length > 0) HorrorAudio.Instance.Play2D(HorrorAudio.Instance.vocals[0], 0.8f);
        yield return new WaitForSecondsRealtime(3f);
        yield return Say("THE CURSE OF KULDHARA");
        if (HorrorAudio.Instance) HorrorAudio.Instance.SetCinematic(false);
        PlayerPrefs.DeleteKey(global::MainMenu.SaveKey); // story finished: Continue has nothing left to continue
        PlayerPrefs.Save();
        End(winPanel);
    }

    public void SetCheckpoint(Vector3 at) { checkpoint = at; saveDirty = true; }
    public void SetObjective(string text) { customObjective = text; saveDirty = true; RefreshUI(); }
    public bool StoryDone(string id) => keys.Contains("story:" + id);
    public void MarkStory(string id) => AddKey("story:" + id);

    // ---- Inventory: keys open Doors with the same id; notes go to the journal ----
    public bool HasKey(string id) => keys.Contains(id);
    public void AddKey(string id) { if (keys.Add(id)) saveDirty = true; }
    public void RemoveKey(string id) { if (keys.Remove(id)) saveDirty = true; }

    public void AddNote(string title, string text)
    {
        string entry = "<b>" + title + "</b>: " + text;
        if (stories.Contains(entry)) return;
        stories.Add(entry);
        saveDirty = true;
        RefreshUI();
    }

    public void PlayerCaught() { if (!over) End(losePanel); }

    public void Retry()
    {
        over = false;
        player.IsHidden = false; // teleport skips the hiding spot's exit event
        // Checkpoints are trigger centres (~1.5 m up): land on the floor so the chaser's ground ray never starts above a low ceiling.
        Vector3 at = checkpoint + Vector3.up;
        if (Physics.Raycast(at, Vector3.down, out RaycastHit hit, 5f, ~0, QueryTriggerInteraction.Ignore)) at = hit.point + Vector3.up * 0.05f;
        MovePlayer(at);
        Play();
        if (chaser) chaser.RetryChase(player.transform);
    }

    private void MovePlayer(Vector3 at)
    {
        var cc = player.GetComponent<CharacterController>();
        cc.enabled = false; // CharacterController overrides transform moves while enabled
        player.transform.position = at;
        cc.enabled = true;
    }

    private void End(GameObject panel)
    {
        over = true;
        if (chaser) chaser.Stop();
        CloseOverlay();
        Show(panel);
        SetPaused(true);
    }

    // ---- Helpers ----
    private void RefreshUI()
    {
        bool has = !string.IsNullOrEmpty(customObjective);
        questTitle.text = has ? "NEW OBJECTIVE" : "OBJECTIVE";
        questBody.text = has ? customObjective : "Collect the camera equipment from the jeep.";
        string objective = questTitle.text + questBody.text;
        if (objective != lastObjective) { lastObjective = objective; objectiveTimer = objectiveShowTime; }

        if (journalText)
            journalText.text = "<b>" + questBody.text + "</b>\n\n" +
                (stories.Count > 0 ? "- " + string.Join("\n- ", stories) : "Nothing found yet.");
    }

    private void SetPaused(bool paused)
    {
        Time.timeScale = paused ? 0f : 1f;
        player.enabled = !paused && !cinematic;
        if (player.TryGetComponent(out PlayerInteractor interactor)) interactor.enabled = player.enabled; // no grabbing the phone mid-cutscene
        if (mobileControls) mobileControls.SetActive(!paused && !cinematic && Application.isMobilePlatform);
        if (skipButton) skipButton.SetActive(!paused && inIntro && !skipIntro);
    }

    private void CloseOverlay()
    {
        if (overlay) overlay.SetActive(false);
        overlay = overlayBack = null;
    }

    private void Show(GameObject panel)
    {
        foreach (var p in new[] { hudPanel, winPanel, losePanel }) p.SetActive(p == panel);
    }

    public void Toast(string msg, float seconds = 0f)
    {
        if (string.IsNullOrEmpty(msg)) return;
        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(ToastRoutine(msg, seconds > 0f ? seconds : toastTime));
    }

    private IEnumerator ToastRoutine(string msg, float seconds)
    {
        toastText.text = msg;
        toast.SetActive(true);
        var g = toast.GetComponent<CanvasGroup>();
        if (g) yield return Fade(g, g.alpha, 1f, 0.25f);
        yield return new WaitForSecondsRealtime(seconds);
        if (g) yield return Fade(g, 1f, 0f, 0.6f);
        toast.SetActive(false);
    }

    private static IEnumerator Fade(CanvasGroup g, float from, float to, float seconds)
    {
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / seconds)
        {
            g.alpha = Mathf.Lerp(from, to, t);
            yield return null;
        }
        g.alpha = to;
    }
}
