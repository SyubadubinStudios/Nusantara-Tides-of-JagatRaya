using System.Numerics;
using Blitz.Net.Graphics;
using Blitz.Net.Mathematics;
using Nusantara.Core.Data;
using Nusantara.Core.Simulation;
using Nusantara.Core.World;

namespace Nusantara.Rendering;

/// <summary>
/// Warcraft II-style animated entity renderer:
/// - Breathing idle squash/stretch, marching bob & torso sway, flying wing-beat & height shadow, warship wave pitch + V-shaped wakes
/// - Active attack lunge, melee tilt, cannon recoil & building torch flames
/// - Burning damage flames on injured buildings & falling/sinking corpse wreckage animations
/// - Oriented flaming arrows, parabolic arcing Lantaka cannonballs, Malay Fire-Ship naphtha streams & jagged lightning bolts!
/// </summary>
public sealed class EntityRenderer
{
    public void Draw(SpriteBatch batch, RtsWorld world, Rect visibleWorld, float time, SpriteAtlasLoader sprites)
    {
        var map = world.Map;

        // 0. Warcraft II Falling Corpses, Sinking Warships & Collapsed Rubble
        for (int i = 0; i < RtsWorld.MaxDeathEffects; i++)
        {
            ref var d = ref world.DeathEffects[i];
            if (!d.Active || !visibleWorld.Contains(d.Position)) continue;
            DrawDeathEffect(batch, in d, sprites);
        }

        // 1. Buildings (with torch fire, construction scaffolding & burning battle damage)
        for (int i = 0; i < world.Buildings.Count; i++)
        {
            var b = world.Buildings[i];
            if (!b.Alive) continue;
            float sizePx = b.Def.FootprintTiles * ArchipelagoMap.TileSize;
            var bounds = Rect.FromCenter(b.Position, new Vector2(sizePx + 48f));
            if (!bounds.Intersects(visibleWorld)) continue;

            var bt = map.WorldToTile(b.Position);
            if (b.PlayerId != world.HumanPlayerId && !world.HumanFog.IsExplored(bt.X, bt.Y)) continue;

            DrawBuilding(batch, world, b, sizePx, time, sprites);
        }

        // 2. Units, Warships, Heroes & World Bosses
        for (int i = 0; i < world.Units.Count; i++)
        {
            var u = world.Units[i];
            if (!u.Alive) continue;
            if (!Rect.FromCenter(u.Position, new Vector2(110f)).Intersects(visibleWorld)) continue;

            var ut = map.WorldToTile(u.Position);
            if (u.PlayerId != world.HumanPlayerId && !world.HumanFog.IsVisible(ut.X, ut.Y)) continue;

            DrawUnit(batch, world, u, time, sprites);
        }

        // 3. Oriented Warcraft II Projectiles (Flaming Arrows, Arcing Cannonballs, Naphtha Streams, Lightning!)
        for (int i = 0; i < RtsWorld.MaxProjectiles; i++)
        {
            ref var p = ref world.Projectiles[i];
            if (!p.Active || !visibleWorld.Contains(p.Position)) continue;
            DrawProjectile(batch, in p, time, sprites);
        }

        // 4. Floating Combat / Resource Text
        for (int i = 0; i < RtsWorld.MaxFloatingTexts; i++)
        {
            ref var ft = ref world.FloatingTexts[i];
            if (!ft.Active || !visibleWorld.Contains(ft.Position)) continue;
            float alpha = Math.Clamp(1f - ft.Age / ft.Lifetime, 0f, 1f);
            byte a = (byte)(alpha * 255);
            batch.DrawStringShadowed(BitmapFont.Default, ft.Text, ft.Position - new Vector2(ft.Text.Length * 3f, 0), ft.Color.WithAlpha(a), 1f, new Color(0, 0, 0, (int)(a * 0.85f)));
        }
    }

