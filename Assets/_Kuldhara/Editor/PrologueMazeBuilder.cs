using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using static StoryBuilderCh3;

// "The Farewell Lamps": the walled maze between the jeep and the lane into Kuldhara.
// The families who left lit three lamps on their way out; the iron gate only opens when Aarav lights them in the same order.
// Order is told by the inscription at the entrance (water, bread, threshold); each lamp stands beside the matching remains.
// Rerunnable: deletes and rebuilds Prologue_Set/Farewell_Maze and Story/Prologue/Maze.
public static class PrologueMazeBuilder
{
    const string Kit = "Assets/_Kuldhara/Art/Environment/KuldharaKit/", Props = "Assets/_Kuldhara/Art/Props/", Sfx = "Assets/_Kuldhara/Audio/SFX/";
    static readonly Vector3 Centre = new Vector3(430, 0, 355);
    const int Cols = 7, Rows = 5;
    const float Cell = 4f, X0 = -14f, Z0 = -144f; // south-west corner, metres from the map centre

    // Open connections between cells, "column row". Everything else on the grid is wall. (3,0) is the entrance, (3,4) the gate.
    static readonly string[] Paths = {
        "30 31 32 33 23 24 34",          // spine to the gate
        "31 21 20 10 00 01 02 12 11",    // west: water lamp at 01, Kabir's page at 11
        "02 03 13 23", "03 04 14",       // west loop back to the spine
        "31 41 40 50 60 61", "41 51",    // south-east: threshold lamp at 61
        "32 42 52 53 63 64 54 44", "61 62 63", // north-east: bread lamp at 44, right beside the gate
        "33 43", "32 22",                // short dead ends
    };

    static Transform geo, story;
    static HashSet<string> open;

    [MenuItem("Tools/Kuldhara/Build Prologue Maze")]
    public static void Build()
    {
        var set = Find("Prologue_Set").transform; var prologue = Find("Prologue").transform;
        foreach (var old in new[] { set.Find("Farewell_Maze"), prologue.Find("Maze") }) if (old) Object.DestroyImmediate(old.gameObject);
        geo = Point("Farewell_Maze", set, Centre).transform; story = Point("Maze", prologue, Centre).transform;
        Random.InitState(1825);

        ClearSite(set);
        BuildWalls();
        BuildClearing();
        BuildPuzzle();
        BuildBeats();
        Physics.SyncTransforms();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(geo.gameObject.scene);
    }

    // Trees and bushes that stand where the maze goes, and the two flared lane walls its north side replaces, are switched off, not deleted.
    static void ClearSite(Transform set)
    {
        foreach (Transform t in Find("_Kuldhara_Level").transform.Find("Vegetation"))
        {
            var p = t.position - Centre;
            if (Mathf.Abs(p.x) < 17f && p.z > -146.5f && p.z < -122f) t.gameObject.SetActive(false);
        }
        foreach (Transform t in set)
        {
            var p = t.position - Centre;
            if (t.name.StartsWith("Kit_Wall") && Mathf.Abs(Mathf.Abs(p.x) - 4.4f) < 0.2f && Mathf.Abs(p.z + 124f) < 0.2f) t.gameObject.SetActive(false);
        }
    }

    static Vector3 C(int c, int r) => Ground(X0 + (c + 0.5f) * Cell, Z0 + (r + 0.5f) * Cell);
    static Vector3 Ground(float x, float z)
    {
        var p = Centre + new Vector3(x, 0, z); var t = Terrain.activeTerrain;
        p.y = t.SampleHeight(p) + t.transform.position.y;
        return p;
    }

