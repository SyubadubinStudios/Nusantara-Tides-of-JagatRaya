using Blitz.Net.Graphics;
using Blitz.Net.Mathematics;
using Nusantara.Core.Data;

namespace Nusantara.Rendering;

/// <summary>
/// Pre-bakes painterly Warcraft II-inspired 32x32 pixel-art terrain textures,
/// 4 animated ocean frames, tropical jungle tree canopies, and coastline foam textures
/// into Blitz.Net Texture2D objects once at startup for maximum visual richness & 60+ FPS performance.
/// </summary>
public sealed class TerrainTileAtlas
{
    public const int TilePx = 32;

    // [TileKind, Variant (0..3)]
    private readonly Texture2D[,] _tiles = new Texture2D[10, 4];
    // Animated ocean frames [0=DeepOcean, 1=CoastalWater, 2=ShallowFord] x 4 animation frames
    private readonly Texture2D[,] _waterFrames = new Texture2D[3, 4];
    // Lush layered tropical rainforest canopy sprites (4 variants, 44x44 transparent)
    public Texture2D[] JungleCanopies { get; } = new Texture2D[4];
    // Warm soft shoreline transition overlays (N/S/E/W beach lip & white surf crest)
    public Texture2D SandEdgeHorizontal { get; }
    public Texture2D SandEdgeVertical { get; }
    public Texture2D SurfFoamHorizontal { get; }
    public Texture2D SurfFoamVertical { get; }
    public Texture2D GrassFringeHorizontal { get; }
    public Texture2D GrassFringeVertical { get; }

    public TerrainTileAtlas()
    {
        BuildWaterFrames();
        BuildLandTiles();
        BuildJungleCanopies();

        SandEdgeHorizontal = CreateShoreStrip(32, 10, new Color(212, 188, 134, 215), new Color(164, 142, 96, 110), horizontal: true);
        SandEdgeVertical = CreateShoreStrip(10, 32, new Color(212, 188, 134, 215), new Color(164, 142, 96, 110), horizontal: false);
        SurfFoamHorizontal = CreateSurfStrip(32, 7, horizontal: true);
        SurfFoamVertical = CreateSurfStrip(7, 32, horizontal: false);
        GrassFringeHorizontal = CreateFringeStrip(32, 8, new Color(76, 132, 56, 200), horizontal: true);
        GrassFringeVertical = CreateFringeStrip(8, 32, new Color(76, 132, 56, 200), horizontal: false);
    }

    public Texture2D GetTileTexture(TileKind kind, byte variant, int waterFrame)
    {
        return kind switch
        {
            TileKind.DeepOcean => _waterFrames[0, waterFrame & 3],
            TileKind.CoastalWater => _waterFrames[1, waterFrame & 3],
            TileKind.ShallowFord => _waterFrames[2, waterFrame & 3],
            _ => _tiles[(int)kind, variant & 3]
        };
    }

    private void BuildWaterFrames()
    {
        for (int f = 0; f < 4; f++)
        {
            float phase = f * (MathF.PI * 0.5f);
            _waterFrames[0, f] = BakeWater(new Color(14, 52, 88), new Color(24, 78, 122), new Color(84, 174, 212), phase, isShallow: false);
            _waterFrames[1, f] = BakeWater(new Color(22, 96, 126), new Color(36, 134, 152), new Color(136, 228, 224), phase + 0.7f, isShallow: false);
            _waterFrames[2, f] = BakeWater(new Color(52, 148, 144), new Color(88, 178, 162), new Color(196, 245, 228), phase + 1.3f, isShallow: true);
        }
    }

