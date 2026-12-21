using System.Collections;
using UnityEngine;

// Door (look + Use) or walk-in trigger between the village and a hidden set (haveli interior, underground, both at y -40).
// Short fade, player moved to target (keeps his own facing: no camera yank), sets switched on/off, zone light + fog applied.
public class ZonePortal : Interactable
{
    [SerializeField] private string prompt = "Enter";
    [SerializeField] private bool walkIn; // true: fires when the player walks into this trigger instead of on Use
    [SerializeField] private string requiresKey;
    [SerializeField] private string lockedToast = "It won't open.";
    [SerializeField] private Transform target;
    [SerializeField] private GameObject[] enable, disable;
    [SerializeField] private CanvasGroup fade;

    [Header("Zone look on arrival")]
    [SerializeField] private bool sun = true;
    [SerializeField] private Color ambientSky = new Color(0.30f, 0.27f, 0.29f), ambientEquator = new Color(0.20f, 0.17f, 0.16f), ambientGround = new Color(0.10f, 0.085f, 0.075f);
    [SerializeField] private Color fogColor = new Color(0.26f, 0.20f, 0.17f);
    [SerializeField] private float fogDensity = 0.03f;

    private bool busy;

    public override string Prompt => prompt;

    protected override void Interact() => Go();

    private void OnTriggerEnter(Collider other) { if (walkIn && other.CompareTag("Player")) Go(); }

    public void Go()
    {
        var gm = GameManager.Instance;
        if (busy || !target) return;
        if (!string.IsNullOrEmpty(requiresKey) && gm && !gm.HasKey(requiresKey)) { gm.Toast(lockedToast); return; }
        // Run on GameManager: an exit door inside the set it disables would kill its own coroutine mid-fade (stuck black screen).
        MonoBehaviour host = gm ? gm : this;
        host.StartCoroutine(Move());
    }

    private IEnumerator Move()
    {
        busy = true;
        var player = FindFirstObjectByType<PlayerController>();
        for (float t = 0f; fade && t < 1f; t += Time.deltaTime / 0.4f) { fade.alpha = t; yield return null; }
        if (fade) fade.alpha = 1f;

        foreach (var g in enable) if (g) g.SetActive(true);
        var cc = player.GetComponent<CharacterController>();
        cc.enabled = false; // CharacterController overrides transform moves while enabled
        player.transform.position = target.position;
        cc.enabled = true;
        foreach (var g in disable) if (g) g.SetActive(false);

        if (RenderSettings.sun) RenderSettings.sun.enabled = sun;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = ambientSky;
        RenderSettings.ambientEquatorColor = ambientEquator;
        RenderSettings.ambientGroundColor = ambientGround;
        RenderSettings.fogColor = fogColor;
        RenderSettings.fogDensity = fogDensity;
        if (GameManager.Instance) GameManager.Instance.SetCheckpoint(target.position);

        yield return new WaitForSeconds(0.15f);
        for (float t = 1f; fade && t > 0f; t -= Time.deltaTime / 0.5f) { fade.alpha = t; yield return null; }
        if (fade) fade.alpha = 0f;
        busy = false;
    }
}
