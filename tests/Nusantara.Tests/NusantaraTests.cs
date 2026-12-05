using System.Diagnostics;
using System.Numerics;
using Nusantara.Audio;
using Nusantara.Core.Data;
using Nusantara.Core.Localization;
using Nusantara.Core.Simulation;
using Nusantara.Core.World;
using Nusantara.Rendering;
using Xunit;
using Xunit.Abstractions;

namespace Nusantara.Tests;

public sealed class NusantaraTests(ITestOutputHelper output)
{
    [Fact]
    public void CatalogContainsAllFactionsCampaignsAndArtifacts()
    {
        Assert.Equal(8, GameCatalog.Factions.Count); // 7 playable + NeutralMythic
        Assert.Equal(11, GameCatalog.CampaignActs.Count); // 7 Core Acts + 4 Expansion Acts
        Assert.Equal(8, GameCatalog.Artifacts.Count); // 6 Core + Yupa Emas + Gajah Dompak
        Assert.Equal(4, GameCatalog.Expansions.Count);
        Assert.True(GameCatalog.Units.Count >= 52);
        Assert.True(GameCatalog.Buildings.Count >= 14);
        Assert.Contains("Ariana Mischa Fadhila", Loc.CreditsLine.Id);
        Assert.Contains("Syubadubin Studios", Loc.CreditsLine.En);
    }

    [Fact]
    public void AllFourExpansionsArePlayableWithBossesHeroesAndCustomMaps()
    {
        // EXP-01: Rise of Sriwijaya (Act 8)
        var sri = RtsWorld.FromCampaignAct(8);
        Assert.Equal(FactionId.Sriwijaya, sri.HumanPlayer.Faction);
        Assert.Contains(sri.Units, u => u.TypeId == UnitTypeId.HeroDapuntaHyang);
        Assert.Contains(sri.Units, u => u.TypeId == UnitTypeId.KapalApiMelayu);

        // EXP-02: Kingdom of Borneo (Act 9) with Naga Erau World Boss
        var borneo = RtsWorld.FromCampaignAct(9);
        Assert.Equal(FactionId.KutaiBorneo, borneo.HumanPlayer.Faction);
        Assert.Contains(borneo.Units, u => u.TypeId == UnitTypeId.HeroMulawarman);
        Assert.Contains(borneo.Units, u => u.TypeId == UnitTypeId.NagaErau);

        // EXP-03: Eastern Archipelago (Act 10)
        var maluku = RtsWorld.FromCampaignAct(10);
        Assert.Equal(FactionId.MalukuTimur, maluku.HumanPlayer.Faction);
        Assert.Contains(maluku.Units, u => u.TypeId == UnitTypeId.HeroSultanBaabullah);
        Assert.Contains(maluku.Units, u => u.TypeId == UnitTypeId.KoraKoraPerang);
        Assert.Contains(maluku.Units, u => u.TypeId == UnitTypeId.RohCenderawasih);

        // EXP-04: Legends of Nusantara (Act 11) with Cross-Era Trio & Dual World Bosses
        var legends = RtsWorld.FromCampaignAct(11);
        Assert.Contains(legends.Units, u => u.TypeId == UnitTypeId.HeroHayamWuruk);
        Assert.Contains(legends.Units, u => u.TypeId == UnitTypeId.HeroKenArok);
        Assert.Contains(legends.Units, u => u.TypeId == UnitTypeId.HeroSisingamangaraja);
        Assert.Contains(legends.Units, u => u.TypeId == UnitTypeId.BataraKala);
        Assert.Contains(legends.Units, u => u.TypeId == UnitTypeId.NagaErau);

        // EXP-04: Custom Map Editor roundtrip
        var customMap = ArchipelagoGenerator.Generate(64, MapTheme.DanauTobaLegenda, 1234, 2);
        string saved = CustomMapStorage.SaveMap(customMap, "unit_test_map");
        try
        {
            var loaded = CustomMapStorage.LoadMap(saved);
            Assert.NotNull(loaded);
            Assert.Equal(64, loaded!.Width);
            var customWorld = new RtsWorld(new MatchConfig { MapSize = 64, MapTheme = MapTheme.DanauTobaLegenda }, loaded);
            customWorld.Step(1f / 30f);
            Assert.True(customWorld.Units.Count > 10);
        }
        finally
        {
            if (File.Exists(saved)) File.Delete(saved);
        }
    }