    private static Texture2D BakeWater(Color deep, Color mid, Color spec, float phase, bool isShallow)
    {
        var t = new Texture2D(TilePx, TilePx);
        for (int y = 0; y < TilePx; y++)
        for (int x = 0; x < TilePx; x++)
        {
            float u = x / (float)TilePx * MathF.PI * 2f;
            float v = y / (float)TilePx * MathF.PI * 2f;
            float w1 = MathF.Sin(u * 2f + phase + MathF.Sin(v) * 0.8f);
            float w2 = MathF.Cos(v * 2f - phase * 0.5f + u);
            float caustic = (w1 + w2) * 0.5f;

            Color c = Lerp(deep, mid, Math.Clamp(0.5f + caustic * 0.45f, 0f, 1f));
            if (caustic > 0.72f)
                c = Lerp(c, spec, (caustic - 0.72f) * 2.4f);
            if (isShallow && ((x * 13 + y * 29) & 31) == 0)
                c = Lerp(c, new Color(214, 198, 150), 0.35f); // underwater coral sand glint

            t.SetPixel(x, y, c);
        }
        return t;
    }

    private void BuildLandTiles()
    {
        for (int v = 0; v < 4; v++)
        {
            _tiles[(int)TileKind.SandBeach, v] = BakeSand(v);
            _tiles[(int)TileKind.GrassPlains, v] = BakeGrass(v);
            _tiles[(int)TileKind.RiceTerrace, v] = BakeRiceTerrace(v);
            _tiles[(int)TileKind.JungleForest, v] = BakeJungleFloor(v);
            _tiles[(int)TileKind.VolcanicRock, v] = BakeVolcanicRock(v);
            _tiles[(int)TileKind.SacredStone, v] = BakeSacredStone(v);
            _tiles[(int)TileKind.LavaRim, v] = BakeLavaRim(v);
        }
    }

    private static Texture2D BakeSand(int seed)
    {
        var t = new Texture2D(TilePx, TilePx);
        var rng = new Random(100 + seed * 37);
        for (int y = 0; y < TilePx; y++)
        for (int x = 0; x < TilePx; x++)
        {
            float wave = MathF.Sin((x + y * 0.45f) * 0.35f + seed) * 0.5f + 0.5f;
            float grain = (float)rng.NextDouble();
            Color c = Lerp(new Color(188, 166, 118), new Color(218, 196, 144), wave * 0.65f + grain * 0.35f);
            if (grain > 0.965f) c = new Color(242, 228, 186); // tiny seashell highlight
            else if (grain < 0.03f) c = new Color(148, 128, 88); // pebble
            t.SetPixel(x, y, c);
        }
        return t;
    }

    private static Texture2D BakeGrass(int seed)
    {
        var t = new Texture2D(TilePx, TilePx);
        var rng = new Random(200 + seed * 53);
        for (int y = 0; y < TilePx; y++)
        for (int x = 0; x < TilePx; x++)
        {
            float patch = MathF.Sin(x * 0.25f + seed * 1.4f) * MathF.Cos(y * 0.25f - seed) * 0.5f + 0.5f;
            float n = (float)rng.NextDouble();
            Color baseC = Lerp(new Color(56, 108, 46), new Color(96, 148, 62), patch * 0.6f + n * 0.4f);
            t.SetPixel(x, y, baseC);
        }
        // Hand-painted Warcraft II grass blade tufts & wildflowers
        for (int b = 0; b < 14; b++)
        {
            int bx = rng.Next(2, TilePx - 3);
            int by = rng.Next(3, TilePx - 2);
            t.SetPixel(bx, by, new Color(40, 82, 34));
            t.SetPixel(bx, by - 1, new Color(122, 174, 74));
            if (b < 2 && seed % 2 == 0)
                t.SetPixel(bx + 1, by - 2, seed == 0 ? new Color(246, 224, 108) : new Color(235, 240, 212)); // tiny Javanese blossoms
        }
        return t;
    }