    static void BuildWalls()
    {
        open = new HashSet<string>();
        foreach (var path in Paths)
        {
            var s = path.Split(' ');
            for (int i = 1; i < s.Length; i++)
            {
                Debug.Assert(Mathf.Abs(s[i][0] - s[i - 1][0]) + Mathf.Abs(s[i][1] - s[i - 1][1]) == 1, "maze path jumps: " + path);
                open.Add(s[i - 1] + s[i]); open.Add(s[i] + s[i - 1]);
            }
        }
        for (int c = 0; c < Cols; c++)
            for (int r = 0; r <= Rows; r++)
            {
                bool gate = c == 3 && (r == 0 || r == Rows);
                if (gate) Wall("Kit_Wall_4m_Doorway", X0 + (c + .5f) * Cell, Z0 + r * Cell, 0);
                else if (r == 0 || r == Rows || !open.Contains("" + c + (r - 1) + c + r)) Wall("Kit_Wall_4m", X0 + (c + .5f) * Cell, Z0 + r * Cell, 0);
            }
        for (int r = 0; r < Rows; r++)
            for (int c = 0; c <= Cols; c++)
                if (c == 0 || c == Cols || !open.Contains("" + (c - 1) + r + c + r)) Wall("Kit_Wall_4m", X0 + c * Cell, Z0 + (r + .5f) * Cell, 90);
        for (int c = 0; c <= Cols; c++)
            for (int r = 0; r <= Rows; r++)
                Place(Kit + "Kit_Wall_CornerPost.fbx", Ground(X0 + c * Cell, Z0 + r * Cell) + Vector3.down * Random.Range(0.1f, 0.35f), 90 * Random.Range(0, 4), 1f, true);

        // The lane used to be open at its north end: walls from its last segment to the village gate towers.
        foreach (float s in new[] { -1f, 1f })
        {
            var w = Place(Kit + "Kit_Wall_4m.fbx", Ground(s * 4.4f, -94f) + Vector3.down * 0.15f, -51f * s, 1f, true);
            w.transform.localScale = Vector3.Scale(w.transform.localScale, new Vector3(1.35f, 1f, 1f));
        }

        Place(Kit + "Kit_Wall_2m.fbx", Ground(2.8f, -101.1f) + Vector3.down * 0.15f, 90, 1f, true); // gap beside the stone-gate lane

        // Age: rubble, splintered wood and thorn scrub in the corners, clear of the walking line.
        string[] litter = { Kit + "Kit_Rubble_Pile.fbx", Props + "HorrorProps/Bush_Dry.fbx", Props + "HorrorProps/Wood_Debris.fbx", Props + "HorrorProps/Bush_Dry.fbx", Props + "HorrorProps/ClayPots.fbx" };
        for (int c = 0; c < Cols; c++)
            for (int r = 0; r < Rows; r++)
            {
                if ("30 34 01 44 61 11 43".Contains("" + c + r) || Random.value < 0.35f) continue;
                var at = C(c, r) + new Vector3(Random.value < .5f ? -1.25f : 1.25f, -0.03f, Random.value < .5f ? -1.25f : 1.25f);
                Place(litter[Random.Range(0, litter.Length)], at, Random.Range(0f, 360f), Random.Range(0.4f, 0.6f), false);
            }
    }

    // The village wall has breaches far to the west: without this ring the maze could simply be walked around.
    // Thorn hedge with solid bounds; the road the jeep came in on stays visually open, Aarav just won't leave.
    static void BuildClearing()
    {
        const float W = 17f, S = -166f, N = -143.6f;
        void Bound(string n, float x, float z, float sx, float sz)
        {
            var g = Point(n, geo, Ground(x, z)); var b = g.AddComponent<BoxCollider>(); b.size = new Vector3(sx, 12f, sz);
        }
        Bound("Bound_W", -W, (S + N) / 2, 1f, N - S); Bound("Bound_E", W, (S + N) / 2, 1f, N - S);
        Bound("Bound_S", 0, S, 2 * W, 1f);
        Bound("Bound_NW", -W + 1.2f, N, 3.4f, 1f); Bound("Bound_NE", W - 1.2f, N, 3.4f, 1f);
        void Hedge(float x, float z)
        {
            if (x > 0 && z < -146f && z > -158f) return; // the road
            Place(Props + (Random.value < .6f ? "HorrorProps/Bush_Thicket.fbx" : "HorrorProps/Bush_Dry.fbx"), Ground(x + Random.Range(-.5f, .5f), z + Random.Range(-.5f, .5f)) + Vector3.down * .1f, Random.Range(0f, 360f), Random.Range(.65f, 1.05f), false);
        }
        for (float z = S; z < N; z += 2.3f) { Hedge(-W - .4f, z); Hedge(W + .4f, z); }
        for (float x = -W; x < W; x += 2.3f) Hedge(x, S - .4f);
        Trig("T_PROLOGUE_NO_TURNING_BACK", story, Ground(W - 2f, -152f) + Vector3.up * 1.4f, new Vector3(2, 3, 14), null, null,
            "The road is black in both directions. Kabir is in there, not out here.", "", 0f, null, null, false, null);
    }

