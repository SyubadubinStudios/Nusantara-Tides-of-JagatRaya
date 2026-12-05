using System.Numerics;
using Blitz.Net.Mathematics;
using Nusantara.Core.Data;

namespace Nusantara.Core.Simulation;

public sealed class MatchConfig
{
    public GameMode Mode { get; set; } = GameMode.Conquest;
    public MapTheme MapTheme { get; set; } = MapTheme.JawaMajapahit;
    public FactionId PlayerFaction { get; set; } = FactionId.SuryaNusantara;
    public FactionId EnemyFaction { get; set; } = FactionId.LautSelatan;
    public FactionId? SecondEnemyFaction { get; set; }
    public FactionId? AllyFaction { get; set; }
    public AiDifficulty Difficulty { get; set; } = AiDifficulty.Ksatria;
    public int MapSize { get; set; } = 96;
    public int Seed { get; set; } = 2026;
    public int CampaignActNumber { get; set; } = 0; // 0 = non-campaign
    public bool SpawnWorldBoss { get; set; }
    public bool RevealMapAtStart { get; set; }
    public int TargetShrinesToWin { get; set; } = 3;
}

public sealed class PlayerState
{
    public int Id { get; init; }
    public string Name { get; set; } = "";
    public FactionId Faction { get; init; }
    public int Team { get; init; }
    public bool IsHuman { get; init; }
    public bool IsNeutral { get; init; }
    public Color BannerColor { get; init; }
    public ResourceBank Resources;
    public int SupplyUsed { get; set; }
    public int SupplyCap { get; set; }
    public int UnitsTrained { get; set; }
    public int EnemiesSlain { get; set; }
    public int ShrinesControlled { get; set; }
    public float ConquestScore { get; set; }
    public int WeaponUpgradeLevel { get; set; }
    public int ArmorUpgradeLevel { get; set; }
    public bool IsDefeated { get; set; }
}

public sealed class Unit
{
    public int Id;
    public int PlayerId;
    public UnitTypeId TypeId;
    public bool Alive = true;

    public Vector2 Position;
    public Vector2 Velocity;
    public float FacingX = 1f;

    public int Hp;
    public int MaxHp;
    public float Mana;
    public int MaxMana;

    public OrderType Order = OrderType.Idle;
    public Vector2 TargetPos;
    public Vector2 PatrolOrigin;
    public int TargetEntityId;
    public bool TargetIsBuilding;
    public int TargetResourceId;
    public int BuildTargetId;

    // Resource harvesting
    public ResourceType CarryingType;
    public int CarryingAmount;
    public float HarvestTimer;

    // Combat & Warcraft II Animation Telemetry
    public float AttackTimer;
    public float AttackAnimTimer;
    public Vector2 AttackAimDir = new(1f, 0f);
    public float StepFxTimer;
    public float AnimTime;
    public float HitFlash;
    public float BuffTimer;
    public float BuffDamageBonus;
    public float StealthAlpha = 1f;

    // Pathing
    public readonly List<Vector2> Waypoints = new(16);
    public int WaypointIndex;
    public float RepathTimer;
    public bool NeedsPath;

    // Hero progression
    public bool IsHero;
    public int Level = 1;
    public int Xp;
    public int SkillPoints;
    public int WarfareRank;
    public int MysticismRank;
    public int CommandRank;
    public readonly float[] SkillCooldowns = new float[4];
    public readonly ArtifactId[] Artifacts = new ArtifactId[3];

    // Selection
    public bool Selected;

    public UnitDef Def => GameCatalog.Units[TypeId];

    public int XpToNextLevel => 120 + (Level - 1) * 95;

    public int EffectiveAttack
    {
        get
        {
            int dmg = Def.AttackDamage + (IsHero ? (Level - 1) * 7 + WarfareRank * 8 : 0);
            if (BuffTimer > 0f) dmg += (int)BuffDamageBonus;
            for (int i = 0; i < Artifacts.Length; i++)
                if (Artifacts[i] != ArtifactId.None)
                    dmg += GameCatalog.Artifacts[Artifacts[i]].BonusAttack;
            return dmg;
        }
    }

    public int EffectiveArmor
    {
        get
        {
            int arm = Def.Armor + (IsHero ? (Level - 1) + CommandRank * 2 : 0);
            for (int i = 0; i < Artifacts.Length; i++)
                if (Artifacts[i] != ArtifactId.None)
                    arm += GameCatalog.Artifacts[Artifacts[i]].BonusArmor;
            return arm;
        }
    }

    public float EffectiveMoveSpeed
    {
        get
        {
            float mult = 1f;
            if (IsHero) mult += MysticismRank * 0.05f;
            for (int i = 0; i < Artifacts.Length; i++)
                if (Artifacts[i] != ArtifactId.None)
                    mult += GameCatalog.Artifacts[Artifacts[i]].BonusMoveSpeed;
            return Def.MoveSpeed * mult;
        }
    }

