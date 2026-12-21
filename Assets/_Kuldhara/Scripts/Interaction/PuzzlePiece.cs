using UnityEngine;

// One choice of a SequencePuzzle (photo, tablet, lever, ritual stone). Index = its position in the correct order (0-based).
public class PuzzlePiece : Interactable
{
    [SerializeField] private int index;
    [SerializeField] private string prompt = "Place";

    private SequencePuzzle puzzle;
    private Vector3 homePos;
    private Quaternion homeRot;

    public int Index => index;
    public bool Placed { get; private set; }
    public override string Prompt => prompt;

    private void Awake()
    {
        puzzle = GetComponentInParent<SequencePuzzle>();
        homePos = transform.position;
        homeRot = transform.rotation;
    }

    protected override void Interact() { if (puzzle) puzzle.Press(this); }

    public void PlaceAt(Transform slot) { transform.SetPositionAndRotation(slot.position, slot.rotation); Placed = true; }
    public void MarkPlaced() => Placed = true;
    public void ResetHome() { transform.SetPositionAndRotation(homePos, homeRot); Placed = false; }
}