    [Fact]
    public void ArchipelagoGeneratorBuildsNavigableLandAndSeaGrids()
    {
        foreach (MapTheme theme in Enum.GetValues<MapTheme>())
        {
            var map = ArchipelagoGenerator.Generate(80, theme, 2026 + (int)theme, 2);
            Assert.Equal(2, map.PlayerSpawns.Count);
            Assert.True(map.ShrinePositions.Count >= 4);
            Assert.True(map.TradeBuoys.Count >= 2);

            int landWalkable = 0;
            int seaWalkable = 0;
            for (int y = 0; y < map.Height; y++)
            for (int x = 0; x < map.Width; x++)
            {
                if (map.LandNav.IsWalkable(x, y)) landWalkable++;
                if (map.SeaNav.IsWalkable(x, y)) seaWalkable++;
            }

            Assert.True(landWalkable > 600, $"Theme {theme} has too few land tiles ({landWalkable})");
            Assert.True(seaWalkable > 400, $"Theme {theme} has too few navigable sea tiles ({seaWalkable})");
            Assert.NotNull(map.FindCoastalDockSpot(map.PlayerSpawns[0], 26));
        }
    }

    [Fact]
    public void WorkersHarvestResourcesAndIncreaseKingdomTreasury()
    {
        var world = RtsWorld.FromCampaignAct(1, AiDifficulty.Ksatria);
        int initialTotal = SumResources(world.HumanPlayer.Resources);

        for (int i = 0; i < 360; i++) // 12 seconds of simulation
            world.Step(1f / 30f);

        int afterTotal = SumResources(world.HumanPlayer.Resources);
        Assert.True(afterTotal > initialTotal, $"Expected resources to grow via worker harvesting ({initialTotal} -> {afterTotal})");
    }

    [Fact]
    public void HeroLevelingSkillTreeAndActiveSkillsWork()
    {
        var world = RtsWorld.FromCampaignAct(1);
        var hero = world.Units.First(u => u.PlayerId == 0 && u.IsHero);

        bool leveled = hero.GainXp(200);
        Assert.True(leveled);
        Assert.True(hero.Level >= 2);
        Assert.True(hero.SkillPoints >= 1);

        int atkBefore = hero.EffectiveAttack;
        Assert.True(world.UpgradeHeroSkillBranch(hero, SkillBranch.Warfare));
        Assert.True(hero.EffectiveAttack > atkBefore);

        // Equip a legendary Pusaka Artifact
        Assert.True(hero.TryEquipArtifact(ArtifactId.KerisMpuGandring));
        Assert.Contains(ArtifactId.KerisMpuGandring, hero.Artifacts);

        // Cast active hero skill Q (Sumpah Palapa)
        int dupaBefore = world.HumanPlayer.Resources.DupaSakti;
        Assert.True(world.CastHeroSkill(hero, 0, hero.Position));
        Assert.True(world.HumanPlayer.Resources.DupaSakti < dupaBefore);
        Assert.True(hero.SkillCooldowns[0] > 0f);
    }

    [Fact]
    public void FinalActSpawnsBataraKalaAndDefeatingBossGrantsVictory()
    {
        var world = RtsWorld.FromCampaignAct(7, AiDifficulty.Ksatria);
        var boss = world.Units.FirstOrDefault(u => u.TypeId == UnitTypeId.BataraKala);
        Assert.NotNull(boss);
        Assert.Equal(UnitRole.WorldBoss, boss!.Def.Role);

        // Advance past 5s grace window and slay boss
        for (int i = 0; i < 160; i++) world.Step(1f / 30f);
        boss.Alive = false;
        for (int i = 0; i < 12; i++) world.Step(1f / 30f);

        Assert.Equal(MatchOutcome.Victory, world.Outcome);
    }

