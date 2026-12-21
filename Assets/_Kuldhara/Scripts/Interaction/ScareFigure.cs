using System.Collections;
using UnityEngine;
using UnityEngine.Events;

// A scripted Silent One pose for one scare (shown by a StoryTrigger).
// vanishInBeam: gone the moment the flashlight finds it (or after vanishAfter, so the beat never stalls).
// dropHeight > 0: appears that far up (the ceiling) and falls to its placed position.
public class ScareFigure : MonoBehaviour
{
    [SerializeField] private bool vanishInBeam;
    [SerializeField] private float vanishAfter = 8f;
    [SerializeField] private float beamAngle = 14f, beamRange = 12f;
    [SerializeField] private float dropHeight;
    [SerializeField] private float dropTime = 0.25f;
    [SerializeField] private bool appearOffscreen;  // stays invisible until its spot is out of view (or appearTimeout): never pops in on camera
    [SerializeField] private float appearTimeout = 6f;
    [SerializeField] private bool vanishWhenUnseen; // gone once the player has seen it for 1 s and then looks away / loses sight
    [SerializeField] private UnityEvent onVanish;

    private Vector3 home;
    private bool homeSet, appeared;
    private float shownAt, seen;
    private Renderer[] renderers;

    private void OnEnable()
    {
        if (!homeSet) { home = transform.position; homeSet = true; }
        shownAt = Time.time;
        seen = 0f;
        renderers ??= GetComponentsInChildren<Renderer>(true);
        appeared = !appearOffscreen;
        foreach (var r in renderers) r.enabled = appeared;
        if (dropHeight > 0f) StartCoroutine(Drop());
    }

    private bool InView(Camera cam)
    {
        Vector3 head = transform.position + Vector3.up * 1.5f;
        Vector3 v = cam.WorldToViewportPoint(head);
        return v.z > 0f && v.x > 0f && v.x < 1f && v.y > 0f && v.y < 1f
            && !Physics.Linecast(cam.transform.position, head, ~0, QueryTriggerInteraction.Ignore);
    }

    private IEnumerator Drop()
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime / dropTime)
        {
            transform.position = home + Vector3.up * dropHeight * (1f - t * t);
            yield return null;
        }
        transform.position = home;
    }

    private void Update()
    {
        var cam = Camera.main;
        if (!appeared)
        {
            if (cam && InView(cam) && Time.time - shownAt < appearTimeout) return;
            appeared = true;
            shownAt = Time.time;
            foreach (var r in renderers) r.enabled = true;
            return;
        }
        if (!vanishInBeam && !vanishWhenUnseen) return;
        bool inView = cam && InView(cam);
        if (inView) seen += Time.deltaTime;
        var torch = TorchController.Instance;
        Vector3 to = transform.position + Vector3.up * 1.5f - (cam ? cam.transform.position : Vector3.zero);
        bool lit = vanishInBeam && torch && torch.IsOn && cam && to.magnitude < beamRange && Vector3.Angle(cam.transform.forward, to) < beamAngle;
        bool lookedAway = vanishWhenUnseen && seen >= 1f && !inView;
        if (!lit && !lookedAway && Time.time - shownAt < vanishAfter) return;
        gameObject.SetActive(false);
        onVanish.Invoke();
    }
}