    private static Texture2D BakeRiceTerrace(int seed)
    {
        var t = new Texture2D(TilePx, TilePx);
        var rng = new Random(300 + seed * 29);
        for (int y = 0; y < TilePx; y++)
        for (int x = 0; x < TilePx; x++)
        {
            // Curved Subak terrace bands with water sheen & golden-green rice stalks
            float curve = MathF.Sin(x * 0.22f + seed) * 1.6f;
            int band = (int)MathF.Floor((y + curve) / 8f);
            int inBand = ((int)MathF.Floor(y + curve) % 8 + 8) % 8;
            Color c;
            if (inBand == 0) c = new Color(68, 108, 42); // raised earthen bund shadow
            else if (inBand == 1) c = new Color(156, 184, 72); // sunlit ridge
            else if (inBand is 2 or 3) c = Lerp(new Color(98, 152, 92), new Color(132, 188, 144), (float)rng.NextDouble() * 0.5f); // irrigated water sheen
            else c = Lerp(new Color(124, 174, 56), new Color(178, 206, 74), ((x + band) & 1) * 0.5f + (float)rng.NextDouble() * 0.35f);
            t.SetPixel(x, y, c);
        }
        return t;
    }

    private static Texture2D BakeJungleFloor(int seed)
    {
        var t = new Texture2D(TilePx, TilePx);
        var rng = new Random(400 + seed * 41);
        for (int y = 0; y < TilePx; y++)
        for (int x = 0; x < TilePx; x++)
        {
            float n = (float)rng.NextDouble();
            Color c = Lerp(new Color(28, 66, 32), new Color(52, 98, 44), n);
            t.SetPixel(x, y, c);
        }
        return t;
    }

    private static Texture2D BakeVolcanicRock(int seed)
    {
        var t = new Texture2D(TilePx, TilePx);
        var rng = new Random(500 + seed * 67);
        for (int y = 0; y < TilePx; y++)
        for (int x = 0; x < TilePx; x++)
        {
            float ridge = MathF.Sin(x * 0.35f + y * 0.25f + seed) * 0.5f + 0.5f;
            float n = (float)rng.NextDouble();
            Color c = Lerp(new Color(46, 40, 38), new Color(98, 86, 80), ridge * 0.7f + n * 0.3f);
            // Oblique sunlit crag bevel
            if (x + y < 22 && ridge > 0.65f) c = Lerp(c, new Color(138, 122, 110), 0.45f);
            t.SetPixel(x, y, c);
        }
        return t;
    }

    private static Texture2D BakeSacredStone(int seed)
    {
        var t = new Texture2D(TilePx, TilePx);
        var rng = new Random(600 + seed * 73);
        for (int y = 0; y < TilePx; y++)
        for (int x = 0; x < TilePx; x++)
        {
            bool mortar = x == 0 || y == 0 || (y == 16) || (x == 16 && y < 16) || (x == 8 && y >= 16);
            bool highlight = x == 1 || y == 1 || (y == 17);
            float n = (float)rng.NextDouble();
            Color c = mortar
                ? new Color(58, 52, 46)
                : highlight
                    ? new Color(158, 146, 124)
                    : Lerp(new Color(108, 98, 84), new Color(134, 124, 106), n);
            if (!mortar && seed == 0 && x is >= 12 and <= 19 && y is >= 12 and <= 19 && ((x + y) & 1) == 0)
                c = Lerp(c, new Color(214, 174, 78), 0.35f); // weathered Majapahit gold relief
            t.SetPixel(x, y, c);
        }
        return t;
    }

    private static Texture2D BakeLavaRim(int seed)
    {
        var t = new Texture2D(TilePx, TilePx);
        var rng = new Random(700 + seed * 89);
        for (int y = 0; y < TilePx; y++)
        for (int x = 0; x < TilePx; x++)
        {
            float vein = MathF.Abs(MathF.Sin((x * 0.25f + MathF.Sin(y * 0.2f)) + seed));
            Color c = vein < 0.22f
                ? Lerp(new Color(255, 212, 72), new Color(235, 78, 18), vein / 0.22f)
                : Lerp(new Color(44, 24, 22), new Color(78, 42, 34), (float)rng.NextDouble());
            t.SetPixel(x, y, c);
        }
        return t;
    }

