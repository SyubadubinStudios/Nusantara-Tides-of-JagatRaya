using System.Numerics;
using System.Text.Json;
using Nusantara.Core.Data;

namespace Nusantara.Core.Simulation;

public sealed record SavedPlayer(int Id, int Pangan, int Kayu, int Batu, int Emas, int Dupa, int WeaponLvl, int ArmorLvl, float ConquestScore);
public sealed record SavedUnit(int PlayerId, UnitTypeId TypeId, float X, float Y, int Hp, int Level, int Xp, int SkillPoints, int War, int Mys, int Cmd, ArtifactId[] Artifacts);
public sealed record SavedBuilding(int PlayerId, BuildingTypeId TypeId, int TileX, int TileY, int Hp, float BuildProgress);

public sealed class SaveGameSnapshot
{
    public DateTime SavedAtUtc { get; set; } = DateTime.UtcNow;
    public MatchConfig Config { get; set; } = new();
    public float ElapsedTime { get; set; }
    public float TimeOfDay { get; set; }
    public List<SavedPlayer> Players { get; set; } = [];
    public List<SavedUnit> Units { get; set; } = [];
    public List<SavedBuilding> Buildings { get; set; } = [];
}

/// <summary>
/// Clean JSON save/load persistence for Nusantara chronicles.
/// </summary>
public static class SaveLoadSystem
{
    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };

    public static string DefaultSavePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SyubadubinStudios", "NusantaraJagatRaya", "quicksave.json");

    public static SaveGameSnapshot Capture(RtsWorld world)
    {
        var snap = new SaveGameSnapshot
        {
            SavedAtUtc = DateTime.UtcNow,
            Config = world.Config,
            ElapsedTime = world.ElapsedTime,
            TimeOfDay = world.Environment.TimeOfDay
        };

        foreach (var p in world.Players)
            snap.Players.Add(new SavedPlayer(p.Id, p.Resources.Pangan, p.Resources.Kayu, p.Resources.Batu,
                p.Resources.Emas, p.Resources.DupaSakti, p.WeaponUpgradeLevel, p.ArmorUpgradeLevel, p.ConquestScore));

        foreach (var u in world.Units)
            if (u.Alive)
                snap.Units.Add(new SavedUnit(u.PlayerId, u.TypeId, u.Position.X, u.Position.Y, u.Hp,
                    u.Level, u.Xp, u.SkillPoints, u.WarfareRank, u.MysticismRank, u.CommandRank, (ArtifactId[])u.Artifacts.Clone()));

        foreach (var b in world.Buildings)
            if (b.Alive)
                snap.Buildings.Add(new SavedBuilding(b.PlayerId, b.TypeId, b.TileX, b.TileY, b.Hp, b.BuildProgress));

        return snap;
    }

    public static void SaveToFile(RtsWorld world, string? path = null)
    {
        string target = path ?? DefaultSavePath;
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        var snap = Capture(world);
        File.WriteAllText(target, JsonSerializer.Serialize(snap, JsonOpts));
    }

    public static RtsWorld? LoadFromFile(string? path = null)
    {
        string target = path ?? DefaultSavePath;
        if (!File.Exists(target)) return null;
        var snap = JsonSerializer.Deserialize<SaveGameSnapshot>(File.ReadAllText(target), JsonOpts);
        return snap == null ? null : Restore(snap);
    }

    public static RtsWorld Restore(SaveGameSnapshot snap)
    {
        var world = new RtsWorld(snap.Config);
        world.Units.Clear();
        world.Buildings.Clear();
        world.Map.RebuildNavGrids();
        world.Environment.TimeOfDay = snap.TimeOfDay;

        foreach (var sp in snap.Players)
        {
            if ((uint)sp.Id >= (uint)world.Players.Count) continue;
            var p = world.Players[sp.Id];
            p.Resources = new ResourceBank(sp.Pangan, sp.Kayu, sp.Batu, sp.Emas, sp.Dupa);
            p.WeaponUpgradeLevel = sp.WeaponLvl;
            p.ArmorUpgradeLevel = sp.ArmorLvl;
            p.ConquestScore = sp.ConquestScore;
        }

        foreach (var sb in snap.Buildings)
        {
            var b = world.SpawnBuilding(sb.PlayerId, sb.TypeId, sb.TileX, sb.TileY, sb.BuildProgress >= 0.999f);
            if (b != null)
            {
                b.Hp = sb.Hp;
                b.BuildProgress = sb.BuildProgress;
            }
        }

        foreach (var su in snap.Units)
        {
            var u = world.SpawnUnit(su.PlayerId, su.TypeId, new Vector2(su.X, su.Y));
            if (u != null)
            {
                u.Hp = su.Hp;
                u.Level = su.Level;
                u.Xp = su.Xp;
                u.SkillPoints = su.SkillPoints;
                u.WarfareRank = su.War;
                u.MysticismRank = su.Mys;
                u.CommandRank = su.Cmd;
                for (int i = 0; i < Math.Min(u.Artifacts.Length, su.Artifacts.Length); i++)
                    u.Artifacts[i] = su.Artifacts[i];
            }
        }

        world.RecalculateSupply();
        world.UpdateFogOfWar();
        return world;
    }
}
