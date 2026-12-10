using UnityEngine;
using UnityEngine.Events;

// Anything the player can use by looking at it and pressing E / the Use button (PlayerInteractor).
// onInteract lets chapter scripting hook story beats (scares, objectives) without new code per object.
public abstract class Interactable : MonoBehaviour
{
    [SerializeField] private UnityEvent onInteract;

    public abstract string Prompt { get; }

    public void Use()
    {
        Interact();
        onInteract?.Invoke();
    }

    protected abstract void Interact();
}
