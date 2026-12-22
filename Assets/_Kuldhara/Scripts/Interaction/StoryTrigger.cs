using System.Collections;
using UnityEngine;
using UnityEngine.Events;

// One-shot story beat. Put on a trigger collider (fires on player entry) or call Fire() from an Interactable's onInteract.
// id is stable and saved as a GameManager flag, so a beat never repeats. requiresKey gates it on an item/flag.
public class StoryTrigger : MonoBehaviour
{
    [SerializeField] private string id;
    [SerializeField] private string requiresKey;
    [SerializeField] private float delay;
    [SerializeField, TextArea] private string toast;
    [SerializeField] private string objective;
    [SerializeField] private AudioClip clip;
    [SerializeField] private bool checkpoint = true;
    [SerializeField] private GameObject[] show, hide;
    [SerializeField] private float hideShowAfter; // >0: 'show' objects vanish again after this many seconds (silhouette sighting)
    [SerializeField] private Door[] lockDoors;
    [SerializeField] private bool unlockAfterHide; // doors re-open when the 'show' objects vanish (escape beat)
    [SerializeField] private Transform lookAt; // the player's view is pulled onto this (head height) so the beat can't be missed
    [SerializeField] private float lookTime = 2f;
    [SerializeField] private UnityEvent onFire;

    public static bool AnyRunning => running > 0; // a beat is mid-delay or its figure is still showing: not a moment to save
    private static int running;
    private bool busy, counted;

    private void OnDisable() { if (counted) { counted = false; running--; } } // disabling or unloading kills the coroutine

    private void Reset() { var c = GetComponent<Collider>(); if (c) c.isTrigger = true; }

    private void OnTriggerEnter(Collider other) { if (other.CompareTag("Player")) Fire(); }

    public void Fire()
    {
        var gm = GameManager.Instance;
        if (busy || !gm || gm.StoryDone(id)) return;
        if (!string.IsNullOrEmpty(requiresKey) && !gm.HasKey(requiresKey)) return;
        busy = true;
        gm.MarkStory(id);
        if (isActiveAndEnabled) { counted = true; running++; }
        StartCoroutine(Run(gm));
    }

    private IEnumerator Run(GameManager gm)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);
#if UNITY_EDITOR
        Debug.Log("[Story] " + id);
#endif
        if (clip && HorrorAudio.Instance) HorrorAudio.Instance.Play2D(clip, 1f);
        if (!string.IsNullOrEmpty(toast)) gm.Toast(toast, 6f);
        if (!string.IsNullOrEmpty(objective)) gm.SetObjective(objective);
        if (checkpoint) gm.SetCheckpoint(transform.position);
        foreach (var d in lockDoors) if (d) d.Lock("sealed");
        foreach (var g in hide) if (g) g.SetActive(false);
        foreach (var g in show) if (g) g.SetActive(true);
        if (lookAt) { var p = FindFirstObjectByType<PlayerController>(); if (p) p.FocusOn(lookAt.position + Vector3.up * 2f, lookTime); }
        onFire?.Invoke();
        if (hideShowAfter > 0f)
        {
            yield return new WaitForSeconds(hideShowAfter);
            foreach (var g in show) if (g) g.SetActive(false);
            if (unlockAfterHide) foreach (var d in lockDoors) if (d) d.Unlock();
        }
        if (counted) { counted = false; running--; }
    }
}