    private void BuildJungleCanopies()
    {
        for (int v = 0; v < 4; v++)
        {
            const int sz = 44;
            var t = new Texture2D(sz, sz);
            var rng = new Random(900 + v * 113);
            float cx = sz * 0.5f, cy = sz * 0.5f;

            // 5 overlapping leafy sub-crowns for lush Warcraft II forest silhouette
            (float ox, float oy, float r)[] lobes =
            [
                (0, 2, 16f), (-8, -4, 12f), (8, -3, 12f), (-5, 7, 11f), (6, 6, 11f)
            ];

            for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float bestD = 999f;
                int bestLobe = 0;
                for (int l = 0; l < lobes.Length; l++)
                {
                    float dx = x - (cx + lobes[l].ox);
                    float dy = y - (cy + lobes[l].oy);
                    float d = MathF.Sqrt(dx * dx + dy * dy) / lobes[l].r;
                    if (d < bestD) { bestD = d; bestLobe = l; }
                }
                if (bestD >= 1.0f) continue;

                // Directional top-left sunlight shading (classic Warcraft II top-down oblique lighting!)
                float light = Math.Clamp(0.65f - ((x - cx) * 0.025f + (y - cy) * 0.030f), 0f, 1f);
                float leafTex = (float)rng.NextDouble() * 0.25f + (bestLobe % 2 == 0 ? 0.08f : 0f);
                Color darkLeaf = v % 2 == 0 ? new Color(16, 56, 26) : new Color(20, 62, 28);
                Color brightLeaf = v == 3 ? new Color(118, 174, 58) : new Color(82, 152, 58);
                Color c = Lerp(darkLeaf, brightLeaf, Math.Clamp(light + leafTex - bestD * 0.35f, 0f, 1f));
                byte alpha = bestD > 0.88f ? (byte)((1f - bestD) / 0.12f * 255) : (byte)255;
                t.SetPixel(x, y, new Color(c.R, c.G, c.B, alpha));
            }
            JungleCanopies[v] = t;
        }
    }

    private static Texture2D CreateShoreStrip(int w, int h, Color edgeCol, Color fadeCol, bool horizontal)
    {
        var t = new Texture2D(w, h);
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float along = horizontal ? x / (float)w : y / (float)h;
            float across = horizontal ? y / (float)h : x / (float)w;
            float wobble = MathF.Sin(along * MathF.PI * 2f) * 0.18f;
            float d = Math.Clamp(across + wobble, 0f, 1f);
            float a = Math.Clamp(1f - d, 0f, 1f);
            Color c = Lerp(edgeCol, fadeCol, d);
            t.SetPixel(x, y, new Color(c.R, c.G, c.B, (byte)(c.A * a)));
        }
        return t;
    }

    private static Texture2D CreateSurfStrip(int w, int h, bool horizontal)
    {
        var t = new Texture2D(w, h);
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float along = horizontal ? x / (float)w : y / (float)h;
            float across = horizontal ? y / (float)h : x / (float)w;
            float crest = MathF.Abs(across - (0.45f + MathF.Sin(along * MathF.PI * 4f) * 0.18f));
            if (crest < 0.28f)
            {
                int a = (int)((1f - crest / 0.28f) * 195);
                t.SetPixel(x, y, new Color(224, 250, 248, a));
            }
        }
        return t;
    }

    private static Texture2D CreateFringeStrip(int w, int h, Color col, bool horizontal)
    {
        var t = new Texture2D(w, h);
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float along = horizontal ? x / (float)w : y / (float)h;
            float across = horizontal ? y / (float)h : x / (float)w;
            float tuft = 0.55f + 0.35f * MathF.Sin(along * MathF.PI * 6f);
            if (across < tuft)
            {
                byte a = (byte)((1f - across / tuft) * col.A);
                t.SetPixel(x, y, new Color(col.R, col.G, col.B, a));
            }
        }
        return t;
    }

    private static Color Lerp(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return new Color((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t), 255);
    }
}
