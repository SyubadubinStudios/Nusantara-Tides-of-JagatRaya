using System.Numerics;
using Nusantara.Core.Data;

namespace Nusantara.Core.World;

/// <summary>
/// Generates authentic Indonesian archipelago maps with guaranteed island strongholds,
/// navigable straits, shallow amphibious fords, volcanic calderas, terraced sawah, and mythic shrines.
/// </summary>
public static class ArchipelagoGenerator
{
    public static ArchipelagoMap Generate(int size, MapTheme theme, int seed, int playerCount = 2)
    {
        size = Math.Clamp(size, 64, 144);
        var map = new ArchipelagoMap(size, size, theme, seed);
        var rng = new Random(seed);

        float[,] height = new float[size, size];
        float[,] moisture = new float[size, size];

        // Multi-octave deterministic value noise
        float ox1 = (float)(rng.NextDouble() * 500.0);
        float oy1 = (float)(rng.NextDouble() * 500.0);
        float ox2 = (float)(rng.NextDouble() * 500.0);
        float oy2 = (float)(rng.NextDouble() * 500.0);

        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float nx = x / (float)size;
            float ny = y / (float)size;
            float n = 0.55f * ValueNoise(nx * 4.5f + ox1, ny * 4.5f + oy1)
                    + 0.30f * ValueNoise(nx * 9.5f + ox2, ny * 9.5f + oy2)
                    + 0.15f * ValueNoise(nx * 19f + ox1, ny * 19f + oy2);

            float m = 0.65f * ValueNoise(nx * 6f + ox2, ny * 6f + oy1)
                    + 0.35f * ValueNoise(nx * 13f + ox1, ny * 13f + oy2);

            // Shape according to archipelago theme
            float islandMask = ComputeThemeMask(nx, ny, theme);
            height[x, y] = Math.Clamp(n * 0.42f + islandMask * 0.68f, 0f, 1f);
            moisture[x, y] = m;
        }

        // Define guaranteed player island strongholds (2..4 corners)
        Vector2[] spawnNorms = playerCount <= 2
            ? [new(0.18f, 0.78f), new(0.82f, 0.22f)]
            : playerCount == 3
                ? [new(0.17f, 0.80f), new(0.82f, 0.20f), new(0.82f, 0.80f)]
                : [new(0.17f, 0.80f), new(0.82f, 0.20f), new(0.18f, 0.20f), new(0.82f, 0.80f)];

        foreach (var sn in spawnNorms)
        {
            int sx = (int)(sn.X * size);
            int sy = (int)(sn.Y * size);
            RaiseIsland(height, size, sx, sy, size * 0.17f, 0.72f);
            map.PlayerSpawns.Add(map.TileCenter(sx, sy));
        }

        // Raise a rich central Nusantara island (Borobudur / Bromo / Jagat Raya Rift Island)
        int cx = size / 2;
        int cy = size / 2;
        RaiseIsland(height, size, cx, cy, size * 0.15f, 0.74f);

        // Two flanking strategic islands for Shrines & Naval flanking
        RaiseIsland(height, size, (int)(size * 0.28f), (int)(size * 0.34f), size * 0.10f, 0.68f);
        RaiseIsland(height, size, (int)(size * 0.72f), (int)(size * 0.66f), size * 0.10f, 0.68f);

