using System.Numerics;
using Nusantara.Core.Data;
using Nusantara.Core.Simulation;
using Nusantara.Core.World;

namespace Nusantara.Core.AI;

/// <summary>
/// Tactical & economic RTS AI Commander managing harvesting, base building, naval fleet expansion,
/// hero ability casting, defense rallying, shrine capture, and coordinated archipelago raids.
/// </summary>
public sealed class NusantaraAiCommander
{
    private readonly int _playerId;
    private readonly AiDifficulty _difficulty;
    private readonly bool _isAlly;
    private float _thinkTimer;
    private float _attackWaveTimer;
    private int _waveCounter;

    public NusantaraAiCommander(int playerId, AiDifficulty difficulty, bool isAlly)
    {
        _playerId = playerId;
        _difficulty = difficulty;
        _isAlly = isAlly;
        _thinkTimer = 1.5f + playerId * 0.4f;
        _attackWaveTimer = difficulty switch
        {
            AiDifficulty.Muda => 65f,
            AiDifficulty.Ksatria => 46f,
            AiDifficulty.Senopati => 34f,
            _ => 24f
        };
    }

    public void Update(RtsWorld world, float dt)
    {
        if ((uint)_playerId >= (uint)world.Players.Count) return;
        var player = world.Players[_playerId];
        if (player.IsDefeated) return;

        // Higher difficulty resource efficiency pulse
        if (_difficulty >= AiDifficulty.Senopati && world.ElapsedTime % 5f < dt)
        {
            int bonus = _difficulty == AiDifficulty.Mahapatih ? 24 : 12;
            player.Resources.Emas += bonus;
            player.Resources.Kayu += bonus;
            player.Resources.Pangan += bonus;
            player.Resources.DupaSakti += 6;
        }

        _thinkTimer -= dt;
        _attackWaveTimer -= dt;

        if (_thinkTimer <= 0f)
        {
            _thinkTimer = _difficulty switch
            {
                AiDifficulty.Muda => 3.5f,
                AiDifficulty.Ksatria => 2.2f,
                AiDifficulty.Senopati => 1.5f,
                _ => 1.0f
            };
            ThinkEconomyAndProduction(world, player);
            ThinkHeroAndDefense(world);
        }

        if (_attackWaveTimer <= 0f)
        {
            _waveCounter++;
            _attackWaveTimer = _difficulty switch
            {
                AiDifficulty.Muda => 55f,
                AiDifficulty.Ksatria => 40f,
                AiDifficulty.Senopati => 28f,
                _ => 22f
            };
            LaunchCoordinatedAssault(world);
        }
    }

    private void ThinkEconomyAndProduction(RtsWorld world, PlayerState player)
    {
        Building? pendopo = null;
        Building? barracks = null;
        Building? dock = null;
        int workers = 0;
        int granaries = 0;
        int towers = 0;

        for (int i = 0; i < world.Buildings.Count; i++)
        {
            var b = world.Buildings[i];
            if (!b.Alive || b.PlayerId != _playerId) continue;
            if (b.TypeId == BuildingTypeId.PendopoAgung) pendopo = b;
            else if (b.TypeId is BuildingTypeId.BalaiPrajurit or BuildingTypeId.AltarLautSelatan or BuildingTypeId.KuilRangda or BuildingTypeId.BalaiRimba or BuildingTypeId.KratonSriwijaya or BuildingTypeId.LaminKutai or BuildingTypeId.BentengRempahMaluku) barracks = b;
            else if (b.TypeId == BuildingTypeId.DermagaNusantara) dock = b;
            else if (b.TypeId == BuildingTypeId.LumbungPadi) granaries++;
            else if (b.TypeId == BuildingTypeId.CandiPenjaga) towers++;
        }

        for (int i = 0; i < world.Units.Count; i++)
        {
            var u = world.Units[i];
            if (!u.Alive || u.PlayerId != _playerId) continue;
            if (u.Def.Role == UnitRole.Worker)
            {
                workers++;
                if (u.Order == OrderType.Idle)
                {
                    ResourceType need = PickLowestResource(player.Resources);
                    var node = world.FindNearestResource(u.Position, need);
                    if (node != null) world.IssueHarvest(u, node);
                }
            }
        }

        if (pendopo == null) return;

        // Train workers up to 7
        if (workers < 7 && pendopo.TrainQueue.Count == 0)
            world.TryQueueUnitTraining(pendopo, UnitTypeId.Pekerja);

        // Expand supply with Lumbung Padi
        if (player.SupplyUsed >= player.SupplyCap - 4 && granaries < 5)
            TryBuildNearBase(world, pendopo.Position, BuildingTypeId.LumbungPadi, false);

        // Build Candi Penjaga defenses
        if (towers < 2 && player.Resources.Batu >= 110)
            TryBuildNearBase(world, pendopo.Position, BuildingTypeId.CandiPenjaga, false);

        // Build Barracks if destroyed
        if (barracks == null)
        {
            BuildingTypeId bType = player.Faction switch
            {
                FactionId.LautSelatan => BuildingTypeId.AltarLautSelatan,
                FactionId.LeakRangda => BuildingTypeId.KuilRangda,
                FactionId.AliansiHutan => BuildingTypeId.BalaiRimba,
                FactionId.Sriwijaya => BuildingTypeId.KratonSriwijaya,
                FactionId.KutaiBorneo => BuildingTypeId.LaminKutai,
                FactionId.MalukuTimur => BuildingTypeId.BentengRempahMaluku,
                _ => BuildingTypeId.BalaiPrajurit
            };
            TryBuildNearBase(world, pendopo.Position, bType, false);
        }

        // Train combat army!
        if (barracks != null && barracks.IsComplete && barracks.TrainQueue.Count < 2)
        {
            var list = GameCatalog.GetBuildingTrainList(barracks.TypeId, player.Faction);
            if (list.Length > 0)
            {
                var pick = list[(_waveCounter + workers) % list.Length];
                world.TryQueueUnitTraining(barracks, pick);
            }
        }

        // Train Naval fleet from Dermaga Nusantara
        if (dock != null && dock.IsComplete && dock.TrainQueue.Count == 0 && world.ElapsedTime > 25f)
        {
            var ships = GameCatalog.GetBuildingTrainList(BuildingTypeId.DermagaNusantara, player.Faction);
            if (ships.Length > 0)
                world.TryQueueUnitTraining(dock, ships[_waveCounter % ships.Length]);
        }
    }

