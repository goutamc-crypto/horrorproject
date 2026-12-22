using System;
using System.Collections.Generic;
using UnityEngine;

// One JSON save slot in PlayerPrefs (MainMenu.SaveKey). GameManager decides when to save; this class only captures and restores.
// World state = every object under the save roots whose active flag differs from the authored scene (pickups taken, beats shown,
// sets switched), plus doors. Story flags cover the rest: StoryTrigger, SequencePuzzle and PhotoTarget read them back themselves.
[Serializable]
public class SaveData
{
    [Serializable] public class DoorState { public string path, key; public bool open; }

    public List<string> keys = new List<string>(), notes = new List<string>(), shown = new List<string>(), hidden = new List<string>();
    public List<DoorState> doors = new List<DoorState>();
    public string objective;
    public Vector3 position, checkpoint, sunEuler;
    public float yaw, battery, fogDensity;
    public bool torchOn, viewfinder, sunOn;
    public Color sky, equator, ground, fog;

    public static SaveData Load()
    {
        try
        {
            var d = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(MainMenu.SaveKey, ""));
            return d != null && d.keys.Count > 0 ? d : null;
        }
        catch (Exception e) { Debug.LogWarning("Save unreadable, starting a new game: " + e.Message); return null; }
    }

    public void Write()
    {
        PlayerPrefs.SetString(MainMenu.SaveKey, JsonUtility.ToJson(this));
        PlayerPrefs.Save();
    }
}

public class WorldState
{
    private readonly List<KeyValuePair<Transform, bool>> authored = new List<KeyValuePair<Transform, bool>>();

    public WorldState(Transform[] roots)
    {
        foreach (var root in roots)
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                authored.Add(new KeyValuePair<Transform, bool>(t, t.gameObject.activeSelf));
    }

    public void Capture(SaveData d)
    {
        foreach (var a in authored)
            if (a.Key && a.Key.gameObject.activeSelf != a.Value) (a.Value ? d.hidden : d.shown).Add(PathOf(a.Key));
        foreach (var a in authored)
            if (a.Key && a.Key.TryGetComponent(out Door door)) d.doors.Add(new SaveData.DoorState { path = PathOf(a.Key), key = door.KeyId, open = door.IsOpen });
    }

    public void Apply(SaveData d)
    {
        var hidden = new HashSet<string>(d.hidden);
        var shown = new HashSet<string>(d.shown);
        var doors = new Dictionary<string, SaveData.DoorState>();
        foreach (var s in d.doors) doors[s.path] = s;
        var paths = new string[authored.Count]; // resolve every path before anything changes
        for (int i = 0; i < paths.Length; i++) paths[i] = PathOf(authored[i].Key);
        for (int i = 0; i < paths.Length; i++)
        {
            var go = authored[i].Key.gameObject;
            if (doors.TryGetValue(paths[i], out var s) && go.TryGetComponent(out Door door)) door.Restore(s.key, s.open);
            if (hidden.Contains(paths[i])) go.SetActive(false);
            else if (shown.Contains(paths[i])) go.SetActive(true);
        }
    }

    // Name plus its index among same-named siblings: survives unrelated siblings being added or reordered.
    private static string PathOf(Transform t)
    {
        string path = "";
        for (; t; t = t.parent)
        {
            int n = 0;
            if (t.parent)
                for (int i = t.GetSiblingIndex() - 1; i >= 0; i--) if (t.parent.GetChild(i).name == t.name) n++;
            path = "/" + t.name + (n > 0 ? "#" + n : "") + path;
        }
        return path;
    }
}