        // Carve guaranteed deep navigable sea/river channels tailored to each Archipelago & Expansion region!
        if (theme is MapTheme.SelatMalaka or MapTheme.LautSelatan or MapTheme.RajaAmpatKalimantan or MapTheme.SinggasanaJagatRaya or MapTheme.KepulauanMalukuRempah)
        {
            CarveChannel(height, size, new Vector2(size * 0.10f, size * 0.48f), new Vector2(size * 0.90f, size * 0.52f), 4.6f, 0.14f);
            CarveChannel(height, size, new Vector2(size * 0.48f, size * 0.08f), new Vector2(size * 0.52f, size * 0.92f), 4.2f, 0.14f);
        }
        else if (theme is MapTheme.SungaiMusiSriwijaya or MapTheme.SungaiMahakamBorneo)
        {
            // Wide curving tropical Borneo/Sumatra delta river branches!
            CarveChannel(height, size, new Vector2(size * 0.06f, size * 0.25f), new Vector2(size * 0.94f, size * 0.72f), 5.0f, 0.15f);
            CarveChannel(height, size, new Vector2(size * 0.20f, size * 0.90f), new Vector2(size * 0.80f, size * 0.12f), 4.0f, 0.16f);
        }
        else if (theme == MapTheme.DanauTobaLegenda)
        {
            // Iconic Lake Toba caldera ring surrounding Samosir sacred island in the center!
            for (int y = 2; y < size - 2; y++)
            for (int x = 2; x < size - 2; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy)) / (size * 0.5f);
                if (d is > 0.28f and < 0.58f)
                    height[x, y] = MathF.Min(height[x, y], 0.16f + MathF.Abs(d - 0.43f) * 0.45f);
            }
            RaiseIsland(height, size, cx, cy, size * 0.16f, 0.76f); // Samosir Island!
        }
        else
        {
            CarveChannel(height, size, new Vector2(size * 0.08f, size * 0.46f), new Vector2(size * 0.92f, size * 0.54f), 3.8f, 0.16f);
        }

        // Ensure every player base has a nearby coastal bay so Dermaga Nusantara can always be built
        foreach (var sp in map.PlayerSpawns)
        {
            var t = map.WorldToTile(sp);
            Vector2 towardCenter = Vector2.Normalize(new Vector2(cx - t.X, cy - t.Y));
            int bayX = Math.Clamp((int)(t.X + towardCenter.X * 14f), 5, size - 6);
            int bayY = Math.Clamp((int)(t.Y + towardCenter.Y * 14f), 5, size - 6);
            CarveBay(height, size, bayX, bayY, 5.2f);
        }

        // Carve shallow amphibious land bridges (fords) connecting islands so both land armies AND ships can clash!
        for (int i = 0; i < spawnNorms.Length; i++)
        {
            var s = spawnNorms[i] * size;
            BuildShallowFordBridge(height, size, s, new Vector2(cx, cy), 2.3f);
        }
        BuildShallowFordBridge(height, size, new Vector2(size * 0.28f, size * 0.34f), new Vector2(cx, cy), 2.1f);
        BuildShallowFordBridge(height, size, new Vector2(size * 0.72f, size * 0.66f), new Vector2(cx, cy), 2.1f);

        // Classify tiles
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float h = height[x, y];
            float m = moisture[x, y];
            byte variant = (byte)((x * 31 + y * 17 + seed) & 3);

            // Outer edge always deep ocean
            if (x <= 1 || y <= 1 || x >= size - 2 || y >= size - 2)
            {
                map.SetTile(x, y, TileKind.DeepOcean, 0, variant);
                continue;
            }

            TileKind kind;
            byte elev;
            if (h < 0.26f) { kind = TileKind.DeepOcean; elev = 0; }
            else if (h < 0.37f) { kind = TileKind.CoastalWater; elev = 0; }
            else if (h < 0.44f) { kind = TileKind.ShallowFord; elev = 1; }
            else if (h < 0.50f) { kind = TileKind.SandBeach; elev = 1; }
            else if (h > 0.87f)
            {
                kind = theme is MapTheme.KalderaBromo or MapTheme.SinggasanaJagatRaya ? TileKind.LavaRim : TileKind.VolcanicRock;
                elev = 3;
            }
            else if (h > 0.79f)
            {
                kind = TileKind.VolcanicRock;
                elev = 2;
            }
            else
            {
                if (theme is MapTheme.KalderaBromo or MapTheme.SinggasanaJagatRaya && h > 0.71f)
                    kind = TileKind.SacredStone;
                else if (m > 0.63f && h > 0.55f)
                    kind = TileKind.JungleForest;
                else if (m > 0.47f && m <= 0.56f && h < 0.65f)
                    kind = TileKind.RiceTerrace;
                else
                    kind = TileKind.GrassPlains;
                elev = 1;
            }
            map.SetTile(x, y, kind, elev, variant);
        }

        // Flatten clear building plateaus around player spawns & central shrine
        foreach (var sp in map.PlayerSpawns)
        {
            var pt = map.WorldToTile(sp);
            FlattenPlateau(map, pt.X, pt.Y, 7, TileKind.GrassPlains);
        }
        FlattenPlateau(map, cx, cy, 6, TileKind.SacredStone);

        // Place Territory Shrines
        Vector2[] shrineCoords =
        [
            map.TileCenter(cx, cy),
            map.TileCenter((int)(size * 0.28f), (int)(size * 0.34f)),
            map.TileCenter((int)(size * 0.72f), (int)(size * 0.66f)),
            map.TileCenter((int)(size * 0.50f), (int)(size * 0.19f)),
            map.TileCenter((int)(size * 0.50f), (int)(size * 0.81f))
        ];
        foreach (var sc in shrineCoords)
        {
            var st = map.WorldToTile(sc);
            FlattenPlateau(map, st.X, st.Y, 3, TileKind.SacredStone);
            map.ShrinePositions.Add(map.TileCenter(st.X, st.Y));
        }

        // Place Maritime Trade Buoys on open ocean for Sriwijaya Trade Galleys
        Vector2[] buoyCandidates =
        [
            map.TileCenter((int)(size * 0.16f), (int)(size * 0.48f)),
            map.TileCenter((int)(size * 0.84f), (int)(size * 0.52f)),
            map.TileCenter((int)(size * 0.48f), (int)(size * 0.12f)),
            map.TileCenter((int)(size * 0.52f), (int)(size * 0.88f))
        ];
        foreach (var bc in buoyCandidates)
        {
            var bt = map.WorldToTile(bc);
            if (!ArchipelagoMap.IsWater(map.GetTile(bt.X, bt.Y)))
                map.SetTile(bt.X, bt.Y, TileKind.CoastalWater, 0);
            map.TradeBuoys.Add(map.TileCenter(bt.X, bt.Y));
        }

        // Rift anchor points (central island + flanks)
        map.RiftAnchorPoints.Add(map.TileCenter(cx, cy));
        map.RiftAnchorPoints.Add(map.TileCenter((int)(size * 0.28f), (int)(size * 0.34f)));
        map.RiftAnchorPoints.Add(map.TileCenter((int)(size * 0.72f), (int)(size * 0.66f)));

        map.RebuildNavGrids();
        return map;
    }

    private static float ComputeThemeMask(float nx, float ny, MapTheme theme)
    {
        float dx = nx - 0.5f;
        float dy = ny - 0.5f;
        float distCenter = MathF.Sqrt(dx * dx + dy * dy);

        return theme switch
        {
            MapTheme.SelatMalaka => 0.48f - MathF.Abs(ny - 0.5f) * 0.35f + MathF.Sin(nx * MathF.PI * 2f) * 0.14f,
            MapTheme.LautSelatan => 0.52f - ny * 0.22f - distCenter * 0.35f,
            MapTheme.RajaAmpatKalimantan => 0.38f + 0.25f * MathF.Sin(nx * 9f) * MathF.Cos(ny * 9f),
            MapTheme.KalderaBromo => 0.68f - distCenter * 0.65f,
            MapTheme.SinggasanaJagatRaya => 0.58f - distCenter * 0.52f + 0.12f * MathF.Cos((nx + ny) * 10f),
            MapTheme.SungaiMusiSriwijaya => 0.54f - MathF.Abs(ny - 0.5f) * 0.30f + 0.14f * MathF.Sin(nx * 7f),
            MapTheme.SungaiMahakamBorneo => 0.64f - distCenter * 0.38f + 0.12f * MathF.Cos(nx * 8f - ny * 6f),
            MapTheme.KepulauanMalukuRempah => 0.34f + 0.28f * MathF.Sin(nx * 10f) * MathF.Cos(ny * 10f),
            MapTheme.DanauTobaLegenda => 0.72f - MathF.Abs(distCenter - 0.42f) * 0.15f,
            _ => 0.60f - distCenter * 0.55f
        };
    }

    private static void RaiseIsland(float[,] h, int size, int cx, int cy, float radius, float peak)
    {
        int r = (int)MathF.Ceiling(radius);
        for (int dy = -r; dy <= r; dy++)
        for (int dx = -r; dx <= r; dx++)
        {
            int x = cx + dx, y = cy + dy;
            if ((uint)x >= (uint)size || (uint)y >= (uint)size) continue;
            float d = MathF.Sqrt(dx * dx + dy * dy) / radius;
            if (d >= 1f) continue;
            float falloff = MathF.Cos(d * MathF.PI * 0.5f);
            float v = peak * falloff * falloff;
            if (v > h[x, y]) h[x, y] = MathF.Min(0.84f, h[x, y] * 0.35f + v * 0.75f);
        }
    }

    private static void CarveChannel(float[,] h, int size, Vector2 a, Vector2 b, float width, float depth)
    {
        Vector2 ab = b - a;
        float lenSq = MathF.Max(1f, ab.LengthSquared());
        Vector2 perp = Vector2.Normalize(new Vector2(-ab.Y, ab.X));
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            Vector2 p = new(x, y);
            float t = Math.Clamp(Vector2.Dot(p - a, ab) / lenSq, 0f, 1f);
            float meander = MathF.Sin(t * MathF.PI * 3.0f) * 3.6f + MathF.Cos(t * MathF.PI * 5.0f) * 1.6f;
            Vector2 curvePt = a + ab * t + perp * meander;
            float dist = Vector2.Distance(p, curvePt);
            if (dist < width)
            {
                float k = 1f - dist / width;
                h[x, y] = MathF.Min(h[x, y], depth + (1f - k) * 0.22f);
            }
        }
    }

    private static void CarveBay(float[,] h, int size, int cx, int cy, float radius)
    {
        int r = (int)MathF.Ceiling(radius);
        for (int dy = -r; dy <= r; dy++)
        for (int dx = -r; dx <= r; dx++)
        {
            int x = cx + dx, y = cy + dy;
            if ((uint)x >= (uint)size || (uint)y >= (uint)size) continue;
            float d = MathF.Sqrt(dx * dx + dy * dy) / radius;
            if (d < 1f) h[x, y] = MathF.Min(h[x, y], 0.22f + d * 0.24f);
        }
    }

    private static void BuildShallowFordBridge(float[,] h, int size, Vector2 a, Vector2 b, float halfWidth)
    {
        Vector2 ab = b - a;
        float lenSq = MathF.Max(1f, ab.LengthSquared());
        for (int y = 2; y < size - 2; y++)
        for (int x = 2; x < size - 2; x++)
        {
            Vector2 p = new(x, y);
            float t = Math.Clamp(Vector2.Dot(p - a, ab) / lenSq, 0f, 1f);
            float dist = Vector2.Distance(p, a + ab * t);
            if (dist <= halfWidth && h[x, y] < 0.41f)
            {
                h[x, y] = 0.405f; // ShallowFord: walkable by land AND navigable by coastal/amphibious units!
            }
        }
    }

    private static void FlattenPlateau(ArchipelagoMap map, int cx, int cy, int radius, TileKind kind)
    {
        for (int dy = -radius; dy <= radius; dy++)
        for (int dx = -radius; dx <= radius; dx++)
        {
            if (dx * dx + dy * dy > radius * radius) continue;
            int x = cx + dx, y = cy + dy;
            if (!map.InBounds(x, y)) continue;
            map.SetTile(x, y, kind, 1, (byte)((x + y) & 3));
        }
    }

    private static float ValueNoise(float x, float y)
    {
        int ix = (int)MathF.Floor(x);
        int iy = (int)MathF.Floor(y);
        float fx = x - ix;
        float fy = y - iy;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);

        float a = Hash(ix, iy);
        float b = Hash(ix + 1, iy);
        float c = Hash(ix, iy + 1);
        float d = Hash(ix + 1, iy + 1);
        return (a * (1f - fx) + b * fx) * (1f - fy) + (c * (1f - fx) + d * fx) * fy;
    }

    private static float Hash(int x, int y)
    {
        unchecked
        {
            uint n = (uint)(x * 374761393 + y * 668265263);
            n = (n ^ (n >> 13)) * 1274126177u;
            return ((n ^ (n >> 16)) & 0xFFFFu) / 65535f;
        }
    }
}
