using System.Collections.Generic;
using Pathfinding;
using UnityEngine;

// One per level. Lays a grid of cells over the level, marks each cell walkable or blocked,
// and finds routes with the A* search from the AI demos (PathSolver.RunAStar on a Grid2D).
//
// A cell is blocked if a circle the size of a guard (plus a little room) placed at its centre
// would touch a wall or a closed door. So any walkable cell is a spot where a guard fits,
// and a route made of walkable cells keeps the guard off the walls.
//
// Guards call FindPath(from, to) and get a list of world points to walk, or null if there is no route.
public class GridPathfinder : MonoBehaviour
{
    public static GridPathfinder Instance { get; private set; }

    [Header("Grid")]
    [SerializeField] float cellSize = 0.5f;                 // world units between cell centres
    [SerializeField] Vector2 boundsCenter;                  // the area the grid covers
    [SerializeField] Vector2 boundsSize;                    // leave at 0,0 to fit it to the walls when the level loads

    [Header("Obstacles")]
    // only static colliders on these layers count, so guards, crates and the player never block a cell.
    // Default is included because some levels keep their wall tilemap (and every door blocker) on it.
    [SerializeField] LayerMask obstacleMask = (1 << 0) | (1 << 8) | (1 << 11) | (1 << 12);   // Default, Walls, Obstruction, Desk
    [SerializeField] float clearanceRadius = 0.6f;          // a bit more than half the guard's width, keeps routes off wall edges
    [SerializeField] Collider2D[] extraDoorBlockers = new Collider2D[0];   // blockers of doors that aren't a CodeLockedDoor or PuzzleDoor

    [Header("Debug")]
    [SerializeField] bool drawBounds = true;
    [SerializeField] bool drawCells = false;                // walkable cells green, blocked cells red (Scene view only)
    [SerializeField] bool drawGuardPaths = true;            // each guard draws its route, target and resolved goal
    [SerializeField] bool logSearches = false;              // one line per search: cells explored and route length
    [SerializeField] Transform debugTarget;                 // in Play mode, right-click this component > Send Guards To Debug Target

    public bool DrawGuardPaths => drawGuardPaths;
    public float CellSize => cellSize;

    // goes up by one every time a door opens or closes, so a guard knows its route may be out of date
    public int Version { get; private set; }

    Grid2D grid;
    Vector2 origin;   // world position of cell (0,0)'s centre
    ContactFilter2D wallFilter;
    readonly List<Collider2D> hits = new List<Collider2D>();

    // closed doors are solid colliders on the Default layer, so they are tracked here instead of by layer
    class Door
    {
        public Collider2D blocker;
        public Bounds bounds;   // remembered while enabled, a disabled collider reports empty bounds
        public bool closed;
    }
    readonly List<Door> doors = new List<Door>();

    void Awake()
    {
        if (Instance != null && Instance != this)
            Debug.LogWarning("GridPathfinder: there is more than one in this scene, only the newest is used.", this);
        Instance = this;
        SetUpFilter();
    }

    void SetUpFilter()
    {
        wallFilter = new ContactFilter2D();
        wallFilter.useLayerMask = true;
        wallFilter.layerMask = obstacleMask;
        wallFilter.useTriggers = false;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // built in Start so the tilemap colliders have their shapes
    void Start()
    {
        if (boundsSize.x <= 0f || boundsSize.y <= 0f) FitBoundsToWalls();
        Rebuild();
    }

    // a door that opens or closes only changes the cells around it
    void Update()
    {
        foreach (Door d in doors)
        {
            bool closed = IsClosed(d.blocker);
            if (closed == d.closed) continue;

            d.closed = closed;
            if (closed) d.bounds = d.blocker.bounds;
            RebuildArea(d.bounds);
            Version++;
            string doorName = d.blocker != null && d.blocker.transform.parent != null ? d.blocker.transform.parent.name : "a door";
            Debug.Log("GridPathfinder: " + doorName + (closed ? " closed" : " opened") + ", grid updated");
        }
    }

    // ---- building the grid ----

    // also works from the component's menu in Edit mode, to preview the cells with Draw Cells ticked
    [ContextMenu("Rebuild")]
    public void Rebuild()
    {
        if (cellSize <= 0.05f) cellSize = 0.05f;
        SetUpFilter();
        FindDoors();

        int width = Mathf.Max(1, Mathf.CeilToInt(boundsSize.x / cellSize));
        int height = Mathf.Max(1, Mathf.CeilToInt(boundsSize.y / cellSize));
        origin = boundsCenter - boundsSize / 2f + Vector2.one * (cellSize / 2f);
        grid = new Grid2D(width, height);

        float startTime = Time.realtimeSinceStartup;
        int walkable = 0;
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                bool free = !CellBlocked(CellToWorld(x, y));
                grid.SetWalkable(x, y, free);
                if (free) walkable++;
            }

        float ms = (Time.realtimeSinceStartup - startTime) * 1000f;
        Debug.Log($"GridPathfinder: built a {width}x{height} grid ({walkable} walkable cells) in {ms:0} ms");
    }