    static void Wall(string piece, float x, float z, float yaw)
    {
        var half = yaw == 0 ? new Vector2(2, 0) : new Vector2(0, 2);
        var p = Ground(x, z);
        p.y = Mathf.Min(p.y, Ground(x - half.x, z - half.y).y, Ground(x + half.x, z + half.y).y) - 0.1f;
        Place(Kit + piece + ".fbx", p, yaw + (Random.value < .5f ? 180 : 0), 1f, true);
    }

    static GameObject Place(string asset, Vector3 pos, float yaw, float scale, bool solid, Transform parent = null)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(asset);
        if (!src) throw new System.Exception("missing " + asset);
        var g = (GameObject)PrefabUtility.InstantiatePrefab(src, parent ? parent : geo);
        g.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0) * src.transform.rotation);
        g.transform.localScale = src.transform.localScale * scale;
        if (solid)
        {
            foreach (var m in g.GetComponentsInChildren<MeshFilter>()) if (!m.GetComponent<Collider>()) m.gameObject.AddComponent<MeshCollider>();
            foreach (var t in g.GetComponentsInChildren<Transform>())
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
        }
        return g;
    }

    static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

    static void BuildPuzzle()
    {
        var root = Point("PZ_FarewellLamps", story, C(3, 2)).transform;
        Lamp(root, "Lamp_Water", 0, "Light the lamp by the water pots", C(0, 1) + new Vector3(-0.9f, 0, 0));
        Lamp(root, "Lamp_Bread", 1, "Light the lamp by the cold meal", C(4, 4) + new Vector3(-0.9f, 0, 0.3f));
        Lamp(root, "Lamp_Threshold", 2, "Light the lamp at the sealed door", C(6, 1) + new Vector3(1.0f, 0, -1.0f));
        var pz = root.gameObject.AddComponent<SequencePuzzle>();
        Set(pz, "id", "PROLOGUE_FAREWELL_LAMPS");
        Set(pz, "wrongToast", "A breath, close to my ear. Every flame goes out. That wasn't the order they left in.");
        Set(pz, "placeSound", Load<AudioClip>(Sfx + "world_whisper_1.wav"));
        Set(pz, "wrongSound", Load<AudioClip>(Sfx + "silent_whisper_2.wav"));
        Set(pz, "solvedSound", Load<AudioClip>(Sfx + "world_wail.wav"));

        // Remains beside each lamp: the only thing that tells the three apart.
        Place(Props + "HorrorProps/ClayPots.fbx", C(0, 1) + new Vector3(-0.9f, 0, 1.1f), 30, 1f, false);
        Place(Props + "HorrorProps/ClayPots.fbx", C(0, 1) + new Vector3(-1.1f, 0, -1.1f), 200, 0.8f, false);
        Place(Props + "AbandonedMeal/AbandonedMeal.prefab", C(4, 4) + new Vector3(0.1f, 0.02f, 0.8f), 15, 1.4f, false);
        Place(Props + "HorrorProps/Charpoy_Broken.fbx", C(4, 4) + new Vector3(0.9f, 0, -0.9f), 80, 0.9f, false);
        Place(Kit + "Kit_Door_Small.fbx", C(6, 1) + new Vector3(1.75f, -0.1f, 0.3f), 90, 0.72f, false);

        // Gate: iron grille in the north doorway, so the lane beyond is visible from the first time Aarav reaches it.
        var hinge = Point("Maze_Gate", story, Ground(-0.78f, -124f) + Vector3.up * 0.05f);
        var leaf = new GameObject("Grille"); leaf.transform.SetParent(hinge.transform, false);
        leaf.AddComponent<MeshFilter>().sharedMesh = Grille();
        leaf.AddComponent<MeshRenderer>().sharedMaterial = Load<Material>("Assets/_Kuldhara/Art/Materials/MazeGate_Iron.mat");
        var box = leaf.AddComponent<BoxCollider>(); box.center = new Vector3(.78f, 1.35f, 0); box.size = new Vector3(1.56f, 2.7f, .08f);
        var door = hinge.AddComponent<Door>();
        Set(door, "keyId", "prologue:lamps"); Set(door, "openAngle", -105f); Set(door, "swingTime", 3.5f);
        Set(door, "lockedMessage", "Chained from inside. Three lamps are carved above it, all dark.");

        var solved = Trig("T_PROLOGUE_MAZE_SOLVED", story, C(3, 4), null, null, null,
            "Three flames. Somewhere ahead, iron drags on stone.", "The gate is open. Enter the lane into Kuldhara.", 0.6f, null, null, false, null);
        var creak = Load<AudioClip>(Sfx + "world_door_creak.wav"); Set(solved, "clip", creak);
        UnityEventTools.AddPersistentListener(Ev(pz, "onSolved"), solved.Fire);
        UnityEventTools.AddBoolPersistentListener(Ev(solved, "onFire"), door.Unlock, true);
        Glow("L_MazeGate", C(3, 4) + new Vector3(0, 2.6f, 0.4f), new Color(1f, .42f, .16f), 1.6f, 6f, geo);
        Glow("L_MazeEntrance", C(3, 0) + new Vector3(0, 2.7f, -0.6f), new Color(1f, .55f, .25f), 1.8f, 7f, geo);
    }

    static void Lamp(Transform puzzle, string name, int index, string prompt, Vector3 pos)
    {
        var g = Point(name, puzzle, pos);
        var pillar = Place(Kit + "Kit_Pillar_Carved.fbx", pos + Vector3.down * 0.05f, 0, 1f, false, g.transform);
        pillar.transform.localScale = Vector3.Scale(pillar.transform.localScale, new Vector3(.42f, .24f, .42f));
        Place(Props + "Diya/Diya.prefab", pos + Vector3.up * 1.03f, 40, 2.2f, false, g.transform);
        var box = g.AddComponent<BoxCollider>(); box.center = Vector3.up * .65f; box.size = new Vector3(.6f, 1.3f, .6f);
        var flame = GameObject.CreatePrimitive(PrimitiveType.Sphere); flame.name = "Flame"; Object.DestroyImmediate(flame.GetComponent<Collider>());
        flame.transform.SetParent(g.transform, false); flame.transform.localPosition = new Vector3(0, 1.27f, 0); flame.transform.localScale = new Vector3(.045f, .13f, .045f);
        flame.GetComponent<Renderer>().sharedMaterial = FlameMat(); flame.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var lit = Glow("FlameLight", pos + Vector3.up * 1.6f, new Color(1f, .58f, .24f), 3f, 7f, g.transform);
        flame.transform.SetParent(lit.transform, true);
        lit.SetActive(false);
        var piece = g.AddComponent<PuzzlePiece>();
        Set(piece, "index", index); Set(piece, "prompt", prompt); Set(piece, "placedVisual", lit);
    }

    static GameObject Glow(string name, Vector3 pos, Color color, float intensity, float range, Transform parent)
    {
        var g = Point(name, parent, pos); var l = g.AddComponent<Light>();
        l.color = color; l.intensity = intensity; l.range = range; l.shadows = LightShadows.None;
        var f = g.AddComponent<LightFlicker>(); f.dipThreshold = 0.12f;
        return g;
    }

    static Material FlameMat()
    {
        const string path = "Assets/_Kuldhara/Art/Materials/FX_Flame.mat";
        var m = Load<Material>(path);
        if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", new Color(3.2f, 1.7f, .55f)); // over 1: picked up by bloom where HDR is on
        return m;
    }

    static Mesh Grille()
    {
        const string path = "Assets/_Kuldhara/Generated/MazeGrille.asset";
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube); var src = cube.GetComponent<MeshFilter>().sharedMesh;
        var parts = new List<CombineInstance>();
        void Bar(Vector3 at, Vector3 size, float yaw) => parts.Add(new CombineInstance { mesh = src, transform = Matrix4x4.TRS(at, Quaternion.Euler(0, yaw, 0), size) });
        for (int i = 0; i < 9; i++) Bar(new Vector3(.06f + i * .18f, 1.35f, 0), new Vector3(.032f, 2.7f, .032f), 45);
        foreach (float y in new[] { .12f, .95f, 1.78f, 2.6f }) Bar(new Vector3(.78f, y, 0), new Vector3(1.56f, .07f, .05f), 0);
        var mesh = Load<Mesh>(path); bool isNew = !mesh; if (isNew) mesh = new Mesh();
        mesh.Clear(); mesh.CombineMeshes(parts.ToArray()); mesh.RecalculateBounds();
        if (isNew) AssetDatabase.CreateAsset(mesh, path); else EditorUtility.SetDirty(mesh);
        Object.DestroyImmediate(cube);
        return mesh;
    }

    static void BuildBeats()
    {
        // The photograph of "the village entrance" is now the maze mouth; the old spot is behind its walls.
        Find("Photo_VillageEntrance").transform.position = Ground(0, -144.6f) + Vector3.up * 2f;

        var glimpse = FindOpt("Glimpse"); // the drive's silhouette: now stands in the maze mouth, where the headlights look
        if (glimpse) { float up = glimpse.transform.position.y - Ground(glimpse.transform.position.x - Centre.x, glimpse.transform.position.z - Centre.z).y; glimpse.transform.position = Ground(0.2f, -145.2f) + Vector3.up * up; }

        var stone = Box("Inscription", story, C(3, 0) + new Vector3(-1.45f, .75f, .5f), new Vector3(.22f, 1.5f, .95f), Load<Material>("Assets/_Kuldhara/Art/Materials/PH_CarvedStone.mat"));
        stone.transform.rotation = Quaternion.Euler(0, 0, 5);
        Note(stone, "The inscription", "Read the inscription", true,
            "\"The night we left, three lamps were lit, so the village would know it was alone. One where we drew our last water. One where the last bread was left to cool. One at the threshold no one will cross again. Let no one enter who does not take leave as we did.\"");

        var page = GameObject.CreatePrimitive(PrimitiveType.Cube); page.name = "Pickup_KabirMazePage"; page.transform.SetParent(story, false);
        page.transform.SetPositionAndRotation(C(1, 1) + new Vector3(.2f, .03f, -.3f), Quaternion.Euler(0, 25, 0)); page.transform.localScale = new Vector3(.24f, .02f, .32f);
        page.GetComponent<BoxCollider>().size = new Vector3(1.6f, 14f, 1.6f);
        page.GetComponent<Renderer>().sharedMaterial = PageMat();
        Note(page, "Kabir's torn page", "Pick up", false,
            "\"Lit one just to see the wall. It blew out. No wind. Lit it again and heard someone breathe in. I think they have to go in the order the families left - it's cut into the stone at the entrance. - K\"");

        var cell = Object.Instantiate(Find("Pickup_Battery"), story); cell.name = "Pickup_MazeBattery"; cell.transform.position = C(4, 3) + new Vector3(.8f, .05f, .5f);

        Trig("T_PROLOGUE_MAZE_ENTERED", story, C(3, 0) + Vector3.up * 1.4f, new Vector3(3, 3, 2), null, null,
            "These walls weren't built to keep people out. They're built like a farewell.", "Read the stone by the entrance. Find a way to the gate.", 0f, null, null, false, null);
        Trig("T_PROLOGUE_MAZE_STEPS", story, C(4, 2) + Vector3.up * 1.4f, new Vector3(2, 3, 3), null,
            new[] { Noise("Noise_Running", C(4, 1) + new Vector3(0, .5f, 1f), "silent_run_2.wav", false) },
            "Bare feet, running. On the other side of this wall.", "", 0.4f, null, null, false, null);
        Trig("T_PROLOGUE_MAZE_BREATH", story, C(1, 3) + Vector3.up * 1.4f, new Vector3(2, 3, 3), null,
            new[] { Noise("Noise_Breath", C(1, 2) + new Vector3(0, 1.6f, 1.2f), "silent_breath_loop.wav", true) },
            "...That isn't the wind.", "", 0.8f, null, null, false, null);
        foreach (var n in new[] { "T_PROLOGUE_MAZE_STEPS", "T_PROLOGUE_MAZE_BREATH" }) Set(Find(n).GetComponent<StoryTrigger>(), "hideShowAfter", 6f);
    }

    static void Note(GameObject g, string title, string prompt, bool stays, string text)
    {
        var p = g.AddComponent<Pickup>();
        Set(p, "kind", (int)Pickup.Kind.Note); Set(p, "title", title); Set(p, "prompt", prompt); Set(p, "text", text); Set(p, "stays", stays);
    }

    static Material PageMat()
    {
        const string path = "Assets/_Kuldhara/Art/Materials/KabirPage.mat";
        var m = Load<Material>(path);
        if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.SetColor("_BaseColor", new Color(.72f, .66f, .52f)); m.SetFloat("_Smoothness", .05f); AssetDatabase.CreateAsset(m, path); }
        return m;
    }

    static GameObject Noise(string name, Vector3 pos, string clip, bool loop)
    {
        var g = Point(name, story, pos); var a = g.AddComponent<AudioSource>();
        a.clip = Load<AudioClip>(Sfx + clip); a.loop = loop; a.playOnAwake = true; a.spatialBlend = 1f; a.minDistance = 1.5f; a.maxDistance = 14f; a.rolloffMode = AudioRolloffMode.Linear;
        g.SetActive(false);
        return g;
    }
}