    private static void DrawDeathEffect(SpriteBatch batch, in DeathEffect d, SpriteAtlasLoader sprites)
    {
        float t = Math.Clamp(d.Age / d.Lifetime, 0f, 1f);
        int alpha = (int)((1f - t) * 220f);
        float depth = 0.002f;

        if (d.IsBuilding)
        {
            // Scorched rubble & lingering embers
            float r = d.Size * 0.42f;
            batch.FillCircle(d.Position, r, new Color(34, 28, 24, alpha), depth);
            batch.FillCircle(d.Position + new Vector2(-r * 0.35f, r * 0.2f), r * 0.45f, new Color(68, 56, 46, alpha), depth);
            if (t < 0.65f)
                batch.FillCircle(d.Position + new Vector2(4, -4), r * 0.3f * (1f - t), new Color(255, 118, 26, alpha), depth + 0.0001f);
            return;
        }

        if (d.IsNaval)
        {
            // Sinking warship tilting beneath churning white foam rings!
            float sinkY = t * 14f;
            float tilt = d.FacingX * t * 0.65f;
            batch.DrawCircle(d.Position + new Vector2(0, 4), d.Size * (0.35f + t * 0.45f), new Color(214, 248, 246, alpha), 2f, depth);
            if (sprites.TryGet(d.SpriteKey, out var tex))
            {
                float sc = (d.Size / tex.Width) * (1f - t * 0.35f);
                batch.Draw(new TextureRegion(tex), d.Position + new Vector2(0, sinkY), new Color(185, 224, 232, alpha), tilt,
                    new Vector2(tex.Width * 0.5f, tex.Height * 0.5f), new Vector2(sc), d.FacingX < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None, depth + 0.0001f);
            }
            return;
        }

        // Ground warrior falling sideways & fading cleanly
        float fallAngle = d.FacingX * MathF.Min(1.35f, t * 3.8f);
        if (sprites.TryGet(d.SpriteKey, out var uTex))
        {
            float sc = d.Size / uTex.Width;
            batch.Draw(new TextureRegion(uTex), d.Position + new Vector2(0, t * 6f), new Color(195, 165, 155, alpha), fallAngle,
                new Vector2(uTex.Width * 0.5f, uTex.Height * 0.5f), new Vector2(sc), d.FacingX < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None, depth);
        }
    }

