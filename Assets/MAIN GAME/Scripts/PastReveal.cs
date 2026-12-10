using UnityEngine;

// The village as it was in 1825: renderers and colliders under this object exist only inside the diya beam.
// Put it on a relic to make it findable (and collectable) only in Diya-mode.
public class PastReveal : MonoBehaviour
{
    private Renderer[] renderers;
    private Collider[] colliders;
    private bool shown = true, whispered;

    private void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
        colliders = GetComponentsInChildren<Collider>(true);
        Show(false);
    }

    private void Update()
    {
        bool lit = TorchController.DiyaLit && TorchController.Instance.InBeam(transform.position);
        if (lit == shown) return;
        Show(lit);
        if (lit && !whispered && HorrorAudio.Instance)
        {
            whispered = true; // first sight only, so the reveal stays special
            var vocals = HorrorAudio.Instance.vocals;
            HorrorAudio.Instance.Play3D(vocals[Random.Range(0, vocals.Length)], transform.position, 0.6f, 25f);
        }
    }

    private void Show(bool on)
    {
        shown = on;
        foreach (var r in renderers) r.enabled = on;
        foreach (var c in colliders) c.enabled = on;
    }
}
