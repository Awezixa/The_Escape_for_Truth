// Builds the level 3 "blackout" layout in TheTruthEscalates: new walls, and moves the documents, notes,
// doors, desks, cameras and guards. Run it from Tools > Level 3 > Build Blackout Layout with the scene open.
// Every change goes through Undo, so Edit > Undo reverts it. Safe to run again.
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public static class Level3Builder
{
    const string SceneName = "TheTruthEscalates";
    const float WallLength = 9.58f;     // the wall sprite is 0.87 x 9.58 units
    const float WallHalfThickness = 0.435f;
    const float MaxPiece = 9.4f;

    struct Seg { public bool horizontal, outer; public float c, a, b;
        public Seg(bool h, float c, float a, float b, bool outer) { horizontal = h; this.c = c; this.a = a; this.b = b; this.outer = outer; } }
    struct Place { public string name; public Vector2 pos; public float? rotZ;
        public Place(string n, float x, float y, float? r) { name = n; pos = new Vector2(x, y); rotZ = r; } }

    // horizontal: c = y, a..b = x range. vertical: c = x, a..b = y range. Door gaps are already cut out.
    static readonly Seg[] Walls = {
        new Seg(true, -37.5f, -37.5f, 37.5f, true),
        new Seg(true, 37.5f, -37.5f, 37.5f, true),
        new Seg(true, 22.0f, -37.5f, -21.0f, false),
        new Seg(true, 22.0f, -16.0f, -2.5f, false),
        new Seg(true, 22.0f, 2.5f, 16.0f, false),
        new Seg(true, 22.0f, 21.0f, 37.5f, false),
        new Seg(true, 6.0f, -37.5f, -21.0f, false),
        new Seg(true, 6.0f, -16.0f, -13.0f, false),
        new Seg(true, 4.0f, 24.0f, 37.5f, false),
        new Seg(true, -12.0f, -37.5f, -27.5f, false),
        new Seg(true, -12.0f, -22.5f, -2.5f, false),
        new Seg(true, -12.0f, 2.5f, 22.5f, false),
        new Seg(true, -12.0f, 27.5f, 37.5f, false),
        new Seg(true, -22.0f, -37.5f, -27.5f, false),
        new Seg(true, -22.0f, -22.5f, -2.5f, false),
        new Seg(true, -22.0f, 2.5f, 15.0f, false),
        new Seg(true, -22.0f, 20.0f, 27.5f, false),
        new Seg(true, -22.0f, 32.5f, 37.5f, false),
        new Seg(true, -4.0f, -7.5f, -3.0f, false),
        new Seg(true, -4.0f, 3.0f, 7.5f, false),
        new Seg(true, 12.0f, -7.5f, -3.0f, false),
        new Seg(true, 12.0f, 3.0f, 7.5f, false),
        new Seg(false, -37.5f, -37.5f, 37.5f, true),
        new Seg(false, 37.5f, -37.5f, 37.5f, true),
        new Seg(false, -13.0f, 22.0f, 27.0f, false),
        new Seg(false, -13.0f, 32.0f, 37.5f, false),
        new Seg(false, -13.0f, -12.0f, -5.5f, false),
        new Seg(false, -13.0f, -0.5f, 22.0f, false),
        new Seg(false, -13.0f, -37.5f, -22.0f, false),
        new Seg(false, 13.0f, 22.0f, 27.0f, false),
        new Seg(false, 13.0f, 32.0f, 37.5f, false),
        new Seg(false, 13.0f, -12.0f, -5.5f, false),
        new Seg(false, 13.0f, -0.5f, 22.0f, false),
        new Seg(false, 13.0f, -37.5f, -22.0f, false),
        new Seg(false, -24.0f, 6.0f, 11.5f, false),
        new Seg(false, -24.0f, 16.5f, 22.0f, false),
        new Seg(false, 24.0f, 4.0f, 10.5f, false),
        new Seg(false, 24.0f, 15.5f, 22.0f, false),
        new Seg(false, 22.0f, -37.5f, -22.0f, false)
    };

    static readonly Place[] Places = {
        new Place("Player", 0.0f, 31.0f, null),
        new Place("Main Camera", 0.0f, 31.0f, null),
        new Place("ExitDoor", 7.0f, 35.5f, null),          // the lift, next to where the player spawns
        new Place("CodeLockedDoor", -25.0f, -22.0f, -90.0f),   // records vault (bottom-left), note in the E archive
        new Place("CodeLockedDoor (1)", 24.0f, 13.0f, 0.0f),
        new Place("CodeLockedDoor (2)", 30.0f, -22.0f, -90.0f),
        new Place("PhysicsDoor", 0.0f, -22.0f, -90.0f),
        new Place("CodeNote (1)", -34.0f, -8.0f, null),
        new Place("CodeNote", 34.0f, 19.0f, null),
        new Place("CodeNote (2)", 34.0f, 34.0f, null),
        new Place("Document", 0.0f, -33.0f, null),
        new Place("Document (1)", 31.0f, 8.0f, null),
        new Place("Document (2)", -25.0f, -31.0f, null),     // locked away in the records vault
        new Place("Document (3)", 20.0f, 34.0f, null),
        new Place("Desk (1)", -22.0f, 30.0f, null),        // room below it to stand at the desk, out of the SW camera
        new Place("Desk (2)", 0.0f, 4.0f, null),
        new Place("BreakRoom", -30.5f, 14.0f, null),
        new Place("MaintenanceRoom", 30.0f, -30.0f, null),
        new Place("PressurePlate", 8.0f, -17.0f, null),
        new Place("Trolley", 17.5f, -30.0f, null),
        new Place("Stapler", -6.0f, 16.0f, null),
        new Place("Guard", -10.0f, 18.0f, null)
    };

    // x, y, facing angle (0 = right, 90 = up)
    static readonly Vector3[] Cameras = {
        new Vector3(-12.3f, -11.3f, 45.0f),
        new Vector3(12.3f, -11.3f, 135.0f),
        new Vector3(12.3f, 21.3f, 225.0f),
        new Vector3(-36.8f, -17.0f, 0.0f),
        new Vector3(36.8f, -17.0f, 180.0f),
        new Vector3(0.0f, -36.8f, 90.0f),
        new Vector3(36.8f, -4.0f, 180.0f),
        new Vector3(25.0f, 36.8f, 270.0f),
        new Vector3(-36.8f, 30.0f, 0.0f)
    };

    static readonly Vector2[] HubPatrol = { new Vector2(-10.0f, 18.0f), new Vector2(0.0f, 18.0f), new Vector2(10.0f, 18.0f), new Vector2(10.0f, 5.0f), new Vector2(10.0f, -8.0f), new Vector2(0.0f, -8.0f), new Vector2(-10.0f, -8.0f), new Vector2(-10.0f, 5.0f) };
    static readonly Vector2[] CorridorPatrol = { new Vector2(-32.0f, -17.0f), new Vector2(-16.0f, -17.0f), new Vector2(0.0f, -17.0f), new Vector2(16.0f, -17.0f), new Vector2(32.0f, -17.0f), new Vector2(16.0f, -17.0f), new Vector2(0.0f, -17.0f), new Vector2(-16.0f, -17.0f) };
    static readonly Vector2 Guard2Start = new Vector2(-32.0f, -17.0f);
    static readonly Vector2 MaintenanceCentre = new Vector2(30.0f, -30.0f);
    const float MaintenanceSize = 14.6f;

    [MenuItem("Tools/Level 3/Build Blackout Layout")]
    static void Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != SceneName)
        {
            EditorUtility.DisplayDialog("Level 3 builder", "Open " + SceneName + " first.", "OK");
            return;
        }
        if (EditorApplication.isPlaying) { Debug.LogWarning("Level3Builder: leave Play mode first."); return; }

        Undo.SetCurrentGroupName("Build level 3 blackout layout");
        int group = Undo.GetCurrentGroup();

        List<Transform> all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToList();
        GameObject Find(string n)
        {
            Transform root = scene.GetRootGameObjects().Select(g => g.transform).FirstOrDefault(t => t.name == n);
            return root ? root.gameObject : all.FirstOrDefault(t => t.name == n)?.gameObject;
        }

        BuildWalls(Find("Level1WallLayer"), Find("Level2WallLayer"));

        foreach (Place p in Places)
        {
            GameObject go = Find(p.name);
            if (!go) { Debug.LogWarning("Level3Builder: no object called " + p.name); continue; }
            Move(go.transform, p.pos, p.rotZ);
        }

        SetUpMaintenanceRoom(Find("MaintenanceRoom"));
        SetUpPuzzleDoor(Find("PhysicsDoor"), Find("PressurePlate"));
        SetUpCameras(scene);
        SetUpGuards(scene, Find("Guard"), Find("NODES"), Find);

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Level3Builder: layout built. Save the scene to keep it.");
    }

    static void Move(Transform t, Vector2 pos, float? rotZ)
    {
        Undo.RecordObject(t, "Move " + t.name);
        t.position = new Vector3(pos.x, pos.y, t.position.z);
        if (rotZ.HasValue) t.rotation = Quaternion.Euler(0f, 0f, rotZ.Value);
    }

    static void BuildWalls(GameObject innerGo, GameObject outerGo)
    {
        Tilemap inner = innerGo ? innerGo.GetComponent<Tilemap>() : null;
        Tilemap outer = outerGo ? outerGo.GetComponent<Tilemap>() : null;
        if (!inner || !outer) { Debug.LogError("Level3Builder: wall tilemaps not found."); return; }

        TileBase tile = FirstTile(outer) ?? FirstTile(inner);
        if (!tile) { Debug.LogError("Level3Builder: no wall tile to paint with."); return; }

        // the inner tilemap was switched off in this scene; it is on the Walls layer, which guards can't see through
        if (!innerGo.activeSelf)
        {
            Undo.RecordObject(innerGo, "Enable inner walls");
            innerGo.SetActive(true);
        }

        Undo.RegisterCompleteObjectUndo(new Object[] { inner, outer }, "Rebuild walls");
        inner.ClearAllTiles();
        outer.ClearAllTiles();

        var usedInner = new HashSet<Vector3Int>();
        var usedOuter = new HashSet<Vector3Int>();
        foreach (Seg s in Walls)
        {
            Tilemap tm = s.outer ? outer : inner;   // inner walls sit on the Walls layer so guards can't see through them
            var used = s.outer ? usedOuter : usedInner;
            float start = s.a - WallHalfThickness, end = s.b + WallHalfThickness;
            float length = end - start;
            int pieces = Mathf.CeilToInt(length / MaxPiece);
            float pieceLength = length / pieces;
            for (int i = 0; i < pieces; i++)
            {
                float along = start + pieceLength * (i + 0.5f);
                Vector2 centre = s.horizontal ? new Vector2(along, s.c) : new Vector2(s.c, along);
                Paint(tm, tile, centre, s.horizontal, pieceLength, used);
            }
        }
        EditorUtility.SetDirty(inner);
        EditorUtility.SetDirty(outer);
    }

    static TileBase FirstTile(Tilemap tm)
    {
        foreach (Vector3Int p in tm.cellBounds.allPositionsWithin)
        {
            TileBase t = tm.GetTile(p);
            if (t) return t;
        }
        return null;
    }

    static void Paint(Tilemap tm, TileBase tile, Vector2 worldCentre, bool horizontal, float length, HashSet<Vector3Int> used)
    {
        Vector3 local = tm.transform.InverseTransformPoint(worldCentre);
        Vector3Int cell = new Vector3Int(Mathf.FloorToInt(local.x), Mathf.FloorToInt(local.y), 0);
        Vector3Int step = horizontal ? Vector3Int.right : Vector3Int.up;
        for (int k = 1; used.Contains(cell) && k < 10; k++)
            cell += (k % 2 == 1 ? 1 : -1) * k * step;   // nudge along the wall to a free cell
        used.Add(cell);

        Vector3 offset = local - new Vector3(cell.x + 0.5f, cell.y + 0.5f, 0f);
        tm.SetTile(cell, tile);
        tm.SetTileFlags(cell, TileFlags.None);
        tm.SetTransformMatrix(cell, Matrix4x4.TRS(offset, Quaternion.Euler(0f, 0f, horizontal ? 90f : 0f),
                                                  new Vector3(1f, length / WallLength, 1f)));
    }

    static void SetUpMaintenanceRoom(GameObject room)
    {
        if (!room) return;
        Move(room.transform, MaintenanceCentre, null);
        var box = room.GetComponent<BoxCollider2D>();
        if (box)
        {
            Undo.RecordObject(box, "Resize maintenance room");
            box.offset = Vector2.zero;
            box.size = new Vector2(MaintenanceSize, MaintenanceSize);
        }
        foreach (Transform child in room.transform)
        {
            Undo.RecordObject(child, "Place " + child.name);
            if (child.name == "Square")
            {
                child.localPosition = new Vector3(0f, 0f, child.localPosition.z);
                child.localScale = new Vector3(MaintenanceSize, MaintenanceSize, 1f);
            }
            else if (child.GetComponent<CircuitBreaker>())
                child.position = new Vector3(MaintenanceCentre.x, MaintenanceCentre.y - MaintenanceSize / 2f + 1.5f, child.position.z);   // against the back wall
        }
    }

    // the door existed but had no plate, blocker or sprite assigned, so it could never open
    static void SetUpPuzzleDoor(GameObject doorGo, GameObject plateGo)
    {
        if (!doorGo || !plateGo) return;
        var door = doorGo.GetComponent<PuzzleDoor>();
        var plate = plateGo.GetComponent<PressurePlate>();
        if (!door || !plate) return;
        Transform blocker = doorGo.transform.Find("DoorBlocker");
        var so = new SerializedObject(door);
        var plates = so.FindProperty("plates");
        plates.arraySize = 1;
        plates.GetArrayElementAtIndex(0).objectReferenceValue = plate;
        if (blocker)
        {
            so.FindProperty("doorBlocker").objectReferenceValue = blocker.GetComponent<Collider2D>();
            so.FindProperty("doorSprite").objectReferenceValue = blocker.GetComponent<SpriteRenderer>();
        }
        so.ApplyModifiedProperties();
    }

    static GameObject CopyPrefabInstance(GameObject original, string newName, Scene scene)
    {
        GameObject source = PrefabUtility.GetCorrespondingObjectFromSource(original);
        var copy = (GameObject)PrefabUtility.InstantiatePrefab(source, scene);
        PrefabUtility.SetPropertyModifications(copy, PrefabUtility.GetPropertyModifications(original));
        copy.name = newName;
        copy.transform.SetParent(original.transform.parent, false);
        Undo.RegisterCreatedObjectUndo(copy, "Create " + newName);
        return copy;
    }

    static void SetUpCameras(Scene scene)
    {
        List<GameObject> cams = Object.FindObjectsByType<CameraBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Select(c => PrefabUtility.GetOutermostPrefabInstanceRoot(c.gameObject) ?? c.gameObject)
            .Where(g => g.scene == scene).Distinct()
            .OrderBy(g => g.name == "CameraEntity (9)" ? 1 : 0).ThenBy(g => g.transform.GetSiblingIndex()).ToList();
        while (cams.Count < Cameras.Length)
            cams.Add(CopyPrefabInstance(cams[0], "CameraEntity (" + (cams.Count + 1) + ")", scene));
        for (int i = 0; i < Cameras.Length; i++)
            Move(cams[i].transform, new Vector2(Cameras[i].x, Cameras[i].y), Cameras[i].z);
    }

    static void SetUpGuards(Scene scene, GameObject guard, GameObject nodes, System.Func<string, GameObject> find)
    {
        if (!guard || !nodes) { Debug.LogWarning("Level3Builder: Guard or NODES missing."); return; }
        SetPath(nodes.transform, HubPatrol);

        GameObject nodes2 = find("NODES2");
        if (!nodes2)
        {
            nodes2 = Object.Instantiate(nodes, nodes.transform.parent);
            nodes2.name = "NODES2";
            Undo.RegisterCreatedObjectUndo(nodes2, "Create NODES2");
        }
        SetPath(nodes2.transform, CorridorPatrol);

        GameObject guard2 = find("Guard (2)") ?? CopyPrefabInstance(guard, "Guard (2)", scene);
        Move(guard2.transform, Guard2Start, null);
        var follow = guard2.GetComponentInChildren<WaypointFollow>(true);
        if (follow)
        {
            var so = new SerializedObject(follow);
            so.FindProperty("path").objectReferenceValue = nodes2.GetComponent<WaypointPath>();
            so.ApplyModifiedProperties();
        }
    }

    static void SetPath(Transform path, Vector2[] points)
    {
        for (int i = 0; i < path.childCount && i < points.Length; i++)
            Move(path.GetChild(i), points[i], null);
        if (path.childCount < points.Length)
            Debug.LogWarning("Level3Builder: " + path.name + " has fewer nodes than the patrol needs.");
    }
}
