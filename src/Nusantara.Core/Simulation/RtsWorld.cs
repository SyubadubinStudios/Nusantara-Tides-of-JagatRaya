using System.Numerics;
using Blitz.Net.Mathematics;
using Nusantara.Core.AI;
using Nusantara.Core.Data;
using Nusantara.Core.Localization;
using Nusantara.Core.World;

namespace Nusantara.Core.Simulation;

public enum MatchOutcome : byte
{
    Ongoing = 0,
    Victory = 1,
    Defeat = 2
}

/// <summary>
/// Deterministic, high-throughput RTS simulation engine for Nusantara: Tides of Jagat Raya.
/// Designed for 500–1,000+ simultaneous units at 60 FPS using SpatialGrid and time-sliced Blitz.Net A*.
/// </summary>
public sealed class RtsWorld
{
    public const int MaxProjectiles = 512;
    public const int MaxFloatingTexts = 160;
    public const int MaxDeathEffects = 192;
    public const int HardUnitCap = 1200;

    public MatchConfig Config { get; }
    public ArchipelagoMap Map { get; }
    public WorldEnvironment Environment { get; } = new();
    public FogOfWar HumanFog { get; }
    public SpatialGrid Spatial { get; }
    public PathfindingManager Pathfinding { get; } = new();

    public List<PlayerState> Players { get; } = [];
    public List<Unit> Units { get; } = new(256);
    public List<Building> Buildings { get; } = new(64);
    public List<ResourceNode> ResourceNodes { get; } = new(160);
    public List<TerritoryShrine> Shrines { get; } = new(8);
    public List<ArtifactDrop> Artifacts { get; } = new(12);
    public List<RetakanRift> Rifts { get; } = new(6);

    public Projectile[] Projectiles { get; } = new Projectile[MaxProjectiles];
    public FloatingText[] FloatingTexts { get; } = new FloatingText[MaxFloatingTexts];
    public DeathEffect[] DeathEffects { get; } = new DeathEffect[MaxDeathEffects];
    public float PendingCameraShake { get; set; }

    public Queue<VfxBurst> PendingVfx { get; } = new(256);
    public Queue<AudioCue> PendingAudio { get; } = new(64);
    public List<MinimapPing> ActivePings { get; } = new(16);
    public List<ChronicleEvent> EventLog { get; } = new(32);

    private readonly List<NusantaraAiCommander> _aiCommanders = [];
    private readonly Dictionary<int, Unit> _unitById = new(512);
    private readonly Dictionary<int, Building> _buildingById = new(128);
    private readonly Dictionary<int, ResourceNode> _nodeById = new(256);

    private readonly Random _rng;
    private int _nextEntityId = 1;
    private int _projCursor;
    private int _textCursor;
    private int _deathCursor;
    private int _fogTickCounter;
    private float _survivalWaveTimer = 28f;
    private float _riftSurgeTimer = 55f;
    private float _bossAbilityTimer = 14f;

    public int SurvivalWave { get; private set; }
    public float ElapsedTime { get; private set; }
    public MatchOutcome Outcome { get; private set; } = MatchOutcome.Ongoing;
    public string OutcomeReasonId { get; private set; } = "";
    public string OutcomeReasonEn { get; private set; } = "";

    public int HumanPlayerId => 0;
    public PlayerState HumanPlayer => Players[0];
    public int NeutralPlayerId => Players.Count - 1;

    public int ActiveUnitCount { get; private set; }
    public int HumanUnitCount { get; private set; }

    public RtsWorld(MatchConfig config, ArchipelagoMap? customMap = null)
    {
        Config = config;
        _rng = new Random(config.Seed);

        int factionSlots = 2;
        if (config.SecondEnemyFaction.HasValue) factionSlots++;
        if (config.AllyFaction.HasValue || config.Mode == GameMode.CoopCampaign) factionSlots++;

        Map = customMap ?? ArchipelagoGenerator.Generate(config.MapSize, config.MapTheme, config.Seed, factionSlots);
        HumanFog = new FogOfWar(Map.Width, Map.Height) { RevealAll = config.RevealMapAtStart };
        Spatial = new SpatialGrid(Map.WorldWidth, Map.WorldHeight);

        SetupPlayers();
        PopulateWorldResourcesAndShrines();
        SpawnInitialForces();
        UpdateFogOfWar();

        LogEvent(
            "Panji Nusantara berkibar! Kumpulkan sumber daya, bangun armada, dan kuasai kepulauan.",
            "The Nusantara war banner rises! Gather resources, build fleets, and unite the archipelago.",
            new Color(235, 190, 76));
    }

    public static RtsWorld FromCampaignAct(int actNumber, AiDifficulty difficulty = AiDifficulty.Ksatria)
    {
        var act = GameCatalog.CampaignActs.FirstOrDefault(a => a.ActNumber == actNumber) ?? GameCatalog.CampaignActs[0];
        var cfg = new MatchConfig
        {
            Mode = GameMode.Campaign,
            MapTheme = act.Theme,
            PlayerFaction = act.PlayerFaction,
            EnemyFaction = act.EnemyFaction,
            SecondEnemyFaction = act.SecondEnemyFaction,
            Difficulty = difficulty,
            MapSize = act.MapSize,
            Seed = act.MapSeed,
            CampaignActNumber = act.ActNumber,
            SpawnWorldBoss = act.HasWorldBoss,
            TargetShrinesToWin = act.TargetShrinesToWin
        };
        return new RtsWorld(cfg);
    }

    private void SetupPlayers()
    {
        // Player 0: Human
        var hFac = GameCatalog.Factions[Config.PlayerFaction];
        Players.Add(new PlayerState
        {
            Id = 0,
            Name = hFac.Name.Current,
            Faction = Config.PlayerFaction,
            Team = 0,
            IsHuman = true,
            BannerColor = hFac.PrimaryColor,
            Resources = new ResourceBank(450, 500, 260, 550, 110)
        });

        // Player 1: Primary Enemy AI
        var eFac = GameCatalog.Factions[Config.EnemyFaction];
        Players.Add(new PlayerState
        {
            Id = 1,
            Name = eFac.Name.Current,
            Faction = Config.EnemyFaction,
            Team = 1,
            IsHuman = false,
            BannerColor = eFac.PrimaryColor,
            Resources = new ResourceBank(480, 520, 280, 580, 120)
        });
        _aiCommanders.Add(new NusantaraAiCommander(1, Config.Difficulty, isAlly: false));

        // Optional Second Enemy (Mythology War / Late Campaign Acts)
        if (Config.SecondEnemyFaction is { } secFac)
        {
            var sDef = GameCatalog.Factions[secFac];
            int id = Players.Count;
            Players.Add(new PlayerState
            {
                Id = id,
                Name = sDef.Name.Current,
                Faction = secFac,
                Team = Config.Mode == GameMode.MythologyWar ? id : 1,
                IsHuman = false,
                BannerColor = sDef.PrimaryColor,
                Resources = new ResourceBank(450, 480, 240, 520, 120)
            });
            _aiCommanders.Add(new NusantaraAiCommander(id, Config.Difficulty, isAlly: false));
        }

        // Optional Allied AI Commander (Co-op Campaign)
        if (Config.Mode == GameMode.CoopCampaign || Config.AllyFaction.HasValue)
        {
            var aFacId = Config.AllyFaction ?? FactionId.AliansiHutan;
            var aDef = GameCatalog.Factions[aFacId];
            int id = Players.Count;
            Players.Add(new PlayerState
            {
                Id = id,
                Name = aDef.Name.Current + " (Sekutu)",
                Faction = aFacId,
                Team = 0,
                IsHuman = false,
                BannerColor = new Color(92, 198, 232),
                Resources = new ResourceBank(460, 500, 260, 540, 100)
            });
            _aiCommanders.Add(new NusantaraAiCommander(id, Config.Difficulty, isAlly: true));
        }

        // Last Player: Neutral Mythic Monsters & World Boss
        Players.Add(new PlayerState
        {
            Id = Players.Count,
            Name = GameCatalog.Factions[FactionId.NeutralMythic].Name.Current,
            Faction = FactionId.NeutralMythic,
            Team = 99,
            IsHuman = false,
            IsNeutral = true,
            BannerColor = new Color(240, 112, 42),
            Resources = new ResourceBank(9999, 9999, 9999, 9999, 9999)
        });
    }

    private void PopulateWorldResourcesAndShrines()
    {
        // Starting resource clusters near every player spawn
        foreach (var spawn in Map.PlayerSpawns)
        {
            PlaceResourceCluster(spawn + new Vector2(-150, -90), ResourceType.Pangan, 3, 1200);
            PlaceResourceCluster(spawn + new Vector2(150, -110), ResourceType.Kayu, 4, 1400);
            PlaceResourceCluster(spawn + new Vector2(-155, 110), ResourceType.Emas, 2, 1800);
            PlaceResourceCluster(spawn + new Vector2(145, 115), ResourceType.Batu, 2, 1400);
            PlaceResourceCluster(spawn + new Vector2(0, -175), ResourceType.DupaSakti, 1, 900);
        }

        // Rich contested neutral resource clusters across the archipelago
        for (int i = 0; i < 28; i++)
        {
            int tx = _rng.Next(6, Map.Width - 6);
            int ty = _rng.Next(6, Map.Height - 6);
            var tile = Map.GetTile(tx, ty);
            if (!ArchipelagoMap.IsLandWalkable(tile)) continue;

            var pos = Map.TileCenter(tx, ty);
            if (Map.PlayerSpawns.Any(s => Vector2.Distance(s, pos) < 230f)) continue;

            ResourceType type = tile switch
            {
                TileKind.JungleForest => ResourceType.Kayu,
                TileKind.RiceTerrace => ResourceType.Pangan,
                TileKind.SacredStone => ResourceType.DupaSakti,
                _ => (i % 3) switch
                {
                    0 => ResourceType.Emas,
                    1 => ResourceType.Batu,
                    _ => ResourceType.Kayu
                }
            };
            SpawnResourceNode(type, pos, type == ResourceType.Emas ? 2200 : 1400);
        }

        // Territory Shrines
        string[] shrineNamesId = ["Candi Borobudur Purba", "Candi Prambanan Surya", "Pura Besakih Agung", "Candi Muaro Jambi", "Candi Penataran"];
        string[] shrineNamesEn = ["Ancient Borobudur Shrine", "Solar Prambanan Shrine", "Grand Besakih Temple", "Muaro Jambi Sanctuary", "Penataran Citadel Shrine"];

        for (int i = 0; i < Map.ShrinePositions.Count; i++)
        {
            var pos = Map.ShrinePositions[i];
            Shrines.Add(new TerritoryShrine
            {
                Id = _nextEntityId++,
                NameId = shrineNamesId[i % shrineNamesId.Length],
                NameEn = shrineNamesEn[i % shrineNamesEn.Length],
                Position = pos
            });
            // Place a Sacred Incense vein beside each shrine
            SpawnResourceNode(ResourceType.DupaSakti, pos + new Vector2(56, 36), 1200);
        }

        // Initial Jagat Raya Rift at central island
        if (Map.RiftAnchorPoints.Count > 0)
        {
            Rifts.Add(new RetakanRift
            {
                Id = _nextEntityId++,
                Position = Map.RiftAnchorPoints[0],
                SpawnTimer = 38f
            });
        }
    }