    private static void DrawBuilding(SpriteBatch batch, RtsWorld world, Building b, float sizePx, float time, SpriteAtlasLoader sprites)
    {
        var banner = world.Players[b.PlayerId].BannerColor;
        var pos = b.Position;
        float depth = Math.Clamp(pos.Y / world.Map.WorldHeight, 0.003f, 0.985f);

        // Soft ground shadow
        batch.Draw(sprites.SoftShadow, new Rect(pos.X - sizePx * 0.64f, pos.Y - sizePx * 0.34f, sizePx * 1.28f, sizePx * 0.88f), Color.White, depth - 0.0005f);

        // Selection ring + Rally point pennant
        if (b.Selected)
        {
            float selPulse = 1f + MathF.Sin(time * 6f) * 0.025f;
            batch.DrawCircle(pos, sizePx * 0.56f * selPulse, new Color(92, 248, 164, 235), 2.6f, depth);
            batch.DrawLine(pos, b.RallyPoint, new Color(252, 214, 86, 185), 1.6f, depth);
            batch.FillCircle(b.RallyPoint, 5f, new Color(252, 214, 86, 230), depth);
        }

        // Team plinth outline
        batch.DrawRect(new Rect(pos.X - sizePx * 0.46f, pos.Y - sizePx * 0.44f, sizePx * 0.92f, sizePx * 0.88f), banner.WithAlpha((byte)145), 2f, depth);

        Color tint = b.HitFlash > 0f
            ? new Color(255, 175, 150)
            : b.IsComplete ? Color.White : new Color(210, 200, 180, 195);

        float drawW = sizePx * 1.28f;
        float drawH = sizePx * 1.28f;
        float progressScale = b.IsComplete ? 1f : 0.62f + 0.38f * b.BuildProgress;

        if (sprites.TryGet(b.Def.SpriteKey, out var tex))
        {
            var dest = new Rect(pos.X - drawW * 0.5f, pos.Y - drawH * 0.58f + drawH * (1f - progressScale) * 0.5f, drawW, drawH * progressScale);
            batch.Draw(new TextureRegion(tex), dest, tint, depth);
        }
        else
        {
            batch.FillRect(new Rect(pos.X - sizePx * 0.42f, pos.Y - sizePx * 0.42f, sizePx * 0.84f, sizePx * 0.84f), banner, depth);
        }

        // Animated Torch / Brazier Fire on completed Nusantara buildings!
        if (b.IsComplete && b.TypeId is BuildingTypeId.PendopoAgung or BuildingTypeId.CandiPenjaga or BuildingTypeId.IstanaSurya or BuildingTypeId.KratonSriwijaya or BuildingTypeId.BentengRempahMaluku or BuildingTypeId.CandiRetakan)
        {
            float flicker = MathF.Sin(time * 14f + b.Id * 2.1f) * 2f;
            Vector2 flamePos = b.TypeId is BuildingTypeId.CandiPenjaga or BuildingTypeId.CandiRetakan
                ? pos + new Vector2(0, -sizePx * 0.52f)
                : pos + new Vector2(-sizePx * 0.30f, sizePx * 0.14f);
            Color fCol = b.TypeId == BuildingTypeId.CandiRetakan ? new Color(204, 86, 255) : new Color(255, 162, 36);
            batch.Draw(sprites.GlowDisc, new Rect(flamePos.X - 18, flamePos.Y - 18, 36, 36), fCol.WithAlpha((byte)95), depth + 0.0002f);
            batch.FillCircle(flamePos + new Vector2(0, flicker * 0.3f), 5.5f + flicker * 0.4f, fCol, depth + 0.0003f);
            batch.FillCircle(flamePos + new Vector2(0, -2 + flicker * 0.25f), 2.8f, new Color(255, 248, 186), depth + 0.0004f);
        }

        // Warcraft II Burning Flames when Building HP < 50%!
        if (b.IsComplete && b.Hp < b.MaxHp * 0.50f)
        {
            int fireCount = b.Hp < b.MaxHp * 0.25f ? 3 : 1;
            for (int f = 0; f < fireCount; f++)
            {
                float fx = (f - 1) * 16f;
                float fy = -10f - f * 7f;
                float fl = 6f + MathF.Sin(time * 16f + b.Id + f * 3f) * 2.5f;
                var fp = pos + new Vector2(fx, fy);
                batch.FillCircle(fp, fl, new Color(255, 92, 22, 215), depth + 0.0004f);
                batch.FillCircle(fp + new Vector2(0, -3), fl * 0.52f, new Color(255, 232, 112, 235), depth + 0.0005f);
            }
        }

        // Construction scaffolding
        if (!b.IsComplete)
        {
            batch.DrawRect(new Rect(pos.X - sizePx * 0.44f, pos.Y - sizePx * 0.44f, sizePx * 0.88f, sizePx * 0.88f), new Color(216, 178, 92, 220), 2f, depth + 0.0002f);
            float bw = sizePx * 0.78f;
            batch.FillRect(new Rect(pos.X - bw * 0.5f, pos.Y + sizePx * 0.42f, bw, 5f), new Color(16, 14, 12, 220), depth + 0.0003f);
            batch.FillRect(new Rect(pos.X - bw * 0.5f, pos.Y + sizePx * 0.42f, bw * b.BuildProgress, 5f), new Color(245, 198, 72), depth + 0.0004f);
        }

        // Fluttering Kingdom Banner Pennant
        float wave = MathF.Sin(time * 6.5f + b.Id) * 3f;
        Vector2 poleBase = pos + new Vector2(sizePx * 0.36f, -sizePx * 0.14f);
        batch.DrawLine(poleBase, poleBase + new Vector2(0, -20), new Color(228, 192, 108), 2f, depth + 0.0003f);
        batch.FillTriangle(poleBase + new Vector2(0, -20), poleBase + new Vector2(14, -15 + wave), poleBase + new Vector2(0, -10), banner, depth + 0.0004f);

        if (b.Selected || b.Hp < b.MaxHp)
            DrawHealthBar(batch, pos + new Vector2(0, -sizePx * 0.58f), sizePx * 0.78f, b.Hp, b.MaxHp, banner, depth + 0.0005f);

        if (b.IsComplete && b.TrainQueue.Count > 0 && b.PlayerId == world.HumanPlayerId)
        {
            float bw = sizePx * 0.72f;
            batch.FillRect(new Rect(pos.X - bw * 0.5f, pos.Y + sizePx * 0.46f, bw, 4.5f), new Color(16, 14, 12, 215), depth + 0.0005f);
            batch.FillRect(new Rect(pos.X - bw * 0.5f, pos.Y + sizePx * 0.46f, bw * Math.Clamp(b.TrainProgress, 0f, 1f), 4.5f), new Color(92, 212, 255), depth + 0.0006f);
        }
    }