    // re-checks only the cells that touch an area, used when a door changes
    public void RebuildArea(Bounds area)
    {
        if (grid == null) return;

        area.Expand(2f * (clearanceRadius + cellSize));
        Vector2Int min = WorldToCell(area.min);
        Vector2Int max = WorldToCell(area.max);

        for (int y = Mathf.Max(0, min.y); y <= Mathf.Min(grid.Height - 1, max.y); y++)
            for (int x = Mathf.Max(0, min.x); x <= Mathf.Min(grid.Width - 1, max.x); x++)
                grid.SetWalkable(x, y, !CellBlocked(CellToWorld(x, y)));
    }

    // walls, desks and door blockers have no Rigidbody2D (or a Static one). Guards, crates and the player move, so they don't count.
    static bool IsStatic(Collider2D c) => c.attachedRigidbody == null || c.attachedRigidbody.bodyType == RigidbodyType2D.Static;

    bool CellBlocked(Vector2 centre)
    {
        int count = Physics2D.OverlapCircle(centre, clearanceRadius, wallFilter, hits);
        for (int i = 0; i < count; i++)
            if (IsStatic(hits[i])) return true;

        foreach (Door d in doors)
        {
            if (!d.closed) continue;
            Bounds b = d.bounds;
            b.Expand(2f * clearanceRadius);
            if (b.Contains(new Vector3(centre.x, centre.y, b.center.z))) return true;
        }
        return false;
    }

    void FindDoors()
    {
        doors.Clear();
        foreach (CodeLockedDoor door in FindObjectsByType<CodeLockedDoor>(FindObjectsSortMode.None)) AddDoor(door.Blocker);
        foreach (PuzzleDoor door in FindObjectsByType<PuzzleDoor>(FindObjectsSortMode.None)) AddDoor(door.Blocker);
        foreach (Collider2D blocker in extraDoorBlockers) AddDoor(blocker);
    }

    void AddDoor(Collider2D blocker)
    {
        if (blocker == null || blocker.isTrigger) return;
        foreach (Door d in doors) if (d.blocker == blocker) return;

        doors.Add(new Door { blocker = blocker, bounds = blocker.bounds, closed = IsClosed(blocker) });
    }

    static bool IsClosed(Collider2D blocker) => blocker != null && blocker.enabled && blocker.gameObject.activeInHierarchy;

    // makes the grid cover every wall collider in the level
    [ContextMenu("Fit Bounds To Walls")]
    void FitBoundsToWalls()
    {
        bool any = false;
        Bounds all = new Bounds();
        foreach (Collider2D c in FindObjectsByType<Collider2D>(FindObjectsSortMode.None))
        {
            if (c.isTrigger || !c.enabled || !IsStatic(c) || (obstacleMask.value & (1 << c.gameObject.layer)) == 0) continue;
            if (!any) { all = c.bounds; any = true; }
            else all.Encapsulate(c.bounds);
        }

        if (!any) { Debug.LogWarning("GridPathfinder: no colliders on the obstacle layers, set the bounds by hand.", this); return; }
        boundsCenter = all.center;
        boundsSize = (Vector2)all.size + Vector2.one * 2f * cellSize;   // a cell of margin on every side
    }