    private void PlaceResourceCluster(Vector2 center, ResourceType type, int count, int amount)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = i * (MathF.PI * 2f / Math.Max(1, count)) + 0.4f;
            var offset = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * (i == 0 ? 0f : 38f);
            var pos = Map.FindNearestWalkable(center + offset, UnitDomain.Land, 8);
            SpawnResourceNode(type, pos, amount);
        }
    }

    private void SpawnResourceNode(ResourceType type, Vector2 pos, int amount)
    {
        var node = new ResourceNode
        {
            Id = _nextEntityId++,
            Type = type,
            Position = pos,
            Remaining = amount,
            MaxAmount = amount
        };
        ResourceNodes.Add(node);
        _nodeById[node.Id] = node;
    }

    private void SpawnInitialForces()
    {
        int activePlayers = Players.Count - 1; // exclude Neutral
        for (int p = 0; p < activePlayers; p++)
        {
            var player = Players[p];
            Vector2 spawn = Map.PlayerSpawns[p % Map.PlayerSpawns.Count];
            var baseTile = Map.WorldToTile(spawn);

            // Core Pendopo Agung
            SpawnBuilding(p, BuildingTypeId.PendopoAgung, baseTile.X - 1, baseTile.Y - 1, complete: true);
            // Starting Lumbung Padi + Faction Military Production
            SpawnBuilding(p, BuildingTypeId.LumbungPadi, baseTile.X + 3, baseTile.Y - 1, complete: true);
            BuildingTypeId barracksType = player.Faction switch
            {
                FactionId.LautSelatan => BuildingTypeId.AltarLautSelatan,
                FactionId.LeakRangda => BuildingTypeId.KuilRangda,
                FactionId.AliansiHutan => BuildingTypeId.BalaiRimba,
                FactionId.Sriwijaya => BuildingTypeId.KratonSriwijaya,
                FactionId.KutaiBorneo => BuildingTypeId.LaminKutai,
                FactionId.MalukuTimur => BuildingTypeId.BentengRempahMaluku,
                _ => BuildingTypeId.BalaiPrajurit
            };
            SpawnBuilding(p, barracksType, baseTile.X - 5, baseTile.Y + 1, complete: true);

            // Coastal Dermaga Nusantara + Starting Naval Vessels!
            var dockSpot = Map.FindCoastalDockSpot(spawn, 26);
            if (dockSpot is { } ds)
            {
                var dock = SpawnBuilding(p, BuildingTypeId.DermagaNusantara, (int)ds.X, (int)ds.Y, complete: true);
                if (dock != null)
                {
                    UnitTypeId warship = player.Faction switch
                    {
                        FactionId.LautSelatan => UnitTypeId.ArmadaLautSelatan,
                        FactionId.LeakRangda => UnitTypeId.ArmadaLautSelatan,
                        FactionId.Sriwijaya => UnitTypeId.KapalApiMelayu,
                        FactionId.KutaiBorneo => UnitTypeId.PerahuMahakam,
                        FactionId.MalukuTimur => UnitTypeId.KoraKoraPerang,
                        _ => UnitTypeId.KapalJongMajapahit
                    };
                    var seaSpot = Map.FindNearestWalkable(dock.Position, UnitDomain.Naval, 12);
                    SpawnUnit(p, warship, seaSpot);
                    if (Config.Mode == GameMode.NavalEmpire || player.Faction is FactionId.SuryaNusantara or FactionId.Sriwijaya)
                    {
                        var tradeShip = SpawnUnit(p, UnitTypeId.KapalSriwijaya, seaSpot + new Vector2(36, 18));
                        if (tradeShip != null && Map.TradeBuoys.Count > 0)
                        {
                            tradeShip.Order = OrderType.TradeRoute;
                            tradeShip.TargetPos = Map.TradeBuoys[0];
                            tradeShip.PatrolOrigin = seaSpot;
                        }
                    }
                }
            }

            // Starting Workers (auto-assigned to harvest!)
            for (int w = 0; w < 5; w++)
            {
                float ang = w * 1.25f;
                var wPos = Map.FindNearestWalkable(spawn + new Vector2(MathF.Cos(ang) * 76f, MathF.Sin(ang) * 76f), UnitDomain.Land, 6);
                var worker = SpawnUnit(p, UnitTypeId.Pekerja, wPos);
                if (worker != null)
                {
                    ResourceType desired = (w % 4) switch
                    {
                        0 => ResourceType.Pangan,
                        1 => ResourceType.Kayu,
                        2 => ResourceType.Emas,
                        _ => ResourceType.Batu
                    };
                    var node = FindNearestResource(wPos, desired);
                    if (node != null) IssueHarvest(worker, node);
                }
            }

            // Starting Hero!
            UnitTypeId heroType = GameCatalog.Factions[player.Faction].StartingHero;
            if (Config.CampaignActNumber > 0)
            {
                var act = GameCatalog.CampaignActs[Math.Clamp(Config.CampaignActNumber - 1, 0, GameCatalog.CampaignActs.Count - 1)];
                if (p == 0) heroType = act.PlayerHero;
                else if (p == 1) heroType = act.EnemyHero;
            }
            var hero = SpawnUnit(p, heroType, spawn + new Vector2(68, 72));
            if (p == 0 && hero != null) hero.Selected = true;

            // Starting Vanguard Squad
            UnitTypeId melee = player.Faction switch
            {
                FactionId.LautSelatan => UnitTypeId.PrajuritOmbak,
                FactionId.LeakRangda => UnitTypeId.BarongTerkutuk,
                FactionId.AliansiHutan => UnitTypeId.PenjagaHutan,
                FactionId.Sriwijaya => UnitTypeId.LaksamanaSriwijaya,
                FactionId.KutaiBorneo => UnitTypeId.KsatriaYupaKutai,
                FactionId.MalukuTimur => UnitTypeId.PrajuritAsmat,
                _ => UnitTypeId.Jawara
            };
            UnitTypeId ranged = player.Faction switch
            {
                FactionId.LautSelatan => UnitTypeId.DuyungTempur,
                FactionId.LeakRangda => UnitTypeId.LeakTerbang,
                FactionId.AliansiHutan => UnitTypeId.PemburuDayak,
                FactionId.Sriwijaya => UnitTypeId.PemanahKeraton,
                FactionId.KutaiBorneo => UnitTypeId.PawangSungai,
                FactionId.MalukuTimur => UnitTypeId.RohCenderawasih,
                _ => UnitTypeId.PemanahKeraton
            };

            for (int i = 0; i < 4; i++)
                SpawnUnit(p, melee, spawn + new Vector2(-40 + i * 28, 92));
            for (int i = 0; i < 3; i++)
                SpawnUnit(p, ranged, spawn + new Vector2(-28 + i * 32, 122));
            if (player.Faction is FactionId.SuryaNusantara or FactionId.MalukuTimur)
                SpawnUnit(p, UnitTypeId.MeriamLantaka, spawn + new Vector2(96, 98));

            // EXP-04 Legends of Nusantara (Act 11 or LegendsRaid): Deploy Cross-Era Legends Trio!
            if (p == 0 && (Config.CampaignActNumber == 11 || Config.Mode == GameMode.LegendsRaid))
            {
                SpawnUnit(0, UnitTypeId.HeroKenArok, spawn + new Vector2(98, 48));
                SpawnUnit(0, UnitTypeId.HeroSisingamangaraja, spawn + new Vector2(36, 118));
            }
        }

        // Spawn Neutral Mythic Guardians & Artifacts around Shrines
        UnitTypeId[] guardians = [UnitTypeId.GarudaPurba, UnitTypeId.ButoIjo, UnitTypeId.GenderuwoAgung, UnitTypeId.HarimauJadiJadian, UnitTypeId.Banaspati, UnitTypeId.NagaBesukih];
        ArtifactId[] pusakas = [ArtifactId.KerisMpuGandring, ArtifactId.KotangAntakusuma, ArtifactId.GadaRujakpala, ArtifactId.SelendangLautSelatan, ArtifactId.TopengRangda, ArtifactId.MandauTerbang, ArtifactId.YupaEmasKutai, ArtifactId.GajahDompak];

        for (int i = 0; i < Shrines.Count; i++)
        {
            var sp = Shrines[i].Position;
            SpawnUnit(NeutralPlayerId, guardians[i % guardians.Length], sp + new Vector2(44, -26));
            SpawnUnit(NeutralPlayerId, guardians[(i + 2) % guardians.Length], sp + new Vector2(-44, 30));

            // Drop a legendary Pusaka near neutral shrine
            Artifacts.Add(new ArtifactDrop
            {
                Id = _nextEntityId++,
                Artifact = pusakas[i % pusakas.Length],
                Position = sp + new Vector2(0, 56)
            });
        }

        // World Bosses: Batara Kala (Act 7 / Act 11 / MythologyWar / LegendsRaid) & Naga Erau (Act 9 / Act 11 / LegendsRaid)!
        if (Config.SpawnWorldBoss || Config.Mode is GameMode.MythologyWar or GameMode.LegendsRaid)
        {
            Vector2 bossPos = Map.RiftAnchorPoints.Count > 0 ? Map.RiftAnchorPoints[0] : Map.TileCenter(Map.Width / 2, Map.Height / 2);
            bool spawnNagaErauOnly = Config.CampaignActNumber == 9 || Config.MapTheme == MapTheme.SungaiMahakamBorneo;
            bool spawnDualBosses = Config.CampaignActNumber == 11 || Config.Mode == GameMode.LegendsRaid;

            if (spawnNagaErauOnly)
            {
                SpawnUnit(NeutralPlayerId, UnitTypeId.NagaErau, bossPos);
                LogEvent(
                    "PERINGATAN MAHAKAM: Bos Dunia NAGA ERAU telah bangkit di jantung Borneo!",
                    "BORNEO WARNING: World Boss NAGA ERAU has awakened in the Mahakam rapids!",
                    new Color(46, 232, 168));
            }
            else
            {
                SpawnUnit(NeutralPlayerId, UnitTypeId.BataraKala, bossPos);
                if (spawnDualBosses)
                    SpawnUnit(NeutralPlayerId, UnitTypeId.NagaErau, bossPos + new Vector2(78, -42));
                LogEvent(
                    spawnDualBosses
                        ? "PERINGATAN LEGENDA: BATARA KALA & NAGA ERAU bangkit bersama di Pulau Samosir!"
                        : "PERINGATAN JAGAT RAYA: BATARA KALA telah bangkit di pusat kepulauan!",
                    spawnDualBosses
                        ? "LEGENDS WARNING: BATARA KALA & NAGA ERAU manifest together upon Samosir Island!"
                        : "COSMIC WARNING: World Boss BATARA KALA has manifested at the heart of the archipelago!",
                    new Color(216, 92, 255));
            }
            SpawnUnit(NeutralPlayerId, UnitTypeId.GarudaPurba, bossPos + new Vector2(-60, -40));
            SpawnUnit(NeutralPlayerId, UnitTypeId.NagaBesukih, bossPos + new Vector2(60, 40));
            var bt = Map.WorldToTile(bossPos);
            SpawnBuilding(NeutralPlayerId, BuildingTypeId.CandiRetakan, bt.X - 1, bt.Y - 4, complete: true);
        }

        RecalculateSupply();
    }

    // ------------------------------------------------------------------ Entity Spawning

    public Unit? SpawnUnit(int playerId, UnitTypeId typeId, Vector2 position)
    {
        if (Units.Count >= HardUnitCap) return null;
        var def = GameCatalog.Units[typeId];
        var validPos = Map.FindNearestWalkable(position, def.Domain, 10);

        var u = new Unit
        {
            Id = _nextEntityId++,
            PlayerId = playerId,
            TypeId = typeId,
            Position = validPos,
            TargetPos = validPos,
            Hp = def.MaxHp,
            MaxHp = def.MaxHp,
            Mana = def.MaxMana,
            MaxMana = def.MaxMana,
            IsHero = def.Role == UnitRole.Hero,
            AnimTime = (float)(_rng.NextDouble() * 4.0)
        };
        Units.Add(u);
        _unitById[u.Id] = u;

        if ((uint)playerId < (uint)Players.Count)
            Players[playerId].UnitsTrained++;
        return u;
    }

    public Building? SpawnBuilding(int playerId, BuildingTypeId typeId, int tileX, int tileY, bool complete)
    {
        var def = GameCatalog.Buildings[typeId];
        if (!Map.InBounds(tileX, tileY) || !Map.InBounds(tileX + def.FootprintTiles - 1, tileY + def.FootprintTiles - 1))
            return null;

        float cx = (tileX + def.FootprintTiles * 0.5f) * ArchipelagoMap.TileSize;
        float cy = (tileY + def.FootprintTiles * 0.5f) * ArchipelagoMap.TileSize;
        var pos = new Vector2(cx, cy);

        int maxHp = def.MaxHp;
        if (Players[playerId].Faction == FactionId.SuryaNusantara)
            maxHp = (int)(maxHp * 1.15f); // Sumpah Palapa durability trait

        var b = new Building
        {
            Id = _nextEntityId++,
            PlayerId = playerId,
            TypeId = typeId,
            TileX = tileX,
            TileY = tileY,
            Position = pos,
            MaxHp = maxHp,
            Hp = complete ? maxHp : Math.Max(40, maxHp / 6),
            BuildProgress = complete ? 1f : 0.05f,
            RallyPoint = pos + new Vector2(0, def.FootprintTiles * ArchipelagoMap.TileSize * 0.72f)
        };
        Buildings.Add(b);
        _buildingById[b.Id] = b;
        Map.SetBuildingFootprint(tileX, tileY, def.FootprintTiles, true, def.RequiresCoast);
        return b;
    }

    public Unit? FindUnit(int id) => _unitById.TryGetValue(id, out var u) && u.Alive ? u : null;
    public Building? FindBuilding(int id) => _buildingById.TryGetValue(id, out var b) && b.Alive ? b : null;

    public bool AreEnemies(int pA, int pB)
    {
        if (pA == pB) return false;
        if ((uint)pA >= (uint)Players.Count || (uint)pB >= (uint)Players.Count) return false;
        return Players[pA].Team != Players[pB].Team;
    }

    // ------------------------------------------------------------------ Main Fixed-Step Update

    public void Step(float dt)
    {
        if (Outcome != MatchOutcome.Ongoing) return;

        ElapsedTime += dt;
        Environment.Update(dt, _rng);

        // 1. Rebuild Spatial Hash Grid in O(N) with zero allocations
        Spatial.Clear(Units.Count + 16);
        int aliveCount = 0;
        int humanCount = 0;
        for (int i = 0; i < Units.Count; i++)
        {
            var u = Units[i];
            if (!u.Alive) continue;
            Spatial.Insert(i, u.Position);
            aliveCount++;
            if (u.PlayerId == HumanPlayerId) humanCount++;
        }
        ActiveUnitCount = aliveCount;
        HumanUnitCount = humanCount;

        // 2. Process bounded A* pathfinding budget
        Pathfinding.ProcessBudget(Map, Units);

        // 3. Update Units (Economy, Movement, Separation, Combat, Hero Cooldowns)
        UpdateUnits(dt);

        // 4. Update Buildings (Production Queues, Turrets, Passive Income)
        UpdateBuildings(dt);

        // 5. Update Projectiles, Death Animations & Floating Text
        UpdateProjectiles(dt);
        UpdateDeathEffects(dt);
        UpdateFloatingTexts(dt);

        // 6. Update Territory Shrines, Artifact Pickups, Retakan Rifts, Boss & Survival Waves
        UpdateShrinesAndArtifacts(dt);
        UpdateRiftsAndWaves(dt);

        // 7. Update AI Commanders
        for (int i = 0; i < _aiCommanders.Count; i++)
            _aiCommanders[i].Update(this, dt);

        // 8. Periodic Fog of War refresh (every 8 sim ticks) & Ping decay
        if (++_fogTickCounter >= 8)
        {
            _fogTickCounter = 0;
            UpdateFogOfWar();
            RecalculateSupply();
            CheckMatchOutcome();
        }

        for (int i = ActivePings.Count - 1; i >= 0; i--)
        {
            var p = ActivePings[i];
            float rem = p.Duration - dt;
            if (rem <= 0f) ActivePings.RemoveAt(i);
            else ActivePings[i] = p with { Duration = rem };
        }

        // Compact dead units occasionally to keep arrays tight during long battles
        if (Units.Count > 200 && _fogTickCounter == 4)
            CompactDeadEntities();
    }

    private void UpdateUnits(float dt)
    {
        Span<int> neighbors = stackalloc int[48];
        int unitCount = Units.Count;

        for (int i = 0; i < unitCount; i++)
        {
            var u = Units[i];
            if (!u.Alive) continue;

            var def = u.Def;
            u.AnimTime += dt;
            if (u.AttackTimer > 0f) u.AttackTimer = MathF.Max(0f, u.AttackTimer - dt);
            if (u.AttackAnimTimer > 0f) u.AttackAnimTimer = MathF.Max(0f, u.AttackAnimTimer - dt * 3.4f);
            if (u.HitFlash > 0f) u.HitFlash = MathF.Max(0f, u.HitFlash - dt * 4f);
            if (u.BuffTimer > 0f) u.BuffTimer = MathF.Max(0f, u.BuffTimer - dt);
            if (u.RepathTimer > 0f) u.RepathTimer = MathF.Max(0f, u.RepathTimer - dt);

            // Movement trail VFX (Warcraft II footstep dust & warship foam wakes!)
            if (u.Velocity.LengthSquared() > 160f)
            {
                u.StepFxTimer -= dt;
                if (u.StepFxTimer <= 0f)
                {
                    if (def.Domain == UnitDomain.Naval)
                    {
                        u.StepFxTimer = 0.22f;
                        PendingVfx.Enqueue(new VfxBurst(VfxKind.WaterWake, u.Position, def.Radius * 1.1f, new Color(185, 245, 240, 145), Vector2.Normalize(u.Velocity)));
                    }
                    else if (def.Domain == UnitDomain.Land)
                    {
                        u.StepFxTimer = def.Role == UnitRole.Cavalry ? 0.16f : 0.34f;
                        PendingVfx.Enqueue(new VfxBurst(VfxKind.FootDust, u.Position + new Vector2(0, 8), def.Radius * 0.6f, new Color(204, 186, 146, 115)));
                    }
                }
            }

            if (u.IsHero)
            {
                u.Mana = MathF.Min(u.MaxMana, u.Mana + (4.5f + u.MysticismRank * 1.2f) * dt);
                for (int s = 0; s < u.SkillCooldowns.Length; s++)
                    if (u.SkillCooldowns[s] > 0f) u.SkillCooldowns[s] = MathF.Max(0f, u.SkillCooldowns[s] - dt);
                // Natural hero regen
                if (u.Hp < u.MaxHp && u.HitFlash <= 0f)
                    u.Hp = Math.Min(u.MaxHp, u.Hp + (int)MathF.Floor((u.AnimTime % 1f < dt ? 3 : 0)));
            }

            // Laut Selatan & Kutai Borneo Coastal/River Regeneration trait
            if (Players[u.PlayerId].Faction is FactionId.LautSelatan or FactionId.KutaiBorneo && def.Domain is UnitDomain.Amphibious or UnitDomain.Naval)
            {
                var tile = Map.GetTile(Map.WorldToTile(u.Position).X, Map.WorldToTile(u.Position).Y);
                if ((ArchipelagoMap.IsWater(tile) || tile == TileKind.ShallowFord) && u.Hp < u.MaxHp && u.AnimTime % 1f < dt)
                    u.Hp = Math.Min(u.MaxHp, u.Hp + 4);
            }

            // World Boss Batara Kala periodic AoE Rift Nova
            if (def.Role == UnitRole.WorldBoss)
            {
                _bossAbilityTimer -= dt;
                if (_bossAbilityTimer <= 0f)
                {
                    _bossAbilityTimer = 11f;
                    CastWorldBossNova(u);
                }
            }

            // Orang Bunian stealth shimmer when not attacking
            if (u.TypeId == UnitTypeId.OrangBunian)
                u.StealthAlpha = u.AttackTimer > 0.2f ? 1f : 0.45f;

            switch (u.Order)
            {
                case OrderType.Harvest:
                    TickWorkerHarvest(i, u, dt);
                    break;
                case OrderType.ReturnResource:
                    TickWorkerReturn(i, u, dt);
                    break;
                case OrderType.Build:
                    TickWorkerBuild(i, u, dt);
                    break;
                case OrderType.TradeRoute:
                    TickTradeShip(i, u, dt);
                    break;
                case OrderType.AttackTarget:
                    TickAttackTarget(i, u, dt);
                    break;
                case OrderType.AttackMove:
                case OrderType.Patrol:
                    TickAttackMoveOrPatrol(i, u, dt, neighbors);
                    break;
                case OrderType.Move:
                    if (!MoveUnitAlongPath(i, u, dt, neighbors))
                        u.Order = OrderType.Idle;
                    break;
                case OrderType.Hold:
                    AcquireAndFireLocalTarget(u, neighbors, chase: false);
                    break;
                default: // Idle: auto-acquire nearby enemies
                    AcquireAndFireLocalTarget(u, neighbors, chase: def.Role != UnitRole.Worker);
                    ApplySeparationOnly(i, u, dt, neighbors);
                    break;
            }
        }
    }

    private void TickWorkerHarvest(int idx, Unit u, float dt)
    {
        if (!_nodeById.TryGetValue(u.TargetResourceId, out var node) || node.Depleted)
        {
            node = FindNearestResource(u.Position, u.CarryingType);
            if (node == null) { u.Order = OrderType.Idle; return; }
            u.TargetResourceId = node.Id;
        }

        float dist = Vector2.Distance(u.Position, node.Position);
        if (dist > 44f)
        {
            u.TargetPos = node.Position;
            if (u.Waypoints.Count == 0 && u.RepathTimer <= 0f)
            {
                u.RepathTimer = 0.6f;
                Pathfinding.RequestPath(idx, u);
            }
            Span<int> nb = stackalloc int[24];
            MoveUnitAlongPath(idx, u, dt, nb);
            return;
        }

        u.HarvestTimer += dt;
        if (u.HarvestTimer >= 1.5f)
        {
            u.HarvestTimer = 0f;
            int yield = Players[u.PlayerId].Faction == FactionId.KutaiBorneo ? 18 : 15; // EXP-02 Golden Yupa +20% gather rate!
            int take = Math.Min(yield, node.Remaining);
            node.Remaining -= take;
            u.CarryingType = node.Type;
            u.CarryingAmount += take;
            if (u.CarryingAmount >= 15 || node.Depleted)
            {
                var drop = FindNearestDropOff(u.PlayerId, u.Position);
                if (drop != null)
                {
                    u.Order = OrderType.ReturnResource;
                    u.TargetPos = drop.Position;
                    Pathfinding.RequestPath(idx, u);
                }
                else
                {
                    // Instant fallback deposit if Pendopo was destroyed
                    Players[u.PlayerId].Resources.Add(u.CarryingType, u.CarryingAmount);
                    u.CarryingAmount = 0;
                }
            }
        }
    }

    private void TickWorkerReturn(int idx, Unit u, float dt)
    {
        var drop = FindNearestDropOff(u.PlayerId, u.Position);
        if (drop == null) { u.Order = OrderType.Idle; return; }

        float dist = Vector2.Distance(u.Position, drop.Position);
        if (dist > drop.Def.FootprintTiles * ArchipelagoMap.TileSize * 0.72f + 26f)
        {
            u.TargetPos = drop.Position;
            if (u.Waypoints.Count == 0 && u.RepathTimer <= 0f)
            {
                u.RepathTimer = 0.6f;
                Pathfinding.RequestPath(idx, u);
            }
            Span<int> nb = stackalloc int[24];
            MoveUnitAlongPath(idx, u, dt, nb);
            return;
        }

        if (u.CarryingAmount > 0)
        {
            Players[u.PlayerId].Resources.Add(u.CarryingType, u.CarryingAmount);
            if (u.PlayerId == HumanPlayerId)
                SpawnFloatingText(drop.Position + new Vector2(0, -24), $"+{u.CarryingAmount}", ResourceColor(u.CarryingType));
            u.CarryingAmount = 0;
        }

        // Return to previous resource node
        if (_nodeById.TryGetValue(u.TargetResourceId, out var node) && !node.Depleted)
        {
            u.Order = OrderType.Harvest;
            u.TargetPos = node.Position;
            Pathfinding.RequestPath(idx, u);
        }
        else
        {
            var next = FindNearestResource(u.Position, u.CarryingType);
            if (next != null) IssueHarvest(u, next);
            else u.Order = OrderType.Idle;
        }
    }

    private void TickWorkerBuild(int idx, Unit u, float dt)
    {
        var b = FindBuilding(u.BuildTargetId);
        if (b == null || b.IsComplete)
        {
            u.Order = OrderType.Idle;
            return;
        }

        float dist = Vector2.Distance(u.Position, b.Position);
        float reach = b.Def.FootprintTiles * ArchipelagoMap.TileSize * 0.7f + 34f;
        if (dist > reach)
        {
            u.TargetPos = b.Position;
            if (u.Waypoints.Count == 0 && u.RepathTimer <= 0f)
            {
                u.RepathTimer = 0.6f;
                Pathfinding.RequestPath(idx, u);
            }
            Span<int> nb = stackalloc int[24];
            MoveUnitAlongPath(idx, u, dt, nb);
            return;
        }

        float step = dt / MathF.Max(2f, b.Def.BuildTime);
        b.BuildProgress = MathF.Min(1f, b.BuildProgress + step);
        b.Hp = Math.Min(b.MaxHp, Math.Max(b.Hp, (int)(b.MaxHp * b.BuildProgress)));
        if (b.IsComplete)
        {
            b.Hp = b.MaxHp;
            u.Order = OrderType.Idle;
            RecalculateSupply();
            if (b.PlayerId == HumanPlayerId)
            {
                PendingAudio.Enqueue(new AudioCue(AudioCueKind.BuildingComplete, b.Position));
                SpawnFloatingText(b.Position + new Vector2(0, -28), b.Def.Name.Current, new Color(245, 206, 92));
            }
        }
    }

    private void TickTradeShip(int idx, Unit u, float dt)
    {
        Span<int> nb = stackalloc int[24];
        bool moving = MoveUnitAlongPath(idx, u, dt, nb);
        if (!moving)
        {
            // Arrived at trade buoy or dock! Award maritime Gold
            int bonus = Players[u.PlayerId].Faction switch
            {
                FactionId.Sriwijaya => 48,      // EXP-01 Strait Sovereignty +35% Trade Gold!
                FactionId.SuryaNusantara => 38,
                _ => 26
            };
            Players[u.PlayerId].Resources.Emas += bonus;
            if (u.PlayerId == HumanPlayerId)
                SpawnFloatingText(u.Position + new Vector2(0, -18), $"+{bonus} Emas", new Color(252, 212, 74));

            (u.TargetPos, u.PatrolOrigin) = (u.PatrolOrigin, u.TargetPos);
            Pathfinding.RequestPath(idx, u);
        }
    }

    private void TickAttackTarget(int idx, Unit u, float dt)
    {
        Vector2 targetPos;
        float targetRadius;
        if (u.TargetIsBuilding)
        {
            var tb = FindBuilding(u.TargetEntityId);
            if (tb == null) { u.Order = OrderType.Idle; return; }
            targetPos = tb.Position;
            targetRadius = tb.Def.FootprintTiles * ArchipelagoMap.TileSize * 0.48f;
        }
        else
        {
            var tu = FindUnit(u.TargetEntityId);
            if (tu == null) { u.Order = OrderType.Idle; return; }
            targetPos = tu.Position;
            targetRadius = tu.Def.Radius;
        }

        float dist = Vector2.Distance(u.Position, targetPos);
        if (dist <= u.Def.AttackRange + targetRadius + u.Def.Radius)
        {
            u.FacingX = targetPos.X >= u.Position.X ? 1f : -1f;
            if (u.AttackTimer <= 0f)
                ExecuteAttack(u, targetPos, u.TargetEntityId, u.TargetIsBuilding);
        }
        else
        {
            u.TargetPos = targetPos;
            if ((u.Waypoints.Count == 0 || u.RepathTimer <= 0f))
            {
                u.RepathTimer = 0.7f;
                Pathfinding.RequestPath(idx, u);
            }
            Span<int> nb = stackalloc int[28];
            MoveUnitAlongPath(idx, u, dt, nb);
        }
    }

    private void TickAttackMoveOrPatrol(int idx, Unit u, float dt, Span<int> neighbors)
    {
        if (AcquireAndFireLocalTarget(u, neighbors, chase: true))
            return;

        bool stillMoving = MoveUnitAlongPath(idx, u, dt, neighbors);
        if (!stillMoving)
        {
            if (u.Order == OrderType.Patrol)
            {
                (u.TargetPos, u.PatrolOrigin) = (u.PatrolOrigin, u.TargetPos);
                Pathfinding.RequestPath(idx, u);
            }
            else
            {
                u.Order = OrderType.Idle;
            }
        }
    }

    private bool AcquireAndFireLocalTarget(Unit u, Span<int> neighbors, bool chase)
    {
        var def = u.Def;
        if (def.AttackDamage <= 0) return false;

        float aggroRange = MathF.Max(def.AttackRange + 85f, def.Role == UnitRole.Worker ? 40f : 195f);
        int found = Spatial.QueryCircle(u.Position, aggroRange, neighbors);

        Unit? bestUnit = null;
        float bestDistSq = aggroRange * aggroRange;

        for (int k = 0; k < found; k++)
        {
            var cand = Units[neighbors[k]];
            if (!cand.Alive || !AreEnemies(u.PlayerId, cand.PlayerId)) continue;
            // Melee land units cannot strike Air units
            if (cand.Def.Domain == UnitDomain.Air && def.AttackRange < 60f && def.Domain != UnitDomain.Air) continue;

            float dSq = Vector2.DistanceSquared(u.Position, cand.Position);
            if (dSq < bestDistSq)
            {
                bestDistSq = dSq;
                bestUnit = cand;
            }
        }

        if (bestUnit != null)
        {
            float dist = MathF.Sqrt(bestDistSq);
            if (dist <= def.AttackRange + bestUnit.Def.Radius + def.Radius)
            {
                u.FacingX = bestUnit.Position.X >= u.Position.X ? 1f : -1f;
                if (u.AttackTimer <= 0f)
                    ExecuteAttack(u, bestUnit.Position, bestUnit.Id, false);
                return true;
            }
            if (chase)
            {
                u.TargetEntityId = bestUnit.Id;
                u.TargetIsBuilding = false;
                u.Order = OrderType.AttackTarget;
                return true;
            }
        }

        // Also check nearby hostile buildings
        if (def.Role != UnitRole.Worker)
        {
            Building? bestBld = null;
            float bDistSq = aggroRange * aggroRange;
            for (int b = 0; b < Buildings.Count; b++)
            {
                var cand = Buildings[b];
                if (!cand.Alive || !AreEnemies(u.PlayerId, cand.PlayerId)) continue;
                float dSq = Vector2.DistanceSquared(u.Position, cand.Position);
                if (dSq < bDistSq)
                {
                    bDistSq = dSq;
                    bestBld = cand;
                }
            }
            if (bestBld != null)
            {
                float dist = MathF.Sqrt(bDistSq);
                float br = bestBld.Def.FootprintTiles * ArchipelagoMap.TileSize * 0.48f;
                if (dist <= def.AttackRange + br + def.Radius)
                {
                    u.FacingX = bestBld.Position.X >= u.Position.X ? 1f : -1f;
                    if (u.AttackTimer <= 0f)
                        ExecuteAttack(u, bestBld.Position, bestBld.Id, true);
                    return true;
                }
                if (chase && u.Order != OrderType.Idle)
                {
                    u.TargetEntityId = bestBld.Id;
                    u.TargetIsBuilding = true;
                    u.Order = OrderType.AttackTarget;
                    return true;
                }
            }
        }
        return false;
    }

    private bool MoveUnitAlongPath(int idx, Unit u, float dt, Span<int> neighbors)
    {
        Vector2 waypoint = u.WaypointIndex < u.Waypoints.Count ? u.Waypoints[u.WaypointIndex] : u.TargetPos;
        Vector2 toGoal = waypoint - u.Position;
        float dist = toGoal.Length();

        if (dist < 14f)
        {
            if (u.WaypointIndex + 1 < u.Waypoints.Count)
            {
                u.WaypointIndex++;
                waypoint = u.Waypoints[u.WaypointIndex];
                toGoal = waypoint - u.Position;
                dist = toGoal.Length();
            }
            else
            {
                u.Velocity = Vector2.Zero;
                return false;
            }
        }

        Vector2 dir = dist > 0.001f ? toGoal / dist : Vector2.Zero;
        Vector2 sep = ComputeSeparation(idx, u, neighbors);
        Vector2 steer = dir + sep * 0.85f;
        if (steer.LengthSquared() > 0.0001f) steer = Vector2.Normalize(steer);

        float speed = u.EffectiveMoveSpeed;
        var def = u.Def;
        if (def.Domain == UnitDomain.Naval)
        {
            speed *= Environment.ComputeMonsoonSpeedBonus(steer);
            if (Players[u.PlayerId].Faction == FactionId.Sriwijaya) speed *= 1.15f; // EXP-01 Sriwijaya naval mastery!
        }
        else if (def.Domain == UnitDomain.Amphibious && Players[u.PlayerId].Faction == FactionId.LautSelatan)
        {
            var t = Map.GetTile(Map.WorldToTile(u.Position).X, Map.WorldToTile(u.Position).Y);
            if (ArchipelagoMap.IsWater(t) || t == TileKind.ShallowFord) speed *= 1.25f;
        }

        Vector2 candidate = Map.ClampWorld(u.Position + steer * speed * dt);
        var tile = Map.WorldToTile(candidate);
        if (Map.IsDomainWalkable(tile.X, tile.Y, def.Domain))
        {
            u.Position = candidate;
            u.Velocity = steer * speed;
            if (MathF.Abs(steer.X) > 0.1f) u.FacingX = steer.X >= 0 ? 1f : -1f;
        }
        else
        {
            // Slide along X or Y axis to avoid snagging on shoreline corners
            var cx = Map.ClampWorld(new Vector2(candidate.X, u.Position.Y));
            var cy = Map.ClampWorld(new Vector2(u.Position.X, candidate.Y));
            var tx = Map.WorldToTile(cx);
            var ty = Map.WorldToTile(cy);
            if (Map.IsDomainWalkable(tx.X, tx.Y, def.Domain)) u.Position = cx;
            else if (Map.IsDomainWalkable(ty.X, ty.Y, def.Domain)) u.Position = cy;
            else if (u.RepathTimer <= 0f)
            {
                u.RepathTimer = 0.8f;
                Pathfinding.RequestPath(idx, u);
            }
        }
        return true;
    }

    private void ApplySeparationOnly(int idx, Unit u, float dt, Span<int> neighbors)
    {
        Vector2 sep = ComputeSeparation(idx, u, neighbors);
        if (sep.LengthSquared() < 0.01f) return;
        Vector2 next = Map.ClampWorld(u.Position + sep * 42f * dt);
        var t = Map.WorldToTile(next);
        if (Map.IsDomainWalkable(t.X, t.Y, u.Def.Domain))
            u.Position = next;
    }

    private Vector2 ComputeSeparation(int idx, Unit u, Span<int> neighbors)
    {
        float myR = u.Def.Radius;
        int found = Spatial.QueryCircle(u.Position, myR * 2.5f, neighbors);
        Vector2 push = Vector2.Zero;

        for (int k = 0; k < found; k++)
        {
            int nIdx = neighbors[k];
            if (nIdx == idx) continue;
            var other = Units[nIdx];
            if (!other.Alive || other.Def.Domain != u.Def.Domain) continue;

            Vector2 diff = u.Position - other.Position;
            float minDist = myR + other.Def.Radius;
            float dSq = diff.LengthSquared();
            if (dSq < minDist * minDist && dSq > 0.001f)
            {
                float d = MathF.Sqrt(dSq);
                push += (diff / d) * ((minDist - d) / minDist);
            }
        }
        return push;
    }

    // ------------------------------------------------------------------ Combat & Hero Skills

    private void ExecuteAttack(Unit attacker, Vector2 targetPos, int targetId, bool isBuilding)
    {
        var def = attacker.Def;
        attacker.AttackTimer = def.AttackCooldown;
        attacker.AttackAnimTimer = 1.0f;
        Vector2 delta = targetPos - attacker.Position;
        attacker.AttackAimDir = delta.LengthSquared() > 1f ? Vector2.Normalize(delta) : new Vector2(attacker.FacingX, 0f);

        int damage = attacker.EffectiveAttack + Players[attacker.PlayerId].WeaponUpgradeLevel * 3;
        // Aliansi Hutan Jungle Blessing (+20% damage near forest)
        if (Players[attacker.PlayerId].Faction == FactionId.AliansiHutan)
        {
            var t = Map.GetTile(Map.WorldToTile(attacker.Position).X, Map.WorldToTile(attacker.Position).Y);
            if (t == TileKind.JungleForest) damage = (int)(damage * 1.20f);
        }

        if (def.ProjectileKind == 0)
        {
            ApplyDirectDamage(attacker.PlayerId, attacker.Id, targetId, isBuilding, targetPos, damage, def.SplashRadius);
            PendingAudio.Enqueue(new AudioCue(AudioCueKind.SwordHit, attacker.Position, 0.55f));
            Color slashCol = attacker.IsHero ? new Color(255, 226, 98) : new Color(235, 242, 252);
            PendingVfx.Enqueue(new VfxBurst(VfxKind.SlashArc, attacker.Position + attacker.AttackAimDir * (def.Radius * 0.9f), def.Radius * 1.35f, slashCol, attacker.AttackAimDir));
            PendingVfx.Enqueue(new VfxBurst(VfxKind.HitSpark, targetPos, 20f, new Color(255, 224, 130)));
        }
        else
        {
            Vector2 muzzle = attacker.Position + attacker.AttackAimDir * (def.Radius * 0.85f) + new Vector2(0, -6);
            SpawnProjectile(attacker.PlayerId, attacker.Id, muzzle, targetPos, targetId, isBuilding, damage, def.SplashRadius, def.ProjectileKind);
            if (def.ProjectileKind is 2 or 8)
            {
                PendingVfx.Enqueue(new VfxBurst(VfxKind.MuzzleFlash, muzzle, def.ProjectileKind == 8 ? 34f : 24f, new Color(255, 168, 48), attacker.AttackAimDir));
                if (def.ProjectileKind == 2 && attacker.PlayerId == HumanPlayerId) PendingCameraShake = MathF.Max(PendingCameraShake, 2.2f);
            }
            var cue = def.ProjectileKind is 2 or 8 ? AudioCueKind.CannonBoom : AudioCueKind.ArrowShot;
            PendingAudio.Enqueue(new AudioCue(cue, attacker.Position, 0.65f));
        }
    }

    private void SpawnProjectile(int ownerPlayer, int sourceUnitId, Vector2 start, Vector2 targetPos, int targetId, bool isBuilding, int damage, float splash, int kind)
    {
        float spd = kind == 2 ? 255f : kind == 5 ? 430f : kind == 8 ? 305f : 335f;
        Vector2 diff = targetPos - start;
        Vector2 vel = diff.LengthSquared() > 1f ? Vector2.Normalize(diff) * spd : new Vector2(spd, 0f);
        ref var p = ref Projectiles[_projCursor++ % MaxProjectiles];
        p = new Projectile
        {
            Active = true,
            OwnerPlayerId = ownerPlayer,
            SourceUnitId = sourceUnitId,
            StartPos = start,
            Position = start,
            Velocity = vel,
            TargetPos = targetPos,
            TargetUnitId = targetId,
            TargetIsBuilding = isBuilding,
            Speed = spd,
            Damage = damage,
            SplashRadius = splash,
            Kind = kind,
            Age = 0f
        };
    }

    private void UpdateProjectiles(float dt)
    {
        for (int i = 0; i < MaxProjectiles; i++)
        {
            ref var p = ref Projectiles[i];
            if (!p.Active) continue;

            p.Age += dt;
            if (!p.TargetIsBuilding && p.TargetUnitId > 0)
            {
                var tu = FindUnit(p.TargetUnitId);
                if (tu != null) p.TargetPos = tu.Position;
            }

            Vector2 to = p.TargetPos - p.Position;
            float dist = to.Length();
            float step = p.Speed * dt;

            if (dist <= step + 8f || p.Age > 4.5f)
            {
                p.Active = false;
                ApplyDirectDamage(p.OwnerPlayerId, p.SourceUnitId, p.TargetUnitId, p.TargetIsBuilding, p.TargetPos, p.Damage, p.SplashRadius);

                var vfx = p.Kind switch
                {
                    2 => VfxKind.CannonExplosion,
                    3 => VfxKind.WaterSplash,
                    4 => VfxKind.CurseNova,
                    5 => VfxKind.RiftLightning,
                    7 => VfxKind.CannonExplosion,
                    8 => VfxKind.FlameStream,
                    _ => VfxKind.HitSpark
                };
                var col = p.Kind switch
                {
                    2 => new Color(255, 148, 42),
                    3 => new Color(46, 232, 198),
                    4 => new Color(196, 78, 255),
                    5 => new Color(255, 226, 98),
                    7 => new Color(255, 92, 34),
                    8 => new Color(255, 112, 22),
                    _ => new Color(255, 215, 110)
                };
                PendingVfx.Enqueue(new VfxBurst(vfx, p.TargetPos, MathF.Max(22f, p.SplashRadius), col));
            }
            else
            {
                Vector2 dir = to / dist;
                p.Velocity = dir * p.Speed;
                p.Position += dir * step;
            }
        }
    }

    private void ApplyDirectDamage(int attackerPlayer, int sourceUnitId, int targetId, bool isBuilding, Vector2 impactPos, int rawDamage, float splashRadius)
    {
        if (splashRadius > 4f)
        {
            Span<int> hit = stackalloc int[48];
            int count = Spatial.QueryCircle(impactPos, splashRadius, hit);
            for (int i = 0; i < count; i++)
            {
                var u = Units[hit[i]];
                if (!u.Alive || !AreEnemies(attackerPlayer, u.PlayerId)) continue;
                float d = Vector2.Distance(impactPos, u.Position);
                if (d > splashRadius) continue;
                float falloff = 1f - 0.45f * (d / splashRadius);
                DamageUnit(attackerPlayer, sourceUnitId, u, (int)(rawDamage * falloff));
            }
            if (isBuilding && FindBuilding(targetId) is { } tb)
                DamageBuilding(attackerPlayer, tb, rawDamage);
            return;
        }

        if (isBuilding)
        {
            if (FindBuilding(targetId) is { } tb)
                DamageBuilding(attackerPlayer, tb, rawDamage);
        }
        else
        {
            if (FindUnit(targetId) is { } tu)
                DamageUnit(attackerPlayer, sourceUnitId, tu, rawDamage);
        }
    }

    private void DamageUnit(int attackerPlayer, int sourceUnitId, Unit victim, int rawDamage)
    {
        int armor = victim.EffectiveArmor + Players[victim.PlayerId].ArmorUpgradeLevel * 2;
        int final = Math.Max(3, rawDamage - armor);
        victim.Hp -= final;
        victim.HitFlash = 1f;

        // Alert human player if attacked
        if (victim.PlayerId == HumanPlayerId && ActivePings.Count < 4)
            ActivePings.Add(new MinimapPing(victim.Position, new Color(245, 72, 62), 2.4f));

        if (victim.Hp <= 0)
        {
            victim.Alive = false;
            victim.Selected = false;
            Players[attackerPlayer].EnemiesSlain++;

            // Warcraft II Death/Sinking Animation!
            SpawnDeathEffect(victim.Position, victim.Def.SpriteKey, victim.Def.Radius * 2.4f, victim.Def.Domain == UnitDomain.Naval, false, victim.FacingX, Players[victim.PlayerId].BannerColor);
            if (victim.Def.Domain == UnitDomain.Naval)
                PendingVfx.Enqueue(new VfxBurst(VfxKind.WaterSplash, victim.Position, 48f, new Color(185, 245, 242)));

            // Gold & XP bounty
            int goldBounty = victim.Def.Role switch
            {
                UnitRole.WorldBoss => 600,
                UnitRole.Monster => 95,
                UnitRole.Hero => 160,
                UnitRole.Warship => 55,
                _ => 18
            };
            Players[attackerPlayer].Resources.Emas += goldBounty;

            // Leak & Rangda Soul Tithe trait
            if (Players[attackerPlayer].Faction == FactionId.LeakRangda)
                Players[attackerPlayer].Resources.DupaSakti += 6;

            // Award XP to nearby allied Heroes
            int xpReward = victim.Def.Role switch
            {
                UnitRole.WorldBoss => 450,
                UnitRole.Monster => 90,
                UnitRole.Hero => 140,
                _ => 32
            };
            for (int i = 0; i < Units.Count; i++)
            {
                var h = Units[i];
                if (!h.Alive || !h.IsHero || h.PlayerId != attackerPlayer) continue;
                if (Vector2.DistanceSquared(h.Position, victim.Position) <= 360f * 360f)
                {
                    if (h.GainXp(xpReward))
                    {
                        PendingVfx.Enqueue(new VfxBurst(VfxKind.LevelUp, h.Position, 64f, new Color(255, 225, 92)));
                        PendingAudio.Enqueue(new AudioCue(AudioCueKind.LevelUp, h.Position));
                        SpawnFloatingText(h.Position + new Vector2(0, -34), $"LEVEL {h.Level}!", new Color(255, 232, 98));
                    }
                }
            }

            // World Boss & Mythic Monster Artifact Drop!
            if (victim.Def.Role is UnitRole.Monster or UnitRole.WorldBoss)
            {
                ArtifactId drop = (ArtifactId)(1 + _rng.Next(8));
                Artifacts.Add(new ArtifactDrop
                {
                    Id = _nextEntityId++,
                    Artifact = drop,
                    Position = victim.Position
                });
                Players[attackerPlayer].Resources.DupaSakti += victim.Def.Role == UnitRole.WorldBoss ? 250 : 35;

                if (victim.Def.Role == UnitRole.WorldBoss)
                {
                    PendingCameraShake = 9f;
                    string bossName = victim.TypeId == UnitTypeId.NagaErau ? "NAGA ERAU" : "BATARA KALA";
                    LogEvent(
                        $"{bossName} TELAH DITAKLUKKAN! Kejayaan abadi bagi Nusantara!",
                        $"{bossName} HAS BEEN VANQUISHED! Eternal glory illuminates Nusantara!",
                        new Color(255, 224, 96));
                }
            }
        }
    }

    private void DamageBuilding(int attackerPlayer, Building b, int rawDamage)
    {
        int final = Math.Max(4, rawDamage - b.Def.Armor);
        b.Hp -= final;
        b.HitFlash = 1f;

        if (b.PlayerId == HumanPlayerId && ActivePings.Count < 6)
            ActivePings.Add(new MinimapPing(b.Position, new Color(255, 72, 54), 3.0f));

        if (b.Hp <= 0)
        {
            b.Alive = false;
            b.Selected = false;
            Map.SetBuildingFootprint(b.TileX, b.TileY, b.Def.FootprintTiles, false, b.Def.RequiresCoast);
            SpawnDeathEffect(b.Position, b.Def.SpriteKey, b.Def.FootprintTiles * ArchipelagoMap.TileSize * 1.1f, false, true, 1f, Players[b.PlayerId].BannerColor);
            PendingVfx.Enqueue(new VfxBurst(VfxKind.BuildingCollapse, b.Position, 86f, new Color(255, 130, 42)));
            PendingCameraShake = MathF.Max(PendingCameraShake, 7.5f);
            PendingAudio.Enqueue(new AudioCue(AudioCueKind.CannonBoom, b.Position));
            Players[attackerPlayer].Resources.Emas += 85;
            RecalculateSupply();
        }
    }

    public bool CastHeroSkill(Unit hero, int skillIndex, Vector2? targetWorld = null)
    {
        if (!hero.Alive || !hero.IsHero) return false;
        var skills = hero.Def.HeroSkills;
        if (skills == null || (uint)skillIndex >= (uint)skills.Length) return false;
        if (hero.SkillCooldowns[skillIndex] > 0f) return false;

        var skill = skills[skillIndex];
        var player = Players[hero.PlayerId];
        if (player.Resources.DupaSakti < skill.DupaCost)
        {
            if (hero.PlayerId == HumanPlayerId)
                SpawnFloatingText(hero.Position + new Vector2(0, -28), Loc.T("Dupa Sakti Kurang!", "Need Sacred Incense!"), new Color(216, 118, 255));
            return false;
        }

        player.Resources.DupaSakti -= skill.DupaCost;
        hero.SkillCooldowns[skillIndex] = skill.Cooldown * MathF.Max(0.6f, 1f - hero.MysticismRank * 0.08f);
        float powerMult = 1f + (hero.Level - 1) * 0.14f + hero.MysticismRank * 0.18f;
        Vector2 origin = targetWorld ?? hero.Position;
        if (Vector2.Distance(origin, hero.Position) > 260f)
            origin = hero.Position + Vector2.Normalize(origin - hero.Position) * 240f;

        Span<int> hits = stackalloc int[64];

        switch (skill.EffectKind)
        {
            case SkillEffectKind.WarCryAura:
            {
                int count = Spatial.QueryCircle(hero.Position, skill.Radius, hits);
                for (int i = 0; i < count; i++)
                {
                    var ally = Units[hits[i]];
                    if (!ally.Alive || AreEnemies(hero.PlayerId, ally.PlayerId)) continue;
                    ally.Hp = Math.Min(ally.MaxHp, ally.Hp + (int)(skill.Power * powerMult));
                    ally.BuffTimer = 10f;
                    ally.BuffDamageBonus = 10 + hero.CommandRank * 4;
                }
                PendingVfx.Enqueue(new VfxBurst(VfxKind.GoldenAura, hero.Position, skill.Radius, new Color(255, 214, 78)));
                break;
            }
            case SkillEffectKind.ShockwaveStrike:
            case SkillEffectKind.TidalWave:
            case SkillEffectKind.DarkCurse:
            {
                int count = Spatial.QueryCircle(origin, skill.Radius, hits);
                int dmg = (int)(skill.Power * powerMult);
                for (int i = 0; i < count; i++)
                {
                    var foe = Units[hits[i]];
                    if (!foe.Alive || !AreEnemies(hero.PlayerId, foe.PlayerId)) continue;
                    if (Vector2.Distance(origin, foe.Position) <= skill.Radius)
                        DamageUnit(hero.PlayerId, hero.Id, foe, dmg);
                }
                var vfx = skill.EffectKind switch
                {
                    SkillEffectKind.TidalWave => VfxKind.WaterSplash,
                    SkillEffectKind.DarkCurse => VfxKind.CurseNova,
                    _ => VfxKind.RiftLightning
                };
                var col = skill.EffectKind switch
                {
                    SkillEffectKind.TidalWave => new Color(36, 232, 198),
                    SkillEffectKind.DarkCurse => new Color(196, 68, 255),
                    _ => new Color(255, 206, 72)
                };
                PendingVfx.Enqueue(new VfxBurst(vfx, origin, skill.Radius, col));
                break;
            }
            case SkillEffectKind.SummonGuardians:
            {
                UnitTypeId summonType = hero.PlayerId < Players.Count ? Players[hero.PlayerId].Faction switch
                {
                    FactionId.LautSelatan => UnitTypeId.PrajuritOmbak,
                    FactionId.LeakRangda => UnitTypeId.LeakTerbang,
                    FactionId.AliansiHutan => UnitTypeId.PemburuDayak,
                    FactionId.Sriwijaya => UnitTypeId.LaksamanaSriwijaya,
                    FactionId.KutaiBorneo => UnitTypeId.KsatriaYupaKutai,
                    FactionId.MalukuTimur => UnitTypeId.PrajuritAsmat,
                    _ => UnitTypeId.Jawara
                } : UnitTypeId.Jawara;
                int qty = Math.Max(2, (int)skill.Power);
                for (int s = 0; s < qty; s++)
                {
                    float a = s * (MathF.PI * 2f / qty);
                    SpawnUnit(hero.PlayerId, summonType, hero.Position + new Vector2(MathF.Cos(a) * 44f, MathF.Sin(a) * 44f));
                }
                PendingVfx.Enqueue(new VfxBurst(VfxKind.GoldenAura, hero.Position, 88f, new Color(138, 235, 198)));
                break;
            }
            case SkillEffectKind.IronShield:
            {
                hero.Hp = Math.Min(hero.MaxHp, hero.Hp + (int)(skill.Power * powerMult));
                hero.BuffTimer = 9f;
                hero.BuffDamageBonus = 14f;
                PendingVfx.Enqueue(new VfxBurst(VfxKind.GoldenAura, hero.Position, 76f, new Color(255, 230, 128)));
                break;
            }
        }

        PendingAudio.Enqueue(new AudioCue(AudioCueKind.HeroSkill, origin));
        SpawnFloatingText(hero.Position + new Vector2(0, -34), skill.Name.Current, new Color(255, 224, 102));
        return true;
    }

    public bool UpgradeHeroSkillBranch(Unit hero, SkillBranch branch)
    {
        if (!hero.Alive || !hero.IsHero || hero.SkillPoints <= 0) return false;
        hero.SkillPoints--;
        switch (branch)
        {
            case SkillBranch.Warfare:
                hero.WarfareRank++;
                hero.MaxHp += 40;
                hero.Hp += 40;
                break;
            case SkillBranch.Mysticism:
                hero.MysticismRank++;
                hero.MaxMana += 35;
                hero.Mana = hero.MaxMana;
                break;
            case SkillBranch.Command:
                hero.CommandRank++;
                hero.MaxHp += 30;
                hero.Hp += 30;
                break;
        }
        PendingVfx.Enqueue(new VfxBurst(VfxKind.LevelUp, hero.Position, 56f, new Color(255, 226, 108)));
        PendingAudio.Enqueue(new AudioCue(AudioCueKind.LevelUp, hero.Position));
        return true;
    }

    private void CastWorldBossNova(Unit boss)
    {
        Span<int> hits = stackalloc int[64];
        int count = Spatial.QueryCircle(boss.Position, 220f, hits);
        bool hitAny = false;
        for (int i = 0; i < count; i++)
        {
            var u = Units[hits[i]];
            if (!u.Alive || !AreEnemies(boss.PlayerId, u.PlayerId)) continue;
            DamageUnit(boss.PlayerId, boss.Id, u, 72);
            hitAny = true;
        }
        if (hitAny)
        {
            bool isNaga = boss.TypeId == UnitTypeId.NagaErau;
            PendingVfx.Enqueue(new VfxBurst(isNaga ? VfxKind.WaterSplash : VfxKind.CurseNova, boss.Position, 210f, isNaga ? new Color(36, 240, 198) : new Color(216, 72, 255)));
            PendingCameraShake = MathF.Max(PendingCameraShake, 6.5f);
            PendingAudio.Enqueue(new AudioCue(AudioCueKind.RiftOpen, boss.Position));
            SpawnFloatingText(boss.Position + new Vector2(0, -40), isNaga ? "PUSARAN NAGA ERAU!" : "MURKA BATARA KALA!", isNaga ? new Color(68, 255, 214) : new Color(235, 96, 255));
            // Summon 2 Banaspati/Ombak guardians when injured
            if (boss.Hp < boss.MaxHp * 0.65f && Units.Count < HardUnitCap - 10)
            {
                var summon = isNaga ? UnitTypeId.PrajuritOmbak : UnitTypeId.Banaspati;
                SpawnUnit(NeutralPlayerId, summon, boss.Position + new Vector2(-46, 24));
                SpawnUnit(NeutralPlayerId, summon, boss.Position + new Vector2(46, -24));
            }
        }
    }

    // ------------------------------------------------------------------ Buildings

    private void UpdateBuildings(float dt)
    {
        Span<int> nearby = stackalloc int[32];

        for (int i = 0; i < Buildings.Count; i++)
        {
            var b = Buildings[i];
            if (!b.Alive) continue;
            if (b.HitFlash > 0f) b.HitFlash = MathF.Max(0f, b.HitFlash - dt * 4f);
            if (!b.IsComplete) continue;

            var def = b.Def;

            // Warcraft II Burning & Smoking Damage Plumes on damaged buildings!
            if (b.IsComplete && b.Hp < b.MaxHp * 0.55f && _rng.NextDouble() < dt * 4.5f)
            {
                bool critical = b.Hp < b.MaxHp * 0.30f;
                PendingVfx.Enqueue(new VfxBurst(VfxKind.BuildingSmoke, b.Position + new Vector2(_rng.Next(-22, 22), _rng.Next(-24, 6)), critical ? 28f : 18f, critical ? new Color(255, 118, 28) : new Color(72, 66, 62, 180)));
            }

            // Passive resource income (Lumbung Padi -> Pangan, Padepokan -> Dupa, Benteng Rempah -> Spice Gold & Food!)
            b.PassiveIncomeTimer += dt;
            if (b.PassiveIncomeTimer >= 4.0f)
            {
                b.PassiveIncomeTimer = 0f;
                if (b.TypeId == BuildingTypeId.LumbungPadi)
                    Players[b.PlayerId].Resources.Pangan += 10;
                else if (b.TypeId is BuildingTypeId.Padepokan or BuildingTypeId.KuilRangda or BuildingTypeId.AltarLautSelatan)
                    Players[b.PlayerId].Resources.DupaSakti += 6;
                else if (b.TypeId == BuildingTypeId.BentengRempahMaluku)
                {
                    Players[b.PlayerId].Resources.Emas += 14;
                    Players[b.PlayerId].Resources.Pangan += 10;
                }
                else if (b.TypeId == BuildingTypeId.IstanaSurya)
                {
                    Players[b.PlayerId].Resources.Emas += 14;
                    Players[b.PlayerId].Resources.DupaSakti += 8;
                }
            }

            // Defensive Turret firing (Candi Penjaga, Pendopo Agung, Istana Surya)
            if (def.HasTurret)
            {
                b.TurretTimer -= dt;
                if (b.TurretTimer <= 0f)
                {
                    int n = Spatial.QueryCircle(b.Position, def.TurretRange, nearby);
                    Unit? target = null;
                    float best = def.TurretRange * def.TurretRange;
                    for (int k = 0; k < n; k++)
                    {
                        var u = Units[nearby[k]];
                        if (!u.Alive || !AreEnemies(b.PlayerId, u.PlayerId)) continue;
                        float d = Vector2.DistanceSquared(b.Position, u.Position);
                        if (d < best) { best = d; target = u; }
                    }
                    if (target != null)
                    {
                        b.TurretTimer = 1.25f;
                        SpawnProjectile(b.PlayerId, 0, b.Position + new Vector2(0, -24), target.Position, target.Id, false, def.TurretDamage, 18f, 7);
                        PendingAudio.Enqueue(new AudioCue(AudioCueKind.ArrowShot, b.Position, 0.45f));
                    }
                }
            }

            // Unit Training Queue
            if (b.TrainQueue.Count > 0)
            {
                var nextUnit = b.TrainQueue.Peek();
                var uDef = GameCatalog.Units[nextUnit];
                b.TrainProgress += dt / MathF.Max(1.5f, uDef.TrainTime);
                if (b.TrainProgress >= 1f)
                {
                    var p = Players[b.PlayerId];
                    if (p.SupplyUsed + uDef.SupplyCost <= p.SupplyCap)
                    {
                        b.TrainQueue.Dequeue();
                        b.TrainProgress = 0f;
                        var spawnPos = Map.FindNearestWalkable(b.Position + new Vector2(0, def.FootprintTiles * 18f), uDef.Domain, 10);
                        var created = SpawnUnit(b.PlayerId, nextUnit, spawnPos);
                        if (created != null)
                        {
                            if (uDef.Role == UnitRole.TradeShip && Map.TradeBuoys.Count > 0)
                            {
                                created.Order = OrderType.TradeRoute;
                                created.PatrolOrigin = spawnPos;
                                created.TargetPos = Map.TradeBuoys[_rng.Next(Map.TradeBuoys.Count)];
                            }
                            else
                            {
                                IssueMove(created, b.RallyPoint);
                            }
                            if (b.PlayerId == HumanPlayerId)
                                PendingAudio.Enqueue(new AudioCue(AudioCueKind.UnitTrained, created.Position, 0.7f));
                        }
                        RecalculateSupply();
                    }
                    else
                    {
                        b.TrainProgress = 1f; // paused waiting for Lumbung Padi supply
                    }
                }
            }
        }
    }

    // ------------------------------------------------------------------ Shrines, Artifacts, Rifts & Waves

    private void UpdateShrinesAndArtifacts(float dt)
    {
        Span<int> nearby = stackalloc int[32];

        // Shrines capture & passive Dupa/Gold
        for (int p = 0; p < Players.Count; p++) Players[p].ShrinesControlled = 0;

        for (int s = 0; s < Shrines.Count; s++)
        {
            var shrine = Shrines[s];
            int count = Spatial.QueryCircle(shrine.Position, 130f, nearby);
            int dominantPlayer = -1;
            bool contested = false;

            for (int k = 0; k < count; k++)
            {
                var u = Units[nearby[k]];
                if (!u.Alive || Players[u.PlayerId].IsNeutral) continue;
                if (dominantPlayer == -1) dominantPlayer = u.PlayerId;
                else if (Players[dominantPlayer].Team != Players[u.PlayerId].Team) { contested = true; break; }
            }

            if (!contested && dominantPlayer != -1 && dominantPlayer != shrine.OwnerPlayerId)
            {
                if (shrine.CapturingPlayerId != dominantPlayer)
                {
                    shrine.CapturingPlayerId = dominantPlayer;
                    shrine.CaptureProgress = 0f;
                }
                shrine.CaptureProgress += dt * 16f;
                if (shrine.CaptureProgress >= 100f)
                {
                    shrine.OwnerPlayerId = dominantPlayer;
                    shrine.CaptureProgress = 100f;
                    PendingVfx.Enqueue(new VfxBurst(VfxKind.GoldenAura, shrine.Position, 110f, Players[dominantPlayer].BannerColor));
                    ActivePings.Add(new MinimapPing(shrine.Position, Players[dominantPlayer].BannerColor, 4f));
                    LogEvent(
                        $"{shrine.NameId} dikuasai oleh {Players[dominantPlayer].Name}!",
                        $"{shrine.NameEn} has been captured by {Players[dominantPlayer].Name}!",
                        Players[dominantPlayer].BannerColor);
                }
            }

            if (shrine.OwnerPlayerId >= 0)
            {
                Players[shrine.OwnerPlayerId].ShrinesControlled++;
                Players[shrine.OwnerPlayerId].ConquestScore += dt * 2.5f;
                if (ElapsedTime % 3f < dt)
                {
                    Players[shrine.OwnerPlayerId].Resources.DupaSakti += 4;
                    Players[shrine.OwnerPlayerId].Resources.Emas += 8;
                }
            }
        }

        // Pusaka Artifact pickups by Heroes
        for (int a = 0; a < Artifacts.Count; a++)
        {
            var drop = Artifacts[a];
            if (drop.Collected) continue;
            drop.PulseTime += dt;

            int count = Spatial.QueryCircle(drop.Position, 48f, nearby);
            for (int k = 0; k < count; k++)
            {
                var u = Units[nearby[k]];
                if (!u.Alive || !u.IsHero || Players[u.PlayerId].IsNeutral) continue;
                if (u.TryEquipArtifact(drop.Artifact))
                {
                    drop.Collected = true;
                    var artDef = GameCatalog.Artifacts[drop.Artifact];
                    PendingVfx.Enqueue(new VfxBurst(VfxKind.LevelUp, u.Position, 80f, new Color(255, 224, 92)));
                    PendingAudio.Enqueue(new AudioCue(AudioCueKind.ArtifactFound, u.Position));
                    SpawnFloatingText(u.Position + new Vector2(0, -34), artDef.Name.Current, new Color(255, 226, 98));
                    LogEvent(
                        $"{u.Def.Name.Id} menemukan Pusaka Legendaris: {artDef.Name.Id}!",
                        $"{u.Def.Name.En} claimed Legendary Pusaka: {artDef.Name.En}!",
                        new Color(255, 212, 76));
                    break;
                }
            }
        }
    }

    private void UpdateRiftsAndWaves(float dt)
    {
        // Periodic Retakan Jagat Raya Surges
        _riftSurgeTimer -= dt;
        if (_riftSurgeTimer <= 0f)
        {
            _riftSurgeTimer = Config.Mode == GameMode.MythologyWar ? 48f : 78f;
            if (Map.RiftAnchorPoints.Count > 0 && Units.Count < HardUnitCap - 20)
            {
                var pt = Map.RiftAnchorPoints[_rng.Next(Map.RiftAnchorPoints.Count)];
                UnitTypeId[] riftSpawns = [UnitTypeId.Banaspati, UnitTypeId.GenderuwoAgung, UnitTypeId.GarudaPurba, UnitTypeId.HarimauJadiJadian];
                var mType = riftSpawns[_rng.Next(riftSpawns.Length)];
                SpawnUnit(NeutralPlayerId, mType, pt + new Vector2(36, -24));
                PendingVfx.Enqueue(new VfxBurst(VfxKind.RiftLightning, pt, 120f, new Color(196, 86, 255)));
                PendingAudio.Enqueue(new AudioCue(AudioCueKind.RiftOpen, pt));
                ActivePings.Add(new MinimapPing(pt, new Color(196, 86, 255), 5f));
                LogEvent(
                    $"Retakan Jagat Raya bergejolak! {GameCatalog.Units[mType].Name.Id} muncul!",
                    $"A Jagat Raya Rift surges! {GameCatalog.Units[mType].Name.En} emerges!",
                    new Color(196, 108, 255));
            }
        }

        // Survival Mode escalating waves
        if (Config.Mode == GameMode.Survival)
        {
            _survivalWaveTimer -= dt;
            if (_survivalWaveTimer <= 0f)
            {
                SurvivalWave++;
                _survivalWaveTimer = MathF.Max(22f, 40f - SurvivalWave * 1.5f);
                Vector2 enemySpawn = Map.PlayerSpawns.Count > 1 ? Map.PlayerSpawns[1] : Map.TileCenter(Map.Width - 14, 14);
                Vector2 humanBase = Map.PlayerSpawns[0];

                UnitTypeId[] pool = [UnitTypeId.LeakTerbang, UnitTypeId.SilumanBuaya, UnitTypeId.BarongTerkutuk, UnitTypeId.Banaspati, UnitTypeId.PrajuritOmbak];
                int waveCount = 4 + SurvivalWave * 2;
                for (int w = 0; w < waveCount; w++)
                {
                    var spawned = SpawnUnit(1, pool[_rng.Next(pool.Length)], enemySpawn + new Vector2(_rng.Next(-80, 80), _rng.Next(-80, 80)));
                    if (spawned != null) IssueAttackMove(spawned, humanBase);
                }

                if (SurvivalWave % 4 == 0)
                {
                    var boss = SpawnUnit(1, UnitTypeId.BataraKala, enemySpawn);
                    if (boss != null) IssueAttackMove(boss, humanBase);
                }

                LogEvent(
                    $"Gelombang Bertahan Hidup #{SurvivalWave} menyerbu Nusantara!",
                    $"Survival Wave #{SurvivalWave} marches upon your stronghold!",
                    new Color(245, 96, 78));
            }
        }
    }

    // ------------------------------------------------------------------ RTS Command API

    public void IssueMove(Unit u, Vector2 worldPos)
    {
        if (!u.Alive) return;
        u.Order = OrderType.Move;
        u.TargetPos = Map.ClampWorld(worldPos);
        u.TargetEntityId = 0;
        u.Waypoints.Clear();
        int idx = Units.IndexOf(u);
        if (idx >= 0) Pathfinding.RequestPath(idx, u);
    }

    public void IssueAttackMove(Unit u, Vector2 worldPos)
    {
        if (!u.Alive) return;
        u.Order = OrderType.AttackMove;
        u.TargetPos = Map.ClampWorld(worldPos);
        u.TargetEntityId = 0;
        u.Waypoints.Clear();
        int idx = Units.IndexOf(u);
        if (idx >= 0) Pathfinding.RequestPath(idx, u);
    }

    public void IssuePatrol(Unit u, Vector2 worldPos)
    {
        if (!u.Alive) return;
        u.Order = OrderType.Patrol;
        u.PatrolOrigin = u.Position;
        u.TargetPos = Map.ClampWorld(worldPos);
        u.Waypoints.Clear();
        int idx = Units.IndexOf(u);
        if (idx >= 0) Pathfinding.RequestPath(idx, u);
    }

    public void IssueAttackUnit(Unit u, Unit target)
    {
        if (!u.Alive || !target.Alive) return;
        u.Order = OrderType.AttackTarget;
        u.TargetEntityId = target.Id;
        u.TargetIsBuilding = false;
        u.TargetPos = target.Position;
        u.Waypoints.Clear();
        int idx = Units.IndexOf(u);
        if (idx >= 0) Pathfinding.RequestPath(idx, u);
    }

    public void IssueAttackBuilding(Unit u, Building target)
    {
        if (!u.Alive || !target.Alive) return;
        u.Order = OrderType.AttackTarget;
        u.TargetEntityId = target.Id;
        u.TargetIsBuilding = true;
        u.TargetPos = target.Position;
        u.Waypoints.Clear();
        int idx = Units.IndexOf(u);
        if (idx >= 0) Pathfinding.RequestPath(idx, u);
    }

    public void IssueHarvest(Unit worker, ResourceNode node)
    {
        if (!worker.Alive || worker.Def.Role != UnitRole.Worker || node.Depleted) return;
        worker.Order = OrderType.Harvest;
        worker.TargetResourceId = node.Id;
        worker.CarryingType = node.Type;
        worker.TargetPos = node.Position;
        worker.Waypoints.Clear();
        int idx = Units.IndexOf(worker);
        if (idx >= 0) Pathfinding.RequestPath(idx, worker);
    }

    public void IssueStop(Unit u)
    {
        u.Order = OrderType.Idle;
        u.TargetEntityId = 0;
        u.Waypoints.Clear();
    }

    public void IssueHold(Unit u)
    {
        u.Order = OrderType.Hold;
        u.TargetEntityId = 0;
        u.Waypoints.Clear();
    }

    public Building? TryPlaceBuilding(int playerId, BuildingTypeId typeId, int tileX, int tileY, Unit? assignedWorker = null)
    {
        var def = GameCatalog.Buildings[typeId];
        var player = Players[playerId];
        if (!player.Resources.CanAfford(def.Cost)) return null;
        if (!Map.CanPlaceBuilding(tileX, tileY, def.FootprintTiles, def.RequiresCoast)) return null;

        player.Resources.Spend(def.Cost);
        var b = SpawnBuilding(playerId, typeId, tileX, tileY, complete: false);
        if (b == null) return null;

        var builder = assignedWorker ?? FindIdleOrNearestWorker(playerId, b.Position);
        if (builder != null)
        {
            builder.Order = OrderType.Build;
            builder.BuildTargetId = b.Id;
            builder.TargetPos = b.Position;
            int idx = Units.IndexOf(builder);
            if (idx >= 0) Pathfinding.RequestPath(idx, builder);
        }
        return b;
    }

    public bool TryQueueUnitTraining(Building b, UnitTypeId unitType)
    {
        if (!b.Alive || !b.IsComplete || b.TrainQueue.Count >= 5) return false;
        var player = Players[b.PlayerId];
        var uDef = GameCatalog.Units[unitType];
        if (!player.Resources.CanAfford(uDef.Cost)) return false;

        // Only allow 1 instance of a specific Hero per player
        if (uDef.Role == UnitRole.Hero)
        {
            bool alreadyExists = Units.Any(u => u.Alive && u.PlayerId == b.PlayerId && u.TypeId == unitType)
                                 || b.TrainQueue.Contains(unitType);
            if (alreadyExists) return false;
        }

        player.Resources.Spend(uDef.Cost);
        b.TrainQueue.Enqueue(unitType);
        return true;
    }

    public bool TryResearchUpgrade(int playerId, bool isWeapon)
    {
        var p = Players[playerId];
        int level = isWeapon ? p.WeaponUpgradeLevel : p.ArmorUpgradeLevel;
        if (level >= 3) return false;
        var cost = new ResourceBank(0, 60 + level * 40, 40 + level * 30, 120 + level * 80, 20 + level * 20);
        if (!p.Resources.CanAfford(cost)) return false;
        p.Resources.Spend(cost);
        if (isWeapon) p.WeaponUpgradeLevel++;
        else p.ArmorUpgradeLevel++;

        if (playerId == HumanPlayerId)
        {
            PendingAudio.Enqueue(new AudioCue(AudioCueKind.LevelUp, Map.PlayerSpawns[0]));
            LogEvent(
                isWeapon ? $"Keris & Senjata ditempa ke Tingkat {p.WeaponUpgradeLevel}!" : $"Zirah Keraton ditingkatkan ke Tingkat {p.ArmorUpgradeLevel}!",
                isWeapon ? $"Keris & Weapons forged to Tier {p.WeaponUpgradeLevel}!" : $"Royal Armor reinforced to Tier {p.ArmorUpgradeLevel}!",
                new Color(245, 202, 76));
        }
        return true;
    }

    /// <summary>Spawns a large formation for 500–1,000 unit benchmark / sandbox clashes.</summary>
    public void SpawnEpicArmyStressTest(int unitsPerSide)
    {
        Vector2 left = Map.TileCenter(Map.Width / 2 - 14, Map.Height / 2);
        Vector2 right = Map.TileCenter(Map.Width / 2 + 14, Map.Height / 2);
        UnitTypeId[] p0Types = [UnitTypeId.Jawara, UnitTypeId.PrajuritTombak, UnitTypeId.PemanahKeraton, UnitTypeId.PenunggangKudaSumba];
        UnitTypeId[] p1Types = [UnitTypeId.PrajuritOmbak, UnitTypeId.SilumanBuaya, UnitTypeId.LeakTerbang, UnitTypeId.DuyungTempur];

        for (int i = 0; i < unitsPerSide; i++)
        {
            float ox = (i % 20 - 10) * 18f;
            float oy = (i / 20 - 10) * 18f;
            var u0 = SpawnUnit(0, p0Types[i % p0Types.Length], left + new Vector2(ox, oy));
            if (u0 != null) IssueAttackMove(u0, right);
            var u1 = SpawnUnit(1, p1Types[i % p1Types.Length], right + new Vector2(ox, oy));
            if (u1 != null) IssueAttackMove(u1, left);
        }
    }

    // ------------------------------------------------------------------ Helpers & Victory

    public ResourceNode? FindNearestResource(Vector2 pos, ResourceType? preferred = null)
    {
        ResourceNode? best = null;
        float bestDist = float.MaxValue;
        for (int i = 0; i < ResourceNodes.Count; i++)
        {
            var n = ResourceNodes[i];
            if (n.Depleted) continue;
            if (preferred.HasValue && n.Type != preferred.Value) continue;
            float d = Vector2.DistanceSquared(pos, n.Position);
            if (d < bestDist) { bestDist = d; best = n; }
        }
        if (best == null && preferred.HasValue)
            return FindNearestResource(pos, null);
        return best;
    }

    public Building? FindNearestDropOff(int playerId, Vector2 pos)
    {
        Building? best = null;
        float bestDist = float.MaxValue;
        for (int i = 0; i < Buildings.Count; i++)
        {
            var b = Buildings[i];
            if (!b.Alive || !b.IsComplete || b.PlayerId != playerId || !b.Def.IsDropOff) continue;
            float d = Vector2.DistanceSquared(pos, b.Position);
            if (d < bestDist) { bestDist = d; best = b; }
        }
        return best;
    }

    private Unit? FindIdleOrNearestWorker(int playerId, Vector2 pos)
    {
        Unit? best = null;
        float bestScore = float.MaxValue;
        for (int i = 0; i < Units.Count; i++)
        {
            var u = Units[i];
            if (!u.Alive || u.PlayerId != playerId || u.Def.Role != UnitRole.Worker) continue;
            float penalty = u.Order == OrderType.Idle ? 0f : 300f;
            float score = Vector2.Distance(pos, u.Position) + penalty;
            if (score < bestScore) { bestScore = score; best = u; }
        }
        return best;
    }

    public void UpdateFogOfWar()
    {
        HumanFog.BeginVisionUpdate();
        int humanTeam = Players[HumanPlayerId].Team;
        for (int i = 0; i < Units.Count; i++)
        {
            var u = Units[i];
            if (!u.Alive || Players[u.PlayerId].Team != humanTeam) continue;
            var t = Map.WorldToTile(u.Position);
            HumanFog.StampVision(t.X, t.Y, Math.Max(3, (int)(u.Def.SightRange / ArchipelagoMap.TileSize)));
        }
        for (int i = 0; i < Buildings.Count; i++)
        {
            var b = Buildings[i];
            if (!b.Alive || Players[b.PlayerId].Team != humanTeam) continue;
            var t = Map.WorldToTile(b.Position);
            HumanFog.StampVision(t.X, t.Y, Math.Max(4, (int)(b.Def.SightRange / ArchipelagoMap.TileSize)));
        }
    }

    public void RecalculateSupply()
    {
        for (int p = 0; p < Players.Count; p++)
        {
            Players[p].SupplyUsed = 0;
            Players[p].SupplyCap = 10;
        }
        for (int i = 0; i < Units.Count; i++)
        {
            var u = Units[i];
            if (u.Alive) Players[u.PlayerId].SupplyUsed += u.Def.SupplyCost;
        }
        for (int i = 0; i < Buildings.Count; i++)
        {
            var b = Buildings[i];
            if (b.Alive && b.IsComplete)
                Players[b.PlayerId].SupplyCap = Math.Min(250, Players[b.PlayerId].SupplyCap + b.Def.SupplyProvided);
        }
    }

    private void CheckMatchOutcome()
    {
        if (ElapsedTime < 5f) return;

        bool humanHasBase = Buildings.Any(b => b.Alive && b.PlayerId == HumanPlayerId);
        bool humanHasUnits = Units.Any(u => u.Alive && u.PlayerId == HumanPlayerId);
        if (!humanHasBase && !humanHasUnits)
        {
            SetOutcome(MatchOutcome.Defeat,
                "Seluruh markas dan pasukan Nusantara telah tumbang.",
                "All your strongholds and forces have fallen.");
            return;
        }

        // World Boss Victory (Final Act, EXP-02 Naga Erau, EXP-04 Dual Legends Raid!)
        if (Config.SpawnWorldBoss || Config.Mode == GameMode.LegendsRaid)
        {
            bool bossAlive = Units.Any(u => u.Alive && u.Def.Role == UnitRole.WorldBoss);
            if (!bossAlive)
            {
                SetOutcome(MatchOutcome.Victory,
                    "Bos Dunia telah tumbang! Retakan Jagat Raya tertutup dan seluruh Nusantara bersatu!",
                    "The World Boss has fallen! The Jagat Raya Rift is sealed and all of Nusantara stands united!");
                return;
            }
        }

        // Shrine Conquest Victory
        if (Config.Mode is GameMode.Conquest or GameMode.NavalEmpire or GameMode.Campaign && Config.TargetShrinesToWin > 0)
        {
            if (HumanPlayer.ShrinesControlled >= Config.TargetShrinesToWin && HumanPlayer.ConquestScore >= 120f)
            {
                SetOutcome(MatchOutcome.Victory,
                    "Candi-candi suci Nusantara telah bersatu di bawah panjimu!",
                    "The sacred shrines of Nusantara stand united beneath your banner!");
                return;
            }
        }

        // Survival wave victory (survive 8 waves)
        if (Config.Mode == GameMode.Survival && SurvivalWave >= 8 && !Units.Any(u => u.Alive && AreEnemies(HumanPlayerId, u.PlayerId) && !Players[u.PlayerId].IsNeutral))
        {
            SetOutcome(MatchOutcome.Victory,
                "Kerajaanmu bertahan melewati seluruh gelombang Legiun Kegelapan!",
                "Your kingdom endured every wave of the Dark Legion!");
            return;
        }

        // Total Military Annihilation Victory
        if (Config.Mode != GameMode.Survival && !Config.SpawnWorldBoss)
        {
            bool enemyRemaining = Buildings.Any(b => b.Alive && AreEnemies(HumanPlayerId, b.PlayerId) && !Players[b.PlayerId].IsNeutral);
            if (!enemyRemaining)
            {
                SetOutcome(MatchOutcome.Victory,
                    "Seluruh benteng musuh telah dihancurkan. Kepulauan Nusantara milikmu!",
                    "All hostile strongholds have been shattered. The Nusantara archipelago is yours!");
            }
        }
    }

    private void SetOutcome(MatchOutcome outcome, string reasonId, string reasonEn)
    {
        if (Outcome != MatchOutcome.Ongoing) return;
        Outcome = outcome;
        OutcomeReasonId = reasonId;
        OutcomeReasonEn = reasonEn;
        PendingAudio.Enqueue(new AudioCue(
            outcome == MatchOutcome.Victory ? AudioCueKind.VictoryFanfare : AudioCueKind.DefeatGong,
            Map.PlayerSpawns[0]));
    }

    private void SpawnDeathEffect(Vector2 pos, string spriteKey, float size, bool isNaval, bool isBuilding, float facingX, Color banner)
    {
        ref var d = ref DeathEffects[_deathCursor++ % MaxDeathEffects];
        d = new DeathEffect
        {
            Active = true,
            Position = pos,
            SpriteKey = spriteKey,
            Size = size,
            IsNaval = isNaval,
            IsBuilding = isBuilding,
            FacingX = facingX,
            BannerColor = banner,
            Age = 0f,
            Lifetime = isBuilding ? 2.4f : isNaval ? 1.8f : 1.3f
        };
    }

    private void UpdateDeathEffects(float dt)
    {
        for (int i = 0; i < MaxDeathEffects; i++)
        {
            ref var d = ref DeathEffects[i];
            if (!d.Active) continue;
            d.Age += dt;
            if (d.Age >= d.Lifetime) d.Active = false;
        }
    }

    private void UpdateFloatingTexts(float dt)
    {
        for (int i = 0; i < MaxFloatingTexts; i++)
        {
            ref var ft = ref FloatingTexts[i];
            if (!ft.Active) continue;
            ft.Age += dt;
            ft.Position.Y -= 26f * dt;
            if (ft.Age >= ft.Lifetime) ft.Active = false;
        }
    }

    public void SpawnFloatingText(Vector2 worldPos, string text, Color color)
    {
        ref var ft = ref FloatingTexts[_textCursor++ % MaxFloatingTexts];
        ft = new FloatingText
        {
            Active = true,
            Position = worldPos,
            Text = text,
            Color = color,
            Age = 0f,
            Lifetime = 1.6f
        };
    }

    public void LogEvent(string idText, string enText, Color accent)
    {
        EventLog.Add(new ChronicleEvent(idText, enText, accent, ElapsedTime));
        if (EventLog.Count > 24) EventLog.RemoveAt(0);
    }

    private void CompactDeadEntities()
    {
        Units.RemoveAll(u => !u.Alive);
        Buildings.RemoveAll(b => !b.Alive);
        Pathfinding.Clear();
    }

    public static Color ResourceColor(ResourceType t) => t switch
    {
        ResourceType.Pangan => new Color(242, 206, 86),
        ResourceType.Kayu => new Color(138, 198, 92),
        ResourceType.Batu => new Color(188, 196, 208),
        ResourceType.Emas => new Color(255, 202, 54),
        ResourceType.DupaSakti => new Color(204, 118, 255),
        _ => Color.White
    };
}