    private static void DrawUnit(SpriteBatch batch, RtsWorld world, Unit u, float time, SpriteAtlasLoader sprites)
    {
        var def = u.Def;
        var banner = world.Players[u.PlayerId].BannerColor;
        var pos = u.Position;
        float depth = Math.Clamp(pos.Y / world.Map.WorldHeight, 0.003f, 0.985f);
        if (def.Domain == UnitDomain.Air) depth = MathF.Min(0.992f, depth + 0.18f);

        bool moving = u.Velocity.LengthSquared() > 25f;
        float phase = time + u.Id * 0.73f;

        // Warcraft II Multi-Phase Animation Motion (Idle breathing, march bob/sway, wing-flap, ocean wave pitch, attack lunge/recoil!)
        float bob;
        float rot = 0f;
        float sx = 1f;
        float sy = 1f;

        if (def.Domain == UnitDomain.Air)
        {
            float wing = MathF.Sin(phase * 8.5f);
            bob = wing * 4.5f - 16f;
            sx = 1f + wing * 0.075f;
            sy = 1f - wing * 0.055f;
            rot = moving ? u.FacingX * 0.08f : 0f;
        }
        else if (def.Domain == UnitDomain.Naval)
        {
            bob = MathF.Sin(phase * 2.8f) * 2.4f;
            rot = MathF.Sin(phase * 2.3f) * 0.065f; // authentic ocean swell roll!
            sy = 1f + MathF.Sin(phase * 3.1f) * 0.025f;
        }
        else
        {
            if (moving)
            {
                float strideFreq = def.Role == UnitRole.Cavalry ? 14f : 11.5f;
                bob = -MathF.Abs(MathF.Sin(phase * strideFreq)) * (def.Role == UnitRole.Cavalry ? 5.2f : 3.6f);
                rot = MathF.Sin(phase * strideFreq) * 0.09f; // rhythmic Warcraft II shoulder sway!
            }
            else
            {
                // Alive idle breathing
                bob = 0f;
                sy = 1f + MathF.Sin(phase * 2.6f) * 0.03f;
                sx = 1f - MathF.Sin(phase * 2.6f) * 0.015f;
            }
        }

        // Attack lunge (melee) or cannon recoil (ranged/siege)!
        Vector2 animOffset = Vector2.Zero;
        if (u.AttackAnimTimer > 0f)
        {
            float k = MathF.Sin(u.AttackAnimTimer * MathF.PI);
            if (def.ProjectileKind == 0)
            {
                animOffset = u.AttackAimDir * (k * 8.5f);
                rot += u.FacingX * k * 0.22f;
            }
            else if (def.ProjectileKind is 2 or 8)
            {
                animOffset = -u.AttackAimDir * (k * 5.0f); // cannon recoil kickback!
                sx += k * 0.08f;
            }
            else
            {
                sy += k * 0.06f;
            }
        }

        // Water V-Wake behind Warships OR Dynamic Ground Shadow
        if (def.Domain == UnitDomain.Naval)
        {
            float wakePulse = 0.80f + 0.20f * MathF.Sin(phase * 5.2f);
            batch.DrawCircle(pos + new Vector2(0, 7), def.Radius * 1.18f * wakePulse, new Color(175, 245, 238, 125), 2f, depth - 0.0006f);
            if (moving)
            {
                Vector2 dir = Vector2.Normalize(u.Velocity);
                Vector2 side = new(-dir.Y, dir.X);
                Vector2 bow = pos + dir * (def.Radius * 0.85f);
                Vector2 sternL = pos - dir * (def.Radius * 1.25f) + side * (def.Radius * 0.72f);
                Vector2 sternR = pos - dir * (def.Radius * 1.25f) - side * (def.Radius * 0.72f);
                batch.DrawLine(bow, sternL, new Color(224, 252, 248, 130), 2.4f, depth - 0.0007f);
                batch.DrawLine(bow, sternR, new Color(224, 252, 248, 130), 2.4f, depth - 0.0007f);
            }
        }
        else
        {
            float shOffset = def.Domain == UnitDomain.Air ? 20f : 7f;
            float shScale = def.Radius * (def.Domain == UnitDomain.Air ? 1.65f : 1.95f);
            batch.Draw(sprites.SoftShadow, new Rect(pos.X - shScale * 0.5f, pos.Y + shOffset - shScale * 0.35f, shScale, shScale * 0.7f), Color.White, depth - 0.0005f);
        }

        // Hero Prestige Aura or World Boss Menace Aura (Batara Kala / Naga Erau!)
        if (u.IsHero)
        {
            float auraR = def.Radius * 1.48f + MathF.Sin(phase * 3.8f) * 2.2f;
            batch.Draw(sprites.GlowDisc, new Rect(pos.X - auraR, pos.Y - auraR, auraR * 2, auraR * 2), new Color(255, 214, 76, 65), depth - 0.0004f);
            batch.DrawCircle(pos + new Vector2(0, 3), auraR, new Color(255, 218, 84, 195), 2f, depth - 0.0003f);
        }
        else if (def.Role == UnitRole.WorldBoss)
        {
            bool isNaga = u.TypeId == UnitTypeId.NagaErau;
            float auraR = def.Radius * 1.72f + MathF.Sin(phase * 4.5f) * 4f;
            Color glowC = isNaga ? new Color(36, 238, 178, 130) : new Color(196, 56, 255, 130);
            Color ringC = isNaga ? new Color(118, 255, 208, 225) : new Color(255, 96, 62, 225);
            batch.Draw(sprites.GlowDisc, new Rect(pos.X - auraR, pos.Y - auraR, auraR * 2, auraR * 2), glowC, depth - 0.0004f);
            batch.DrawCircle(pos, auraR, ringC, 2.8f, depth - 0.0003f);
        }

        // Selection Ring or Crisp Team Circle
        if (u.Selected)
        {
            float selP = 1f + MathF.Sin(time * 7f) * 0.04f;
            batch.DrawCircle(pos + new Vector2(0, 3), def.Radius * 1.22f * selP, new Color(84, 252, 158, 245), 2.4f, depth - 0.0002f);
        }
        else
        {
            batch.DrawCircle(pos + new Vector2(0, 4), def.Radius * 0.90f, banner.WithAlpha((byte)160), 1.5f, depth - 0.0002f);
        }

        if (u.BuffTimer > 0f)
            batch.DrawCircle(pos, def.Radius * 1.38f, new Color(255, 226, 98, 190), 1.8f, depth - 0.0001f);

        float spriteSize = def.Role switch
        {
            UnitRole.WorldBoss => 86f,
            UnitRole.Warship => 70f,
            UnitRole.TradeShip => 56f,
            UnitRole.Monster => 60f,
            UnitRole.Hero => 54f,
            UnitRole.Siege => 56f,
            UnitRole.Cavalry => 48f,
            UnitRole.Worker => 35f,
            _ => 42f
        };

        int alpha = (int)(u.StealthAlpha * 255f);
        Color tint = u.HitFlash > 0f
            ? new Color(255, 165, 155, alpha)
            : def.Role == UnitRole.Worker
                ? new Color(235, 224, 198, alpha)
                : new Color(255, 255, 255, alpha);

        var effects = u.FacingX < 0f ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        Vector2 drawCenter = pos + animOffset + new Vector2(0, bob - spriteSize * 0.14f);

        if (sprites.TryGet(def.SpriteKey, out var tex))
        {
            float baseScale = spriteSize / tex.Width;
            batch.Draw(new TextureRegion(tex), drawCenter, tint, rot,
                new Vector2(tex.Width * 0.5f, tex.Height * 0.5f), new Vector2(baseScale * sx, baseScale * sy), effects, depth);
        }
        else
        {
            batch.FillCircle(drawCenter, def.Radius, banner.WithAlpha((byte)alpha), depth);
        }

        if (def.Role == UnitRole.Worker && u.CarryingAmount > 0)
            batch.FillCircle(drawCenter + new Vector2(u.FacingX * 9f, 4f), 4.5f, RtsWorld.ResourceColor(u.CarryingType), depth + 0.0002f);

        if (u.IsHero)
        {
            batch.FillCircle(pos + new Vector2(-15, bob - spriteSize * 0.52f), 8.5f, new Color(24, 18, 12, 238), depth + 0.0003f);
            batch.DrawCircle(pos + new Vector2(-15, bob - spriteSize * 0.52f), 8.5f, new Color(252, 208, 76), 1.5f, depth + 0.0004f);
            batch.DrawString(BitmapFont.Default, u.Level.ToString(), pos + new Vector2(-18, bob - spriteSize * 0.52f - 4f), new Color(255, 236, 142), 1f, depth + 0.0005f);
        }
        else if (def.Role == UnitRole.WorldBoss)
        {
            string bTag = u.TypeId == UnitTypeId.NagaErau ? "NAGA ERAU" : "BATARA KALA";
            Color bCol = u.TypeId == UnitTypeId.NagaErau ? new Color(108, 255, 212) : new Color(255, 138, 255);
            batch.DrawStringShadowed(BitmapFont.Default, bTag, pos + new Vector2(-bTag.Length * 3.2f, bob - spriteSize * 0.62f), bCol, 1f);
        }

        if (u.Selected || u.Hp < u.MaxHp || u.IsHero || def.Role == UnitRole.WorldBoss)
        {
            float barW = MathF.Max(28f, spriteSize * 0.70f);
            Vector2 barPos = pos + new Vector2(0, bob - spriteSize * 0.50f);
            DrawHealthBar(batch, barPos, barW, u.Hp, u.MaxHp, banner, depth + 0.0005f);

            if (u.IsHero && u.MaxMana > 0)
            {
                float manaRatio = Math.Clamp(u.Mana / u.MaxMana, 0f, 1f);
                batch.FillRect(new Rect(barPos.X - barW * 0.5f, barPos.Y + 5f, barW, 2.5f), new Color(10, 12, 22, 215), depth + 0.0005f);
                batch.FillRect(new Rect(barPos.X - barW * 0.5f, barPos.Y + 5f, barW * manaRatio, 2.5f), new Color(188, 108, 255), depth + 0.0006f);
            }
        }
    }

