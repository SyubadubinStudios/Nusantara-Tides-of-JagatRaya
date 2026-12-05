using System.Numerics;
using System.Text.Json;
using Nusantara.Core.Data;

namespace Nusantara.Core.World;

public sealed class CustomMapData
{
    public string Name { get; set; } = "Kepulauan Kustom";
    public int Width { get; set; } = 80;
    public int Height { get; set; } = 80;
    public MapTheme Theme { get; set; } = MapTheme.JawaMajapahit;
    public byte[] Tiles { get; set; } = [];
    public List<float[]> Spawns { get; set; } = [];
    public List<float[]> Shrines { get; set; } = [];
    public List<float[]> Rifts { get; set; } = [];
}

/// <summary>
/// Saves and loads player-designed archipelago maps from the EXP-04 Map Editor.
/// </summary>
public static class CustomMapStorage
{
    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };

    public static string MapsFolder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SyubadubinStudios", "NusantaraJagatRaya", "CustomMaps");

    public static string SaveMap(ArchipelagoMap map, string mapName)
    {
        Directory.CreateDirectory(MapsFolder);
        string safe = string.Concat(mapName.Where(c => char.IsLetterOrDigit(c) || c is '-' or '_'));
        if (string.IsNullOrWhiteSpace(safe)) safe = "nusantara_custom";
        string path = Path.Combine(MapsFolder, $"{safe}.json");

        var data = new CustomMapData
        {
            Name = mapName,
            Width = map.Width,
            Height = map.Height,
            Theme = map.Theme,
            Tiles = Array.ConvertAll(map.Tiles, t => (byte)t),
            Spawns = map.PlayerSpawns.Select(p => new[] { p.X, p.Y }).ToList(),
            Shrines = map.ShrinePositions.Select(p => new[] { p.X, p.Y }).ToList(),
            Rifts = map.RiftAnchorPoints.Select(p => new[] { p.X, p.Y }).ToList()
        };
        File.WriteAllText(path, JsonSerializer.Serialize(data, JsonOpts));
        return path;
    }

    public static ArchipelagoMap? LoadMap(string path)
    {
        if (!File.Exists(path)) return null;
        var data = JsonSerializer.Deserialize<CustomMapData>(File.ReadAllText(path), JsonOpts);
        if (data == null || data.Tiles.Length != data.Width * data.Height) return null;

        var map = new ArchipelagoMap(data.Width, data.Height, data.Theme, 9001);
        for (int y = 0; y < data.Height; y++)
        for (int x = 0; x < data.Width; x++)
        {
            var kind = (TileKind)data.Tiles[y * data.Width + x];
            map.SetTile(x, y, kind, kind is TileKind.VolcanicRock or TileKind.LavaRim ? (byte)2 : (byte)1, (byte)((x * 31 + y * 17) & 3));
        }
        foreach (var s in data.Spawns) if (s.Length >= 2) map.PlayerSpawns.Add(new Vector2(s[0], s[1]));
        foreach (var s in data.Shrines) if (s.Length >= 2) map.ShrinePositions.Add(new Vector2(s[0], s[1]));
        foreach (var r in data.Rifts) if (r.Length >= 2) map.RiftAnchorPoints.Add(new Vector2(r[0], r[1]));

        if (map.PlayerSpawns.Count < 2)
        {
            map.PlayerSpawns.Clear();
            map.PlayerSpawns.Add(map.TileCenter(12, data.Height - 14));
            map.PlayerSpawns.Add(map.TileCenter(data.Width - 14, 12));
        }
        if (map.ShrinePositions.Count == 0)
            map.ShrinePositions.Add(map.TileCenter(data.Width / 2, data.Height / 2));
        if (map.RiftAnchorPoints.Count == 0)
            map.RiftAnchorPoints.Add(map.TileCenter(data.Width / 2, data.Height / 2));
        map.TradeBuoys.Add(map.TileCenter(data.Width / 2, 10));
        map.TradeBuoys.Add(map.TileCenter(data.Width / 2, data.Height - 10));
        map.RebuildNavGrids();
        return map;
    }

    public static string[] ListSavedMaps() =>
        Directory.Exists(MapsFolder) ? Directory.GetFiles(MapsFolder, "*.json") : [];
}
