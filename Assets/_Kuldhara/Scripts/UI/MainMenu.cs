using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Main menu scene: Continue (only with a save), New Game (confirms before overwriting), Settings, Quit.
// The background still drifts slowly; the game scene loads asynchronously behind a fade to black.
public class MainMenu : MonoBehaviour
{
    public const string MenuScene = "MainMenu", GameScene = "GameScene";
    public const string SaveKey = "save_chapter"; // written by GameManager (see SaveData)

    public static bool Resume; // set by Continue; anything else that opens the game scene starts a new game

    [SerializeField] private GameObject continueButton, settingsPanel, confirmNewPanel;
    [SerializeField] private CanvasGroup fade;
    [SerializeField] private RectTransform background;

    private bool loading;

    private void Start()
    {
        Time.timeScale = 1f;
        continueButton.SetActive(PlayerPrefs.HasKey(SaveKey));
        StartCoroutine(Fade(1f, 0f, 1.5f));
    }

    private void Update()
    {
        // Slow drift so the still feels alive; cheap compared with rendering the village behind the menu.
        float t = Time.unscaledTime;
        background.localScale = Vector3.one * (1.08f + 0.02f * Mathf.Sin(t * 0.05f));
        background.anchoredPosition = new Vector2(Mathf.Sin(t * 0.03f) * 25f, Mathf.Cos(t * 0.04f) * 12f);
    }

    public void Continue() { Resume = true; Load(); }
    public void NewGame()
    {
        if (PlayerPrefs.HasKey(SaveKey)) confirmNewPanel.SetActive(true);
        else StartNewGame();
    }

    public void StartNewGame()
    {
        PlayerPrefs.DeleteKey(SaveKey);
        Resume = false;
        Load();
    }

    public void CloseConfirm() => confirmNewPanel.SetActive(false);
    public void OpenSettings() => settingsPanel.SetActive(true);
    public void CloseSettings() => settingsPanel.SetActive(false);

    public void Quit()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    private void Load()
    {
        if (loading) return;
        loading = true;
        StartCoroutine(LoadRoutine());
    }

    private IEnumerator LoadRoutine()
    {
        var op = SceneManager.LoadSceneAsync(GameScene);
        op.allowSceneActivation = false;
        yield return Fade(0f, 1f, 0.8f);
        while (op.progress < 0.9f) yield return null;
        op.allowSceneActivation = true;
    }

    private IEnumerator Fade(float from, float to, float seconds)
    {
        fade.blocksRaycasts = true;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / seconds)
        {
            fade.alpha = Mathf.Lerp(from, to, t);
            yield return null;
        }
        fade.alpha = to;
        fade.blocksRaycasts = to > 0.5f;
    }
}