    private static void DrawProjectile(SpriteBatch batch, in Projectile p, float time, SpriteAtlasLoader sprites)
    {
        Vector2 dir = p.Velocity.LengthSquared() > 1f ? Vector2.Normalize(p.Velocity) : new Vector2(1, 0);
        Vector2 tail = p.Position - dir * 13f;

        switch (p.Kind)
        {
            case 2: // Arcing Bronze Lantaka Cannonball with altitude arc + ground shadow + gunpowder smoke!
            {
                float totalDist = MathF.Max(24f, Vector2.Distance(p.StartPos, p.TargetPos));
                float traveled = Vector2.Distance(p.StartPos, p.Position);
                float prog = Math.Clamp(traveled / totalDist, 0f, 1f);
                float arcHeight = MathF.Sin(prog * MathF.PI) * MathF.Min(36f, totalDist * 0.16f);

                Vector2 airPos = p.Position + new Vector2(0, -arcHeight);
                batch.FillCircle(p.Position + new Vector2(0, 4), 4.5f, new Color(12, 10, 8, 110), 0.94f);
                batch.DrawLine(airPos, airPos - dir * 14f, new Color(188, 178, 168, 115), 4.5f, 0.955f);
                batch.Draw(sprites.GlowDisc, new Rect(airPos.X - 11, airPos.Y - 11, 22, 22), new Color(255, 148, 38, 155), 0.96f);
                batch.FillCircle(airPos, 4.2f, new Color(36, 32, 28), 0.97f);
                batch.FillCircle(airPos + new Vector2(-1, -1), 1.8f, new Color(255, 220, 128), 0.975f);
                break;
            }
            case 3: // Emerald Southern Sea / Naga Erau Tidal Wave Crescent
            {
                Vector2 perp = new(-dir.Y, dir.X);
                batch.Draw(sprites.GlowDisc, new Rect(p.Position.X - 16, p.Position.Y - 16, 32, 32), new Color(36, 236, 198, 145), 0.955f);
                batch.DrawLine(p.Position + perp * 9f - dir * 4f, p.Position + dir * 4f, new Color(96, 255, 228, 235), 3.2f, 0.965f);
                batch.DrawLine(p.Position - perp * 9f - dir * 4f, p.Position + dir * 4f, new Color(96, 255, 228, 235), 3.2f, 0.965f);
                batch.FillCircle(p.Position, 4.5f, Color.White, 0.97f);
                break;
            }
            case 4: // Rangda Swirling Violet Curse Orb
            {
                float r = 7.5f + MathF.Sin(time * 22f) * 1.5f;
                batch.Draw(sprites.GlowDisc, new Rect(p.Position.X - 16, p.Position.Y - 16, 32, 32), new Color(196, 56, 255, 165), 0.955f);
                batch.DrawLine(tail, p.Position, new Color(186, 62, 245, 160), 4f, 0.96f);
                batch.FillCircle(p.Position, r, new Color(196, 68, 255, 220), 0.965f);
                batch.FillCircle(p.Position, 3.5f, new Color(255, 212, 255), 0.975f);
                break;
            }
            case 5: // Gatotkaca / Hayam Wuruk / Sisingamangaraja Jagged Golden Lightning Bolt!
            {
                Vector2 perp = new(-dir.Y, dir.X);
                Vector2 p0 = p.Position - dir * 24f;
                Vector2 p1 = p.Position - dir * 15f + perp * (MathF.Sin(time * 40f) * 5f);
                Vector2 p2 = p.Position - dir * 7f - perp * (MathF.Cos(time * 36f) * 5f);
                batch.Draw(sprites.GlowDisc, new Rect(p.Position.X - 15, p.Position.Y - 15, 30, 30), new Color(255, 224, 86, 175), 0.955f);
                batch.DrawLine(p0, p1, new Color(255, 212, 72, 235), 3f, 0.965f);
                batch.DrawLine(p1, p2, new Color(255, 245, 175, 245), 2.6f, 0.97f);
                batch.DrawLine(p2, p.Position, Color.White, 2.2f, 0.975f);
                break;
            }
            case 6: // Dayak Venom Blowdart
            {
                batch.DrawLine(tail, p.Position, new Color(118, 245, 92, 225), 2.2f, 0.965f);
                batch.FillCircle(p.Position, 3.2f, new Color(214, 255, 185), 0.97f);
                break;
            }
            case 8: // EXP-01 Kapal Api Melayu Blazing Naphtha Fire Stream!
            {
                batch.Draw(sprites.GlowDisc, new Rect(p.Position.X - 20, p.Position.Y - 20, 40, 40), new Color(255, 118, 22, 185), 0.955f);
                batch.DrawLine(p.Position - dir * 22f, p.Position, new Color(255, 92, 18, 220), 8f, 0.96f);
                batch.DrawLine(p.Position - dir * 14f, p.Position, new Color(255, 214, 68, 240), 4.5f, 0.968f);
                batch.FillCircle(p.Position, 5.5f, new Color(255, 252, 204), 0.975f);
                break;
            }
            case 7: // Candi / Garuda Sacred Fireball
            {
                batch.Draw(sprites.GlowDisc, new Rect(p.Position.X - 15, p.Position.Y - 15, 30, 30), new Color(255, 118, 28, 170), 0.955f);
                batch.DrawLine(tail, p.Position, new Color(255, 138, 36, 195), 4.2f, 0.96f);
                batch.FillCircle(p.Position, 6f, new Color(255, 128, 28, 235), 0.965f);
                batch.FillCircle(p.Position, 3.2f, new Color(255, 248, 178), 0.975f);
                break;
            }
            default: // Oriented Royal Flaming Arrow!
            {
                batch.DrawLine(tail, p.Position, new Color(188, 138, 74, 230), 2f, 0.96f);
                batch.DrawLine(p.Position - dir * 6f, p.Position, new Color(255, 186, 56, 245), 2.8f, 0.965f);
                batch.FillCircle(p.Position, 2.8f, new Color(255, 248, 192), 0.975f);
                break;
            }
        }
    }

    private static void DrawHealthBar(SpriteBatch batch, Vector2 centerTop, float width, int hp, int maxHp, Color teamColor, float depth)
    {
        float ratio = Math.Clamp(hp / (float)Math.Max(1, maxHp), 0f, 1f);
        float x = centerTop.X - width * 0.5f;
        float y = centerTop.Y;
        batch.FillRect(new Rect(x - 1, y - 1, width + 2, 6f), new Color(12, 10, 8, 228), depth);
        Color barCol = ratio > 0.55f ? new Color(86, 232, 124) : ratio > 0.28f ? new Color(250, 198, 56) : new Color(242, 68, 56);
        batch.FillRect(new Rect(x, y, width * ratio, 4f), barCol, depth + 0.0001f);
        batch.FillRect(new Rect(x - 3, y - 1, 2.5f, 6f), teamColor, depth + 0.0001f);
    }
}
