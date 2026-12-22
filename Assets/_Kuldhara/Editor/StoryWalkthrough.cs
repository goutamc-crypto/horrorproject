using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Play-mode regression run of Ch3 -> Finale -> Ending: real trigger colliders (player is moved into them),
// real Interactable.Use() (same call as pressing E), real chase/catch/retry/hide. Results go to the Console as [RUN n].
// Start: enter Play mode, then Tools/Kuldhara/Run Ch3-Ending Walkthrough. Keeps the editor ticking while unfocused.
public static class StoryWalkthrough
{
    static readonly List<KeyValuePair<float, Func<string>>> steps = new List<KeyValuePair<float, Func<string>>>();
    static int i;
    static float next; // game time (deltaTime is clamped when the unfocused editor ticks slowly); skipped while paused

    [MenuItem("Tools/Kuldhara/Run Ch3-Ending Walkthrough")]
    public static void Run()
    {
        if (!EditorApplication.isPlaying) { Debug.LogError("[RUN] enter Play mode first"); return; }
        steps.Clear(); i = 0; speed = 2.5f; // real speed for the chase and the real-time ending
        S(8f, () => { TP(520, -3.9f, 406); U("Underground_Mouth"); return "locked before chase end: underground=" + A("Underground"); });
        S(0.5f, () => { foreach (var k in new[] { "anklet", "temple_seal", "prologue:ended", "story:CH2_CLOSE_ENCOUNTER" }) G.AddKey(k); F("T_CH2_CHASE_END").GetComponent<StoryTrigger>().Fire(); U("Underground_Mouth"); return "portal used"; });
        S(2f, () => "arrive: underground=" + A("Underground") + " village=" + A("_Kuldhara_Level") + " CH3_START=" + D("CH3_START") + " pos=" + P.transform.position);
        S(0.1f, () => { TP(600, -39.9f, 468); return "tp bag"; });
        S(1f, () => "BAG=" + D("CH3_BAG") + " REC=" + D("CH3_RECORDING") + " viewfinder=" + CameraViewfinder.Instance.enabled);
        S(0.1f, () => { TP(600, -39.9f, 479); return "tp far"; });
        S(1f, () => "FAR=" + D("CH3_FAR_SIGHTING"));
        S(0.1f, () => { TP(600, -39.9f, 494); return "tp edge"; });
        S(1f, () => "EDGE=" + D("CH3_BEAM_EDGE"));
        S(0.1f, () => { TP(600, -39.9f, 501); return "tp lure"; });
        S(1f, () => "LURE=" + D("CH3_VOICE_LURE") + " voice=" + A("Lure_KabirVoice"));
        S(0.1f, () => { TP(590, -39.9f, 506.5f); return "tp wrong way"; });
        S(1f, () => "WRONG=" + D("CH3_WRONG_WAY") + " voiceStopped=" + !A("Lure_KabirVoice"));
        S(0.1f, () => { speed = Time.timeScale = 1f; TP(609, -39.9f, 506.5f); return "tp stalk (standing still)"; });
        S(8f, () => "STALK=" + D("CH3_STALK") + " caught=" + (Time.timeScale == 0f));
        S(0.1f, () => { G.Retry(); return "retry: player=" + P.transform.position; });
        S(0.5f, () => "after retry chaser=" + Chaser());
        S(0.1f, () => { TP(615.5f, -39.9f, 509.6f); TorchController.Instance.SetOn(false); return "hide in niche, torch off"; });
        S(15f, () => "hidden=" + P.IsHidden + " caught=" + (Time.timeScale == 0f) + " chaser=" + Chaser());
        S(0.1f, () => { speed = 2.5f; TP(641.5f, -39.9f, 506.5f); return "tp seal chamber"; });
        S(1f, () => "CH3_CHASE_END=" + D("CH3_CHASE_END") + " chaser=" + Chaser());
        S(0.1f, () => { return "socket hidden before anklet=" + !A("Use_PlaceSeal"); });
        S(0.1f, () => { U("Use_PlaceAnklet"); return "anklet used"; });
        S(0.5f, () => "ANKLET_PLACED=" + D("CH3_ANKLET_PLACED") + " socket=" + A("Use_PlaceSeal") + " mesh=" + A("Anklet_OnPedestal"));
        S(0.1f, () => { U("Use_PlaceSeal"); return "seal used"; });
        S(0.5f, () => "SEAL_FITTED=" + D("CH3_SEAL_FITTED") + " symbol=" + A("Seal_HiddenSymbol") + " stones=" + A("PZ_SealStones"));
        S(0.1f, () => { F("Seal_HiddenSymbol").GetComponent<PhotoTarget>().Photograph(); return "photo taken"; });
        S(0.5f, () => "SYMBOL=" + D("CH3_SYMBOL") + " stones=" + A("PZ_SealStones"));
        S(0.1f, () => { U("Stone_Bell"); return "wrong first stone: solved=" + D("CH3_SEAL"); });
        S(0.2f, () => { U("Stone_Cradle"); U("Stone_Bell"); U("Stone_Anklet"); return "CH3_SEAL=" + D("CH3_SEAL"); });
        S(0.5f, () => "SEAL_OPEN=" + D("CH3_SEAL_OPEN") + " slab=" + A("Seal_PassageSlab"));
        S(0.1f, () => { TP(646.5f, -39.9f, 517.5f); return "tp final chamber"; });
        S(1f, () => "FINALE_START=" + D("FINALE_START"));
        S(20f, () => "TRUTH=" + D("FINALE_TRUTH") + " HESITATE_2=" + D("FINALE_HESITATE_2") + " spirit=" + A("Daughter_Spirit") + " silentOne=" + A("SO_Finale") + " altar=" + A("Use_AltarAnklet") + " obj=" + Obj());
        S(0.1f, () => { U("Use_AltarAnklet"); return "altar anklet"; });
        S(0.3f, () => { U("Use_AltarSeal"); return "altar seal: memories=" + A("PZ_FinalMemory"); });
        S(0.3f, () => { U("Memory_Escape"); U("Memory_Family"); U("Memory_Escape"); U("Memory_Betrayal"); U("Memory_Death"); return "RITUAL (after one wrong try)=" + D("FINALE_RITUAL"); });
        S(18f, () => "RELEASE=" + D("FINALE_RELEASE") + " silentGone=" + !A("SO_Finale") + " SPIRIT_GOES=" + D("ENDING_SPIRIT_GOES") + " exit=" + A("Exit_Stair") + " kabir=" + A("Kabir_Released") + " obj=" + Obj());
        S(20f, () => { speed = Time.timeScale = 1f; U("Exit_Stair"); return "exit used"; }); // pause: time to look at Kabir
        S(3f, () => "dawn: village=" + A("_Kuldhara_Level") + " underground=" + A("Underground") + " pos=" + P.transform.position + " grounded=" + P.GetComponent<CharacterController>().isGrounded);
        S(30f, () => "END: ending=" + G.HasKey("ending") + " win=" + A("WinPanel") + " timeScale=" + Time.timeScale);
        next = Time.time + steps[0].Key;
        EditorApplication.update -= Tick; EditorApplication.update += Tick;
    }

