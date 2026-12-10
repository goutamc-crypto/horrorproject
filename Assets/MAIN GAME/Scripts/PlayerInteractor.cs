using TMPro;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Looks along the camera for an Interactable, shows its prompt and uses it on E / the mobile Use button.
public class PlayerInteractor : MonoBehaviour
{
    [SerializeField] private Camera playerCamera;
    [SerializeField] private float range = 2.2f;
    [SerializeField] private MobileButton useButton;
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private CanvasGroup promptGroup;

    private Interactable target;

    private void Update()
    {
        target = null;
        if (playerCamera && Physics.Raycast(playerCamera.transform.position, playerCamera.transform.forward, out var hit, range,
                ~0, QueryTriggerInteraction.Ignore)) // trigger zones (hiding spots, scares) must not block what is behind them
            target = hit.collider.GetComponentInParent<Interactable>();

        string prompt = target ? target.Prompt : null;
        bool show = !string.IsNullOrEmpty(prompt);
        if (promptText && show) promptText.text = (Application.isMobilePlatform ? "" : "[E]  ") + prompt.ToUpperInvariant();
        if (promptGroup) promptGroup.alpha = Mathf.MoveTowards(promptGroup.alpha, show ? 1f : 0f, Time.unscaledDeltaTime * 6f);
        if (useButton && useButton.gameObject.activeSelf != show) useButton.gameObject.SetActive(show); // contextual: only near something usable

        bool pressed = useButton != null && useButton.ConsumePressedThisFrame();
#if ENABLE_INPUT_SYSTEM
        pressed |= Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#endif
        if (pressed && target) target.Use();
    }

    private void OnDisable()
    {
        if (promptGroup) promptGroup.alpha = 0f; // paused (GameManager disables the player)
    }
}