    // ---- searching ----

    // a list of world points from 'from' to 'to', not including 'from'. null if there is no route.
    // if 'to' is inside a wall (a breaker on a wall, say), the route ends at the nearest walkable spot on the same side of that wall.
    public List<Vector2> FindPath(Vector2 from, Vector2 to)
    {
        if (grid == null) return null;

        // the guard can stand closer to a wall than the clearance allows, so start from the nearest free cell it can reach
        if (!NearestWalkable(from, 0f, out Vector2Int start)) return null;
        // the target may be against a wall: accept a cell that sees it, except through the wall it is on
        if (!NearestWalkable(to, clearanceRadius + cellSize, out Vector2Int goal)) return null;

        SearchResult result = PathSolver.RunAStar(grid, start, goal);
        if (logSearches)
            Debug.Log($"GridPathfinder: A* explored {result.NodesExpanded} cells, " + (result.Found ? $"route of {result.Path.Count} cells" : "no route"));
        if (!result.Found) return null;

        var cells = new List<Vector2>(result.Path.Count);
        foreach (Vector2Int c in result.Path) cells.Add(CellToWorld(c.x, c.y));
        return Smooth(cells);
    }

    // the grid route steps from cell to cell. Keep only the corners: skip any point the guard can walk straight past
    // without leaving the walkable cells.
    List<Vector2> Smooth(List<Vector2> cells)
    {
        var points = new List<Vector2>();
        if (cells.Count == 1) { points.Add(cells[0]); return points; }

        int i = 0;
        while (i < cells.Count - 1)
        {
            int furthest = i + 1;
            while (furthest + 1 < cells.Count && LineWalkable(cells[i], cells[furthest + 1]))
                furthest++;
            points.Add(cells[furthest]);
            i = furthest;
        }
        return points;
    }

    // true if every point on the line is in a walkable cell
    public bool LineWalkable(Vector2 a, Vector2 b)
    {
        float length = Vector2.Distance(a, b);
        int steps = Mathf.CeilToInt(length / (cellSize * 0.25f));
        for (int s = 0; s <= steps; s++)
        {
            Vector2 p = Vector2.Lerp(a, b, steps == 0 ? 0f : (float)s / steps);
            Vector2Int c = WorldToCell(p);
            if (!grid.IsWalkable(c.x, c.y)) return false;
        }
        return true;
    }

    // true if the line passes through a closed door (doors aren't on the Walls layer, so a wall raycast misses them)
    public bool CrossesClosedDoor(Vector2 a, Vector2 b, float radius)
    {
        Vector2 dir = b - a;
        float length = dir.magnitude;
        foreach (Door d in doors)
        {
            if (!d.closed) continue;
            Bounds box = d.bounds;
            Vector3 a3 = new Vector3(a.x, a.y, box.center.z);
            // a guard standing right beside the door is already inside the padded box, so test the door itself then
            Bounds padded = box;
            padded.Expand(2f * radius);
            if (!padded.Contains(a3)) box = padded;

            if (box.Contains(a3)) return true;
            if (length > 0.0001f && box.IntersectRay(new Ray(a3, dir / length), out float hit) && hit <= length) return true;
        }
        return false;
    }

