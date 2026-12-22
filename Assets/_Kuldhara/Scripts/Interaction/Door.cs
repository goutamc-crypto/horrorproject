using System.Collections;
using UnityEngine;

// Hinged door: put this on the hinge pivot, with the door mesh + collider as children.
// keyId empty = unlocked. Lock()/Close() are for scripted scares (the door slams and locks behind the player).
public class Door : Interactable
{
    [SerializeField] private string keyId;
    [SerializeField] private float openAngle = 100f;
    [SerializeField] private float swingTime = 0.6f;
    [SerializeField] private string lockedMessage = "It's locked.";

    public bool IsOpen { get; private set; }
    public string KeyId => keyId;
    public bool IsLocked => !string.IsNullOrEmpty(keyId);

    private Quaternion closedRotation;
    private bool ready;
    private Coroutine swing;

    private void Awake() => Init();
    private void Init() { if (!ready) { ready = true; closedRotation = transform.localRotation; } }

    // Loaded save: jump to the state without the swing. Can run before Awake (door inside a set that is still inactive).
    public void Restore(string key, bool open)
    {
        Init();
        keyId = key;
        IsOpen = open;
        if (open) transform.localRotation = closedRotation * Quaternion.Euler(0f, openAngle, 0f);
    }

    public override string Prompt => IsOpen ? "Close" : IsLocked ? "Locked" : "Open";

    protected override void Interact()
    {
        if (!IsOpen && IsLocked)
        {
            if (GameManager.Instance && GameManager.Instance.HasKey(keyId))
            {
                keyId = null;
                GameManager.Instance.Toast("Unlocked.");
            }
            else
            {
                if (GameManager.Instance) GameManager.Instance.Toast(lockedMessage);
                return;
            }
        }
        SetOpen(!IsOpen, swingTime);
    }

    public void Close() => SetOpen(false, swingTime * 0.3f); // scripted slam is fast

    public void Lock(string id = "sealed")
    {
        keyId = id;
        Close();
    }

    public void Unlock(bool open = true) { keyId = null; if (open) SetOpen(true, swingTime); }

    public void SetOpen(bool open, float time)
    {
        IsOpen = open;
        if (swing != null) StopCoroutine(swing);
        swing = StartCoroutine(Swing(open ? closedRotation * Quaternion.Euler(0f, openAngle, 0f) : closedRotation, time));
    }

    private IEnumerator Swing(Quaternion to, float time)
    {
        Quaternion from = transform.localRotation;
        for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(time, 0.01f))
        {
            transform.localRotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        transform.localRotation = to;
    }
}