    // Intro skip -> maze -> save/load with the puzzle half done -> gate -> end of the Prologue -> save/load again.
    // Start right after entering Play mode in GameScene. Overwrites the save slot.
    [MenuItem("Tools/Kuldhara/Run Prologue Walkthrough")]
    public static void RunPrologue()
    {
        if (!EditorApplication.isPlaying) { Debug.LogError("[RUN] enter Play mode first"); return; }
        steps.Clear(); i = 0; fails = 0; speed = 2.5f;
        PlayerPrefs.DeleteKey(MainMenu.SaveKey);
        S(8f, () => { var b = F("Btn_SkipCutscene"); bool top = OnTop(b); b.GetComponent<UnityEngine.UI.Button>().onClick.Invoke(); return Ok("skip button clickable mid-drive", top && !P.enabled); });
        S(4f, () => Ok("control handed over", P.enabled && Camera.main.transform.parent == P.transform && !A("Cutscene_Drive") && !A("Btn_SkipCutscene") && !A("Toast") && !F("Engine").GetComponent<AudioSource>().isPlaying)
            + Ok("jeep parked", Vector3.Distance(F("Jeep").transform.position, new Vector3(426, F("Jeep").transform.position.y, 205.5f)) < 0.1f));
        S(4f, () => Ok("saved once the fade-in is over", PlayerPrefs.HasKey(MainMenu.SaveKey))); // fade is real time
        S(0.1f, () => { U("Pickup_AaravCamera"); F("Photo_VillageEntrance").GetComponent<PhotoTarget>().Photograph(); U("Recording_KabirPhone"); return "camera, photo, recording: " + Obj(); });
        S(0.5f, () => { TPG(430, 213); return "enter maze"; });
        S(1f, () => { U("Inscription"); return Ok("maze entered, stone stays", D("PROLOGUE_MAZE_ENTERED") && A("Inscription")) + Obj(); });
        S(0.1f, () => { TPG(434, 221); return "running steps"; });
        S(1f, () => Ok("steps heard", D("PROLOGUE_MAZE_STEPS") && A("Noise_Running")));
        S(6f, () => { U("Lamp_Bread"); return Ok("wrong first lamp stays dark", !Lit("Lamp_Bread") && Ok2("Maze_Gate", true)); });
        S(0.1f, () => { U("Lamp_Water"); U("Lamp_Threshold"); return Ok("wrong second lamp puts the first out", !Lit("Lamp_Water") && !Lit("Lamp_Threshold")); });
        S(0.1f, () => { U("Pickup_KabirMazePage"); U("Lamp_Water"); TPG(418, 219); return Ok("water lit", Lit("Lamp_Water")); });
        S(2f, () => { Reload(); return "reload with one lamp lit"; });
        S(4f, () => Ok("no intro replay", P.enabled && !A("Cutscene_Drive")) + Ok("position", Vector3.Distance(P.transform.position, new Vector3(418, P.transform.position.y, 219)) < 1f)
            + Ok("pickups stay taken", !A("Pickup_AaravCamera") && !A("Pickup_KabirMazePage") && !A("Recording_KabirPhone")) + Ok("viewfinder", CameraViewfinder.Instance.enabled)
            + Ok("lamp still lit, gate still shut", Lit("Lamp_Water") && Ok2("Maze_Gate", true)) + Ok("photo kept", F("Photo_VillageEntrance").GetComponent<PhotoTarget>().Taken) + Obj());
        S(0.1f, () => { U("Lamp_Bread"); U("Lamp_Threshold"); return Ok("solved", D("PROLOGUE_FAREWELL_LAMPS")); });
        S(5.5f, () => { TPG(430, 233); return Ok("gate open", F("Maze_Gate").GetComponent<Door>().IsOpen && Quaternion.Angle(F("Maze_Gate").transform.localRotation, Quaternion.identity) > 100f) + Obj(); });
        S(1f, () => { TPG(430, 255); return "lane"; });
        S(1f, () => Ok("village gate beat", D("PROLOGUE_VILLAGE_GATE_ENTERED")) + Obj());
        S(0.1f, () => { TPG(439, 250); return "voice"; });
        S(1.5f, () => { F("T_PROLOGUE_GATE_OPENED").GetComponent<StoryTrigger>().Fire(); return Ok("voice", D("PROLOGUE_KABIR_VOICE_HEARD")); });
        S(2f, () => { TPG(433.6f, 250); speed = Time.timeScale = 1f; return "street silhouette"; });
        S(23f, () => Ok("prologue ended, way back sealed", G.HasKey("prologue:ended") && A("Prologue_Seal_Collapse") && P.enabled) + Obj());
        S(4f, () => { sunBefore = RenderSettings.sun.transform.eulerAngles; speed = 2.5f; Reload(); return "reload in chapter 1"; });
        S(4f, () => Ok("chapter 1 restored", A("Prologue_Seal_Collapse") && P.enabled && F("Maze_Gate").GetComponent<Door>().IsOpen && Lit("Lamp_Threshold") && (RenderSettings.sun.transform.eulerAngles - sunBefore).magnitude < 0.1f) + Obj());
        S(0.1f, () => fails == 0 ? "PROLOGUE PASS" : "PROLOGUE FAILED: " + fails);
        next = Time.time + steps[0].Key;
        EditorApplication.update -= Tick; EditorApplication.update += Tick;
    }