    public bool TryEquipArtifact(ArtifactId art)
    {
        if (!IsHero || art == ArtifactId.None) return false;
        for (int i = 0; i < Artifacts.Length; i++)
        {
            if (Artifacts[i] == ArtifactId.None)
            {
                Artifacts[i] = art;
                var def = GameCatalog.Artifacts[art];
                MaxHp += def.BonusMaxHp;
                Hp = Math.Min(MaxHp, Hp + def.BonusMaxHp);
                return true;
            }
        }
        return false;
    }

    public bool GainXp(int amount)
    {
        if (!IsHero || Level >= 10) return false;
        Xp += amount;
        bool leveled = false;
        while (Xp >= XpToNextLevel && Level < 10)
        {
            Xp -= XpToNextLevel;
            Level++;
            SkillPoints++;
            MaxHp += 65;
            Hp = MaxHp;
            MaxMana += 25;
            Mana = MaxMana;
            leveled = true;
        }
        return leveled;
    }
}

public sealed class Building
{
    public int Id;
    public int PlayerId;
    public BuildingTypeId TypeId;
    public bool Alive = true;

    public int TileX;
    public int TileY;
    public Vector2 Position;
    public int Hp;
    public int MaxHp;
    public float BuildProgress = 1f; // 0..1
    public bool IsComplete => BuildProgress >= 0.999f;

    public Vector2 RallyPoint;
    public readonly Queue<UnitTypeId> TrainQueue = new();
    public float TrainProgress;
    public float TurretTimer;
    public float PassiveIncomeTimer;
    public float HitFlash;
    public bool Selected;

    public BuildingDef Def => GameCatalog.Buildings[TypeId];
}

public struct Projectile
{
    public bool Active;
    public int OwnerPlayerId;
    public int SourceUnitId;
    public Vector2 StartPos;
    public Vector2 Position;
    public Vector2 Velocity;
    public Vector2 TargetPos;
    public int TargetUnitId;
    public bool TargetIsBuilding;
    public float Speed;
    public int Damage;
    public float SplashRadius;
    public int Kind; // 1=arrow, 2=cannon, 3=wave, 4=curse, 5=lightning, 6=dart, 7=fireball, 8=naphtha firestream
    public float Age;
}

public struct DeathEffect
{
    public bool Active;
    public Vector2 Position;
    public string SpriteKey;
    public float Size;
    public bool IsNaval;
    public bool IsBuilding;
    public float FacingX;
    public Color BannerColor;
    public float Age;
    public float Lifetime;
}

public sealed class ResourceNode
{
    public int Id;
    public ResourceType Type;
    public Vector2 Position;
    public int Remaining;
    public int MaxAmount;
    public bool Depleted => Remaining <= 0;
}

public sealed class TerritoryShrine
{
    public int Id;
    public string NameId = "";
    public string NameEn = "";
    public Vector2 Position;
    public int OwnerPlayerId = -1; // -1 = neutral
    public float CaptureProgress;  // 0..100
    public int CapturingPlayerId = -1;
}

public sealed class ArtifactDrop
{
    public int Id;
    public ArtifactId Artifact;
    public Vector2 Position;
    public bool Collected;
    public float PulseTime;
}

public sealed class RetakanRift
{
    public int Id;
    public Vector2 Position;
    public float Intensity = 1f;
    public float SpawnTimer;
    public bool Active = true;
}

public struct FloatingText
{
    public bool Active;
    public Vector2 Position;
    public string Text;
    public Color Color;
    public float Age;
    public float Lifetime;
}

public enum VfxKind : byte
{
    HitSpark = 0,
    CannonExplosion = 1,
    WaterSplash = 2,
    CurseNova = 3,
    GoldenAura = 4,
    RiftLightning = 5,
    LevelUp = 6,
    ArrowTrail = 7,
    SlashArc = 8,
    MuzzleFlash = 9,
    FlameStream = 10,
    FootDust = 11,
    WaterWake = 12,
    BuildingSmoke = 13,
    BuildingCollapse = 14
}

public readonly record struct VfxBurst(VfxKind Kind, Vector2 Position, float Radius, Color Color, Vector2 Direction = default);

public enum AudioCueKind : byte
{
    Select = 0,
    MoveOrder = 1,
    AttackOrder = 2,
    SwordHit = 3,
    ArrowShot = 4,
    CannonBoom = 5,
    HeroSkill = 6,
    BuildingComplete = 7,
    UnitTrained = 8,
    LevelUp = 9,
    RiftOpen = 10,
    VictoryFanfare = 11,
    DefeatGong = 12,
    ArtifactFound = 13
}

public readonly record struct AudioCue(AudioCueKind Kind, Vector2 WorldPos, float Volume = 1f);

public readonly record struct MinimapPing(Vector2 WorldPos, Color Color, float Duration);

public sealed record ChronicleEvent(string MessageId, string MessageEn, Color Accent, float TimeSeconds);
