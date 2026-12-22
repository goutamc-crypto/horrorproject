using UnityEngine;
using UnityEngine.Events;

// Ordered-choice puzzle: photo wall (Ch1), memory tablets (Ch2), seal levers (Ch3), ritual stones (finale).
// Each PuzzlePiece has the index of its correct position. Pieces are used in order; a piece moves to the next slot (if slots are set).
// Wrong piece: everything goes back and onWrong fires. Right full order: onSolved, saved as story flag id so it stays solved.
public class SequencePuzzle : MonoBehaviour
{
    [SerializeField] private string id;
    [SerializeField] private Transform[] slots;
    [SerializeField] private AudioClip placeSound, wrongSound, solvedSound;
    [SerializeField, TextArea] private string wrongToast = "That's not the right order.";
    [SerializeField] private UnityEvent onSolved, onWrong;

    private PuzzlePiece[] pieces;
    private int step;
    private bool solved;

    public bool Solved => solved;

    private void Awake() => pieces = GetComponentsInChildren<PuzzlePiece>(true);

    private void Start()
    {
        var gm = GameManager.Instance;
        if (!gm) return;
        solved = gm.StoryDone(id);
        while (step < pieces.Length && (solved || gm.HasKey(StepKey(step)))) step++;
        foreach (var p in pieces) if (p.Index < step) Place(p);
    }

    public void Press(PuzzlePiece piece)
    {
        if (solved || piece.Placed) return;
        if (piece.Index != step) { Fail(); return; }
        Place(piece);
        if (GameManager.Instance) GameManager.Instance.AddKey(StepKey(step)); // half-done puzzles survive a save
        step++;
        Play(placeSound, piece.transform.position);
        if (step < pieces.Length) return;
        solved = true;
        if (GameManager.Instance) GameManager.Instance.MarkStory(id);
        Play(solvedSound, transform.position);
        onSolved.Invoke();
    }

    private string StepKey(int i) => "step:" + id + ":" + i;
    private void Place(PuzzlePiece p) { if (slots.Length > p.Index) p.PlaceAt(slots[p.Index]); else p.MarkPlaced(); }

    private void Fail()
    {
        if (GameManager.Instance) for (int i = 0; i < step; i++) GameManager.Instance.RemoveKey(StepKey(i));
        step = 0;
        foreach (var p in pieces) p.ResetHome();
        Play(wrongSound, transform.position);
        if (GameManager.Instance && !string.IsNullOrEmpty(wrongToast)) GameManager.Instance.Toast(wrongToast);
        onWrong.Invoke();
    }

    private static void Play(AudioClip clip, Vector3 at)
    {
        if (clip && HorrorAudio.Instance) HorrorAudio.Instance.Play3D(clip, at, 1f, 20f);
    }
}
