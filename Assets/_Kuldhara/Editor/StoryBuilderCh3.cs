using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;

// Builds Chapter 3 (underground) and the Finale/Ending from STORY_CANON.md, wired with the existing story components.
// Pocket set at y -40 like the haveli: entered from the bottom of the baori after the Ch2 chase.
// Rerunnable: deletes what it built before (Underground set, Story/Ch3_Underground and Story/Finale children).
public static class StoryBuilderCh3
{
    static readonly Vector3 U = new Vector3(600, -40, 465); // local origin of the underground
    const float H = 3.4f;                                    // tunnel height
    static Material floorMat, wallMat, blackMat, glowMat;
    static Transform set, ch3, fin;

    // Walkable rects (local metres, x0,z0,x1,z1). Walls are generated on every open/closed cell edge.
    static readonly RectInt[] Rooms = {
        R(-3, -2, 3, 6),     // arrival: foot of the stair, Kabir's bag
        R(-2, 6, 2, 40),     // long tunnel north (far-end sighting, beam edge)
        R(-14, 40, 40, 43),  // cross tunnel: west = voice lure dead end, east = stalk corridor
        R(14, 43, 17, 46), R(28, 43, 31, 46), // hiding niches
        R(40, 35, 52, 49),   // seal chamber
        R(45, 49, 48, 52),   // passage (sealed until the mechanism turns)
        R(40, 52, 52, 66),   // final chamber
    };
    static RectInt R(int x0, int z0, int x1, int z1) => new RectInt(x0, z0, x1 - x0, z1 - z0);
    static Vector3 L(float x, float y, float z) => U + new Vector3(x, y, z);