    static int fails;
    static float speed = 1f; // game speed for the Prologue run; 1 while title cards (real time) play
    static Vector3 sunBefore;
    static string Ok(string what, bool pass) { if (!pass) { fails++; Debug.LogError("[RUN] FAIL " + what); } return (pass ? "ok " : "FAIL ") + what + "; "; }
    static bool Ok2(string door, bool locked) => F(door).GetComponent<Door>().IsLocked == locked;
    static bool Lit(string lamp) => F(lamp).transform.Find("FlameLight").gameObject.activeInHierarchy;
    static void Reload() { MainMenu.Resume = true; UnityEngine.SceneManagement.SceneManager.LoadScene(MainMenu.GameScene); }
    static bool OnTop(GameObject button)
    {
        if (!button.activeInHierarchy) return false;
        var hits = new List<UnityEngine.EventSystems.RaycastResult>(); var es = UnityEngine.EventSystems.EventSystem.current;
        es.RaycastAll(new UnityEngine.EventSystems.PointerEventData(es) { position = RectTransformUtility.WorldToScreenPoint(null, ((RectTransform)button.transform).TransformPoint(((RectTransform)button.transform).rect.center)) }, hits);
        return hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(button.transform);
    }
    static void TPG(float x, float z) { var t = Terrain.activeTerrain; TP(x, t.SampleHeight(new Vector3(x, 0, z)) + t.transform.position.y + 0.1f, z); }

