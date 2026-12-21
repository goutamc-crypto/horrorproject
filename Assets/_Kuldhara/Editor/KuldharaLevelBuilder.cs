using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Rebuilds the Kuldhara village in the open scene. Deterministic and re-runnable: wipes _Kuldhara_Level first.
// All layout coordinates are local (x, z) metres from the map centre C; +z is north.
public static class KuldharaLevelBuilder
{
    const string KitDir = "Assets/_Kuldhara/Art/Environment/KuldharaKit/";
    const string SkDir = "Assets/_Kuldhara/Art/Props/Sketchfab/";
    const string DataDir = "Assets/_Kuldhara/Art/Environment/Terrain/Kuldhara/";
    const string MapPng = "Assets/_Kuldhara/UI/Kuldhara/MapBake.png";
    const string WellPrefab = "Assets/_Kuldhara/Art/Props/RajasthaniWell/RajasthaniWell.prefab"; // has its own MeshCollider
    static readonly Vector3 C = new Vector3(430, 0, 355); // MapUI covers C +/- 200m
    // Layout follows the scene arrangement plan: arrival from the south gate, the Mukhiya's haveli on the west side,
    // the well square in the middle, the temple at the north end and the baori (underground entrance) past the north-east wall.
    static readonly Vector2 Baori = new Vector2(90, 38), Shop = new Vector2(26, -30), Cursed = new Vector2(-80, -112), TempleAt = new Vector2(8, 80), SquareAt = new Vector2(6, 0);
    static readonly Vector2 HaveliAt = new Vector2(-54, -8);
    const float HaveliYaw = 90f; // facade faces east, onto the lane to the square
    const float RiverX = -112;

    static readonly Vector2[][] Lanes =
    {
        new[] { V(0, -165), V(0, -92), V(-6, -74), V(-20, -50), V(-28, -26), V(-30, -8) },  // gate to the haveli steps
        new[] { V(-30, -8), V(-12, -4), V(6, 0), V(10, 24), V(6, 42), V(8, 58) },             // haveli - well square - temple
        new[] { V(8, 58), V(30, 52), V(52, 30), V(66, 14), V(90, 10) },                         // temple to the baori stairs (chase)
        new[] { V(-20, -50), V(-52, -58), V(-78, -30), V(-82, 14), V(-60, 50), V(-30, 66), V(8, 58) }, // west ring behind the haveli
        new[] { V(6, 0), V(32, -14), V(44, -44), V(26, -72), V(-6, -74) },                    // east loop past the bazaar
        new[] { V(10, 24), V(36, 24), V(52, 30) },
        new[] { V(-60, 50), V(-34, 30), V(-12, -4) },
        new[] { V(-52, -58), V(-70, -90), V(-80, -112) },                                       // out through the west wall to the cursed well
    };
    static readonly Vector2[] WestWall = { V(-8, -92), V(-48, -88), V(-80, -60), V(-94, -20), V(-90, 25), V(-70, 62), V(-40, 90), V(-8, 106) };
    static readonly Vector2[] EastWall = { V(8, -92), V(40, -84), V(56, -52), V(60, -10), V(64, 30), V(56, 70), V(34, 98), V(8, 106) };
    static readonly Vector2[] CursedWall = { V(-62, -86), V(-100, -88), V(-104, -136), V(-62, -138) };
    static readonly Vector2[] Village = { V(-8, -92), V(-48, -88), V(-80, -60), V(-94, -20), V(-90, 25), V(-70, 62), V(-40, 90), V(-8, 106),
                                          V(8, 106), V(34, 98), V(56, 70), V(64, 30), V(60, -10), V(56, -52), V(40, -84), V(8, -92) };

    static System.Random rng;
    static Transform root;
    static readonly List<Vector2> occupied = new List<Vector2>();
    static readonly List<float> occupiedYaw = new List<float>();
    static readonly List<Vector2> alleys = new List<Vector2>();
    static readonly Dictionary<string, GameObject> cache = new Dictionary<string, GameObject>();

    static void ReserveStory()
    {
        // world -> local; House_A / House_B in Story/Chapter1 are placed by hand
        occupied.Add(V(465.5f - C.x, 281f - C.z));
        occupied.Add(V(394.3f - C.x, 292.5f - C.z));
        occupied.Add(V(-8, -85.5f)); // prologue frontage just inside the gate (BuildPrologue)
        occupied.Add(V(8, -85.5f));
    }

    static Vector2 V(float x, float z) => new Vector2(x, z);
    static float F(float a, float b) => a + (float)rng.NextDouble() * (b - a);

    [MenuItem("Tools/Kuldhara/Build Level")]
    public static void Build()
    {
        rng = new System.Random(1337);
        occupied.Clear();
        occupiedYaw.Clear();
        alleys.Clear();
        ClearOld();
        root = new GameObject("_Kuldhara_Level").transform;
        root.position = C;
        BuildTerrain();
        BuildWalls(Group("Walls"));
        BuildGate(Group("Gate"));
        BuildSquare(Group("VillageSquare"));
        BuildHaveli(Group("HauntedHaveli"));
        BuildTemple(Group("AncientTemple"));
        BuildBaori(Group("Baori"));
        BuildShop(Group("AbandonedShop"));
        BuildCursedWell(Group("CursedWell"));
        ReserveStory();
        BuildStreets(Group("Buildings"));
        BuildScatter(Group("Rocks_Rubble"));
        BuildDressing(Group("HorrorDressing"));
        BuildPrologue();
        BuildOutskirts();
        PaintAlpha(root.Find("Kuldhara_Terrain").GetComponent<Terrain>().terrainData);
        MoveGameplay();
        SetLighting();
        SetStaticFlags();
        BuildIntroDrive(); // after static flags: the jeep drives, so it must stay non-static
        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
    }

    static void ClearOld()
    {
        foreach (var n in new[] { "_Kuldhara_Level", "Kuldhara_Terrain", "_Village_Houses", "_Village_Ruins", "_Village_Props", "_Boundary", "_Environment_Dressing", "_LevelDesign", "Enviroment", "Haveli" })
        {
            var g = GameObject.Find(n);
            if (g && !g.transform.parent) Object.DestroyImmediate(g);
        }
    }

    static Transform Group(string n, Transform parent = null)
    {
        var t = new GameObject(n).transform;
        t.SetParent(parent ? parent : root, false);
        return t;
    }

