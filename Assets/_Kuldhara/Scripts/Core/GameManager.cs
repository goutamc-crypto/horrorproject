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
    [SerializeField] private Transform chapter1Start; // where the player wakes after the prologue black cut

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

    private void Awake() => Instance = this;

    private void Start()
    {
        checkpoint = player.transform.position;
        Play();
        if (screenFade) StartCoroutine(Fade(screenFade, 1f, 0f, 1.5f));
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

    public void Restart() { Time.timeScale = 1f; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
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

    // Silhouette sighted: hard cut to black, "chapter ends", then Chapter 1 begins inside the village.
    public void EndPrologue() { if (!over) StartCoroutine(EndPrologueRoutine()); }

    private IEnumerator EndPrologueRoutine()
    {
        player.enabled = false;
        if (screenFade) yield return Fade(screenFade, screenFade.alpha, 1f, 0.1f);
        yield return new WaitForSecondsRealtime(4f);
        if (chapter1Start)
        {
            var cc = player.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            player.transform.SetPositionAndRotation(chapter1Start.position, chapter1Start.rotation);
            if (cc) cc.enabled = true;
            SetCheckpoint(chapter1Start.position);
        }
        SetObjective("Explore the abandoned houses.");
        player.enabled = true;
        if (screenFade) yield return Fade(screenFade, 1f, 0f, 2f);
    }

    public void SetCheckpoint(Vector3 at) => checkpoint = at;
    public void SetObjective(string text) { customObjective = text; RefreshUI(); }
    public bool StoryDone(string id) => keys.Contains("story:" + id);
    public void MarkStory(string id) => keys.Add("story:" + id);

    // ---- Inventory: keys open Doors with the same id; notes go to the journal ----
    public bool HasKey(string id) => keys.Contains(id);
    public void AddKey(string id) => keys.Add(id);

    public void AddNote(string title, string text)
    {
        stories.Add("<b>" + title + "</b>: " + text);
        RefreshUI();
    }

    public void PlayerCaught() { if (!over) End(losePanel); }

    public void Retry()
    {
        over = false;
        player.IsHidden = false; // teleport skips the hiding spot's exit event
        var cc = player.GetComponent<CharacterController>();
        cc.enabled = false; // CharacterController overrides transform moves while enabled
        player.transform.position = checkpoint + Vector3.up;
        cc.enabled = true;
        Play();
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
        player.enabled = !paused;
        if (mobileControls) mobileControls.SetActive(!paused && Application.isMobilePlatform);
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