    [MenuItem("Tools/Kuldhara/Build Ch3 + Finale")]
    public static void Build()
    {
        var sets = Find("_Sets").transform;
        var story = Find("Story").transform;
        ch3 = Find("Ch3_Underground").transform; fin = Find("Finale").transform;
        var old = sets.Find("Underground"); if (old) Object.DestroyImmediate(old.gameObject);
        foreach (var t in new[] { ch3, fin }) for (int i = t.childCount - 1; i >= 0; i--) Object.DestroyImmediate(t.GetChild(i).gameObject);
        foreach (var n in new[] { "Underground_Mouth", "ChaseRoute_Ch3" }) { var g = FindOpt(n); if (g) Object.DestroyImmediate(g); }
        ch3.gameObject.SetActive(true);

        floorMat = System.Array.Find(Find("Haveli_Interior").GetComponentsInChildren<Renderer>(true), r => r.name.StartsWith("Floor")).GetComponent<Renderer>().sharedMaterial;
        wallMat = Find("Baori").transform.Find("Kit_Wall_4m").GetComponent<Renderer>().sharedMaterial;
        blackMat = Mat("Ch3_Black", Color.black);
        glowMat = Mat("Ch3_SpiritGlow", new Color(0.75f, 0.85f, 1f));

        set = new GameObject("Underground").transform; set.SetParent(sets, false);
        BuildGeometry();
        var player = Find("PlayerMain").transform;
        var gm = Find("_Gameplay").GetComponent<GameManager>();
        var chaser = Find("SilentOne_Chaser").GetComponent<GhostChaser>();
        var fade = Find("ScreenFade").GetComponent<CanvasGroup>();
        var level = Find("_Kuldhara_Level"); var fx = Find("AmbientFX");

        // ---- Entry: an opening under the baori's north wall, usable only after the Ch2 chase ----
        Physics.Raycast(new Vector3(520, -3.5f, 400), Vector3.forward, out var wallHit, 20f);
        var mouth = Box("Underground_Mouth", Find("Ch2_Temple").transform, new Vector3(520, -2.9f, wallHit.point.z - 0.06f), new Vector3(1.6f, 2.2f, 0.1f), blackMat);
        mouth.GetComponent<BoxCollider>().size = new Vector3(1, 1, 8); // reachable from the walkway
        var arrive = Point("Arrive_Underground", set, L(0, 0.1f, -1));
        var down = mouth.AddComponent<ZonePortal>();
        Set(down, "prompt", "Climb down into the dark"); Set(down, "requiresKey", "story:CH2_CHASE_END");
        Set(down, "lockedToast", "Not now. Something is still behind me."); Set(down, "target", arrive.transform);
        SetArr(down, "enable", set.gameObject); SetArr(down, "disable", level, fx); Set(down, "fade", fade); Set(down, "sun", false);
        Set(down, "ambientSky", new Color(.10f, .09f, .09f)); Set(down, "ambientEquator", new Color(.07f, .06f, .055f));
        Set(down, "ambientGround", new Color(.04f, .035f, .03f)); Set(down, "fogColor", new Color(.03f, .03f, .035f)); Set(down, "fogDensity", 0.06f);
        var chaseEnd = Find("T_CH2_CHASE_END").GetComponent<StoryTrigger>();
        Set(chaseEnd, "objective", "Go down the steps. There's an opening at the bottom, under the north wall.");

        // ---- Chapter 3: arrival, Kabir's bag + camera + recording ----
        var viewfinder = Object.FindFirstObjectByType<CameraViewfinder>(FindObjectsInactive.Include);
        var recording = Trig("T_CH3_RECORDING", ch3, L(0, 1.5f, 5), null, 0, req: null,
            toast: "<i>Kabir: \"Bhai... mujhe lagta hai maine kuch galat kar diya. Ye awaaz mujhe har jagah sunai deti hai. Kabhi-kabhi mujhe lagta hai main khud ko bhi pehchaan nahi paa raha.\"</i>",
            objective: "Follow the tunnel. Find what Kabir broke down here.", delay: 4f);
        var bag = Trig("T_CH3_BAG", ch3, L(0, 1.5f, 3), new Vector3(6, 3, 1), 0, req: null,
            toast: "Kabir's bag. His camera, still switched on. The last file is a voice note.");
        UnityEventTools.AddBoolPersistentListener(Ev(bag, "onFire"), (UnityAction<bool>)System.Delegate.CreateDelegate(typeof(UnityAction<bool>), viewfinder, "set_enabled"), true); // his camera works like mine: raise it to see marks
        UnityEventTools.AddPersistentListener(Ev(bag, "onFire"), recording.Fire);
        Prop("Kabir_Bag", L(0.8f, 0.2f, 3), new Vector3(0.5f, 0.4f, 0.3f), floorMat);
        Prop("Kabir_Camera", L(0.3f, 0.08f, 3.3f), new Vector3(0.22f, 0.14f, 0.12f), blackMat);
        var title = Trig("T_CH3_START", ch3, L(0, 1.5f, -1), new Vector3(6, 3, 2), 0, req: null,
            toast: "CHAPTER 3 - THE UNDERGROUND CURSE", objective: "Search the passage. Kabir came down here.");
        Lamp(L(0, 2.6f, 2), 5f, 1.1f);

        // Far-end sighting, then movement at the beam's edge (scripted, no threat yet)
        var farFig = Figure("SO_C3_Far", L(0, 0, 39), 180, beam: true, offscreen: false, unseen: false, after: 6);
        Trig("T_CH3_FAR_SIGHTING", ch3, L(0, 1.5f, 14), new Vector3(4, 3, 1), 0, req: "story:CH3_RECORDING", show: farFig);
        var edgeFig = Figure("SO_C3_Edge", L(1.5f, 0, 35), 270, beam: true, offscreen: true, unseen: true, after: 3);
        Trig("T_CH3_BEAM_EDGE", ch3, L(0, 1.5f, 29), new Vector3(4, 3, 1), 0, req: "story:CH3_FAR_SIGHTING", show: edgeFig);

        // Junction: Kabir's voice calls from the west dead end; the clue (lamp + scratched anklet) marks the east.
        var lure = new GameObject("Lure_KabirVoice"); lure.transform.SetParent(ch3, false); lure.transform.position = L(-12, 1.6f, 41.5f);
        var src = lure.AddComponent<AudioSource>(); src.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Kuldhara/Audio/Voice/Kabir_TuAaGaya.mp3");
        src.spatialBlend = 1f; src.minDistance = 2f; src.maxDistance = 40f; src.rolloffMode = AudioRolloffMode.Linear; lure.SetActive(false);
        Trig("T_CH3_VOICE_LURE", ch3, L(0, 1.5f, 36), new Vector3(4, 3, 1), 0, req: "story:CH3_RECORDING", show: lure,
            toast: "...Kabir? From the left. But the lamp, and the scratches, go right.",
            objective: "Kabir's voice calls from the west. Kabir's scratch marks point east.");
        Lamp(L(5, 2.6f, 41.5f), 5f, 1.2f);
        Prop("Clue_Scratch_Anklet", L(5, 1.3f, 42.95f), new Vector3(0.6f, 0.4f, 0.02f), glowMat);
        var lureFig = Figure("SO_C3_Lure", L(-12.5f, 0, 41.5f), 90, beam: true, offscreen: false, unseen: false, after: 1.2f);
        Trig("T_CH3_WRONG_WAY", ch3, L(-10, 1.5f, 41.5f), new Vector3(1, 3, 3), 0, req: "story:CH3_VOICE_LURE", show: lureFig,
            toast: "It isn't him. It only has his voice.", hide: lure, clipSting: true);

        // Stalk corridor: controlled pursuit along an authored route; hide in a niche (torch off) or reach the seal chamber.
        var route = new GameObject("ChaseRoute_Ch3").transform; route.SetParent(ch3, false);
        foreach (var x in new[] { -6f, 0f, 8f, 15.5f, 22f, 29.5f, 36f, 41f, 46f }) Point("R", route, L(x, 0, 41.5f));
        var stalk = Trig("T_CH3_STALK", ch3, L(9, 1.5f, 41.5f), new Vector3(1, 3, 3), 0, req: "story:CH3_VOICE_LURE",
            objective: "Run east, or hide in a wall niche with the torch OFF.");
        UnityEventTools.AddObjectPersistentListener<Transform>(Ev(stalk, "onFire"), chaser.UseRoute, route);
        UnityEventTools.AddObjectPersistentListener<Transform>(Ev(stalk, "onFire"), chaser.StartChase, player);
        foreach (var x in new[] { 15.5f, 29.5f })
        {
            var h = new GameObject("Hide_Niche"); h.transform.SetParent(set, false); h.transform.position = L(x, 1.2f, 44.6f);
            var hc = h.AddComponent<BoxCollider>(); hc.isTrigger = true; hc.size = new Vector3(2.4f, 2.4f, 2.4f); h.AddComponent<HidingSpot>();
        }
        Lamp(L(22, 2.6f, 41.5f), 4f, 0.6f);
        var c3End = Trig("T_CH3_CHASE_END", ch3, L(41.5f, 1.5f, 41.5f), new Vector3(1, 3, 3), 0, req: "story:CH3_STALK",
            objective: "Find the broken seal.");
        UnityEventTools.AddPersistentListener(Ev(c3End, "onFire"), chaser.Stop);

        // ---- Broken protective seal: anklet -> temple seal -> camera reveals the mark -> stones in order -> passage opens ----
        Box("Seal_BrokenStructure", set, L(46, 0.6f, 44), new Vector3(2.4f, 1.2f, 2.4f), wallMat);
        Box("Seal_Pedestal", set, L(43, 0.5f, 38), new Vector3(0.8f, 1f, 0.8f), wallMat);
        Lamp(L(46, 2.8f, 41), 7f, 1f);
        var sealSocket = Interact("Use_PlaceSeal", L(46, 1.35f, 44), "Fit the temple seal into the stone", "temple_seal");
        var symbol = new GameObject("Seal_HiddenSymbol"); symbol.transform.SetParent(set, false); symbol.transform.position = L(42.5f, 1.8f, 48.8f); // wall left of the passage
        var marks = Box("Marks_Cradle_Bell_Anklet", symbol.transform, symbol.transform.position, new Vector3(2.2f, 0.7f, 0.04f), glowMat);
        Object.DestroyImmediate(marks.GetComponent<BoxCollider>());
        symbol.AddComponent<PastReveal>();
        var photo = symbol.AddComponent<PhotoTarget>();
        Set(photo, "id", "seal_symbol"); Set(photo, "caption", "Marks under the seal wall");
        Set(photo, "note", "Three marks only the camera sees: a cradle, a bell, an anklet. The same order as her photographs."); Set(photo, "range", 15f);
        symbol.SetActive(false);
        var anklet = Interact("Use_PlaceAnklet", L(43, 1.1f, 38), "Place the anklet on the pedestal", "anklet");
        var ankletOn = Copy("Pickup_Anklet", "Anklet_OnPedestal", L(43, 1.05f, 38));
        var sealOn = Copy("Pickup_TempleSeal [PLACEHOLDER mesh]", "Seal_InStone", L(46, 1.3f, 44));
        sealSocket.SetActive(false);
        Trig("T_CH3_ANKLET_PLACED", ch3, anklet.transform.position, null, 0, req: null, show: new[] { ankletOn, sealSocket },
            objective: "Fit the temple seal into the broken stone.", fireFrom: anklet);
        Trig("T_CH3_SEAL_FITTED", ch3, sealSocket.transform.position, null, 0, req: "story:CH3_ANKLET_PLACED", show: new[] { sealOn, symbol },
            toast: "The seal clicks home. Nothing moves. Kabir's camera had a frame of the north wall...",
            objective: "Raise the camera (Q) and look at the north wall.", fireFrom: sealSocket);
        var stones = new GameObject("PZ_SealStones"); stones.transform.SetParent(set, false); stones.transform.position = L(46, 0, 44);
        var seq = stones.AddComponent<SequencePuzzle>(); Set(seq, "id", "CH3_SEAL");
        Set(seq, "wrongToast", "The stones sink back. The marks had an order.");
        // shuffled positions: bell, anklet, cradle along the east wall
        Stone(stones.transform, "Stone_Bell", 1, "Press the bell stone", L(51.5f, 1, 40));
        Stone(stones.transform, "Stone_Anklet", 2, "Press the anklet stone", L(51.5f, 1, 43));
        Stone(stones.transform, "Stone_Cradle", 0, "Press the cradle stone", L(51.5f, 1, 46));
        stones.SetActive(false);
        var symbolSeen = Trig("T_CH3_SYMBOL", ch3, symbol.transform.position, null, 0, req: null, show: stones,
            objective: "Press the three stones in the order the hidden marks showed.");
        UnityEventTools.AddPersistentListener(photo.onPhotographed, symbolSeen.Fire);
        var door = Box("Seal_PassageSlab", set, L(46.5f, H / 2, 50.5f), new Vector3(3, H, 0.6f), wallMat);
        var open = Trig("T_CH3_SEAL_OPEN", ch3, L(46, 1.5f, 48), null, 0, req: null, hide: door,
            toast: "Behind the seal, the wall grinds open. Cold air. Something is waiting.",
            objective: "Go through. Into the last chamber.");
        UnityEventTools.AddPersistentListener(Ev(seq, "onSolved"), open.Fire);

        // ---- Finale: truth, the Silent One hesitates, the ritual, Kabir returns ----
        var spirit = new GameObject("Daughter_Spirit"); spirit.transform.SetParent(set, false); spirit.transform.position = L(46, 0, 62);
        var body = GameObject.CreatePrimitive(PrimitiveType.Capsule); body.name = "Spirit_Form"; Object.DestroyImmediate(body.GetComponent<Collider>());
        body.transform.SetParent(spirit.transform, false); body.transform.localPosition = new Vector3(0, 0.85f, 0); body.transform.localScale = new Vector3(0.45f, 0.85f, 0.35f);
        body.GetComponent<Renderer>().sharedMaterial = glowMat;
        var sl = new GameObject("Spirit_Light").AddComponent<Light>(); sl.transform.SetParent(spirit.transform, false); sl.transform.localPosition = Vector3.up * 1.5f;
        sl.color = new Color(0.6f, 0.75f, 1f); sl.range = 8f; sl.intensity = 1.5f; sl.shadows = LightShadows.None;
        spirit.SetActive(false);
        var silent = Figure("SO_Finale", L(41.5f, 0, 58), 90, beam: false, offscreen: false, unseen: false, after: 0);
        // Kabir, human again: stands where the Silent One was, facing the altar (shown by the release)
        var kabir = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Kuldhara/Art/Characters/Kabir/Kabir.prefab"), set);
        kabir.name = "Kabir_Released"; kabir.transform.SetPositionAndRotation(L(41.5f, 0, 58), Quaternion.Euler(0, 90, 0)); kabir.SetActive(false);
        Box("Altar", set, L(46, 0.5f, 59), new Vector3(2, 1, 1.2f), wallMat);
        Lamp(L(46, 3f, 57), 8f, 0.7f);

        var altarAnk = Interact("Use_AltarAnklet", L(45.5f, 1.15f, 59), "Place the silver anklet on the altar", "anklet");
        var altarSeal = Interact("Use_AltarSeal", L(46.5f, 1.15f, 59), "Set the temple seal on the altar", "temple_seal");
        var altarAnkOn = Copy("Pickup_Anklet", "Anklet_OnAltar", L(45.5f, 1.05f, 59));
        var altarSealOn = Copy("Pickup_TempleSeal [PLACEHOLDER mesh]", "Seal_OnAltar", L(46.5f, 1.1f, 59));
        altarAnk.SetActive(false); altarSeal.SetActive(false);
        var memory = new GameObject("PZ_FinalMemory"); memory.transform.SetParent(set, false); memory.transform.position = L(46, 0, 59);
        var mseq = memory.AddComponent<SequencePuzzle>(); Set(mseq, "id", "FINALE_RITUAL");
        Set(mseq, "wrongToast", "Her memory scatters. Tell it the way the temple told it.");
        // Ch2 tablet order (family, escape, betrayal, death), shuffled around the altar
        Stone(memory.transform, "Memory_Death", 3, "Touch the memory: death", L(42, 1, 55));
        Stone(memory.transform, "Memory_Family", 0, "Touch the memory: family", L(50, 1, 55));
        Stone(memory.transform, "Memory_Betrayal", 2, "Touch the memory: betrayal", L(42, 1, 63));
        Stone(memory.transform, "Memory_Escape", 1, "Touch the memory: escape", L(50, 1, 63));
        memory.SetActive(false);

        var f6 = Trig("T_FINALE_HESITATE_2", fin, L(46, 1.5f, 54), null, 0, req: null, delay: 4f, show: altarAnk,
            toast: "It's Kabir. He's still in there.", objective: "Place the silver anklet on the altar.");
        var f5 = Trig("T_FINALE_HESITATE", fin, L(46, 1.5f, 54), null, 0, req: null, delay: 5f, show: silent, lookAt: silent.transform,
            toast: "The Silent One. It doesn't attack. It stops... and whispers:\n<i>\"Bhai... ghar chalein?\"</i>");
        UnityEventTools.AddPersistentListener(Ev(f5, "onFire"), f6.Fire);
        var f4 = Trig("T_FINALE_TRUTH_2", fin, L(46, 1.5f, 54), null, 0, req: null, delay: 6f,
            toast: "Daughter: \"Your brother took the seal's object. The curse could not have me, so it took him.\"");
        UnityEventTools.AddPersistentListener(Ev(f4, "onFire"), f5.Fire);
        var f3 = Trig("T_FINALE_TRUTH", fin, L(46, 1.5f, 54), null, 0, req: null, delay: 2f, show: spirit, lookAt: spirit.transform,
            toast: "Daughter: \"They sealed me here and never finished the rite. I could not leave.\"");
        UnityEventTools.AddPersistentListener(Ev(f3, "onFire"), f4.Fire);
        var fStart = Trig("T_FINALE_START", fin, L(46.5f, 1.5f, 52.5f), new Vector3(3, 3, 1), 0, req: "story:CH3_SEAL_OPEN",
            toast: "FINALE - THE LAST MEMORY");
        UnityEventTools.AddPersistentListener(Ev(fStart, "onFire"), f3.Fire);

        Trig("T_FINALE_ANKLET", fin, altarAnk.transform.position, null, 0, req: null, show: new[] { altarAnkOn, altarSeal },
            objective: "Set the temple seal on the altar.", fireFrom: altarAnk);
        Trig("T_FINALE_SEAL", fin, altarSeal.transform.position, null, 0, req: "story:FINALE_ANKLET", show: new[] { altarSealOn, memory },
            toast: "The seal glows. Four memories light up around the altar.",
            objective: "Relive her last memory in order: the way the temple tablets told it.", fireFrom: altarSeal);

        // Release -> Kabir returns -> dialogue -> the stairs out
        var up = Box("Exit_Stair", set, L(46, 1.2f, 65.6f), new Vector3(1.6f, 2.4f, 0.1f), blackMat);
        up.GetComponent<BoxCollider>().size = new Vector3(1, 1, 10);
        var dawn = Point("Arrive_Dawn", Find("Ch2_Temple").transform, new Vector3(520, 0.2f, 364));
        var exit = up.AddComponent<ZonePortal>();
        Set(exit, "prompt", "Climb out with Kabir"); Set(exit, "target", dawn.transform);
        SetArr(exit, "enable", level, fx); SetArr(exit, "disable", set.gameObject); Set(exit, "fade", fade); Set(exit, "sun", true);
        Set(exit, "ambientSky", new Color(.55f, .45f, .42f)); Set(exit, "ambientEquator", new Color(.4f, .32f, .28f)); Set(exit, "ambientGround", new Color(.2f, .16f, .13f));
        Set(exit, "fogColor", new Color(.6f, .45f, .38f)); Set(exit, "fogDensity", 0.012f);
        UnityEventTools.AddPersistentListener(Ev(exit, "onInteract"), gm.EndGame);
        up.SetActive(false);
        var r4 = Trig("T_ENDING_SPIRIT_GOES", fin, L(46, 1.5f, 59), null, 0, req: null, delay: 5f, hide: spirit, show: up,
            toast: "Daughter: \"Ab main apne ghar ja sakti hoon.\"", objective: "Take Kabir home. The stairs behind the altar lead up.");
        var r3 = Trig("T_ENDING_AARAV", fin, L(46, 1.5f, 59), null, 0, req: null, delay: 4f, toast: "Aarav: \"Main tujhe chhodkar nahi jaane wala tha.\"");
        UnityEventTools.AddPersistentListener(Ev(r3, "onFire"), r4.Fire);
        var r2 = Trig("T_ENDING_KABIR", fin, L(46, 1.5f, 59), null, 0, req: null, delay: 6f, toast: "Kabir: \"Bhai... tu sach mein aa gaya.\"");
        UnityEventTools.AddPersistentListener(Ev(r2, "onFire"), r3.Fire);
        var rel = Trig("T_FINALE_RELEASE", fin, L(46, 1.5f, 59), null, 0, req: null, hide: silent, show: kabir, lookAt: kabir.transform,
            toast: "Light pours off the altar. The Silent One folds in on itself... and when it settles, it's Kabir. Just Kabir.");
        UnityEventTools.AddPersistentListener(Ev(rel, "onFire"), r2.Fire);
        UnityEventTools.AddPersistentListener(Ev(mseq, "onSolved"), rel.Fire);

        set.gameObject.SetActive(false);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(set.gameObject.scene);
        Debug.Log("[StoryBuilderCh3] built");
    }