    static void Tick()
    {
        if (!EditorApplication.isPlaying) { EditorApplication.update -= Tick; return; }
        EditorApplication.QueuePlayerLoopUpdate(); // keeps play mode running while the editor is unfocused
        if (speed != 1f && Time.timeScale == 1f) Time.timeScale = speed;
        if (Time.timeScale > 0f && Time.time < next) return;
        string r; try { r = steps[i].Value(); } catch (Exception e) { r = "EXC " + e; }
        Debug.Log("[RUN " + i + "] " + r);
        if (++i >= steps.Count) { EditorApplication.update -= Tick; Debug.Log("[RUN] done"); return; }
        next = Time.time + steps[i].Key;
    }

    static void S(float wait, Func<string> f) => steps.Add(new KeyValuePair<float, Func<string>>(wait, f));
    static GameManager G => GameManager.Instance;
    static PlayerController P => UnityEngine.Object.FindFirstObjectByType<PlayerController>();
    static bool D(string id) => G.StoryDone(id);
    static string Obj() => ObjText();
    static string ObjText() { var f = typeof(GameManager).GetField("customObjective", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance); return "'" + f.GetValue(G) + "'"; }
    static string Chaser() { var c = F("SilentOne_Chaser"); return c && c.activeSelf ? c.transform.position.ToString() : "inactive"; }
    static GameObject F(string n)
    {
        foreach (var t in Resources.FindObjectsOfTypeAll<Transform>()) if (t.name == n && t.gameObject.scene.IsValid()) return t.gameObject;
        return null;
    }
    static bool A(string n) { var g = F(n); return g && g.activeInHierarchy; }
    static void U(string n) { var g = F(n); if (g && g.activeInHierarchy) g.GetComponent<Interactable>().Use(); }
    static void TP(float x, float y, float z)
    {
        var p = P; var cc = p.GetComponent<CharacterController>();
        cc.enabled = false; p.transform.position = new Vector3(x, y, z); cc.enabled = true; p.enabled = true;
    }
}
