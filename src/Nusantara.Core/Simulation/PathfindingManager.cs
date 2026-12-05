using System.Numerics;
using Blitz.Net.AI.Navigation;
using Blitz.Net.Navigation;
using Nusantara.Core.Data;
using Nusantara.Core.World;

namespace Nusantara.Core.Simulation;

/// <summary>
/// Time-sliced dual-domain (Land & Sea) A* pathfinding coordinator powered by Blitz.Net.AI.
/// Guarantees bounded per-tick CPU time even when 1,000 units receive group orders simultaneously.
/// </summary>
public sealed class PathfindingManager
{
    private readonly AStarPathfinder _astar = new();
    private readonly List<GridPoint> _scratchGridPath = new(128);
    private readonly Queue<int> _pendingUnitIndices = new(512);
    private readonly HashSet<int> _enqueued = new(512);

    /// <summary>Maximum full A* solves executed per fixed simulation tick.</summary>
    public int MaxSolvesPerTick { get; set; } = 16;

    public void RequestPath(int unitIndex, Unit unit)
    {
        unit.NeedsPath = true;
        if (_enqueued.Add(unitIndex))
            _pendingUnitIndices.Enqueue(unitIndex);
    }

    public void ProcessBudget(ArchipelagoMap map, List<Unit> units)
    {
        int solved = 0;
        while (solved < MaxSolvesPerTick && _pendingUnitIndices.Count > 0)
        {
            int idx = _pendingUnitIndices.Dequeue();
            _enqueued.Remove(idx);
            if ((uint)idx >= (uint)units.Count) continue;

            var u = units[idx];
            if (!u.Alive || !u.NeedsPath) continue;
            u.NeedsPath = false;

            ComputeUnitPath(map, u);
            solved++;
        }
    }

    public void ComputeUnitPath(ArchipelagoMap map, Unit u)
    {
        u.Waypoints.Clear();
        u.WaypointIndex = 0;

        var domain = u.Def.Domain;
        Vector2 dest = map.ClampWorld(u.TargetPos);

        // Air units fly straight over islands and oceans!
        if (domain == UnitDomain.Air)
        {
            u.Waypoints.Add(dest);
            return;
        }

        // Amphibious units walk straight if open or prefer fast straight-line steering across water & land
        if (domain == UnitDomain.Amphibious)
        {
            var tDest = map.WorldToTile(dest);
            if (!map.IsDomainWalkable(tDest.X, tDest.Y, UnitDomain.Amphibious))
                dest = map.FindNearestWalkable(dest, UnitDomain.Amphibious);
            u.Waypoints.Add(dest);
            return;
        }

        var grid = domain == UnitDomain.Naval ? map.SeaNav : map.LandNav;
        var start = map.WorldToTile(u.Position);
        var goal = map.WorldToTile(dest);

        if (!grid.IsWalkable(start))
            start = map.WorldToTile(map.FindNearestWalkable(u.Position, domain, 8));
        if (!grid.IsWalkable(goal))
        {
            dest = map.FindNearestWalkable(dest, domain, 12);
            goal = map.WorldToTile(dest);
        }

        if (start == goal)
        {
            u.Waypoints.Add(dest);
            return;
        }

        // Fast-path straight-line check (skips A* completely when line of sight is clear!)
        if (PathSmoother.HasLineOfSight(grid, start, goal))
        {
            u.Waypoints.Add(dest);
            return;
        }

        _scratchGridPath.Clear();
        if (_astar.FindPath(grid, start, goal, _scratchGridPath, GridConnectivity.Eight) && _scratchGridPath.Count > 0)
        {
            // Light waypoint thinning via line-of-sight string pulling
            int anchor = 0;
            int total = _scratchGridPath.Count;
            while (anchor < total - 1)
            {
                int farthest = Math.Min(total - 1, anchor + 1);
                for (int probe = Math.Min(total - 1, anchor + 14); probe > anchor + 1; probe--)
                {
                    if (PathSmoother.HasLineOfSight(grid, _scratchGridPath[anchor], _scratchGridPath[probe]))
                    {
                        farthest = probe;
                        break;
                    }
                }
                if (farthest == total - 1)
                    u.Waypoints.Add(dest);
                else
                    u.Waypoints.Add(map.TileCenter(_scratchGridPath[farthest].X, _scratchGridPath[farthest].Y));
                anchor = farthest;
            }
        }
        else
        {
            // Graceful fallback towards goal shoreline
            u.Waypoints.Add(dest);
        }
    }

    public void Clear()
    {
        _pendingUnitIndices.Clear();
        _enqueued.Clear();
    }
}
