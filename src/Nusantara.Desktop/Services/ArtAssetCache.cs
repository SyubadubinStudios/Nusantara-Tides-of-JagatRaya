using Avalonia.Media.Imaging;
using Nusantara.Rendering;

namespace Nusantara.Desktop.Services;

/// <summary>
/// Caches Avalonia Bitmaps for Rodin-generated key art, hero portraits, faction emblems, and sprites.
/// </summary>
public static class ArtAssetCache
{
    private static readonly Dictionary<string, Bitmap?> Cache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly string? ArtRoot = SpriteAtlasLoader.ResolveAssetsRoot();

    public static Bitmap? GetKeyArt() => LoadRelative("keyart-nusantara.png");
    public static Bitmap? GetCampaignMap() => LoadRelative("campaign-map-nusantara.png");
    public static Bitmap? GetPortrait(string? key) => string.IsNullOrWhiteSpace(key) ? null : LoadRelative(Path.Combine("portraits", $"{key}.png"));
    public static Bitmap? GetEmblem(string key) => LoadRelative(Path.Combine("emblems", $"{key}.png"));
    public static Bitmap? GetSprite(string key) => LoadRelative(Path.Combine("sprites", $"{key}.png"));

    private static Bitmap? LoadRelative(string relativePath)
    {
        if (Cache.TryGetValue(relativePath, out var existing))
            return existing;

        Bitmap? bmp = null;
        if (ArtRoot != null)
        {
            string full = Path.Combine(ArtRoot, relativePath);
            if (File.Exists(full))
            {
                try
                {
                    bmp = new Bitmap(full);
                }
                catch
                {
                    bmp = null;
                }
            }
        }
        Cache[relativePath] = bmp;
        return bmp;
    }
}