    // ---- geometry: one floor + one ceiling, walls on every open/closed cell edge, merged into runs ----
    static void BuildGeometry()
    {
        int x0 = -16, z0 = -4, x1 = 54, z1 = 68;
        var open = new bool[x1 - x0, z1 - z0];
        foreach (var r in Rooms) for (int x = r.xMin; x < r.xMax; x++) for (int z = r.yMin; z < r.yMax; z++) open[x - x0, z - z0] = true;
        bool O(int x, int z) => x >= x0 && z >= z0 && x < x1 && z < z1 && open[x - x0, z - z0];
        Box("Floor", set, L((x0 + x1) / 2f, -0.25f, (z0 + z1) / 2f), new Vector3(x1 - x0, 0.5f, z1 - z0), floorMat);
        Box("Ceiling", set, L((x0 + x1) / 2f, H + 0.25f, (z0 + z1) / 2f), new Vector3(x1 - x0, 0.5f, z1 - z0), wallMat);
        for (int z = z0; z <= z1; z++) // walls along x (edge between row z-1 and z)
            for (int x = x0; x < x1;)
            {
                if (O(x, z) == O(x, z - 1)) { x++; continue; }
                int s = x; bool side = O(x, z);
                while (x < x1 && O(x, z) != O(x, z - 1) && O(x, z) == side) x++;
                Box("Wall", set, L((s + x) / 2f, H / 2, z), new Vector3(x - s, H, 0.3f), wallMat);
            }
        for (int x = x0; x <= x1; x++) // walls along z
            for (int z = z0; z < z1;)
            {
                if (O(x, z) == O(x - 1, z)) { z++; continue; }
                int s = z; bool side = O(x, z);
                while (z < z1 && O(x, z) != O(x - 1, z) && O(x, z) == side) z++;
                Box("Wall", set, L(x, H / 2, (s + z) / 2f), new Vector3(0.3f, H, z - s), wallMat);
            }
    }