    // ---------- placement helpers ----------
    static GameObject Load(string path)
    {
        if (!cache.TryGetValue(path, out var g) || !g)
        {
            g = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!g) throw new FileNotFoundException(path);
            cache[path] = g;
        }
        return g;
    }

    static GameObject P(string kit, Transform parent, Vector3 pos, float yaw = 0, Vector3? scale = null, bool col = true, float cull = 0)
        => PF(KitDir + kit + ".fbx", parent, pos, yaw, scale, col, cull);

    // PF keeps only yaw; the Blender-exported well needs its +90 X back to stand up.
    static GameObject UprightWell(GameObject g) { g.transform.localRotation *= Quaternion.Euler(90, 0, 0); return g; }

    static GameObject PF(string path, Transform parent, Vector3 pos, float yaw, Vector3? scale, bool col, float cull)
    {
        var g = (GameObject)PrefabUtility.InstantiatePrefab(Load(path), parent);
        g.transform.localPosition = pos;
        g.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        if (scale.HasValue) g.transform.localScale = scale.Value;
        if (col) foreach (var mf in g.GetComponentsInChildren<MeshFilter>()) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
        if (cull > 0) Cull(g, cull);
        return g;
    }

    // No authored LOD meshes exist for these models, so the LOD group only culls at small screen size.
    static void Cull(GameObject g, float size)
    {
        var lod = g.AddComponent<LODGroup>();
        lod.SetLODs(new[] { new LOD(size, g.GetComponentsInChildren<Renderer>()) });
        lod.RecalculateBounds();
    }

    // Foreign models have off-centre pivots: re-seat on the ground by bounds.
    static GameObject Seat(GameObject g, Vector2 xz, float y = 0)
    {
        var b = new Bounds();
        bool first = true;
        foreach (var r in g.GetComponentsInChildren<Renderer>()) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
        g.transform.position += new Vector3(C.x + xz.x - b.center.x, y - b.min.y, C.z + xz.y - b.center.z);
        return g;
    }

    static void Stair(Transform p, Vector3 top, float yawUp)
    {
        var dir = Quaternion.Euler(0, yawUp, 0) * Vector3.forward;
        bool ascendsPlusZ = StairAscendsPlusZ();
        float yaw = ascendsPlusZ ? yawUp : yawUp + 180f;
        var hi = new Vector3(0, 1, ascendsPlusZ ? 0 : -1.6f);
        P("Kit_Stairs_3m", p, top - Quaternion.Euler(0, yaw, 0) * hi, yaw, null, false);
        // Steps are taller than the CharacterController's stepOffset, so the walkable surface is a hidden ramp.
        var low = top - dir * 1.6f - Vector3.up;
        var ramp = new GameObject("StairRamp").AddComponent<BoxCollider>();
        ramp.size = new Vector3(3.1f, 0.1f, Vector3.Distance(top, low) + 0.2f);
        ramp.transform.SetParent(p, false);
        ramp.transform.localPosition = (top + low) * 0.5f;
        ramp.transform.localRotation = Quaternion.LookRotation(top - low);
    }

    static bool StairAscendsPlusZ()
    {
        var m = Load(KitDir + "Kit_Stairs_3m.fbx").GetComponent<MeshFilter>().sharedMesh;
        float sum = 0; int n = 0;
        foreach (var v in m.vertices) if (v.y > m.bounds.max.y - 0.05f) { sum += v.z; n++; }
        return sum / n > m.bounds.center.z;
    }

    // Modular building: w x d tiles of 4m, facing local +z.
    static bool windowHouse;

    static GameObject Block(Transform parent, Vector2 at, float yaw, int w, int d, int floors, bool door, bool roofCap = false)
    {
        var t = Group(door ? "House_Modular" : "Tower", parent);
        t.localPosition = new Vector3(at.x, 0, at.y);
        t.localRotation = Quaternion.Euler(0, yaw, 0);
        for (int f = 0; f < floors; f++)
        {
            float y = f * 4.2f;
            bool ground = f == 0;
            for (int s = 0; s < 4; s++)
            {
                int n = s % 2 == 0 ? w : d;
                float off = (s % 2 == 0 ? d : w) * 2f;
                float sYaw = s * 90f;
                var q = Quaternion.Euler(0, sYaw, 0);
                for (int i = 0; i < n; i++)
                {
                    float lx = (i - (n - 1) * 0.5f) * 4f;
                    bool front = s == 0, mid = i == n / 2;
                    string kit = !ground && rng.NextDouble() < 0.5 ? "Kit_Wall_4m_Window" : "Kit_Wall_4m";
                    if (front && mid && door && ground) kit = "Kit_Wall_4m_Doorway";
                    if (windowHouse && front && mid && !ground) kit = "Kit_Wall_4m_Doorway"; // prologue: a dark open upper doorway; the kit window is too small to frame the figure
                    P(kit, t, q * new Vector3(lx, y, off), sYaw, null, ground);
                    if (front && mid && !ground && !windowHouse) P(rng.NextDouble() < 0.5 ? "Kit_Jharokha_Domed" : "Kit_Window_Balcony", t, q * new Vector3(lx, y + 0.3f, off + 0.35f), sYaw, null, false);
                }
            }
            foreach (var cx in new[] { -1, 1 })
                foreach (var cz in new[] { -1, 1 })
                    P("Kit_Wall_CornerPost", t, new Vector3(cx * w * 2f, y, cz * d * 2f), 0, null, ground);
        }
        float top = floors * 4.2f;
        for (int x = 0; x < w; x++)
            for (int z = 0; z < d; z++)
                P("Kit_Platform_4m", t, new Vector3((x - (w - 1) * 0.5f) * 4f, top - 0.05f, (z - (d - 1) * 0.5f) * 4f), 0, null, false);
        if (roofCap) P("Kit_Jharokha_Domed", t, new Vector3(0, top + 0.6f, -0.5f), 0, null, false);
        Cull(t.gameObject, 0.045f);
        return t.gameObject;
    }

    // ---------- geometry queries ----------
    static float SegDist(Vector2 p, Vector2 a, Vector2 b)
    {
        var ab = b - a;
        return Vector2.Distance(p, a + ab * Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude));
    }

    static float PolyDist(Vector2 p, Vector2[] line)
    {
        float d = 1e9f;
        for (int i = 0; i + 1 < line.Length; i++) d = Mathf.Min(d, SegDist(p, line[i], line[i + 1]));
        return d;
    }

    static float LaneDist(Vector2 p)
    {
        float d = 1e9f;
        foreach (var l in Lanes) d = Mathf.Min(d, PolyDist(p, l));
        return d;
    }

    static bool InVillage(Vector2 p)
    {
        bool inside = false;
        for (int i = 0, j = Village.Length - 1; i < Village.Length; j = i++)
            if ((Village[i].y > p.y) != (Village[j].y > p.y) &&
                p.x < (Village[j].x - Village[i].x) * (p.y - Village[i].y) / (Village[j].y - Village[i].y) + Village[i].x)
                inside = !inside;
        return inside;
    }

    static bool InZone(Vector2 p) =>
        Vector2.Distance(p, SquareAt) < 27 || Vector2.Distance(p, TempleAt) < 21 || Vector2.Distance(p, Shop) < 13 ||
        (Mathf.Abs(p.x - Baori.x) < 31 && Mathf.Abs(p.y - Baori.y) < 31) || (Mathf.Abs(p.x) < 52 && p.y > 84);

    static bool CanBuild(Vector2 p, float yaw)
    {
        if (!InVillage(p) || InZone(p) || LaneDist(p) < 7.2f) return false;
        if (PolyDist(p, WestWall) < 8.5f || PolyDist(p, EastWall) < 8.5f) return false;
        for (int i = 0; i < occupied.Count; i++)
        {
            // Neighbours along one lane share a yaw and stand 11.5m apart (a 2m alley); other pairs need room for their corners.
            bool sameRow = i < occupiedYaw.Count && Mathf.Abs(Mathf.DeltaAngle(occupiedYaw[i], yaw)) < 5f;
            if (Vector2.Distance(occupied[i], p) < (sameRow ? 11.4f : 14.5f)) return false;
        }
        return true;
    }

    // ---------- terrain ----------
    static float Smooth(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }

    static float RiverDist(float x, float z) => Mathf.Abs(x - RiverX - Mathf.Sin(z * 0.025f) * 9f);

    // Flat inside the walls and along the road; gentle dunes outside; low irregular rocky hills at the rim (nothing mountain-sized).
    static float Height(float x, float z)
    {
        if (Mathf.Abs(x - Baori.x) < 24.4f && Mathf.Abs(z - Baori.y) < 24.4f) return -5.2f;
        float r = Mathf.Sqrt(x * x + z * z);
        float h = (Mathf.PerlinNoise(x * 0.07f + 50, z * 0.07f + 50) - 0.5f) * 0.25f;
        h -= 2.5f * (1 - Smooth(6f, 14f, RiverDist(x, z))); // dry Kakni riverbed
        var vp = V(x, z);
        float w = InVillage(vp) ? 0f : Smooth(8f, 45f, PolyDist(vp, Village));
        if (z < -92f) w *= Smooth(4f, 18f, Mathf.Abs(x)); // the approach road stays level
        h += w * ((Mathf.PerlinNoise(x * 0.02f + 70, z * 0.02f + 11) - 0.5f) * 2.6f + (Mathf.PerlinNoise(x * 0.055f + 3, z * 0.055f + 8) - 0.5f) * 0.8f);
        float ang = Mathf.Atan2(z, x);
        float rim = 3f + Mathf.PerlinNoise(ang * 1.6f + 5, 0.5f) * 9f + Mathf.PerlinNoise(x * 0.03f + 20, z * 0.03f) * 3f;
        h += Smooth(150f, 205f, r) * rim;
        // 4 m haveli plinth, in the haveli's own frame (old layout: centre (0,112), front edge z 93.5)
        var o = Quaternion.Euler(0, 180f - HaveliYaw, 0) * new Vector3(x - HaveliAt.x, 0, z - HaveliAt.y);
        float a = Mathf.Clamp01(1 - (Mathf.Abs(o.x) - 22) / 6f), b = Mathf.Clamp01((o.z + 18.5f) / 0.8f) * Mathf.Clamp01((24 - o.z) / 6f);
        return h + 4f * a * b;
    }

    static float OldHeight(float x, float z)
    {
        if (Mathf.Abs(x - Baori.x) < 24.4f && Mathf.Abs(z - Baori.y) < 24.4f) return -5.2f;
        float r = Mathf.Sqrt(x * x + z * z);
        float h = (Mathf.PerlinNoise(x * 0.07f + 50, z * 0.07f + 50) - 0.5f) * 0.25f;
        h -= 2.5f * (1 - Smooth(6f, 14f, RiverDist(x, z))); // dry Kakni riverbed
        h += Smooth(135, 160, r) * Mathf.PerlinNoise(x * 0.012f + 9, z * 0.012f + 3) * 4f;
        // The ridge passes the controller's 45 degree slope limit near r=168: it is the map boundary.
        h += Smooth(165, 192, r) * (40f + Mathf.PerlinNoise(x * 0.03f + 20, z * 0.03f) * 10f);
        float a = Mathf.Clamp01(1 - (Mathf.Abs(x) - 24) / 22f), b = Mathf.Clamp01((z - 93.5f) / 0.8f);
        return h + 4f * a * b;
    }

    // ---------- desert terrain (procedural sand, gentle dunes, low hills) ----------
    static float PN(float x, float y, float f, float s, float seed)
    {
        float u = x / s, v = y / s;
        float a = Mathf.PerlinNoise(u * f + seed, v * f + seed), b = Mathf.PerlinNoise((u - 1) * f + seed, v * f + seed);
        float c = Mathf.PerlinNoise(u * f + seed, (v - 1) * f + seed), d = Mathf.PerlinNoise((u - 1) * f + seed, (v - 1) * f + seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v); // seamless: the four samples wrap at the tile edge
    }

    // kind: 0 wind-rippled sand, 1 packed dust, 2 grey-brown rock, 3 dark cursed soil
    static void GenTerrainTexture(string name, int kind, Color c0, Color c1, int seed)
    {
        const int s = 512;
        var h = new float[s, s];
        var rnd = new System.Random(seed);
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float v = 0.5f * PN(x, y, 5, s, seed) + 0.28f * PN(x, y, 14, s, seed + 7) + 0.14f * PN(x, y, 40, s, seed + 13);
                if (kind == 0) v += 0.11f * Mathf.Sin((x / (float)s * 16f + PN(x, y, 3, s, seed + 3) * 3.2f) * Mathf.PI * 2f);
                else if (kind == 1) v += 0.03f * Mathf.Sin((x / (float)s * 10f + PN(x, y, 3, s, seed + 3) * 2f) * Mathf.PI * 2f);
                else if (kind == 2) v = 1f - Mathf.Abs(PN(x, y, 7, s, seed) - 0.5f) * 3.2f + 0.2f * PN(x, y, 30, s, seed + 5);
                h[y, x] = v;
            }
        var diff = new Texture2D(s, s, TextureFormat.RGB24, false);
        var nrm = new Texture2D(s, s, TextureFormat.RGB24, false);
        float k = kind == 0 ? 4.5f : kind == 2 ? 3.5f : 2.5f;
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float t = Mathf.Clamp01((h[y, x] - 0.3f) * 1.4f);
                float grain = 1f + ((float)rnd.NextDouble() - 0.5f) * 0.12f;
                var col = Color.Lerp(c0, c1, t) * grain;
                col.a = 1;
                diff.SetPixel(x, y, col);
                float dx = h[y, (x + 1) % s] - h[y, (x + s - 1) % s], dy = h[(y + 1) % s, x] - h[(y + s - 1) % s, x];
                var n = new Vector3(-dx * k, -dy * k, 1f).normalized;
                nrm.SetPixel(x, y, new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1));
            }
        SaveTex(diff, DataDir + name + "_D.png", false);
        SaveTex(nrm, DataDir + name + "_N.png", true);
    }

    static void SaveTex(Texture2D t, string path, bool normal)
    {
        File.WriteAllBytes(path, t.EncodeToPNG());
        Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        imp.maxTextureSize = 1024;
        imp.SaveAndReimport();
    }

    static TerrainLayer MakeLayer(string name, float tile, float normalScale)
    {
        string path = DataDir + name + ".terrainlayer";
        var l = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
        if (!l) { l = new TerrainLayer(); AssetDatabase.CreateAsset(l, path); }
        l.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(DataDir + name + "_D.png");
        l.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(DataDir + name + "_N.png");
        l.normalScale = normalScale;
        l.tileSize = new Vector2(tile, tile);
        Matte(l);
        return l;
    }

    // Muted beige/tan palette: no orange. Tile sizes differ so the repeats do not line up.
    static TerrainLayer[] SandLayers()
    {
        GenTerrainTexture("Sand", 0, new Color(0.58f, 0.50f, 0.39f), new Color(0.80f, 0.71f, 0.56f), 11);
        GenTerrainTexture("Path", 1, new Color(0.50f, 0.43f, 0.34f), new Color(0.68f, 0.60f, 0.48f), 23);
        GenTerrainTexture("Rock", 2, new Color(0.30f, 0.27f, 0.24f), new Color(0.55f, 0.49f, 0.42f), 37);
        GenTerrainTexture("Cursed", 3, new Color(0.17f, 0.14f, 0.12f), new Color(0.30f, 0.25f, 0.21f), 41);
        AssetDatabase.SaveAssets();
        return new[] { MakeLayer("Sand", 11f, 1.2f), MakeLayer("Path", 6f, 0.8f), MakeLayer("Rock", 8f, 1f), MakeLayer("Cursed", 9f, 0.8f) };
    }

    [MenuItem("Tools/Kuldhara/Regenerate Sand Textures")]
    public static void RegenSand() { var l = SandLayers(); GameObject.Find("Kuldhara_Terrain").GetComponent<Terrain>().terrainData.terrainLayers = l; }

    static void FillHeights(TerrainData data, float size, int hr, float baseY, float range)
    {
        var heights = new float[hr, hr];
        for (int zi = 0; zi < hr; zi++)
            for (int xi = 0; xi < hr; xi++)
                heights[zi, xi] = Mathf.Clamp01((Height(xi / (hr - 1f) * size - 200, zi / (hr - 1f) * size - 200) - baseY) / range);
        data.SetHeights(0, 0, heights);
        data.SyncHeightmap();
    }

    static void PaintAlpha(TerrainData data)
    {
        int ar = data.alphamapResolution;
        const float size = 400;
        var dust = new float[ar, ar]; // sand drifted and trodden around buildings
        foreach (var o in occupied)
        {
            int cx = Mathf.RoundToInt((o.x + 200) / size * (ar - 1)), cz = Mathf.RoundToInt((o.y + 200) / size * (ar - 1)), rad = Mathf.RoundToInt(9f / size * ar);
            for (int dz = -rad; dz <= rad; dz++)
                for (int dx = -rad; dx <= rad; dx++)
                {
                    int x = cx + dx, z = cz + dz;
                    if (x < 0 || z < 0 || x >= ar || z >= ar) continue;
                    dust[z, x] = Mathf.Max(dust[z, x], 1f - Mathf.Clamp01(Mathf.Sqrt(dx * dx + dz * dz) / rad));
                }
        }
        var map = new float[ar, ar, 4];
        for (int zi = 0; zi < ar; zi++)
            for (int xi = 0; xi < ar; xi++)
            {
                float x = xi / (ar - 1f) * size - 200, z = zi / (ar - 1f) * size - 200;
                var p = V(x, z);
                float n = Mathf.PerlinNoise(x * 0.09f, z * 0.09f) * 2.2f;
                float lane = LaneDist(p);
                float path = 1 - Smooth(2.4f, 4.6f, lane + n);
                path = Mathf.Max(path, 1 - Smooth(19f, 23f, Vector2.Distance(p, SquareAt) + n));
                float patch = Smooth(0.55f, 0.78f, Mathf.PerlinNoise(x * 0.035f + 7, z * 0.035f + 2)) * 0.6f; // macro colour variation
                path = Mathf.Max(path, Mathf.Max(patch, dust[zi, xi] * 0.7f));
                float cursed = (1 - Smooth(22f, 34f, Vector2.Distance(p, Cursed) + n * 2f)) * (1 - path);
                float slope = data.GetSteepness(xi / (ar - 1f), zi / (ar - 1f));
                float rock = Mathf.Max(Mathf.Max(Smooth(26f, 40f, slope), Smooth(2.5f, 6.5f, Height(x, z))), 1 - Smooth(5f, 9f, RiverDist(x, z) + n)) * (1 - path);
                float sand = Mathf.Max(0, 1 - path - cursed - rock);
                float sum = sand + path + cursed + rock;
                map[zi, xi, 0] = sand / sum; map[zi, xi, 1] = path / sum; map[zi, xi, 2] = rock / sum; map[zi, xi, 3] = cursed / sum;
            }
        data.SetAlphamaps(0, 0, map);
        EditorUtility.SetDirty(data);
    }

    // Re-shapes and re-paints the existing terrain in place and re-seats everything that stood on the old ground.
    [MenuItem("Tools/Kuldhara/Rebuild Terrain Look")]
    public static void RebuildTerrainLook()
    {
        root = GameObject.Find("_Kuldhara_Level").transform;
        var terrain = GameObject.Find("Kuldhara_Terrain").GetComponent<Terrain>();
        var data = terrain.terrainData;
        var movers = new List<Transform>();
        foreach (Transform g in root) if (g.name != "Kuldhara_Terrain") foreach (Transform c in g) movers.Add(c);
        foreach (var n in new[] { "Story", "_HidingSpots", "EnterableHouse", "StoryTriggers" })
        {
            var go = GameObject.Find(n);
            if (!go) continue;
            if (n == "Story") { foreach (Transform grp in go.transform) foreach (Transform c in grp) movers.Add(c); }
            else movers.Add(go.transform);
        }
        var olds = new float[movers.Count];
        for (int i = 0; i < movers.Count; i++) olds[i] = OldHeight(movers[i].position.x - C.x, movers[i].position.z - C.z);
        data.terrainLayers = SandLayers();
        FillHeights(data, 400, 513, -10, 60);
        PaintAlpha(data);
        AssetDatabase.SaveAssetIfDirty(data);
        int moved = 0;
        for (int i = 0; i < movers.Count; i++)
        {
            var t = movers[i];
            if (!t) continue;
            float dy = Height(t.position.x - C.x, t.position.z - C.z) - olds[i];
            if (Mathf.Abs(dy) < 0.01f) continue;
            t.position += Vector3.up * dy;
            moved++;
        }
        AddBoundary();
        terrain.Flush();
        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
        Debug.Log("Terrain rebuilt; re-seated " + moved + " objects");
    }

    // Hills are low now, so the player could walk off the map: invisible walls at the terrain edge.
    static void AddBoundary()
    {
        var old = root.Find("Boundary_Invisible");
        if (old) Object.DestroyImmediate(old.gameObject);
        var b = Group("Boundary_Invisible");
        for (int i = 0; i < 4; i++)
        {
            var bc = new GameObject("Wall" + i).AddComponent<BoxCollider>();
            bc.transform.SetParent(b, false);
            bool x = i < 2;
            float s = i % 2 == 0 ? 1 : -1;
            bc.transform.localPosition = x ? new Vector3(s * 186, 10, 0) : new Vector3(0, 10, s * 186);
            bc.size = x ? new Vector3(4, 40, 380) : new Vector3(380, 40, 4);
        }
    }

    // TerrainLayer remap tint has no visible effect in this URP terrain, so each layer gets its own baked 512px tile.
    static Texture2D Tinted(string name, string src, Color tint)
    {
        const int s = 512;
        var rt = RenderTexture.GetTemporary(s, s, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Graphics.Blit(AssetDatabase.LoadAssetAtPath<Texture2D>(src), rt);
        RenderTexture.active = rt;
        var t = new Texture2D(s, s, TextureFormat.RGB24, false);
        t.ReadPixels(new Rect(0, 0, s, s), 0, 0);
        RenderTexture.active = null;
        RenderTexture.ReleaseTemporary(rt);
        var px = t.GetPixels();
        for (int i = 0; i < px.Length; i++) px[i] *= tint;
        t.SetPixels(px);
        string path = DataDir + name + ".png";
        File.WriteAllBytes(path, t.EncodeToPNG());
        Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(path);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static TerrainLayer Layer(string name, string tex, float tile, Color tint)
    {
        var l = new TerrainLayer
        {
            diffuseTexture = Tinted(name + "_Tile", tex, tint),
            tileSize = new Vector2(tile, tile),
        };
        AssetDatabase.CreateAsset(l, DataDir + name + ".terrainlayer");
        Matte(l);
        return l;
    }

    static void BuildTerrain()
    {
        const float size = 400, baseY = -10, range = 60;
        const int hr = 513, ar = 1024;
        Directory.CreateDirectory(DataDir);
        AssetDatabase.DeleteAsset(DataDir.TrimEnd('/'));
        Directory.CreateDirectory(DataDir);
        AssetDatabase.Refresh();

        var data = new TerrainData { heightmapResolution = hr, alphamapResolution = ar, baseMapResolution = 512 };
        data.size = new Vector3(size, range, size);
        AssetDatabase.CreateAsset(data, DataDir + "KuldharaTerrain.asset"); // before painting: creating the asset afterwards drops the alphamap

        data.terrainLayers = SandLayers();
        FillHeights(data, size, hr, baseY, range);
        PaintAlpha(data);
        AssetDatabase.SaveAssetIfDirty(data);

        var go = Terrain.CreateTerrainGameObject(data);
        go.name = "Kuldhara_Terrain";
        go.transform.SetParent(root, false);
        go.transform.position = new Vector3(C.x - 200, baseY, C.z - 200);
        var t = go.GetComponent<Terrain>();
        t.materialTemplate = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/TerrainLit.mat");
        t.drawInstanced = true;
        t.heightmapPixelError = 8;
        t.basemapDistance = 160;
        t.shadowCastingMode = ShadowCastingMode.Off;
        t.drawTreesAndFoliage = false;
    }

    // ---------- zones ----------
    static void WallRun(Transform p, Vector2[] line, float broken, bool towers)
    {
        for (int s = 0; s + 1 < line.Length; s++)
        {
            Vector2 a = line[s], b = line[s + 1];
            float len = Vector2.Distance(a, b);
            int n = Mathf.Max(1, Mathf.RoundToInt(len / 4f));
            var dir = (b - a) / len;
            float yaw = Mathf.Atan2(-dir.y, dir.x) * Mathf.Rad2Deg;
            for (int i = 0; i < n; i++)
            {
                var m = a + dir * ((i + 0.5f) * len / n);
                if (LaneDist(m) < 3.5f) // lanes punch natural breaches through the wall
                {
                    P("Kit_Rubble_Pile", p, new Vector3(m.x, 0, m.y) + new Vector3(dir.x, 0, dir.y) * 3.5f, F(0, 360), Vector3.one * 1.4f, false, 0.02f);
                    continue;
                }
                double r = rng.NextDouble();
                string kit = r < broken ? "Kit_Wall_4m_Broken" : r < broken + 0.08 ? "Kit_Wall_4m_Window" : "Kit_Wall_4m";
                P(kit, p, new Vector3(m.x, 0, m.y), yaw, new Vector3(len / n / 4f, 1, 1));
            }
            if (towers && s > 0 && LaneDist(a) > 7f) Block(p, a, yaw, 1, 1, 2, false, true);
            if (towers && len > 55f && LaneDist((a + b) * 0.5f) > 7f) Block(p, (a + b) * 0.5f, yaw, 1, 1, 2, false, true);
        }
    }

    static void BuildWalls(Transform p)
    {
        WallRun(p, WestWall, 0.12f, true);
        WallRun(p, EastWall, 0.12f, true);
        WallRun(p, CursedWall, 0.45f, false);
    }

    static void BuildGate(Transform p)
    {
        foreach (var s in new[] { -1, 1 }) Block(p, V(s * 8, -92), 0, 1, 1, 2, false, true);
        for (int i = -1; i <= 1; i++) P("Kit_Wall_4m", p, new Vector3(i * 4, 5f, -92), 0, null, false);
        foreach (var s in new[] { -1, 1 })
        {
            P("Kit_Pillar_Carved", p, new Vector3(s * 5.2f, 0, -93), 0);
            P("Kit_Pillar_Carved", p, new Vector3(s * 5.2f, 0, -91), 0);
        }
        P("Kit_Jharokha_Domed", p, new Vector3(0, 8.8f, -92.5f), 180, null, false);
    }

    static void BuildSquare(Transform p)
    {
        foreach (var x in new[] { -2.05f, 2.05f })
            foreach (var z in new[] { -2.05f, 2.05f })
                P("Kit_Platform_4m", p, new Vector3(SquareAt.x + x, 0, SquareAt.y + z));
        Seat(UprightWell(PF(WellPrefab, p, Vector3.zero, 0, Vector3.one * 1.0f, false, 0.02f)), SquareAt, 0.6f);
        for (int i = 0; i < 12; i++)
        {
            if (i == 3 || i == 6 || i == 9 || i == 0) continue; // openings on the four lanes
            float a = i * 30f * Mathf.Deg2Rad;
            P("Kit_Pillar_Carved", p, new Vector3(SquareAt.x + Mathf.Sin(a) * 17, 0, SquareAt.y + Mathf.Cos(a) * 17), i * 30f, null, true, 0.02f);
        }
        for (int i = 0; i < 6; i++)
            P("Kit_Rubble_Pile", p, new Vector3(SquareAt.x + F(-14, 14), 0, SquareAt.y + F(-14, 14)), F(0, 360), Vector3.one * F(0.7f, 1.3f), false, 0.02f);
    }

    // Old haveli frame: centre (0,112), facade toward -z. H() maps those offsets onto HaveliAt / HaveliYaw.
    static Vector3 H(float x, float y, float z) => new Vector3(HaveliAt.x, 0, HaveliAt.y) + Quaternion.Euler(0, HaveliYaw - 180f, 0) * new Vector3(x, y, z - 112);
    static Vector2 H2(float x, float z) { var v = H(x, 0, z); return V(v.x, v.z); }

    static void BuildHaveli(Transform p)
    {
        float turn = HaveliYaw - 180f;
        PF("Assets/_Kuldhara/Art/Environment/Haveli/Haveli.fbx", p, H(0, 4, 112), HaveliYaw, Vector3.one * 1.35f, true, 0);
        for (int x = -22; x <= 22; x += 4)
            if (Mathf.Abs(x) > 5) P("Kit_Wall_4m", p, H(x, 0, 94), turn);
        foreach (var s in new[] { -1, 1 })
        {
            P("Kit_Wall_4m", p, H(s * 5.1f, 0, 89.8f), 90 + turn, new Vector3(1, 0.6f, 1));
            P("Kit_Wall_4m", p, H(s * 5.1f, 0, 92.8f), 90 + turn);
            P("Kit_Pillar_Carved", p, H(s * 7, 4, 98), turn);
            P("Kit_Pillar_Carved", p, H(s * 7, 4, 103), turn);
        }
        for (int k = 0; k < 4; k++)
            foreach (var x in new[] { -3f, 0f, 3f })
                Stair(p, H(x, 4 - k, 94.4f - 1.6f * k), turn);
        foreach (var s in new[] { -1, 1 }) Block(p, H2(s * 30, 112), (s > 0 ? -90 : 90) + turn, 2, 2, 2, true);
        occupied.Add(HaveliAt);
    }

    static void BuildTemple(Transform p)
    {
        const float yaw = 180; // faces the gate down the main street
        P("Temple", p, new Vector3(TempleAt.x, 0, TempleAt.y), yaw, Vector3.one * 1.8f);
        foreach (var s in new[] { -8f, 8f })
        {
            var offs = Quaternion.Euler(0, yaw, 0) * new Vector3(s, 0, 21);
            P("Kit_Pillar_Carved", p, new Vector3(TempleAt.x, 0, TempleAt.y) + offs, yaw);
        }
    }

    static void BuildBaori(Transform p)
    {
        var at = new Vector3(Baori.x, 0, Baori.y);
        float[] grid = { -20, -12, -4, 4, 12, 20 };
        var wide = new Vector3(2, 1, 1);
        var tile = new Vector3(2, 1, 2);
        foreach (var x in grid)
            foreach (var z in grid)
            {
                float m = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
                if (m < 5) continue; // central water tank
                P("Kit_Platform_4m", p, at + new Vector3(x, (m > 15 ? -2 : -4) - 0.65f, z), 0, tile);
            }
        for (int s = 0; s < 4; s++)
        {
            var q = Quaternion.Euler(0, s * 90f, 0);
            foreach (var x in grid)
            {
                P("Kit_Wall_4m", p, at + q * new Vector3(x, -4.2f, 24.4f), s * 90f, wide);
                if (Mathf.Abs(x) < 15) P("Kit_Wall_4m", p, at + q * new Vector3(x, -6.2f, 16.4f), s * 90f, wide);
                if (Mathf.Abs(x) < 5) P("Kit_Wall_4m", p, at + q * new Vector3(x, -8.2f, 8.4f), s * 90f, wide);
            }
            P("Kit_Pillar_Carved", p, at + q * new Vector3(24.5f, 0, 24.5f), s * 90f);
            P("Kit_Jharokha_Domed", p, at + q * new Vector3(24.5f, 4.4f, 24), s * 90f + 45f, null, false, 0.02f);
        }
        foreach (var x in new[] { -3f, 0f, 3f })
            foreach (var top in new[] { new Vector2(0, -23.6f), new Vector2(-1, -22f), new Vector2(-2, -15.6f), new Vector2(-3, -14f), new Vector2(-4, -7.6f) })
                Stair(p, at + new Vector3(x, top.x, top.y), 180);

        var plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
        Object.DestroyImmediate(plane.GetComponent<Collider>());
        plane.name = "BaoriWater";
        plane.transform.SetParent(p, false);
        plane.transform.localPosition = at + Vector3.up * -4.7f;
        plane.transform.localScale = Vector3.one * 1.6f;
        var water = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.05f, 0.2f, 0.19f) };
        water.SetFloat("_Smoothness", 0.85f);
        AssetDatabase.CreateAsset(water, DataDir + "Kuldhara_Water.mat");
        plane.GetComponent<Renderer>().sharedMaterial = water;
        plane.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    static void BuildShop(Transform p)
    {
        // Stalls line both sides of the bazaar lane, facing it.
        Vector2 a = Shop + V(0, -24), b = Shop, c = Shop + V(0, 22); // bazaar on the east street
        for (int i = 0; i < 7; i++)
        {
            var s = i < 4 ? Vector2.Lerp(a, b, 0.2f + i * 0.26f) : Vector2.Lerp(b, c, (i - 3) * 0.2f);
            var dir = i < 4 ? (b - a).normalized : (c - b).normalized;
            var n = new Vector2(dir.y, -dir.x); // south-east side of the lane
            var pos = s + n * 6f;
            P("Kit_Awning", p, new Vector3(pos.x, 0, pos.y), Mathf.Atan2(-n.x, -n.y) * Mathf.Rad2Deg, Vector3.one * 1.25f, false, 0.02f);
            if (i % 3 == 0)
                Seat(PF(SkDir + "AncientClayPots/AncientClayPots.fbx", p, Vector3.zero, F(0, 360), null, false, 0.03f), pos + n * 1.2f);
            if (i % 2 == 0) P("Kit_Rubble_Pile", p, new Vector3(pos.x + F(-2, 2), 0, pos.y + F(-2, 2)), F(0, 360), Vector3.one * 0.7f, false, 0.03f);
        }
        foreach (var at in new[] { Shop + V(-9, -14), Shop + V(-9, 14) })
        {
            P("House_Small", p, new Vector3(at.x, 0, at.y), 90, null, true, 0.045f);
            occupied.Add(at);
        }
        occupied.Add(Shop);
    }

    static void BuildCursedWell(Transform p)
    {
        Seat(UprightWell(PF(WellPrefab, p, Vector3.zero, 40, Vector3.one * 1.35f, false, 0.02f)), Cursed);
        for (int i = 0; i < 8; i++)
        {
            float a = (i * 45f + F(-14, 14)) * Mathf.Deg2Rad, r = F(11, 22);
            var at = Cursed + V(Mathf.Sin(a), Mathf.Cos(a)) * r;
            if (LaneDist(at) < 4f) continue;
            var g = Seat(PF(SkDir + "DeadTree/DeadTree.fbx", p, Vector3.zero, F(0, 360), Vector3.one * F(1.1f, 1.7f), false, 0.06f), at);
            g.AddComponent<CapsuleCollider>().height = 4;
        }
        foreach (var at in new[] { Cursed + V(-14, -18), Cursed + V(-20, 14), Cursed + V(10, 20) })
            P("House_Ruined", p, new Vector3(at.x, 0, at.y), Mathf.Atan2(Cursed.x - at.x, Cursed.y - at.y) * Mathf.Rad2Deg, null, true, 0.045f);
        for (int i = 0; i < 12; i++)
        {
            var at = Cursed + V(F(-22, 22), F(-22, 22));
            P("Kit_Rubble_Pile", p, new Vector3(at.x, 0, at.y), F(0, 360), Vector3.one * F(0.8f, 1.8f), false, 0.02f);
        }
    }

    // Houses front the lanes on both sides, which gives streets instead of a scatter.
    // Second-row houses between the lane frontages: ruined clusters with rubble, so no row is a clean line and nothing is an empty yard.
    static void BuildInfill(Transform p)
    {
        int made = 0;
        for (int i = 0; i < 900 && made < 26; i++)
        {
            var pos = V(F(-92, 62), F(-88, 104));
            float d = LaneDist(pos);
            if (d < 12f || d > 40f) continue;
            float yaw = Mathf.Round(F(0, 360) / 90f) * 90f + F(-7, 7);
            if (!CanBuild(pos, yaw)) continue;
            occupied.Add(pos);
            while (occupiedYaw.Count < occupied.Count - 1) occupiedYaw.Add(float.NaN);
            occupiedYaw.Add(yaw);
            made++;
            double r = rng.NextDouble();
            var at = new Vector3(pos.x, Height(pos.x, pos.y), pos.y);
            if (r < 0.5) P("House_Ruined", p, at, yaw, null, true, 0.045f);
            else if (r < 0.8) P("House_Small", p, at, yaw, null, true, 0.045f);
            else Block(p, pos, yaw, 2, 2, 1, true);
            for (int k = 0; k < 3; k++)
                P("Kit_Rubble_Pile", p, new Vector3(pos.x + F(-7, 7), Height(pos.x, pos.y), pos.y + F(-7, 7)), F(0, 360), Vector3.one * F(0.7f, 1.4f), false, 0.02f);
            Prop(rng.Next(3) == 0 ? "Bush_Thicket" : "Bush_Dry", p, pos + V(F(-6, 6), F(-6, 6)), F(0, 360), F(0.7f, 1f), Col.None);
        }
    }

    // The desert beyond the walls: low clusters of rock, dry scrub and the odd dead tree around ruined wall stubs, instead of bare sand.
    static void BuildOutskirts()
    {
        root = GameObject.Find("_Kuldhara_Level").transform;
        var old = root.Find("Outskirts");
        if (old) Object.DestroyImmediate(old.gameObject);
        var p = Group("Outskirts");
        int clusters = 0;
        for (int i = 0; i < 3000 && clusters < 85; i++)
        {
            var c = V(F(-175, 175), F(-175, 175));
            float rr = c.magnitude;
            if (rr < 56 || rr > 176) continue;
            if (Mathf.Abs(c.x) < 14 && c.y < -86) continue; // keep the approach road readable
            if (InVillage(c) || PolyDist(c, Village) < 6f) continue; // inside / against the village walls
            if (Mathf.Abs(c.x - Baori.x) < 34 && Mathf.Abs(c.y - Baori.y) < 34) continue;
            if (Vector2.Distance(c, Cursed) < 26) continue;
            clusters++;
            int n = rng.Next(4, 9);
            float spread = F(2.5f, 6f);
            bool ruin = clusters % 6 == 0;
            if (ruin) { P("Kit_Wall_4m_Broken", p, new Vector3(c.x, Height(c.x, c.y), c.y), F(0, 360)); Prop("WallRuin", p, c + V(4, 1), F(0, 360), 1.1f, Col.Box); }
            for (int k = 0; k < n; k++)
            {
                var at = c + V(F(-spread, spread), F(-spread, spread));
                double r = rng.NextDouble();
                string name = r < 0.34 ? (rng.Next(2) == 0 ? "Rock_Round" : "Rock_Slab") : r < 0.62 ? "Bush_Dry" : r < 0.78 ? "Bush_Thicket" : r < 0.9 ? (rng.Next(2) == 0 ? "DeadTree_A" : "DeadTree_B") : "Wood_Debris";
                bool tree = name.StartsWith("DeadTree"), rock = name.StartsWith("Rock");
                Prop(name, p, at, F(0, 360), tree ? F(0.8f, 1.2f) : rock ? F(0.8f, 1.7f) : F(0.7f, 1.2f), tree ? Col.Trunk : rock ? Col.Box : Col.None);
            }
        }
    }

    static void BuildStreets(Transform p)
    {
        int built = 0;
        foreach (var lane in Lanes)
            for (int s = 0; s + 1 < lane.Length; s++)
            {
                Vector2 a = lane[s], b = lane[s + 1];
                float len = Vector2.Distance(a, b);
                var dir = (b - a) / len;
                var n = new Vector2(dir.y, -dir.x);
                for (float t = 6; t < len && built < 70; t += 11.5f)
                    foreach (var side in new[] { 1, -1 })
                    {
                        var pos = a + dir * t + n * side * F(7.4f, 8f); // frontage ~3m from lane centre: a 6m street
                        var face = -n * side;
                        float yaw = Mathf.Atan2(face.x, face.y) * Mathf.Rad2Deg;
                        if (!CanBuild(pos, yaw)) continue;
                        occupied.Add(pos);
                        while (occupiedYaw.Count < occupied.Count - 1) occupiedYaw.Add(float.NaN);
                        occupiedYaw.Add(yaw);
                        alleys.Add(pos + dir * 5.75f);
                        built++;
                        double r = rng.NextDouble();
                        if (r < 0.5)
                        {
                            P("House_Small", p, new Vector3(pos.x, 0, pos.y), yaw, null, true, 0.045f);
                        }
                        else if (r < 0.72)
                        {
                            P("House_Ruined", p, new Vector3(pos.x, 0, pos.y), yaw, null, true, 0.045f);
                            for (int i = 0; i < 2; i++)
                                P("Kit_Rubble_Pile", p, new Vector3(pos.x + F(-7, 7), 0, pos.y + F(-7, 7)), F(0, 360), Vector3.one * F(0.8f, 1.5f), false, 0.02f);
                        }
                        else Block(p, pos, yaw, 2, 2, r < 0.9 ? 2 : 1, true);
                    }
            }
        BuildInfill(p);
    }

    static void BuildScatter(Transform rocks)
    {
        for (int i = 0; i < 90; i++) // rock outcrops up the boundary ridge
        {
            float a = i / 90f * Mathf.PI * 2 + F(-0.03f, 0.03f), r = F(155, 188);
            var at = V(Mathf.Sin(a) * r, Mathf.Cos(a) * r);
            if (LaneDist(at) < 8) continue;
            float s = Mathf.Lerp(3f, 11f, Mathf.InverseLerp(155, 188, r));
            P("Kit_Rubble_Pile", rocks, new Vector3(at.x, Height(at.x, at.y) - s * 0.3f, at.y), F(0, 360), new Vector3(s * F(0.8f, 1.3f), s * F(0.8f, 1.6f), s * F(0.8f, 1.3f)), r < 172, 0.008f);
        }
        for (int i = 0; i < 110; i++)
        {
            var at = V(F(-125, 125), F(-90, 85));
            if (!InVillage(at) || LaneDist(at) < 4f || InZone(at)) continue;
            P("Kit_Rubble_Pile", rocks, new Vector3(at.x, 0, at.y), F(0, 360), Vector3.one * F(0.6f, 1.4f), false, 0.025f);
        }
    }

    // ---------- horror dressing: narrows streets, breaks sightlines; zones (InZone) stay open as relief ----------
    const string PropDir = "Assets/_Kuldhara/Art/Props/HorrorProps/";
    static Material propMat;

    [MenuItem("Tools/Kuldhara/Rebuild Streets + Dressing")]
    public static void RebuildStreetsAndDressing()
    {
        root = GameObject.Find("_Kuldhara_Level").transform;
        rng = new System.Random(1337);
        foreach (var n in new[] { "Buildings", "Vegetation", "HorrorDressing" })
        {
            var old = root.Find(n);
            if (old) Object.DestroyImmediate(old.gameObject);
        }
        occupied.Clear();
        occupiedYaw.Clear();
        alleys.Clear();
        occupied.Add(Shop);
        ReserveStory();
        BuildStreets(Group("Buildings"));
        BuildDressing(Group("HorrorDressing"));
        BuildPrologue();
        BuildOutskirts();
        PaintAlpha(root.Find("Kuldhara_Terrain").GetComponent<Terrain>().terrainData);
        SetStaticFlags();
        BuildIntroDrive(); // after static flags: the jeep drives, so it must stay non-static
        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
        CheckNavigation();
    }

    static Material PropMaterial()
    {
        if (propMat) return propMat;
        propMat = MatAsset(PropDir + "HorrorProps.mat", () =>
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(PropDir + "HorrorProps_Atlas.png"));
            m.SetFloat("_Smoothness", 0f);
            m.enableInstancing = true;
            return m;
        });
        return propMat;
    }

    enum Col { None, Box, Trunk }

    // Stone Age pack replacements, hand-picked for dry/dead looks; a HorrorProps name missing here keeps its own model.
    const string SaDir = "Assets/ThirdParty/StoneAge/Prefabs/";
    static readonly Dictionary<string, string[]> StoneAlts = new Dictionary<string, string[]>
    {
        { "Bush_Dry", new[] { "Vegetation/Plants/Bush_7B", "Vegetation/Plants/Bush_9A", "Vegetation/Plants/Bush_12A", "Vegetation/Plants/Bush_13A", "Vegetation/Plants/Bush_3B_Corner" } },
        { "Bush_Thicket", new[] { "Vegetation/Plants/Bush_7A", "Vegetation/Plants/Bush_7C", "Vegetation/Plants/Bush_13A" } },
        { "DeadTree_A", new[] { "Vegetation/Trees/Tree_4A", "Vegetation/Trees/Tree_7A" } },
        { "DeadTree_B", new[] { "Vegetation/Trees/Tree_8A", "Vegetation/Trees/Tree_8B" } },
        { "DeadTree_Snag", new[] { "Vegetation/Trees/Tree_5A", "Vegetation/Trees/Tree_6A" } },
        { "Rock_Round", new[] { "Rocks/Rock_Medium_1A", "Rocks/Rock_Medium_1B", "Rocks/Rock_Medium_2A", "Rocks/Rock_Medium_2B", "Rocks/Rock_Large_3A" } },
        { "Rock_Slab", new[] { "Rocks/Rock_Slab_1A", "Rocks/Rock_Slab_2A", "Rocks/Rock_Slab_5A", "Rocks/Rock_Slab_6A" } },
    };
    static readonly Dictionary<string, float> heightCache = new Dictionary<string, float>();
    static Material sandstone;

    static float Tallness(string path)
    {
        if (heightCache.TryGetValue(path, out var h)) return h;
        var t = (GameObject)Object.Instantiate(Load(path));
        var rs = t.GetComponentsInChildren<Renderer>();
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        Object.DestroyImmediate(t);
        return heightCache[path] = b.size.y;
    }

    // Same footprint height as the HorrorProps model it replaces, so sightline blockers still block.
    static GameObject StoneProp(string name, string[] alts, Transform p, Vector3 pos, float yaw, float scale, Col col)
    {
        // Variant from position, not rng, so the seeded layout of everything after this stays identical.
        if (name.StartsWith("Bush")) scale *= 1.5f; // pack bushes read too small at old heights
        string path = SaDir + alts[Mathf.Abs(Mathf.RoundToInt(pos.x * 73 + pos.z * 31)) % alts.Length] + ".prefab";
        float s = scale * Tallness(PropDir + name + ".fbx") / Tallness(path);
        var g = PF(path, p, pos, yaw, Vector3.one * s, false, name.StartsWith("Rock") ? 0.01f : 0.02f);
        if (name.StartsWith("Rock"))
        {
            // Pack rocks are cold grey; Kuldhara is yellow sandstone.
            if (!sandstone) sandstone = MatAsset("Assets/_Kuldhara/Art/Materials/StoneAge_Sandstone.mat", () =>
            {
                var m = new Material(g.GetComponentInChildren<Renderer>().sharedMaterial);
                m.SetColor("_BaseColor", new Color(0.86f, 0.72f, 0.54f));
                return m;
            });
            foreach (var r in g.GetComponentsInChildren<Renderer>()) r.sharedMaterial = sandstone;
        }
        if (col == Col.Box) foreach (var mf in g.GetComponentsInChildren<MeshFilter>()) mf.gameObject.AddComponent<BoxCollider>();
        else if (col == Col.Trunk)
        {
            var c = g.AddComponent<CapsuleCollider>();
            float k = scale / s; // original capsule was in the old model's local space, scaled by `scale`
            c.radius = 0.4f * k;
            c.height = 4f * k;
            c.center = Vector3.up * 2f * k;
        }
        return g;
    }

    [MenuItem("Tools/Kuldhara/Swap Props To Stone Age (in place)")]
    public static void SwapPropsToStoneAge()
    {
        int n = 0;
        foreach (var name in StoneAlts.Keys)
        {
            var src = Load(PropDir + name + ".fbx");
            foreach (var g in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (!g || !PrefabUtility.IsOutermostPrefabInstanceRoot(g.gameObject) || PrefabUtility.GetCorrespondingObjectFromSource(g.gameObject) != src) continue;
                var col = g.GetComponent<CapsuleCollider>() ? Col.Trunk : g.GetComponent<BoxCollider>() ? Col.Box : Col.None;
                var ng = StoneProp(name, StoneAlts[name], g.parent, g.localPosition, g.localEulerAngles.y, g.localScale.x, col);
                ng.transform.SetSiblingIndex(g.GetSiblingIndex());
                ng.isStatic = g.gameObject.isStatic;
                GameObjectUtility.SetStaticEditorFlags(ng, GameObjectUtility.GetStaticEditorFlags(g.gameObject));
                Object.DestroyImmediate(g.gameObject);
                n++;
            }
        }
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Debug.Log($"Swapped {n} props to Stone Age");
    }

    static GameObject Prop(string name, Transform p, Vector2 at, float yaw, float scale, Col col)
    {
        if (name == "Rock_Slab") return null; // slabs dropped from the look
        if (StoneAlts.TryGetValue(name, out var alts)) return StoneProp(name, alts, p, new Vector3(at.x, Height(at.x, at.y), at.y), yaw, scale, col);
        var g = PF(PropDir + name + ".fbx", p, new Vector3(at.x, Height(at.x, at.y), at.y), yaw, Vector3.one * scale, false, 0);
        Renderer lod0 = null, lod1 = null;
        foreach (var r in g.GetComponentsInChildren<Renderer>())
        {
            r.sharedMaterial = PropMaterial();
            if (r.name.EndsWith("_LOD0")) lod0 = r; else lod1 = r;
        }
        var group = g.GetComponent<LODGroup>();
        if (!group) group = g.AddComponent<LODGroup>();
        group.SetLODs(new[] { new LOD(0.12f, new[] { lod0 }), new LOD(0.02f, new[] { lod1 }) });
        group.RecalculateBounds();
        var bounds = lod0.GetComponent<MeshFilter>().sharedMesh.bounds;
        if (col == Col.Box)
        {
            var b = g.AddComponent<BoxCollider>();
            b.center = bounds.center;
            b.size = bounds.size;
        }
        else if (col == Col.Trunk)
        {
            var c = g.AddComponent<CapsuleCollider>();
            c.radius = 0.4f;
            c.height = 4f;
            c.center = Vector3.up * 2f;
        }
        return g;
    }

    // Blocks one side of the lane; the far side keeps a walkable gap of about 2.5m. Tall pieces hide what lies ahead.
    static void Chicane(Transform p, Vector2 at, Vector2 dir, int side)
    {
        var n = new Vector2(dir.y, -dir.x) * side;
        float across = Mathf.Atan2(-n.y, n.x) * Mathf.Rad2Deg;
        var c = at + n * 1.3f;
        switch (rng.Next(4))
        {
            case 0:
                P("Kit_Wall_4m_Broken", p, new Vector3(c.x, 0, c.y), across);
                P("Kit_Rubble_Pile", p, new Vector3(c.x + dir.x * 1.5f, 0, c.y + dir.y * 1.5f), F(0, 360), Vector3.one * 0.9f, false, 0.02f);
                break;
            case 1:
                Prop("WallRuin", p, c, across, 1f, Col.Box);
                Prop("Bush_Dry", p, c + n - dir * 1.4f, F(0, 360), 0.9f, Col.None);
                break;
            case 2:
                Prop(rng.Next(2) == 0 ? "Fence_Broken_A" : "Fence_Broken_B", p, c, across, 1.15f, Col.Box);
                Prop("Bush_Thicket", p, c + n * 1.2f + dir * 1.2f, F(0, 360), 0.65f, Col.Trunk);
                Prop("Wood_Debris", p, at - dir * 2.5f, F(0, 360), 0.9f, Col.None);
                break;
            default:
                Prop("Cart_Abandoned", p, c, across + F(-12, 12), 0.9f, Col.Box);
                Prop("Wood_Debris", p, at + dir * 2.5f, F(0, 360), 0.8f, Col.None);
                break;
        }
    }

    static void BuildDressing(Transform p)
    {
        var veg = Group("Vegetation");

        // Winding route: alternate-side blockers along every lane, clear of junctions and open zones.
        int side = 1;
        foreach (var lane in Lanes)
            for (int s = 0; s + 1 < lane.Length; s++)
            {
                var dir = (lane[s + 1] - lane[s]).normalized;
                float len = Vector2.Distance(lane[s], lane[s + 1]);
                for (float t = 11; t < len - 9; t += 12)
                {
                    var at = lane[s] + dir * t;
                    if (!InVillage(at) || InZone(at) || Junction(at)) continue;
                    Chicane(p, at, dir, side);
                    side = -side;
                }
            }

        // Alleys: most are choked with something; every fifth is a small abandoned scene.
        for (int i = 0; i < alleys.Count; i++)
        {
            var a = alleys[i];
            if (LaneDist(a) < 4.5f || InZone(a)) continue;
            float yaw = F(0, 360);
            switch (i % 5)
            {
                case 0: Prop("Charpoy_Broken", p, a, yaw, 1f, Col.None); StoryPots(p, a + V(0.9f, 0.7f)); break;
                case 1: Prop("Bush_Thicket", veg, a, yaw, 0.55f, Col.Trunk); break;
                case 2: Prop("Wood_Debris", p, a, yaw, 1f, Col.None); break;
                case 3: Prop("Bush_Dry", veg, a, yaw, 1f, Col.None); break;
                default: P("Kit_Rubble_Pile", p, new Vector3(a.x, 0, a.y), yaw, Vector3.one * F(0.7f, 1.2f), false, 0.02f); break;
            }
        }

        // Thickets behind the rows and along the walls hide the open desert; lanes stay clear.
        var used = new List<Vector2>();
        for (int i = 0; i < 1200 && used.Count < 170; i++)
        {
            var at = V(F(-135, 130), F(-95, 92));
            if (!InVillage(at) || InZone(at) || LaneDist(at) < 9f) continue;
            bool clear = true;
            foreach (var o in occupied) if (Vector2.Distance(o, at) < 7.5f) { clear = false; break; }
            foreach (var o in used) if (Vector2.Distance(o, at) < 4.5f) { clear = false; break; }
            if (!clear) continue;
            used.Add(at);
            Scatter(veg, at);
        }
        // Approach to the gate: bare trees crowding the road.
        for (int i = 0; i < 26; i++)
        {
            float x = (i % 2 == 0 ? 1 : -1) * F(5.5f, 16f);
            Scatter(veg, V(x, F(-160, -98)));
        }
    }

    // ---------- Prologue set ----------
    // Spawn (0,-128) -> bend -> gate (0,-92) -> short canyon of houses -> square. Stone gate branch at (16,-105).
    // Rule: the spawn must not see the gate; the street's far end is only revealed from inside the gate.
    [MenuItem("Tools/Kuldhara/Build Prologue Set")]
    public static void BuildPrologue()
    {
        root = GameObject.Find("_Kuldhara_Level").transform;
        if (rng == null) rng = new System.Random(1337);
        var old = root.Find("Prologue_Set");
        if (old) Object.DestroyImmediate(old.gameObject);
        var p = Group("Prologue_Set");
        var veg = Group("Vegetation", p);
        System.Func<float, float, Vector3> W = (x, z) => new Vector3(x, Height(x, z), z);

        // 1) Entrance neck: z -120..-97, clear width ~4 m. Solid kit walls at x=+-2.2, ruins/thickets/trees stacked behind so nothing peeks over.
        const float hw = 2.8f;
        for (float z = -122; z <= -96; z += 4f)
            foreach (int s in new[] { -1, 1 })
            {
                if (s == 1 && z > -110 && z < -100) continue; // opening of the stone-gate branch
                P("Kit_Wall_4m", p, W(s * hw, z), 90);
                float bx = s * F(5.2f, 6.4f);
                if (rng.Next(2) == 0) Prop("WallRuin", p, V(bx, z + F(-1, 1)), 90 + F(-10, 10), 1f, Col.Box);
                else Prop(rng.Next(2) == 0 ? "DeadTree_A" : "DeadTree_B", veg, V(bx, z), F(0, 360), F(1.1f, 1.4f), Col.Trunk);
                Prop("Bush_Thicket", veg, V(s * F(3.6f, 4.6f), z + F(-1, 1)), F(0, 360), F(0.8f, 1f), Col.Trunk);
                Scatter(veg, V(s * F(7f, 10f), z + F(-2, 2)));
            }
        // Arrival mouth: two ruins flank the neck start so the road visibly funnels from the jeep area.
        P("Kit_Wall_4m_Broken", p, W(-4.4f, -124), 60);
        P("Kit_Wall_4m", p, W(4.4f, -124), 120);

        // 2) S-bend: staggered full walls, 2 m gaps. Gate is hidden until the second gap (~z=-108).
        P("Kit_Wall_4m", p, W(-1.4f, -116), 0);   // blocks west+centre, gap east
        P("Kit_Wall_4m", p, W(1.4f, -110.5f), 0); // blocks east+centre, gap west
        Prop("ClayPots", p, V(1.4f, -114.5f), 20, 1f, Col.None);
        Prop("Wood_Debris", p, V(-1.4f, -108.5f), 70, 1f, Col.None);

        // 3) Stone-gate lane: walled lane ends in a 1.7 m door; behind it an empty yard (Kabir's voice, "nobody is there").
        for (float x = 4f; x <= 24f; x += 4f)
            foreach (float z in new[] { -102.6f, -107.4f })
                P("Kit_Wall_4m", p, W(x, z), 0);
        P("Kit_Wall_4m", p, W(16.5f, -107.35f), 90); // end wall, gap z -105.35..-103.65
        P("Kit_Wall_4m", p, W(16.5f, -101.65f), 90);
        P("Kit_Wall_4m", p, W(26.2f, -106.6f), 90);  // yard back wall
        P("Kit_Wall_4m", p, W(26.2f, -103.4f), 90);
        // The sealed-room door is now a barred cell door; the plain wooden door it used to be is kept as this prefab.
        var hingeSrc = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Kuldhara/Art/Props/WoodenDoor.prefab");
        if (hingeSrc)
        {
            var d = Object.Instantiate(hingeSrc, p);
            d.name = "StoneGate_Door";
            d.transform.position = root.TransformPoint(W(16.5f, -103.65f));
            d.transform.rotation = Quaternion.Euler(0, 270, 0);
            d.transform.localScale = new Vector3(1.7f, 1, 1); // panel width runs along local x
            var sd = new SerializedObject(d.GetComponent<Door>()); // the source is the sealed-room door: drop its house_key lock
            sd.FindProperty("keyId").stringValue = "";
            sd.ApplyModifiedPropertiesWithoutUndo();
        }
        var oldGate = GameObject.Find("StoneGate"); // prop gate leaf: lean it against the yard wall instead of blocking the doorway
        if (oldGate) oldGate.transform.position = root.TransformPoint(W(24f, -106.4f));
        Prop("ClayPots", p, V(21f, -104f), 25, 1f, Col.None);
        Prop("Bush_Dry", veg, V(23f, -103.4f), 0, 1.1f, Col.None);
        Prop("DeadTree_Snag", veg, V(30f, -105f), 20, 1.2f, Col.Trunk);

        // 4) Gate frontage: two houses seal the street sides, the west one has the window of the first sighting.
        windowHouse = true;
        var w = Block(p, V(-8, -85.5f), 90, 2, 2, 2, true);
        windowHouse = false;
        w.name = "House_WindowSighting";
        var wl = new GameObject("Window_Backlight").AddComponent<Light>(); // dim warm glow behind the doorway so the silhouette reads against it
        wl.transform.SetParent(w.transform, true);
        wl.transform.position = root.TransformPoint(new Vector3(-7.6f, 4.6f, -87.5f));
        wl.type = LightType.Point; wl.color = new Color(1f, 0.62f, 0.35f); wl.intensity = 1.6f; wl.range = 6f; wl.shadows = LightShadows.None;
        Block(p, V(8, -85.5f), 270, 2, 2, 2, true);
        foreach (int s in new[] { -1, 1 })
        {
            P("Kit_Wall_4m_Broken", p, W(s * 6.6f, -77), 90);
            P("Kit_Wall_4m", p, W(s * 6.6f, -73), 90);
            Prop("Bush_Thicket", veg, V(s * 9f, -76), 0, 0.8f, Col.Trunk);
        }
        // Outside the gate: abandoned belongings (people left in a hurry).
        Prop("Cart_Abandoned", p, V(-9, -97), 15, 0.9f, Col.Box);
        Prop("ClayPots", p, V(-6.2f, -98.5f), 60, 1f, Col.None);
        Prop("Charpoy_Broken", p, V(8.8f, -96.5f), 30, 1f, Col.None);
        Prop("Wood_Debris", p, V(-1.5f, -122), 70, 1f, Col.None);


        // 6) Square: break the open floor with cover and sightline-stoppers, keep the four lanes and the well clear.
        var sq = Group("SquareDressing", p);
        for (int i = 0; i < 22; i++)
        {
            float a = F(0, 360) * Mathf.Deg2Rad, d = F(9, 19);
            var at = SquareAt + V(Mathf.Sin(a), Mathf.Cos(a)) * d;
            if (LaneDist(at) < 4.2f) continue;
            if (i % 4 == 0) Prop("Cart_Abandoned", sq, at, F(0, 360), 0.9f, Col.Box);
            else if (i % 4 == 1) Prop("WallRuin", sq, at, F(0, 360), 1f, Col.Box);
            else Scatter(sq, at);
        }
    }

    // Prologue look: dusty low sun behind the gate, warm fog, muted grade. Night stays in SetLighting for later chapters.
    [MenuItem("Tools/Kuldhara/Apply Prologue Look")]
    public static void ApplyPrologueLook()
    {
        var sun = GameObject.Find("Directional Light").GetComponent<Light>();
        sun.transform.rotation = Quaternion.Euler(11, 192, 0); // low, from the north: backlights the gate, shadows run toward the player
        sun.color = new Color(1f, 0.82f, 0.66f);
        sun.intensity = 1.0f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.8f;
        RenderSettings.sun = sun;
        var fogColor = new Color(0.26f, 0.2f, 0.17f);
        var sky = MatAsset("Assets/_Kuldhara/Art/Environment/Sky/Kuldhara_Dusk_Sky.mat", () => new Material(Shader.Find("Skybox/Procedural")));
        sky.SetColor("_SkyTint", new Color(0.55f, 0.42f, 0.38f));
        sky.SetColor("_GroundColor", fogColor);
        sky.SetFloat("_SunSize", 0.05f);
        sky.SetFloat("_AtmosphereThickness", 1.9f);
        sky.SetFloat("_Exposure", 0.85f);
        EditorUtility.SetDirty(sky);
        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.3f, 0.27f, 0.29f);
        RenderSettings.ambientEquatorColor = new Color(0.2f, 0.17f, 0.16f);
        RenderSettings.ambientGroundColor = new Color(0.1f, 0.085f, 0.075f);
        RenderSettings.fog = false; // haze comes from the AmbientFX particles on the player
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.03f;
        RenderSettings.fogColor = fogColor;
        DynamicGI.UpdateEnvironment();
        // Torches read as pools of red in daylight: keep them as faint warm accents for the prologue.
        // The temple/haveli blood glow belongs to chapters 2-3; off for the prologue (re-enable per chapter).
        foreach (var n in new[] { "Temple_Blood", "Haveli_Blood" })
        {
            var bg = GameObject.Find(n);
            if (bg) bg.SetActive(false);
        }
        foreach (var n in new[] { "Gate_Torch", "Square_Torch" })
        {
            var tg = GameObject.Find(n);
            var tl = tg ? tg.GetComponent<Light>() : null;
            if (!tl) continue;
            tl.color = new Color(1f, 0.72f, 0.45f);
            tl.intensity = 1.2f;
        }
        var profile = GameObject.Find("Global Volume").GetComponent<Volume>().sharedProfile;
        if (profile.TryGet(out ColorAdjustments ca))
        {
            ca.contrast.value = 18f;
            ca.colorFilter.value = new Color(1f, 0.93f, 0.85f);
            ca.saturation.value = -34f;
        }
        if (profile.TryGet(out Vignette vg)) vg.intensity.value = 0.5f;
        if (profile.TryGet(out ShadowsMidtonesHighlights smh)) smh.shadows.Override(new Vector4(0.95f, 0.9f, 1.0f, -0.03f));
        EditorUtility.SetDirty(profile);
        EditorSceneManager.MarkSceneDirty(sun.gameObject.scene);
    }

    static void Scatter(Transform p, Vector2 at)
    {
        double r = rng.NextDouble();
        if (r < 0.28) Prop("DeadTree_A", p, at, F(0, 360), F(0.85f, 1.25f), Col.Trunk);
        else if (r < 0.5) Prop("DeadTree_B", p, at, F(0, 360), F(0.85f, 1.25f), Col.Trunk);
        else if (r < 0.58) Prop("DeadTree_Snag", p, at, F(0, 360), F(0.9f, 1.3f), Col.Trunk);
        else if (r < 0.78) Prop("Bush_Thicket", p, at, F(0, 360), F(0.55f, 0.8f), Col.Trunk);
        else if (r < 0.9) Prop("Bush_Dry", p, at, F(0, 360), F(0.8f, 1.3f), Col.None);
        else Prop(r < 0.95 ? "Rock_Round" : "Rock_Slab", p, at, F(0, 360), F(0.8f, 1.5f), Col.Box);
    }

    static void StoryPots(Transform p, Vector2 at)
    {
        Prop("ClayPots", p, at, F(0, 360), 1f, Col.None);
    }

    static bool Junction(Vector2 at)
    {
        foreach (var l in Lanes) foreach (var v in l) if (Vector2.Distance(v, at) < 8f) return true;
        return false;
    }

    // Flood-fills walkable ground from the spawn with the player's capsule and logs any objective it cannot reach.
    [MenuItem("Tools/Kuldhara/Check Navigation")]
    public static void CheckNavigation()
    {
        const float cell = 0.5f;
        const int half = 400; // +/- 200m around C
        Physics.SyncTransforms();
        var seen = new bool[half * 2, half * 2];
        var ground = new float[half * 2, half * 2];
        var q = new Queue<Vector2Int>();
        var player = GameObject.Find("PlayerMain").transform;
        var cc = player.GetComponent<CharacterController>();
        cc.enabled = false; // the player shares the Default layer with the level, so its own capsule must not count
        const int mask = ~0;
        System.Func<Vector3, Vector2Int> toCell = w => new Vector2Int(Mathf.RoundToInt((w.x - C.x) / cell) + half, Mathf.RoundToInt((w.z - C.z) / cell) + half);
        var start = toCell(player.position);
        seen[start.x, start.y] = true;
        ground[start.x, start.y] = player.position.y;
        q.Enqueue(start);
        var dirs = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        int walkable = 0;
        while (q.Count > 0)
        {
            var c = q.Dequeue();
            walkable++;
            foreach (var d in dirs)
            {
                var n = c + d;
                if (n.x < 0 || n.y < 0 || n.x >= half * 2 || n.y >= half * 2 || seen[n.x, n.y]) continue;
                var w = new Vector3((n.x - half) * cell + C.x, ground[c.x, c.y] + 1.2f, (n.y - half) * cell + C.z);
                if (!Physics.SphereCast(w, 0.2f, Vector3.down, out var hit, 4f, mask, QueryTriggerInteraction.Ignore)) continue; // a sphere bridges thin seams like the capsule does
                if (hit.point.y - ground[c.x, c.y] > cc.stepOffset || Vector3.Angle(hit.normal, Vector3.up) > cc.slopeLimit) continue;
                var feet = hit.point + Vector3.up * (cc.radius + 0.15f); // clears 32 degree stair ramps
                if (Physics.CheckCapsule(feet, feet + Vector3.up * (cc.height - cc.radius * 2 - 0.15f), cc.radius, mask, QueryTriggerInteraction.Ignore)) continue;
                seen[n.x, n.y] = true;
                ground[n.x, n.y] = hit.point.y;
                q.Enqueue(n);
            }
        }
        cc.enabled = true;
        Debug.Log("NAV: walkable cells " + walkable);
    }

    // ---------- Arrival jeep + FPP opening drive ----------
    // The jeep parks at JeepAt (Prologue pose); the intro drive comes in from the east along DriveWaypoints and ends exactly there.
    const string JeepDir = "Assets/_Kuldhara/Art/Props/Jeep/";
    static readonly Vector3 JeepAt = new Vector3(-4f, 0.03f, -149.5f);
    const float JeepYaw = 8f, JeepLength = 3.4f, JeepModelYaw = 180f; // real Willys MB length; FBX nose points along -Z
    static readonly Vector3 SeatEyeLocal = new Vector3(-0.35f, 1.42f, -0.35f); // left-hand drive: driver on the left
    static readonly Vector3[] DriveWaypoints = { // relative to C; inside Boundary_Invisible (z > -183, x < 185), clear of the rubble at (27,-162)
        new Vector3(175, 0, -173), new Vector3(135, 0, -177), new Vector3(95, 0, -176), new Vector3(57, 0, -171),
        new Vector3(26, 0, -168), new Vector3(7, 0, -162), new Vector3(-4.9f, 0, -155.9f) };

    [MenuItem("Tools/Kuldhara/Build Intro Drive")]
    public static void BuildIntroDrive()
    {
        var prefab = BuildJeepPrefab();
        var parent = GameObject.Find("Prologue").transform;
        for (int i = parent.childCount - 1; i >= 0; i--) // every old copy, inactive ones included
            if (parent.GetChild(i).name == "Jeep") Object.DestroyImmediate(parent.GetChild(i).gameObject);
        var jeep = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, parent)).transform;
        jeep.SetPositionAndRotation(C + JeepAt, Quaternion.Euler(0, JeepYaw, 0));

        var phone = GameObject.Find("Recording_KabirPhone").transform;
        var camBag = GameObject.Find("Pickup_AaravCamera").transform;
        phone.SetPositionAndRotation(jeep.TransformPoint(0.35f, 0.71f, -0.25f), jeep.rotation * Quaternion.Euler(0, -20, 0)); // passenger seat
        camBag.SetPositionAndRotation(jeep.TransformPoint(0.3f, 0.74f, -1.3f), jeep.rotation * Quaternion.Euler(0, 35, 0));   // rear bench

        var oldRoot = GameObject.Find("Cutscene_Drive");
        if (oldRoot) Object.DestroyImmediate(oldRoot);
        var root = new GameObject("Cutscene_Drive").transform; // kept outside Prologue_Set so BuildPrologue never wipes it
        var path = new GameObject("Path").transform;
        path.SetParent(root);
        var ter = Terrain.activeTerrain;
        for (int i = 0; i < DriveWaypoints.Length; i++)
        {
            var w = new GameObject("WP" + i).transform;
            w.SetParent(path);
            var p = C + DriveWaypoints[i];
            p.y = ter.SampleHeight(p) + ter.transform.position.y;
            w.position = p;
        }

        AudioSource Source(string name, Transform under, bool loop, bool spatial)
        {
            var a = new GameObject(name).AddComponent<AudioSource>();
            a.transform.SetParent(under, false);
            a.playOnAwake = false; a.loop = loop; a.spatialBlend = spatial ? 1f : 0f;
            a.minDistance = 0.5f; a.maxDistance = 6f;
            return a;
        }
        for (int i = phone.childCount - 1; i >= 0; i--) // rebuilds must not stack audio sources on the phone
            if (phone.GetChild(i).name == "PhoneAudio") Object.DestroyImmediate(phone.GetChild(i).gameObject);
        var phoneAudio = Source("PhoneAudio", phone, false, true);
        phoneAudio.spatialBlend = 0.4f; // mostly 2D so the buzz is clearly heard from the driver's seat, still placed to the right
        phoneAudio.minDistance = 2f;

        var glimpse = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Kuldhara/Art/Props/SilentOne_Placeholder.prefab"), root);
        glimpse.name = "Glimpse";
        glimpse.transform.SetPositionAndRotation(C + new Vector3(-16, 3.1f, -142), Quaternion.Euler(0, 120, 0));
        glimpse.SetActive(false);

        AudioClip Clip(string p) => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Kuldhara/Audio/" + p);
        var cam = GameObject.Find("PlayerMain").GetComponentInChildren<Camera>().transform;
        var drive = root.gameObject.AddComponent<IntroDrive>();
        var so = new SerializedObject(drive);
        void Set(string f, Object v) => so.FindProperty(f).objectReferenceValue = v;
        Set("jeep", jeep); Set("seatEye", jeep.Find("SeatEye")); Set("path", path); Set("glimpse", glimpse.transform);
        Set("arms", cam.Find("TorchRig/FPSArms")); Set("flashlightModel", cam.Find("TorchRig/FlashlightModel"));
        Set("engine", Source("Engine", root, true, false)); Set("wind", Source("Wind", root, true, false));
        Set("phone", phoneAudio); Set("sfx", Source("SFX", root, false, false));
        Set("swell", Clip("SFX/sus_swell.wav")); Set("metal", Clip("SFX/world_creak_1.wav"));
        Set("engineFail", Clip("SFX/world_engine_fail.mp3")); Set("doorOpen", Clip("SFX/world_door_creak.wav"));
        var ride = so.FindProperty("rideAlong");
        ride.arraySize = 2;
        ride.GetArrayElementAtIndex(0).objectReferenceValue = phone;
        ride.GetArrayElementAtIndex(1).objectReferenceValue = camBag;
        var steps = so.FindProperty("steps");
        steps.arraySize = 4;
        for (int i = 0; i < 4; i++) steps.GetArrayElementAtIndex(i).objectReferenceValue = Clip("SFX/Sand Walk Sound_" + "ABCD"[i] + ".wav");
        so.ApplyModifiedPropertiesWithoutUndo();

        var gm = new SerializedObject(Object.FindFirstObjectByType<GameManager>());
        gm.FindProperty("introDrive").objectReferenceValue = drive;
        gm.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
    }

    // Jeep prefab from the Willys FBX: URP materials remapped onto its slots, model turned nose-forward at real size, box collider, driver eye point.
    // Moves in the intro, so not static. Wheel pivots sit at the model origin, so the wheels don't spin (shortcut: re-pivot in Blender if spin is wanted).
    const string WillysDir = JeepDir + "willy-jeep/";
    static readonly string[][] JeepMaterials = { // slot, base, normal, ao, metallic/smoothness (packed in Blender), max size
        new[] { "Jeep", "Jeep_Jeep_albedo", "Jeep_Jeep_normal", "Jeep_Jeep_ao", "", "2048" },
        new[] { "Wheel", "Tyre_low_Wheel_BaseColor", "Tyre_low_Wheel_Normal", "", "Wheel_MetallicSmooth", "1024" },
        new[] { "Tyre", "Tyre_low_Tyre_BaseColor", "Tyre_low_Tyre_Normal", "", "Tyre_MetallicSmooth", "1024" },
        new[] { "SpareTyre", "Tyre_low_SpareTyre_BaseColor", "Tyre_low_SpareTyre_Normal", "", "SpareTyre_MetallicSmooth", "1024" },
        new[] { "Panel", "Panel_Panel_BaseColor", "Panel_Panel_Normal", "", "Panel_MetallicSmooth", "1024" },
        new[] { "Seats", "Seats_Seats_BaseColor", "Seats_Seats_Normal", "", "Seats_MetallicSmooth", "1024" },
        new[] { "SideHeadlights", "sh_SideHeadlights_BaseColor", "sh_SideHeadlights_Normal", "", "SideHeadlights_MetallicSmooth", "512" },
        new[] { "Tools", "Tools_Tools_albedo", "Tools_Tools_normal", "Tools_Tools_ao", "Tools_MetallicSmooth", "1024" },
        new[] { "Headlight", "Headlight_Headlight_AlbedoTransparency", "", "", "", "512" },
        new[] { "Glass", "", "", "", "", "" },
        new[] { "PanelGlass", "", "", "", "", "" },
    };

    static Texture2D JeepTexture(string name, int maxSize, bool normal, bool linear)
    {
        if (name == "") return null;
        string path = WillysDir + "textures/" + name + ".png";
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        if (ti.maxTextureSize != maxSize || (normal && ti.textureType != TextureImporterType.NormalMap) || ti.sRGBTexture == linear)
        {
            ti.maxTextureSize = maxSize;
            if (normal) ti.textureType = TextureImporterType.NormalMap; else ti.sRGBTexture = !linear;
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static GameObject BuildJeepPrefab()
    {
        string fbx = JeepDir + "Jeep_Willys.fbx", matDir = WillysDir + "Materials";
        if (!AssetDatabase.IsValidFolder(matDir)) AssetDatabase.CreateFolder(WillysDir.TrimEnd('/'), "Materials");
        var mi = (ModelImporter)AssetImporter.GetAtPath(fbx);
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        foreach (var e in JeepMaterials)
        {
            string path = matDir + "/" + e[0] + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat) { mat = new Material(lit); AssetDatabase.CreateAsset(mat, path); }
            int size = e[5] == "" ? 0 : int.Parse(e[5]);
            mat.SetTexture("_BaseMap", JeepTexture(e[1], size, false, false));
            var n = JeepTexture(e[2], size, true, true);
            mat.SetTexture("_BumpMap", n);
            if (n) mat.EnableKeyword("_NORMALMAP");
            var ao = JeepTexture(e[3], size, false, true);
            mat.SetTexture("_OcclusionMap", ao);
            if (ao) mat.EnableKeyword("_OCCLUSIONMAP");
            var ms = JeepTexture(e[4], size, false, true);
            mat.SetTexture("_MetallicGlossMap", ms);
            if (ms) { mat.EnableKeyword("_METALLICSPECGLOSSMAP"); mat.SetFloat("_Smoothness", 1f); }
            else { mat.SetFloat("_Metallic", 0.1f); mat.SetFloat("_Smoothness", 0.35f); }
            if (e[0].EndsWith("Glass"))
            {
                // transparent surface: URP Lit with alpha blending
                mat.SetFloat("_Surface", 1f); mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); mat.SetFloat("_ZWrite", 0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)RenderQueue.Transparent;
                mat.SetColor("_BaseColor", new Color(0.55f, 0.6f, 0.6f, 0.25f));
                mat.SetFloat("_Smoothness", 0.9f);
            }
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), e[0]), mat);
        }
        mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        mi.isReadable = false; mi.importAnimation = false; mi.animationType = ModelImporterAnimationType.None;
        mi.importBlendShapes = false; mi.importCameras = false; mi.importLights = false;
        mi.importNormals = ModelImporterNormals.Import;
        mi.SaveAndReimport();

        var root = new GameObject("Jeep");
        var model = new GameObject("Model"); // wrapper: the FBX instance keeps its own import transform
        model.transform.SetParent(root.transform, false);
        PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx), model.transform);
        var rs = model.GetComponentsInChildren<MeshRenderer>();
        Bounds Box() { var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds); return bb; }
        model.transform.localRotation = Quaternion.Euler(0, JeepModelYaw, 0);
        model.transform.localScale = Vector3.one * (JeepLength / Box().size.z);
        var b = Box(); // root is at the origin here, so world bounds are local
        model.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
        b = Box();
        // Lower body only: the player can't walk through the jeep (step offset 0.35 m), but the cab stays open,
        // so the interaction ray reaches the phone and camera on the seats.
        const float bodyTop = 0.6f;
        var box = root.AddComponent<BoxCollider>();
        box.center = new Vector3(b.center.x, bodyTop / 2f, b.center.z);
        box.size = new Vector3(b.size.x, bodyTop, b.size.z);
        var eye = new GameObject("SeatEye").transform;
        eye.SetParent(root.transform, false);
        eye.localPosition = SeatEyeLocal;
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, JeepDir + "Jeep.prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }

    // ---------- gameplay + look ----------
    static void MoveGameplay()
    {
        var player = GameObject.Find("PlayerMain");
        player.transform.SetPositionAndRotation(C + new Vector3(0, 0.3f, -152), Quaternion.identity); // beside the parked jeep: IntroDrive hands control back here

        var cam = player.GetComponentInChildren<Camera>();
        cam.farClipPlane = 260;
        cam.useOcclusionCulling = true;
        // Lamps only make sense at night; each one is also a per-pixel light on mobile.
        foreach (var l in cam.GetComponentsInChildren<Light>(true)) l.gameObject.SetActive(false);
    }

    static GameObject FindRootEvenIfInactive(string n)
    {
        foreach (var g in root.gameObject.scene.GetRootGameObjects()) if (g.name == n) return g;
        return null;
    }

    static Material MatAsset(string path, System.Func<Material> create)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = create(); AssetDatabase.CreateAsset(m, path); }
        return m;
    }

    // Layers read smoothness from albedo alpha by default, and the baked tiles have alpha 1: that made the terrain glossy.
    static void Matte(TerrainLayer l)
    {
        l.smoothnessSource = TerrainLayerSmoothnessSource.Constant;
        l.smoothness = 0;
        l.metallic = 0;
        EditorUtility.SetDirty(l);
    }

    // Lighting, sky, fog, grading and terrain material only: touches no level objects, safe to re-run.
    [MenuItem("Tools/Kuldhara/Apply Look")]
    public static void SetLighting()
    {
        var sun = GameObject.Find("Directional Light").GetComponent<Light>();
        root = GameObject.Find("_Kuldhara_Level").transform;
        if (rng == null) rng = new System.Random(1337);

        // Cold moon: dim enough that the flashlight and zone lights carry the scene.
        sun.transform.rotation = Quaternion.Euler(38, 205, 0);
        sun.useColorTemperature = false;
        sun.color = new Color(0.58f, 0.63f, 0.78f);
        sun.intensity = 0.32f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.75f;
        RenderSettings.sun = sun;
        var fogColor = new Color(0.045f, 0.06f, 0.09f);
        var sky = MatAsset("Assets/_Kuldhara/Art/Environment/Sky/Kuldhara_Night_Sky.mat", () => new Material(Shader.Find("Kuldhara/NightSkyMobile")));
        sky.SetColor("_Horizon", fogColor);
        sky.SetVector("_MoonDir", -sun.transform.forward);
        sky.SetFloat("_MoonSize", 0.0085f);
        sky.SetFloat("_StarAmount", 0.6f);
        EditorUtility.SetDirty(sky);
        RenderSettings.skybox = sky;

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.20f, 0.22f, 0.32f);
        RenderSettings.ambientEquatorColor = new Color(0.15f, 0.14f, 0.16f);
        RenderSettings.ambientGroundColor = new Color(0.07f, 0.06f, 0.06f);
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        RenderSettings.reflectionIntensity = 0.1f;
        RenderSettings.fog = false; // haze comes from the AmbientFX particles on the player
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.03f; // nothing past ~80m is visible, so the far clip can drop to 120m
        RenderSettings.fogColor = fogColor;
        DynamicGI.UpdateEnvironment();

        BuildZoneLights();

        var terrain = GameObject.Find("Kuldhara_Terrain").GetComponent<Terrain>();
        const string lit = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/TerrainLit.mat";
        var tm = MatAsset("Assets/_Kuldhara/Art/Environment/Terrain/Kuldhara_TerrainLit.mat", () => new Material(AssetDatabase.LoadAssetAtPath<Material>(lit)));
        for (int i = 0; i < 4; i++)
        {
            tm.SetFloat("_Smoothness" + i, 0);
            tm.SetFloat("_Metallic" + i, 0);
        }
        EditorUtility.SetDirty(tm);
        terrain.materialTemplate = tm;
        foreach (var l in terrain.terrainData.terrainLayers) Matte(l);

        var profile = GameObject.Find("Global Volume").GetComponent<Volume>().sharedProfile;
        if (profile.TryGet(out ColorAdjustments ca))
        {
            ca.postExposure.value = 0f;
            ca.contrast.value = 22f;
            ca.colorFilter.value = new Color(0.9f, 0.95f, 1f);
            ca.saturation.value = -30f;
        }
        if (profile.TryGet(out Vignette vg)) vg.intensity.value = 0.42f;
        // Bloom and tonemapping need HDR; nothing here is emissive, so they cost more than they give on mobile.
        if (profile.TryGet(out Bloom bl)) bl.active = false;
        if (profile.TryGet(out Tonemapping tn)) tn.active = false;
        if (!profile.TryGet(out ShadowsMidtonesHighlights smh)) smh = profile.Add<ShadowsMidtonesHighlights>();
        smh.active = true;
        smh.shadows.Override(new Vector4(0.86f, 0.94f, 1.1f, -0.02f)); // blue-black shadows
        smh.highlights.Override(new Vector4(1.02f, 1f, 0.96f, 0f));
        EditorUtility.SetDirty(profile);

        var rp = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
        rp.supportsHDR = false;
        rp.shadowDistance = 45;
        var rpSo = new SerializedObject(rp);
        rpSo.FindProperty("m_MainLightShadowmapResolution").intValue = 1024;
        rpSo.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(rp);

        var cam = GameObject.Find("MainCamera").GetComponent<UniversalAdditionalCameraData>();
        cam.renderPostProcessing = true;
        cam.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
        var camera = cam.GetComponent<Camera>();
        camera.farClipPlane = 120;
        camera.fieldOfView = 60; // 40 magnified the sky and made it feel close
        // The Flashlight light now lives on TorchRig in the scene, aligned to the hand-held model; don't re-pose it here.
        EditorSceneManager.MarkSceneDirty(sun.gameObject.scene);
    }

    // Green palms break the mood: same spots, dead trees.
    // Unshadowed and far apart, so at most a couple of these touch any one object.
    static void BuildZoneLights()
    {
        var old = root.Find("ZoneLights");
        if (old) Object.DestroyImmediate(old.gameObject);
        var p = Group("ZoneLights");
        var blood = new Color(0.95f, 0.1f, 0.07f);
        var sick = new Color(0.35f, 0.85f, 0.45f);
        var torch = new Color(1f, 0.5f, 0.18f);
        ZoneLight(p, "Gate_Torch", new Vector3(0, 6, -98), torch, 7f, 18, 5f);
        ZoneLight(p, "Square_Torch", new Vector3(SquareAt.x, 3.5f, SquareAt.y), torch, 4f, 16, 5f);
        ZoneLight(p, "Haveli_Blood", H(0, 7, 99), blood, 6f, 24, 1.2f);
        ZoneLight(p, "Temple_Blood", new Vector3(TempleAt.x, 4, TempleAt.y - 18), blood, 5f, 18, 1.5f);
        ZoneLight(p, "CursedWell_Sick", new Vector3(Cursed.x, 3, Cursed.y), sick, 5f, 20, 0.8f);
        ZoneLight(p, "Baori_Sick", new Vector3(Baori.x, -2, Baori.y), sick, 4f, 20, 0.8f);
    }

    static void ZoneLight(Transform p, string name, Vector3 at, Color c, float intensity, float range, float flicker)
    {
        var l = new GameObject(name).AddComponent<Light>();
        l.transform.SetParent(p, false);
        l.transform.localPosition = at;
        l.type = LightType.Point;
        l.color = c;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
        l.gameObject.AddComponent<LightFlicker>().speed = flicker;
    }

    static void SetStaticFlags()
    {
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            // Props stay out of static batching so their shared material can instance them.
            if (r.name.Contains("_LOD")) { GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.OccludeeStatic); continue; }
            var flags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic;
            if (r.bounds.size.magnitude > 5f) flags |= StaticEditorFlags.OccluderStatic;
            GameObjectUtility.SetStaticEditorFlags(r.gameObject, flags);
        }
        var terrain = root.GetComponentInChildren<Terrain>().gameObject;
        GameObjectUtility.SetStaticEditorFlags(terrain, StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
    }

    // Re-renders the minimap texture from above, matching MapUI's worldMin/worldSize.
    [MenuItem("Tools/Kuldhara/Bake Map Texture")]
    public static void BakeMap()
    {
        var go = new GameObject("MapBakeCam");
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 200;
        cam.nearClipPlane = 1;
        cam.farClipPlane = 300;
        cam.transform.SetPositionAndRotation(C + Vector3.up * 200, Quaternion.Euler(90, 0, 0));
        bool fog = RenderSettings.fog;
        RenderSettings.fog = false;
        float lodBias = QualitySettings.lodBias;
        QualitySettings.lodBias = 100; // keep cull-only LOD groups visible at map scale
        var rt = new RenderTexture(1024, 1024, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1024, 1024, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1024, 1024), 0, 0);
        tex.Apply();
        File.WriteAllBytes(MapPng, tex.EncodeToPNG());
        RenderTexture.active = null;
        cam.targetTexture = null;
        RenderSettings.fog = fog;
        QualitySettings.lodBias = lodBias;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(go);
        AssetDatabase.ImportAsset(MapPng);
    }

    [MenuItem("Tools/Kuldhara/Bake Occlusion")]
    public static void BakeOcclusion()
    {
        StaticOcclusionCulling.smallestOccluder = 6f;
        StaticOcclusionCulling.smallestHole = 0.5f;
        StaticOcclusionCulling.GenerateInBackground();
    }
}
