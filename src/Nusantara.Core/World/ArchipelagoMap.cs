using System.Numerics;
using Blitz.Net.Navigation;
using Nusantara.Core.Data;

namespace Nusantara.Core.World;

/// <summary>
/// Tile-based Indonesian Archipelago map backing dual Land and Naval Blitz.Net NavGrids.
/// </summary>
public sealed class ArchipelagoMap
{
    public const int TileSize = 32;

    public int Width { get; }
    public int Height { get; }
    public MapTheme Theme { get; }
    public int Seed { get; }

    public TileKind[] Tiles { get; }
    public byte[] Elevation { get; }
    public byte[] Variant { get; }

    public NavGrid LandNav { get; }
    public NavGrid SeaNav { get; }

    public float WorldWidth => Width * TileSize;
    public float WorldHeight => Height * TileSize;

    public List<Vector2> PlayerSpawns { get; } = [];
    public List<Vector2> ShrinePositions { get; } = [];
    public List<Vector2> TradeBuoys { get; } = [];
    public List<Vector2> RiftAnchorPoints { get; } = [];

    public ArchipelagoMap(int width, int height, MapTheme theme, int seed)
    {
        Width = width;
        Height = height;
        Theme = theme;
        Seed = seed;
        Tiles = new TileKind[width * height];
        Elevation = new byte[width * height];
        Variant = new byte[width * height];
        LandNav = new NavGrid(width, height, 0) { CellSize = TileSize };
        SeaNav = new NavGrid(width, height, 0) { CellSize = TileSize };
    }

    public bool InBounds(int x, int y) => (uint)x < (uint)Width && (uint)y < (uint)Height;

    public TileKind GetTile(int x, int y) => InBounds(x, y) ? Tiles[y * Width + x] : TileKind.DeepOcean;

    public void SetTile(int x, int y, TileKind kind, byte elev = 1, byte variant = 0)
    {
        if (!InBounds(x, y)) return;
        int idx = y * Width + x;
        Tiles[idx] = kind;
        Elevation[idx] = elev;
        Variant[idx] = variant;
    }

    public static bool IsWater(TileKind t) => t is TileKind.DeepOcean or TileKind.CoastalWater;
    public static bool IsLandWalkable(TileKind t) => t is TileKind.ShallowFord or TileKind.SandBeach or TileKind.GrassPlains or TileKind.RiceTerrace or TileKind.JungleForest or TileKind.SacredStone;
    public static bool IsSeaNavigable(TileKind t) => t is TileKind.DeepOcean or TileKind.CoastalWater or TileKind.ShallowFord;
    public static bool IsBuildableLand(TileKind t) => t is TileKind.SandBeach or TileKind.GrassPlains or TileKind.RiceTerrace or TileKind.SacredStone;

    public void RebuildNavGrids()
    {
        for (int y = 0; y < Height; y++)
        for (int x = 0; x < Width; x++)
        {
            var t = Tiles[y * Width + x];
            byte landCost = t switch
            {
                TileKind.GrassPlains or TileKind.SandBeach or TileKind.SacredStone => 1,
                TileKind.RiceTerrace => 1,
                TileKind.JungleForest => 2,
                TileKind.ShallowFord => 2,
                _ => 0
            };
            byte seaCost = t switch
            {
                TileKind.DeepOcean => 1,
                TileKind.CoastalWater => 1,
                TileKind.ShallowFord => 2,
                _ => 0
            };
            LandNav.SetCost(x, y, landCost);
            SeaNav.SetCost(x, y, seaCost);
        }
    }

    public void SetBuildingFootprint(int tileX, int tileY, int size, bool blocked, bool isDock)
    {
        for (int dy = 0; dy < size; dy++)
        for (int dx = 0; dx < size; dx++)
        {
            int x = tileX + dx;
            int y = tileY + dy;
            if (!InBounds(x, y)) continue;
            if (blocked)
            {
                LandNav.SetCost(x, y, 0);
                if (!isDock) SeaNav.SetCost(x, y, 0);
            }
            else
            {
                var t = GetTile(x, y);
                LandNav.SetCost(x, y, IsLandWalkable(t) ? (byte)1 : (byte)0);
                SeaNav.SetCost(x, y, IsSeaNavigable(t) ? (byte)1 : (byte)0);
            }
        }
    }

