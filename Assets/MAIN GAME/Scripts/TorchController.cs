using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Handheld torch on the camera: on/off (F key or mobile button), plus sway so the hand lags the view a little.
// Diya-mode (Q key or mobile button): warm flame that shows the village of 1825 (PastReveal) but burns oil and draws the Chudail.
public class TorchController : MonoBehaviour
{
    public static TorchController Instance { get; private set; }
    public static bool DiyaLit => Instance != null && Instance.IsOn && Instance.IsDiya;

    [SerializeField] private Light beam;
    [SerializeField] private GameObject glow;
    [SerializeField] private MobileButton toggleButton;
    [SerializeField] private PlayerController player;
    [SerializeField] private bool startOn = true;

    [Header("Diya mode")]
    [SerializeField] private MobileButton diyaButton;
    [SerializeField] private Color diyaColor = new Color(1f, 0.5f, 0.18f);
    [SerializeField] private float oilSeconds = 25f;
    [SerializeField] private float oilRegen = 0.4f; // per second while the diya is out

    [Header("Battery")]
    [SerializeField] private float batterySeconds = 300f; // full charge, drains while the light is on
    [SerializeField] private float lowBattery01 = 0.15f;  // below this the beam flickers

    public bool IsDiya { get; private set; }
    public float Battery01 => battery / batterySeconds;
    private float battery, baseIntensity;
    public float Oil01 => oil / oilSeconds;

    private Color torchColor;
    private float oil;

    [Header("Sway")]
    [SerializeField] private float swayDegrees = 3f;
    [SerializeField] private float swaySpeed = 9f;
    [SerializeField] private float bobAmount = 0.006f;

    public bool IsOn { get; private set; }
    public float LastToggleTime { get; private set; } = -99f;

    private Vector3 basePosition;
    private Quaternion baseRotation;
    private Quaternion lastCameraRotation;
    private Vector2 sway;
    private float bobPhase;
    private float bobWeight;

    private void Awake()
    {
        Instance = this;
        basePosition = transform.localPosition;
        baseRotation = transform.localRotation;
        lastCameraRotation = transform.parent.rotation;
        torchColor = beam.color;
        oil = oilSeconds;
        battery = batterySeconds;
        baseIntensity = beam.intensity;
        SetOn(startOn);
    }

    public void SetOn(bool on)
    {
        if (on && battery <= 0f)
        {
            if (GameManager.Instance) GameManager.Instance.Toast("The flashlight is dead. Find batteries.");
            on = false;
        }
        if (on != IsOn) LastToggleTime = Time.time;
        IsOn = on;
        beam.enabled = on;
        glow.SetActive(on);
        if (!on) SetDiya(false);
    }

    public void SetDiya(bool on)
    {
        IsDiya = on && oil > 0f;
        if (IsDiya && !IsOn) SetOn(true);
        beam.color = IsDiya ? diyaColor : torchColor;
    }

    public void AddBattery(float seconds) => battery = Mathf.Min(batterySeconds, battery + seconds);

    // Spot cone test; ignores walls on purpose (shortcut: no occlusion, add a Linecast if reveals show through walls).
    public bool InBeam(Vector3 point)
    {
        Vector3 to = point - beam.transform.position;
        return to.magnitude < beam.range && Vector3.Angle(beam.transform.forward, to) < beam.spotAngle * 0.5f;
    }

    private void Update()
    {
        bool pressed = toggleButton != null && toggleButton.ConsumePressedThisFrame();
        bool diyaPressed = diyaButton != null && diyaButton.ConsumePressedThisFrame();
#if ENABLE_INPUT_SYSTEM
        pressed |= Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;
        diyaPressed |= Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame;
#endif
        if (pressed)
        {
            SetOn(!IsOn);
        }
        if (diyaPressed)
        {
            SetDiya(!IsDiya);
            if (!IsDiya && oil <= 0f && GameManager.Instance) GameManager.Instance.Toast("The diya is out of oil. Wait for it to gather.");
        }

        if (DiyaLit)
        {
            oil -= Time.deltaTime;
            if (oil <= 0f)
            {
                oil = 0f;
                SetDiya(false);
                if (GameManager.Instance) GameManager.Instance.Toast("The diya sputters out...");
            }
        }
        else oil = Mathf.Min(oilSeconds, oil + oilRegen * Time.deltaTime);

        if (IsOn)
        {
            battery -= Time.deltaTime;
            if (battery <= 0f)
            {
                battery = 0f;
                SetOn(false);
                if (GameManager.Instance) GameManager.Instance.Toast("The flashlight dies.");
            }
            // Low battery: random dips sell the danger before it goes out.
            beam.intensity = Battery01 < lowBattery01 && Random.value < 0.08f ? baseIntensity * Random.Range(0.1f, 0.6f) : baseIntensity;
        }
    }

    private void LateUpdate()
    {
        // Sway from how far the view turned this frame; clamped so a fast flick can't swing the torch off aim.
        Vector3 delta = (Quaternion.Inverse(lastCameraRotation) * transform.parent.rotation).eulerAngles;
        lastCameraRotation = transform.parent.rotation;
        Vector2 target = new Vector2(Mathf.DeltaAngle(0f, delta.x), Mathf.DeltaAngle(0f, delta.y));
        float blend = 1f - Mathf.Exp(-swaySpeed * Time.deltaTime);
        sway = Vector2.Lerp(sway, Vector2.ClampMagnitude(-target * 1.5f, swayDegrees), blend);
        transform.localRotation = baseRotation * Quaternion.Euler(sway.x, sway.y, 0f);

        // Camera head-bob already carries the torch; this small figure-eight stops it looking welded to the lens.
        bobWeight = Mathf.MoveTowards(bobWeight, player != null && player.IsMoving ? 1f : 0f, 4f * Time.deltaTime);
        bobPhase += Time.deltaTime * (player != null ? 6f + 4f * player.Speed01 : 6f);
        transform.localPosition = basePosition + bobWeight * bobAmount *
            new Vector3(Mathf.Cos(bobPhase), Mathf.Sin(bobPhase * 2f), 0f);
    }
}
