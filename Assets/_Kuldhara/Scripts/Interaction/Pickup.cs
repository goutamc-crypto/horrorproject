using UnityEngine;

// Something Aarav picks up: a key (opens a Door with the same id), a note/manuscript page (goes to the journal),
// a battery (refills the flashlight), a recording (plays its clip with the transcript as subtitle, saved to the journal)
// or a story item (only fires onInteract).
public class Pickup : Interactable
{
    public enum Kind { Key, Note, Battery, Item, Recording }

    [SerializeField] private Kind kind = Kind.Note;
    [SerializeField] private string id;
    [SerializeField] private string title = "Note";
    [SerializeField, TextArea(2, 6)] private string text;
    [SerializeField] private float batterySeconds = 90f;
    [SerializeField] private AudioClip clip; // Recording only
    [SerializeField] private string prompt; // overrides the default prompt (e.g. "Place the anklet")
    [SerializeField] private bool stays; // an inscription: can be read again

    public override string Prompt => !string.IsNullOrEmpty(prompt) ? prompt : kind == Kind.Recording ? "Play recording" : "Pick up";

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
            case Kind.Recording:
                // shortcut: transcript shown as one toast for the clip length; proper timed subtitles come with M1 slice 3.
                if (clip && HorrorAudio.Instance) HorrorAudio.Instance.Play2D(clip, 1f);
                if (gm) { gm.AddNote(title, text); gm.Toast("<i>" + text + "</i>", clip ? clip.length : 7f); }
                break;
            case Kind.Item:
                if (gm && !string.IsNullOrEmpty(text)) gm.Toast(text, 5f);
                break;
        }
        if (!stays) gameObject.SetActive(false);
    }
}