    [Fact]
    public void SaveAndLoadPreservesWorldState()
    {
        var world = RtsWorld.FromCampaignAct(2);
        world.HumanPlayer.Resources.Emas = 1234;
        var hero = world.Units.First(u => u.PlayerId == 0 && u.IsHero);
        hero.GainXp(150);
        hero.TryEquipArtifact(ArtifactId.GadaRujakpala);

        string tempPath = Path.Combine(Path.GetTempPath(), $"nusantara_test_{Guid.NewGuid():N}.json");
        try
        {
            SaveLoadSystem.SaveToFile(world, tempPath);
            var restored = SaveLoadSystem.LoadFromFile(tempPath);
            Assert.NotNull(restored);
            Assert.Equal(1234, restored!.HumanPlayer.Resources.Emas);

            var restoredHero = restored.Units.First(u => u.PlayerId == 0 && u.IsHero);
            Assert.Equal(hero.Level, restoredHero.Level);
            Assert.Contains(ArtifactId.GadaRujakpala, restoredHero.Artifacts);
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }
    }

    [Fact]
    public void BlitzNetHeadlessGameRendersDayAndNightWith2DLighting()
    {
        var world = RtsWorld.FromCampaignAct(1);
        using var game = new NusantaraGame(world, enableAudio: false, width: 640, height: 360);

        // Daylight frames
        world.Environment.TimeOfDay = 0.50f;
        game.RunHeadless(15, 1.0 / 30.0);
        Assert.Contains(game.Framebuffer.Pixels, p => p != 0);

        // Nighttime frames with Blitz.Net LightingSystem enabled
        world.Environment.TimeOfDay = 0.92f;
        game.RunHeadless(15, 1.0 / 30.0);
        Assert.Contains(game.Minimap.Texture.Pixels, p => p != 0);
    }

    [Fact]
    public void ProceduralAudioEngineInitializesSafelyHeadless()
    {
        using var audio = new NusantaraAudioEngine(enableHardwareOutput: false);
        audio.Update(0.016f);
        audio.PlayCue(new AudioCue(AudioCueKind.VictoryFanfare, Vector2.Zero), Vector2.Zero);
        audio.Muted = true;
        Assert.True(audio.Muted);
    }

    [Fact]
    public void StressBenchmark_1000UnitsSimulationMeetsRealtimeBudget()
    {
        var cfg = new MatchConfig
        {
            Mode = GameMode.MythologyWar,
            MapTheme = MapTheme.JawaMajapahit,
            MapSize = 96,
            Seed = 777
        };
        var world = new RtsWorld(cfg);
        world.SpawnEpicArmyStressTest(480); // 960+ combatants + starting armies => ~1,000 live units!

        Assert.True(world.Units.Count >= 950, $"Expected >=950 units, got {world.Units.Count}");

        // Warmup
        for (int i = 0; i < 10; i++) world.Step(1f / 30f);

        var sw = Stopwatch.StartNew();
        const int ticks = 60; // 2 seconds of intense 1,000-unit clash!
        for (int i = 0; i < ticks; i++)
            world.Step(1f / 30f);
        sw.Stop();

        double msPerTick = sw.Elapsed.TotalMilliseconds / ticks;
        output.WriteLine($"1,000-Unit Simulation Benchmark: {world.ActiveUnitCount} active units, avg {msPerTick:F2} ms/tick (33.3ms budget @ 30Hz sim)");
        Assert.True(msPerTick < 33.3, $"Simulation exceeded 30Hz real-time frame budget: {msPerTick:F2} ms/tick");
    }

    private static int SumResources(in ResourceBank r) =>
        r.Pangan + r.Kayu + r.Batu + r.Emas + r.DupaSakti;
}
