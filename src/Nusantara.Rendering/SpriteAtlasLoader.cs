using Blitz.Net.Graphics;
using Blitz.Net.Mathematics;

namespace Nusantara.Rendering;

/// <summary>
/// Loads Rodin-generated transparent 2D Nusantara PNG sprites into Blitz.Net Texture2D objects
/// and synthesizes helper textures (soft shadows, glowing rift halos) for crisp high-FPS rendering.
/// </summary>
public sealed class SpriteAtlasLoader
{
    private readonly Dictionary<string, Texture2D> _sprites = new(StringComparer.OrdinalIgnoreCase);

    public Texture2D SoftShadow { get; }
    public Texture2D GlowDisc { get; }
    public Texture2D FlamePlume { get; }

    public SpriteAtlasLoader(string? assetsBaseDir = null)
    {
        SoftShadow = CreateRadialTexture(48, new Color(8, 10, 14, 155), falloff: 1.7f);
        GlowDisc = CreateRadialTexture(64, new Color(255, 255, 255, 200), falloff: 2.5f);
        FlamePlume = CreateFlamePlumeTexture(64);

        string? dir = ResolveSpritesDirectory(assetsBaseDir);
        if (dir != null && Directory.Exists(dir))
        {
            foreach (var file in Directory.GetFiles(dir, "*.png"))
            {
                try
                {
                    string key = Path.GetFileNameWithoutExtension(file);
                    var tex = Texture2D.LoadPng(file);
                    tex.Name = key;
                    _sprites[key] = tex;
                }
                catch
                {
                    // Skip corrupt or locked asset gracefully; renderer has crisp procedural fallback.
                }
            }
        }
    }

    public bool TryGet(string key, out Texture2D texture) => _sprites.TryGetValue(key, out texture!);

    public static string? ResolveAssetsRoot(string? hint = null)
    {
        string[] probes =
        [
            hint ?? "",
            Path.Combine(AppContext.BaseDirectory, "assets", "art"),
            Path.Combine(Directory.GetCurrentDirectory(), "assets", "art"),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "assets", "art")),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "assets", "art"))
        ];

        foreach (var p in probes)
        {
            if (!string.IsNullOrWhiteSpace(p) && Directory.Exists(p))
                return p;
        }
        return null;
    }

    private static string? ResolveSpritesDirectory(string? hint)
    {
        var root = ResolveAssetsRoot(hint);
        return root == null ? null : Path.Combine(root, "sprites");
    }

    private static Texture2D CreateFlamePlumeTexture(int size)
    {
        // Soft ragged teardrop flame/magic wisp texture (zero hard circle edges -> true Warcraft III painterly fire!)
        var tex = new Texture2D(size, size);
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float nx = (x + 0.5f - half) / half; // -1..1
            float ny = (y + 0.5f - half) / half; // -1..1 (-1 is top tip, +1 is round bottom)
            // Teardrop taper: narrower toward top tip (-1), fuller at lower body (+0.25)
            float widthFactor = Math.Clamp(0.45f + (ny + 1f) * 0.42f, 0.25f, 1.05f);
            float tx = nx / widthFactor;
            float ty = (ny - 0.12f) * 0.92f;
            float d = MathF.Sqrt(tx * tx + ty * ty);
            // Multi-harmonic turbulent edge wisp
            float ang = MathF.Atan2(ty, tx);
            float turb = 0.14f * MathF.Sin(ang * 3f + ny * 3.5f) + 0.08f * MathF.Cos(ang * 5f - ny * 4.2f);
            float eff = d + turb;
            if (eff >= 1f) continue;
            float a = MathF.Pow(1f - Math.Clamp(eff, 0f, 1f), 1.85f);
            int alpha = Math.Clamp((int)(a * 235f), 0, 255);
            tex.SetPixel(x, y, new Color(255, 255, 255, alpha));
        }
        return tex;
    }

    private static Texture2D CreateRadialTexture(int size, Color peak, float falloff)
    {
        var tex = new Texture2D(size, size);
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = (x + 0.5f - half) / half;
            float dy = (y + 0.5f - half) / half;
            float d = MathF.Sqrt(dx * dx + dy * dy);
            if (d >= 1f) continue;
            float a = MathF.Pow(1f - d, falloff);
            byte alpha = (byte)(peak.A * a);
            tex.SetPixel(x, y, new Color(peak.R, peak.G, peak.B, alpha));
        }
        return tex;
    }
}