    public bool CanPlaceBuilding(int tileX, int tileY, int size, bool requiresCoast)
    {
        if (tileX < 2 || tileY < 2 || tileX + size >= Width - 2 || tileY + size >= Height - 2)
            return false;

        bool touchesWater = false;
        bool touchesLand = false;

        for (int dy = 0; dy < size; dy++)
        for (int dx = 0; dx < size; dx++)
        {
            int x = tileX + dx;
            int y = tileY + dy;
            var t = GetTile(x, y);
            if (requiresCoast)
            {
                if (t is TileKind.VolcanicRock or TileKind.LavaRim) return false;
                if (IsWater(t) || t == TileKind.ShallowFord) touchesWater = true;
                if (IsBuildableLand(t) || t == TileKind.SandBeach) touchesLand = true;
            }
            else
            {
                if (!IsBuildableLand(t) || !LandNav.IsWalkable(x, y)) return false;
            }
        }

        if (!requiresCoast) return true;

        // Also check 1-tile ring for water adjacency if all tiles were sand
        if (!touchesWater)
        {
            for (int dy = -1; dy <= size; dy++)
            for (int dx = -1; dx <= size; dx++)
            {
                var t = GetTile(tileX + dx, tileY + dy);
                if (IsWater(t)) { touchesWater = true; break; }
            }
        }
        return touchesWater && touchesLand;
    }

    public Vector2 TileCenter(int tx, int ty) => new((tx + 0.5f) * TileSize, (ty + 0.5f) * TileSize);

    public GridPoint WorldToTile(Vector2 pos) =>
        new(Math.Clamp((int)(pos.X / TileSize), 0, Width - 1),
            Math.Clamp((int)(pos.Y / TileSize), 0, Height - 1));

    public Vector2 ClampWorld(Vector2 pos, float margin = 24f) =>
        new(Math.Clamp(pos.X, margin, WorldWidth - margin),
            Math.Clamp(pos.Y, margin, WorldHeight - margin));

    public Vector2 FindNearestWalkable(Vector2 pos, UnitDomain domain, int maxSearchRadius = 14)
    {
        var origin = WorldToTile(pos);
        if (IsDomainWalkable(origin.X, origin.Y, domain)) return TileCenter(origin.X, origin.Y);

        for (int r = 1; r <= maxSearchRadius; r++)
        {
            for (int dy = -r; dy <= r; dy++)
            for (int dx = -r; dx <= r; dx++)
            {
                if (Math.Abs(dx) != r && Math.Abs(dy) != r) continue;
                int x = origin.X + dx, y = origin.Y + dy;
                if (InBounds(x, y) && IsDomainWalkable(x, y, domain))
                    return TileCenter(x, y);
            }
        }
        return ClampWorld(pos);
    }

    public bool IsDomainWalkable(int tx, int ty, UnitDomain domain)
    {
        if (!InBounds(tx, ty)) return false;
        return domain switch
        {
            UnitDomain.Air => true,
            UnitDomain.Naval => SeaNav.IsWalkable(tx, ty),
            UnitDomain.Amphibious => LandNav.IsWalkable(tx, ty) || SeaNav.IsWalkable(tx, ty),
            _ => LandNav.IsWalkable(tx, ty)
        };
    }

    public Vector2? FindCoastalDockSpot(Vector2 nearWorld, int searchRadius = 26)
    {
        var origin = WorldToTile(nearWorld);
        Vector2? best = null;
        float bestDistSq = float.MaxValue;

        for (int dy = -searchRadius; dy <= searchRadius; dy++)
        for (int dx = -searchRadius; dx <= searchRadius; dx++)
        {
            int x = origin.X + dx;
            int y = origin.Y + dy;
            if (!CanPlaceBuilding(x, y, 3, true)) continue;
            var center = TileCenter(x + 1, y + 1);
            float d = Vector2.DistanceSquared(center, nearWorld);
            if (d < bestDistSq)
            {
                bestDistSq = d;
                best = new Vector2(x, y);
            }
        }
        return best;
    }
}
