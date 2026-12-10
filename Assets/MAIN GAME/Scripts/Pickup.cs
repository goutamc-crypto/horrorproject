using UnityEngine;

// Something Aarav picks up: a key (opens a Door with the same id), a note/manuscript page (goes to the journal),
// a battery (refills the flashlight) or a story item (only fires onInteract).
public class Pickup : Interactable
{
    public enum Kind { Key, Note, Battery, Item }

    [SerializeField] private Kind kind = Kind.Note;
    [SerializeField] private string id;
    [SerializeField] private string title = "Note";
    [SerializeField, TextArea(2, 6)] private string text;
    [SerializeField] private float batterySeconds = 90f;

    public override string Prompt => "Pick up";

    protected override void Interact()
    {
        var gm = GameManager.Instance;
        switch (kind)
        {
            case Kind.Key:
                if (gm) { gm.AddKey(id); gm.Toast("Picked up: " + title); }
                break;
            case Kind.Note:
                if (gm) { gm.AddNote(title, text); gm.Toast("<b>" + title + "</b>\n" + text, 7f); }
                break;
            case Kind.Battery:
                if (TorchController.Instance) TorchController.Instance.AddBattery(batterySeconds);
                if (gm) gm.Toast("Batteries. The flashlight steadies.");
                break;
            case Kind.Item:
                if (gm && !string.IsNullOrEmpty(text)) gm.Toast(text, 5f);
                break;
        }
        gameObject.SetActive(false);
    }
}