    private void ThinkHeroAndDefense(RtsWorld world)
    {
        for (int i = 0; i < world.Units.Count; i++)
        {
            var u = world.Units[i];
            if (!u.Alive || u.PlayerId != _playerId || !u.IsHero) continue;

            if (u.SkillPoints > 0)
                world.UpgradeHeroSkillBranch(u, (SkillBranch)(u.Level % 3));

            // Cast hero ability when enemies are within 200px
            bool foeNear = false;
            Vector2 foePos = u.Position;
            for (int k = 0; k < world.Units.Count; k++)
            {
                var foe = world.Units[k];
                if (!foe.Alive || !world.AreEnemies(_playerId, foe.PlayerId)) continue;
                if (Vector2.DistanceSquared(u.Position, foe.Position) < 200f * 200f)
                {
                    foeNear = true;
                    foePos = foe.Position;
                    break;
                }
            }
            if (foeNear && u.Def.HeroSkills is { Length: > 0 })
            {
                for (int s = 0; s < u.Def.HeroSkills.Length; s++)
                {
                    if (u.SkillCooldowns[s] <= 0f)
                    {
                        world.CastHeroSkill(u, s, foePos);
                        break;
                    }
                }
            }
        }
    }

    private void LaunchCoordinatedAssault(RtsWorld world)
    {
        // Choose tactical target: unowned Shrine first, or enemy stronghold
        Vector2? target = null;
        if (_waveCounter % 2 == 1 && world.Shrines.Count > 0)
        {
            var unowned = world.Shrines.FirstOrDefault(s => s.OwnerPlayerId != _playerId);
            if (unowned != null) target = unowned.Position;
        }

        if (target == null)
        {
            var enemyBase = world.Buildings.FirstOrDefault(b => b.Alive && world.AreEnemies(_playerId, b.PlayerId) && !world.Players[b.PlayerId].IsNeutral);
            if (enemyBase != null) target = enemyBase.Position;
        }

        if (target == null) return;

        int sent = 0;
        for (int i = 0; i < world.Units.Count; i++)
        {
            var u = world.Units[i];
            if (!u.Alive || u.PlayerId != _playerId) continue;
            if (u.Def.Role is UnitRole.Worker or UnitRole.TradeShip) continue;
            if (u.Order is OrderType.Idle or OrderType.Hold or OrderType.Patrol)
            {
                Vector2 dest = u.Def.Domain == UnitDomain.Naval
                    ? world.Map.FindNearestWalkable(target.Value, UnitDomain.Naval, 18)
                    : target.Value;
                world.IssueAttackMove(u, dest);
                sent++;
                if (sent >= (_isAlly ? 8 : 14)) break;
            }
        }
    }

    private void TryBuildNearBase(RtsWorld world, Vector2 basePos, BuildingTypeId typeId, bool coast)
    {
        var def = GameCatalog.Buildings[typeId];
        var center = world.Map.WorldToTile(basePos);
        for (int r = 4; r <= 12; r += 2)
        for (int dy = -r; dy <= r; dy += 2)
        for (int dx = -r; dx <= r; dx += 2)
        {
            int tx = center.X + dx;
            int ty = center.Y + dy;
            if (world.Map.CanPlaceBuilding(tx, ty, def.FootprintTiles, coast))
            {
                world.TryPlaceBuilding(_playerId, typeId, tx, ty);
                return;
            }
        }
    }

    private static ResourceType PickLowestResource(in ResourceBank r)
    {
        if (r.Pangan <= r.Kayu && r.Pangan <= r.Emas) return ResourceType.Pangan;
        if (r.Kayu <= r.Emas) return ResourceType.Kayu;
        if (r.Batu < 120) return ResourceType.Batu;
        if (r.DupaSakti < 60) return ResourceType.DupaSakti;
        return ResourceType.Emas;
    }
}