    // the walkable cell nearest to 'point' that has a clear line to it, searching outwards ring by ring.
    // wallTolerance lets the line end in a wall that is right at the point (the wall a breaker hangs on),
    // but never cross one on the way, so the cell can't be on the far side of a wall.
    bool NearestWalkable(Vector2 point, float wallTolerance, out Vector2Int found)
    {
        Vector2Int centre = WorldToCell(point);
        int maxRing = Mathf.CeilToInt(3f / cellSize);   // look up to about 3 units away

        for (int ring = 0; ring <= maxRing; ring++)
        {
            bool have = false;
            float best = float.MaxValue;
            found = centre;

            for (int y = centre.y - ring; y <= centre.y + ring; y++)
                for (int x = centre.x - ring; x <= centre.x + ring; x++)
                {
                    if (Mathf.Max(Mathf.Abs(x - centre.x), Mathf.Abs(y - centre.y)) != ring) continue;   // the ring's edge only
                    if (!grid.IsWalkable(x, y)) continue;

                    Vector2 world = CellToWorld(x, y);
                    float dist = Vector2.Distance(world, point);
                    if (dist >= best || !CanSee(world, point, wallTolerance)) continue;

                    best = dist;
                    found = new Vector2Int(x, y);
                    have = true;
                }

            if (have) return true;
        }

        found = centre;
        return false;
    }

    bool CanSee(Vector2 from, Vector2 to, float wallTolerance)
    {
        float dist = Vector2.Distance(from, to);
        if (dist < 0.0001f) return true;
        if (CrossesClosedDoor(from, to, 0f)) return false;

        float wallAt = FirstStaticHit(from, to, 0f);
        return wallAt >= dist - wallTolerance;
    }

    // true if a circle of 'radius' can slide from a to b without touching a wall or a closed door.
    // GuardBrain uses it to check trail shortcuts, so they work whatever layer a level's walls are on.
    public bool SegmentClear(Vector2 a, Vector2 b, float radius)
    {
        if (CrossesClosedDoor(a, b, radius)) return false;
        return FirstStaticHit(a, b, radius) >= Vector2.Distance(a, b);
    }

    readonly List<RaycastHit2D> castHits = new List<RaycastHit2D>();

    // distance along a->b to the first static obstacle (radius 0 = a thin line), or infinity if there is none
    float FirstStaticHit(Vector2 a, Vector2 b, float radius)
    {
        Vector2 dir = b - a;
        float length = dir.magnitude;
        if (length < 0.0001f) return float.PositiveInfinity;

        int count = radius > 0f
            ? Physics2D.CircleCast(a, radius, dir / length, wallFilter, castHits, length)
            : Physics2D.Raycast(a, dir / length, wallFilter, castHits, length);

        float nearest = float.PositiveInfinity;
        for (int i = 0; i < count; i++)
            if (IsStatic(castHits[i].collider) && castHits[i].distance < nearest) nearest = castHits[i].distance;
        return nearest;
    }

    // ---- grid <-> world ----

    public Vector2 CellToWorld(int x, int y) => origin + new Vector2(x, y) * cellSize;

    public Vector2Int WorldToCell(Vector2 world)
    {
        Vector2 local = (world - origin) / cellSize;
        return new Vector2Int(Mathf.RoundToInt(local.x), Mathf.RoundToInt(local.y));
    }

    public bool IsWalkable(Vector2 world)
    {
        if (grid == null) return false;
        Vector2Int c = WorldToCell(world);
        return grid.IsWalkable(c.x, c.y);
    }

    // ---- debug ----

    // sends every guard to the debug target the same way a blackout does, to show off or test a route
    [ContextMenu("Send Guards To Debug Target")]
    void SendGuardsToDebugTarget()
    {
        if (!Application.isPlaying || debugTarget == null)
        {
            Debug.LogWarning("GridPathfinder: enter Play mode and assign a Debug Target first.", this);
            return;
        }
        foreach (GuardBrain g in FindObjectsByType<GuardBrain>(FindObjectsSortMode.None))
            g.Investigate(debugTarget.position, g.blackoutTimeout, true);
    }

    void OnDrawGizmos()
    {
        if (drawBounds)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(boundsCenter, boundsSize);
        }

        if (!drawCells || grid == null) return;

        Vector3 size = Vector3.one * cellSize * 0.8f;
        for (int y = 0; y < grid.Height; y++)
            for (int x = 0; x < grid.Width; x++)
            {
                Gizmos.color = grid.IsWalkable(x, y) ? new Color(0f, 1f, 0f, 0.25f) : new Color(1f, 0f, 0f, 0.35f);
                Gizmos.DrawCube(CellToWorld(x, y), size);
            }
    }
}
