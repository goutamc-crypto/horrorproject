using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

// Evidence the camera can photograph (footprints, the village entrance, a silhouette...). Taking it stores
// "photo:<id>" as a GameManager key (so a Door or objective can require it), adds a journal note and fires onPhotographed.
public class PhotoTarget : MonoBehaviour
{
    public static readonly List<PhotoTarget> All = new List<PhotoTarget>();

    [SerializeField] private string id = "evidence";
    [SerializeField] private string caption = "Photo";
    [SerializeField, TextArea(2, 4)] private string note;
    [SerializeField] private float range = 15f;
    public UnityEvent onPhotographed;

    public bool Taken { get; private set; }
    public float Range => range;

    private void OnEnable() => All.Add(this);
    private void OnDisable() => All.Remove(this);

    public void Photograph()
    {
        Taken = true;
        var gm = GameManager.Instance;
        if (gm)
        {
            gm.AddKey("photo:" + id);
            gm.AddNote("Photo: " + caption, note);
            gm.Toast("Photo saved: " + caption);
        }
        onPhotographed.Invoke();
    }
}
