using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Aarav's handheld camera (replaces Diya-mode). Q key or the camera button raises it: view zooms, REC overlay shows,
// memory ghosts (PastReveal) become visible, and the record light makes the Silent One find you faster (GhostChaser).
// Photos are automatic: hold a PhotoTarget near the centre of the frame until the focus ring fills.
// Starts disabled in the Prologue; the camera Pickup's onInteract enables it.
public class CameraViewfinder : MonoBehaviour
{
    public static CameraViewfinder Instance { get; private set; }
    public static bool Raised => Instance != null && Instance.IsRaised;

    [SerializeField] private Camera view;
    [SerializeField] private MobileButton raiseButton;
    [SerializeField] private CanvasGroup overlay;
    [SerializeField] private UnityEngine.UI.Image focusRing;
    [SerializeField] private CanvasGroup flash;
    [SerializeField] private AudioClip shutter;
    [SerializeField] private float zoomFov = 42f;
    [SerializeField] private float focusSeconds = 1f;
    [SerializeField] private LayerMask occluders = ~0;

    public bool IsRaised { get; private set; }
    private float baseFov, focus;
    private PhotoTarget focusTarget;

    private void Awake()
    {
        Instance = this;
        if (!view) view = GetComponentInChildren<Camera>();
        baseFov = view.fieldOfView;
        if (!enabled && raiseButton) raiseButton.gameObject.SetActive(false); // locked until the camera pickup enables this
    }

    private void OnEnable() { if (raiseButton) raiseButton.gameObject.SetActive(true); }

    // Inside the frame (radius in viewport units from centre), in front, in range and not behind a wall.
    // owner: the object being checked, so its own colliders don't count as blocking it.
    public bool InView(Vector3 point, float radius, float range = 40f, Transform owner = null)
    {
        Vector3 vp = view.WorldToViewportPoint(point);
        if (vp.z <= 0f || vp.z > range || new Vector2(vp.x - .5f, vp.y - .5f).magnitude > radius) return false;
        return !Physics.Linecast(view.transform.position, point, out RaycastHit hit, occluders, QueryTriggerInteraction.Ignore)
            || (owner != null && hit.transform.IsChildOf(owner));
    }

    private void Update()
    {
        bool pressed = raiseButton != null && raiseButton.ConsumePressedThisFrame();
#if ENABLE_INPUT_SYSTEM
        pressed |= Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame;
#endif
        if (pressed && Time.timeScale > 0f) IsRaised = !IsRaised;

        float k = 1f - Mathf.Exp(-10f * Time.deltaTime);
        view.fieldOfView = Mathf.Lerp(view.fieldOfView, IsRaised ? zoomFov : baseFov, k);
        if (overlay) overlay.alpha = Mathf.Lerp(overlay.alpha, IsRaised ? 1f : 0f, k);
        if (flash) flash.alpha = Mathf.MoveTowards(flash.alpha, 0f, 3f * Time.deltaTime);

        PhotoTarget target = IsRaised ? Aimed() : null;
        if (target != focusTarget) { focusTarget = target; focus = 0f; }
        if (target != null && (focus += Time.deltaTime) >= focusSeconds) { Capture(target); focusTarget = null; focus = 0f; }
        if (focusRing) focusRing.fillAmount = focusTarget != null ? focus / focusSeconds : 0f;
    }

    private PhotoTarget Aimed()
    {
        foreach (var t in PhotoTarget.All)
            if (!t.Taken && InView(t.transform.position, 0.18f, t.Range, t.transform)) return t;
        return null;
    }

    private void Capture(PhotoTarget t)
    {
        if (flash) flash.alpha = 1f;
        if (shutter && HorrorAudio.Instance) HorrorAudio.Instance.Play2D(shutter, 0.7f);
        t.Photograph();
    }
}