    // ---- helpers ----
    internal static GameObject Find(string n) { var g = FindOpt(n); if (!g) throw new System.Exception("missing " + n); return g; }
    internal static GameObject FindOpt(string n)
    {
        foreach (var t in Resources.FindObjectsOfTypeAll<Transform>()) if (t.name == n && t.gameObject.scene.IsValid()) return t.gameObject;
        return null;
    }

    internal static GameObject Box(string n, Transform p, Vector3 pos, Vector3 size, Material m)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = n; g.transform.SetParent(p, false);
        g.transform.position = pos; g.transform.localScale = size; g.GetComponent<Renderer>().sharedMaterial = m;
        GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic);
        return g;
    }

    static Material Mat(string n, Color c)
    {
        string path = "Assets/_Kuldhara/Art/Materials/" + n + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, path); }
        m.color = c; return m;
    }

    static GameObject Prop(string n, Vector3 pos, Vector3 size, Material m) { var g = Box(n, set, pos, size, m); Object.DestroyImmediate(g.GetComponent<BoxCollider>()); return g; }
    internal static GameObject Point(string n, Transform p, Vector3 pos) { var g = new GameObject(n); g.transform.SetParent(p, false); g.transform.position = pos; return g; }

    static void Lamp(Vector3 pos, float range, float intensity)
    {
        var l = new GameObject("Lamp").AddComponent<Light>(); l.transform.SetParent(set, false); l.transform.position = pos;
        l.range = range; l.intensity = intensity; l.color = new Color(1f, 0.62f, 0.32f); l.shadows = LightShadows.None;
    }

    // A "use" spot: Pickup (Item) with a custom prompt; it disappears and its trigger's onFire shows the placed object.
    static GameObject Interact(string n, Vector3 pos, string prompt, string id)
    {
        var g = Point(n, set, pos); g.AddComponent<BoxCollider>().size = new Vector3(0.6f, 0.4f, 0.6f);
        var p = g.AddComponent<Pickup>(); Set(p, "kind", (int)Pickup.Kind.Item); Set(p, "id", id); Set(p, "prompt", prompt); Set(p, "text", "");
        return g;
    }

    static void Stone(Transform puzzle, string n, int index, string prompt, Vector3 pos)
    {
        var g = Box(n, puzzle, pos, new Vector3(0.5f, 0.5f, 0.5f), glowMat);
        var pc = g.AddComponent<PuzzlePiece>(); Set(pc, "index", index); Set(pc, "prompt", prompt);
    }

    static GameObject Copy(string src, string n, Vector3 pos)
    {
        var s = Find(src);
        var g = new GameObject(n); g.transform.SetParent(set, false); g.transform.position = pos;
        foreach (var r in s.GetComponentsInChildren<MeshRenderer>(true))
        {
            var c = new GameObject("Mesh"); c.transform.SetParent(g.transform, false);
            c.transform.localPosition = s.transform.InverseTransformPoint(r.transform.position); c.transform.localRotation = Quaternion.Inverse(s.transform.rotation) * r.transform.rotation; c.transform.localScale = r.transform.lossyScale;
            c.AddComponent<MeshFilter>().sharedMesh = r.GetComponent<MeshFilter>().sharedMesh; c.AddComponent<MeshRenderer>().sharedMaterials = r.sharedMaterials;
        }
        g.SetActive(false);
        return g;
    }

    static GameObject Figure(string n, Vector3 pos, float yaw, bool beam, bool offscreen, bool unseen, float after)
    {
        var g = Object.Instantiate(Find("SO_C2_Entrance"), set); g.name = n;
        g.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
        var sf = g.GetComponent<ScareFigure>();
        if (after <= 0f) Object.DestroyImmediate(sf); // finale: stays until the ritual releases him
        else { Set(sf, "vanishInBeam", beam); Set(sf, "appearOffscreen", offscreen); Set(sf, "vanishWhenUnseen", unseen); Set(sf, "vanishAfter", after); Set(sf, "appearTimeout", 4f); }
        g.SetActive(false);
        return g;
    }

    static StoryTrigger Trig(string n, Transform p, Vector3 pos, Vector3? size, int _, string req, object show = null, string toast = null,
        string objective = null, float delay = 0f, GameObject hide = null, Transform lookAt = null, bool clipSting = false, GameObject fireFrom = null)
        => Trig(n, p, pos, size, req, show is GameObject one ? new[] { one } : (GameObject[])show, toast, objective, delay, hide, lookAt, clipSting, fireFrom);

    // size null = no collider: fired by code/events only (interaction, chained dialogue)
    internal static StoryTrigger Trig(string n, Transform p, Vector3 pos, Vector3? size, string req, GameObject[] show, string toast, string objective,
        float delay, GameObject hide, Transform lookAt, bool clipSting, GameObject fireFrom)
    {
        var g = Point(n, p, pos);
        if (size.HasValue) { var c = g.AddComponent<BoxCollider>(); c.isTrigger = true; c.size = size.Value; }
        var st = g.AddComponent<StoryTrigger>();
        Set(st, "id", n.Substring(2)); Set(st, "requiresKey", req ?? ""); Set(st, "delay", delay);
        Set(st, "toast", toast ?? ""); Set(st, "objective", objective ?? ""); Set(st, "checkpoint", size.HasValue);
        if (show != null) SetArr(st, "show", show);
        if (hide != null) SetArr(st, "hide", hide);
        if (lookAt) Set(st, "lookAt", lookAt);
        if (clipSting) Set(st, "clip", HorrorAudio.FindFirstObjectByType<HorrorAudio>().detect);
        if (fireFrom) UnityEventTools.AddPersistentListener(Ev(fireFrom.GetComponent<Interactable>(), "onInteract"), st.Fire);
        return st;
    }

    internal static UnityEvent Ev(Object c, string field)
    {
        for (var t = c.GetType(); t != null; t = t.BaseType)
        {
            var f = t.GetField(field, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (f != null) { var e = (UnityEvent)f.GetValue(c); if (e == null) { e = new UnityEvent(); f.SetValue(c, e); } return e; }
        }
        throw new System.Exception("no event " + field);
    }

    internal static void Set(Object c, string prop, object v)
    {
        var so = new SerializedObject(c); var p = so.FindProperty(prop);
        if (p == null) throw new System.Exception(c.GetType().Name + " has no " + prop);
        switch (v)
        {
            case string s: p.stringValue = s; break;
            case bool b: p.boolValue = b; break;
            case float f: p.floatValue = f; break;
            case int i: if (p.propertyType == SerializedPropertyType.Enum) p.enumValueIndex = i; else p.intValue = i; break;
            case Color col: p.colorValue = col; break;
            case Object o: p.objectReferenceValue = o; break;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    internal static void SetArr(Object c, string prop, params Object[] v)
    {
        var so = new SerializedObject(c); var p = so.FindProperty(prop); p.arraySize = v.Length;
        for (int i = 0; i < v.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = v[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
