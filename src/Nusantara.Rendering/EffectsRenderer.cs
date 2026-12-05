using System.Numerics;
using Blitz.Net.Graphics;
using Blitz.Net.Graphics.Lighting;
using Blitz.Net.Mathematics;
using Nusantara.Core.Data;
using Nusantara.Core.Simulation;
using Nusantara.Core.World;

namespace Nusantara.Rendering;

/// <summary>
/// Warcraft III-grade 2D Epic VFX Engine for Nusantara: Tides of Jagat Raya:
/// - Towering Vertical Flame-Strike, Solar Judgment, Rift Curse & Tidal Geyser Spell Pillars (ref3 feel!)
/// - Persistent Ground Scorch Craters & Arcane Impact Decals under battlefields
/// - Curved Melee Slash Arcs, Multi-Ring Shockwaves & 2,560-particle zero-allocation pool
/// - Tropical Monsoon Rain Streaks with Ground Puddle Splash Ripples (ref4 feel!) & Ambient Fireflies
/// - Blitz.Net Deferred 2D HDR Lighting (Candi Obelisks, Stronghold Torches, Spell Pillars & Rifts)
/// </summary>
public sealed class EffectsRenderer
{
    private const int MaxParticles = 2560;
    private const int MaxShockwaves = 72;
    private const int MaxSlashes = 72;
    private const int MaxSpellPillars = 24;
    private const int MaxDecals = 48;
    private const int MaxLights = 48;

    private struct Particle
    {
        public bool Active;
        public Vector2 Position;
        public Vector2 Velocity;
        public float GravityY;
        public float Size;
        public float EndSize;
        public float Age;
        public float Lifetime;
        public Color Color;
    }

    private struct Shockwave
    {
        public bool Active;
        public Vector2 Position;
        public float MaxRadius;
        public float Thickness;
        public Color Color;
        public float Age;
        public float Lifetime;
    }

    private struct SlashArc
    {
        public bool Active;
        public Vector2 Position;
        public Vector2 Direction;
        public float Radius;
        public Color Color;
        public float Age;
        public float Lifetime;
    }

    private struct SpellPillar
    {
        public bool Active;
        public Vector2 Position;
        public float Radius;
        public float Height;
        public Color OuterColor;
        public Color CoreColor;
        public float Age;
        public float Lifetime;
        public byte Style; // 0=Fire Vortex, 1=Golden Solar Beam, 2=Violet Rift Flame, 3=Emerald Tidal Surge
    }

    private struct GroundDecal
    {
        public bool Active;
        public Vector2 Position;
        public float Radius;
        public Color Tint;
        public float Age;
        public float Lifetime;
        public bool IsArcane;
    }

    private readonly Particle[] _particles = new Particle[MaxParticles];
    private readonly Shockwave[] _shockwaves = new Shockwave[MaxShockwaves];
    private readonly SlashArc[] _slashes = new SlashArc[MaxSlashes];
    private readonly SpellPillar[] _pillars = new SpellPillar[MaxSpellPillars];
    private readonly GroundDecal[] _decals = new GroundDecal[MaxDecals];
    private int _pCursor, _swCursor, _slCursor, _plCursor, _dcCursor;
    private readonly Random _rng = new(1337);

    public LightingSystem Lighting { get; } = new()
    {
        Downscale = 3,
        ShadowBins = 180,
        ShadowSoftness = 2,
        Enabled = true
    };

    private readonly PointLight2D[] _lightPool = new PointLight2D[MaxLights];

    public EffectsRenderer()
    {
        for (int i = 0; i < MaxLights; i++)
        {
            _lightPool[i] = new PointLight2D { CastShadows = false, Enabled = false };
            Lighting.Lights.Add(_lightPool[i]);
        }
    }

    public void ConsumeVfx(RtsWorld world)
    {
        while (world.PendingVfx.Count > 0)
            SpawnBurst(world.PendingVfx.Dequeue());
    }

    private void SpawnBurst(VfxBurst b)
    {
        switch (b.Kind)
        {
            case VfxKind.SlashArc:
                SpawnSlash(b.Position, b.Direction, b.Radius, b.Color);
                SpawnParticleRing(b.Position, 7, b.Radius * 0.9f, 2.6f, 0.24f, b.Color, 0f);
                return;

            case VfxKind.MuzzleFlash:
                SpawnShockwave(b.Position, b.Radius * 1.15f, 2.8f, new Color(255, 220, 112), 0.22f);
                SpawnParticleCone(b.Position, b.Direction, 14, b.Radius * 2.6f, 5.5f, 0.35f, new Color(255, 168, 42));
                SpawnParticleCone(b.Position, b.Direction, 8, b.Radius * 1.5f, 7.5f, 0.65f, new Color(148, 142, 134, 155));
                return;

            case VfxKind.FlameStream:
                SpawnSpellPillar(b.Position, Math.Clamp(b.Radius * 0.42f, 16f, 26f), 78f, new Color(255, 96, 18), new Color(255, 232, 122), 0.95f, style: 0);
                SpawnDecal(b.Position, MathF.Max(18f, b.Radius * 0.45f), new Color(36, 20, 14, 135), 7.5f, isArcane: false);
                SpawnShockwave(b.Position, b.Radius * 1.1f, 3.0f, new Color(255, 134, 32), 0.40f);
                SpawnParticleRing(b.Position, 20, b.Radius * 1.4f, 5.5f, 0.55f, new Color(255, 108, 22), -56f);
                SpawnParticleRing(b.Position, 10, b.Radius * 0.9f, 3.8f, 0.42f, new Color(255, 232, 98), -40f);
                return;

            case VfxKind.FootDust:
                SpawnParticleRing(b.Position, 3, 18f, 3.4f, 0.36f, b.Color, -8f);
                return;

            case VfxKind.WaterWake:
                SpawnShockwave(b.Position, b.Radius * 1.35f, 1.8f, b.Color, 0.55f);
                return;

            case VfxKind.BuildingSmoke:
                SpawnParticleRing(b.Position, 5, 24f, 8.5f, 0.95f, b.Color, -52f);
                return;

            case VfxKind.BuildingCollapse:
                SpawnSpellPillar(b.Position, Math.Clamp(b.Radius * 0.46f, 22f, 34f), 96f, new Color(255, 102, 24), new Color(255, 226, 118), 1.15f, style: 0);
                SpawnDecal(b.Position, MathF.Max(30f, b.Radius * 0.65f), new Color(26, 20, 16, 165), 11f, isArcane: false);
                SpawnShockwave(b.Position, b.Radius * 1.4f, 4.0f, new Color(255, 162, 52), 0.55f);
                SpawnParticleRing(b.Position, 30, b.Radius * 1.6f, 7f, 0.85f, new Color(255, 128, 32), -48f);
                SpawnParticleRing(b.Position, 20, b.Radius * 1.2f, 8.5f, 1.10f, new Color(72, 66, 62, 185), -35f);
                return;

            case VfxKind.CannonExplosion:
                SpawnSpellPillar(b.Position, Math.Clamp(b.Radius * 0.34f, 15f, 22f), 64f, new Color(255, 118, 26), new Color(255, 236, 142), 0.68f, style: 0);
                SpawnDecal(b.Position, MathF.Max(16f, b.Radius * 0.42f), new Color(32, 24, 18, 135), 7f, isArcane: false);
                SpawnShockwave(b.Position, b.Radius * 1.2f, 3.2f, new Color(255, 182, 62), 0.40f);
                SpawnParticleRing(b.Position, 18, b.Radius * 1.5f, 5.5f, 0.55f, b.Color, -34f);
                SpawnParticleRing(b.Position, 10, b.Radius * 0.9f, 7f, 0.78f, new Color(78, 72, 68, 160), -26f);
                return;

            case VfxKind.GoldenAura:
            case VfxKind.LevelUp:
                SpawnSpellPillar(b.Position, Math.Clamp(b.Radius * 0.24f, 18f, 26f), 92f, new Color(255, 196, 52), new Color(255, 248, 186), 1.15f, style: 1);
                SpawnDecal(b.Position, Math.Clamp(b.Radius * 0.32f, 20f, 34f), new Color(255, 212, 76, 115), 4.0f, isArcane: true);
                SpawnShockwave(b.Position, b.Radius, 3.4f, new Color(255, 224, 92), 0.62f);
                SpawnShockwave(b.Position, b.Radius * 0.62f, 2.2f, Color.White, 0.42f);
                SpawnParticleRing(b.Position, 24, b.Radius * 1.0f, 4.2f, 0.78f, b.Color, -72f);
                return;

            case VfxKind.WaterSplash:
                SpawnSpellPillar(b.Position, Math.Clamp(b.Radius * 0.28f, 18f, 26f), 84f, new Color(34, 216, 188), new Color(196, 255, 244), 1.0f, style: 3);
                SpawnDecal(b.Position, Math.Clamp(b.Radius * 0.36f, 18f, 30f), new Color(46, 224, 198, 105), 4.0f, isArcane: true);
                SpawnShockwave(b.Position, b.Radius, 3.2f, new Color(72, 246, 220), 0.55f);
                SpawnParticleRing(b.Position, 20, b.Radius * 1.2f, 4.8f, 0.55f, b.Color, -22f);
                return;

            case VfxKind.CurseNova:
            case VfxKind.RiftLightning:
                // Iconic Warcraft III fiery-arcane Flame Strike vortex (compact, sculpted, transparent — never obscures units!)
                SpawnSpellPillar(b.Position, Math.Clamp(b.Radius * 0.28f, 22f, 32f), 116f, new Color(255, 88, 22), new Color(255, 232, 134), 1.35f, style: 0);
                SpawnDecal(b.Position, Math.Clamp(b.Radius * 0.38f, 24f, 40f), new Color(46, 18, 56, 145), 8.0f, isArcane: true);
                SpawnShockwave(b.Position, b.Radius, 3.6f, b.Color, 0.62f);
                SpawnShockwave(b.Position, b.Radius * 0.55f, 2.4f, new Color(255, 212, 132), 0.42f);
                SpawnParticleRing(b.Position, 28, b.Radius * 1.35f, 5.2f, 0.68f, new Color(255, 132, 34), -44f);
                SpawnParticleRing(b.Position, 14, b.Radius * 1.1f, 4.6f, 0.62f, b.Color, -28f);
                return;

            default:
                SpawnParticleRing(b.Position, 9, MathF.Max(28f, b.Radius * 1.3f), 3.6f, 0.35f, b.Color, 10f);
                return;
        }
    }

    private void SpawnSpellPillar(Vector2 pos, float radius, float height, Color outer, Color core, float lifetime, byte style)
    {
        // Prevent overlapping pillars piling up into an opaque blob within 48px!
        for (int i = 0; i < MaxSpellPillars; i++)
        {
            if (_pillars[i].Active && Vector2.DistanceSquared(_pillars[i].Position, pos) < 48f * 48f)
            {
                _pillars[i].Age = MathF.Min(_pillars[i].Age, _pillars[i].Lifetime * 0.25f);
                return;
            }
        }
        ref var pl = ref _pillars[_plCursor++ % MaxSpellPillars];
        pl = new SpellPillar
        {
            Active = true,
            Position = pos,
            Radius = Math.Clamp(radius, 15f, 34f),
            Height = Math.Clamp(height, 56f, 118f),
            OuterColor = outer,
            CoreColor = core,
            Age = 0f,
            Lifetime = lifetime,
            Style = style
        };
    }

    private void SpawnDecal(Vector2 pos, float radius, Color tint, float lifetime, bool isArcane)
    {
        ref var dc = ref _decals[_dcCursor++ % MaxDecals];
        dc = new GroundDecal
        {
            Active = true,
            Position = pos,
            Radius = Math.Clamp(radius, 16f, 64f),
            Tint = tint,
            Age = 0f,
            Lifetime = lifetime,
            IsArcane = isArcane
        };
    }

    private void SpawnShockwave(Vector2 pos, float maxRadius, float thickness, Color color, float lifetime)
    {
        ref var s = ref _shockwaves[_swCursor++ % MaxShockwaves];
        s = new Shockwave
        {
            Active = true,
            Position = pos,
            MaxRadius = MathF.Max(16f, maxRadius),
            Thickness = thickness,
            Color = color,
            Age = 0f,
            Lifetime = lifetime
        };
    }

    private void SpawnSlash(Vector2 pos, Vector2 dir, float radius, Color color)
    {
        if (dir.LengthSquared() < 0.01f) dir = new Vector2(1, 0);
        ref var s = ref _slashes[_slCursor++ % MaxSlashes];
        s = new SlashArc
        {
            Active = true,
            Position = pos,
            Direction = Vector2.Normalize(dir),
            Radius = MathF.Max(14f, radius),
            Color = color,
            Age = 0f,
            Lifetime = 0.24f
        };
    }

    private void SpawnParticleRing(Vector2 pos, int count, float speed, float size, float lifetime, Color color, float gravityY)
    {
        for (int i = 0; i < count; i++)
        {
            float ang = (float)(_rng.NextDouble() * MathF.PI * 2.0);
            float spd = (0.3f + (float)_rng.NextDouble() * 0.85f) * speed;
            ref var p = ref _particles[_pCursor++ % MaxParticles];
            p = new Particle
            {
                Active = true,
                Position = pos + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * 5f,
                Velocity = new Vector2(MathF.Cos(ang) * spd, MathF.Sin(ang) * spd),
                GravityY = gravityY,
                Size = size * (0.65f + (float)_rng.NextDouble() * 0.65f),
                EndSize = gravityY < -20f ? size * 1.45f : 0.8f,
                Age = 0f,
                Lifetime = lifetime * (0.7f + (float)_rng.NextDouble() * 0.6f),
                Color = color
            };
        }
    }

    private void SpawnParticleCone(Vector2 pos, Vector2 dir, int count, float speed, float size, float lifetime, Color color)
    {
        float baseAng = MathF.Atan2(dir.Y, dir.X);
        for (int i = 0; i < count; i++)
        {
            float ang = baseAng + ((float)_rng.NextDouble() - 0.5f) * 0.72f;
            float spd = (0.4f + (float)_rng.NextDouble() * 0.85f) * speed;
            ref var p = ref _particles[_pCursor++ % MaxParticles];
            p = new Particle
            {
                Active = true,
                Position = pos,
                Velocity = new Vector2(MathF.Cos(ang) * spd, MathF.Sin(ang) * spd),
                GravityY = -18f,
                Size = size * (0.7f + (float)_rng.NextDouble() * 0.5f),
                EndSize = 1.2f,
                Age = 0f,
                Lifetime = lifetime * (0.75f + (float)_rng.NextDouble() * 0.5f),
                Color = color
            };
        }
    }

    public void Update(float dt)
    {
        for (int i = 0; i < MaxParticles; i++)
        {
            ref var p = ref _particles[i];
            if (!p.Active) continue;
            p.Age += dt;
            if (p.Age >= p.Lifetime) { p.Active = false; continue; }
            p.Velocity.Y += p.GravityY * dt;
            p.Position += p.Velocity * dt;
            p.Velocity *= MathF.Max(0.25f, 1f - dt * 2.4f);
        }

        for (int i = 0; i < MaxShockwaves; i++)
        {
            ref var s = ref _shockwaves[i];
            if (!s.Active) continue;
            s.Age += dt;
            if (s.Age >= s.Lifetime) s.Active = false;
        }

        for (int i = 0; i < MaxSlashes; i++)
        {
            ref var sl = ref _slashes[i];
            if (!sl.Active) continue;
            sl.Age += dt;
            if (sl.Age >= sl.Lifetime) sl.Active = false;
        }

        for (int i = 0; i < MaxSpellPillars; i++)
        {
            ref var pl = ref _pillars[i];
            if (!pl.Active) continue;
            pl.Age += dt;
            if (pl.Age >= pl.Lifetime) pl.Active = false;
        }

        for (int i = 0; i < MaxDecals; i++)
        {
            ref var dc = ref _decals[i];
            if (!dc.Active) continue;
            dc.Age += dt;
            if (dc.Age >= dc.Lifetime) dc.Active = false;
        }
    }

    /// <summary>
    /// Draws persistent battle scorch craters, glowing arcane spell circles, and tropical rain puddle splashes
    /// directly onto the terrain layer beneath units and buildings.
    /// </summary>
    public void DrawGroundDecals(SpriteBatch batch, RtsWorld world, Rect visibleWorld, float time)
    {
        for (int i = 0; i < MaxDecals; i++)
        {
            ref var dc = ref _decals[i];
            if (!dc.Active || !Rect.FromCenter(dc.Position, new Vector2(dc.Radius * 2.4f)).Intersects(visibleWorld)) continue;

            float k = Math.Clamp(dc.Age / dc.Lifetime, 0f, 1f);
            float fade = k < 0.7f ? 1f : (1f - k) / 0.3f;
            int a = (int)(dc.Tint.A * fade);
            if (a <= 4) continue;

            if (dc.IsArcane)
            {
                batch.FillCircle(dc.Position, dc.Radius * 0.92f, new Color(dc.Tint.R, dc.Tint.G, dc.Tint.B, a / 2));
                batch.DrawCircle(dc.Position, dc.Radius, new Color(dc.Tint.R, dc.Tint.G, dc.Tint.B, Math.Min(230, a + 45)), 2.2f);
                batch.DrawCircle(dc.Position, dc.Radius * 0.62f, new Color(255, 232, 148, a), 1.4f);
            }
            else
            {
                // Scorched impact crater with cracked dark core & cooling ember ring
                batch.FillCircle(dc.Position, dc.Radius, new Color(dc.Tint.R, dc.Tint.G, dc.Tint.B, a));
                batch.FillCircle(dc.Position + new Vector2(-dc.Radius * 0.2f, dc.Radius * 0.14f), dc.Radius * 0.56f, new Color(18, 14, 12, a));
                if (k < 0.35f)
                {
                    int emberA = (int)((1f - k / 0.35f) * 165);
                    batch.DrawCircle(dc.Position, dc.Radius * 0.48f, new Color(255, 122, 32, emberA), 2f);
                }
            }
        }

        // World-space Tropical Rain Puddle Splash Ripples during storms (exact ref4 rain feel!)
        if (world.Environment.Weather == WeatherType.BadaiLautSelatan)
        {
            for (int i = 0; i < 28; i++)
            {
                float cycle = (time * 2.1f + i * 0.37f) % 1f;
                int seed = (int)MathF.Floor(time * 2.1f + i * 0.37f) * 97 + i * 31;
                float rx = visibleWorld.X + (((seed * 733) & 0x7FFF) / 32767f) * visibleWorld.Width;
                float ry = visibleWorld.Y + (((seed * 1499) & 0x7FFF) / 32767f) * visibleWorld.Height;
                float r = 2f + cycle * 11f;
                int ra = (int)((1f - cycle) * 145f);
                batch.DrawCircle(new Vector2(rx, ry), r, new Color(214, 246, 255, ra), 1.2f);
            }
        }
    }

    public void DrawParticles(SpriteBatch batch, Rect visibleWorld, float time, SpriteAtlasLoader sprites)
    {
        // 1. Expanding Shockwave Rings
        for (int i = 0; i < MaxShockwaves; i++)
        {
            ref var s = ref _shockwaves[i];
            if (!s.Active || !Rect.FromCenter(s.Position, new Vector2(s.MaxRadius * 2f)).Intersects(visibleWorld)) continue;
            float k = Math.Clamp(s.Age / s.Lifetime, 0f, 1f);
            float ease = 1f - (1f - k) * (1f - k);
            float r = 6f + ease * s.MaxRadius;
            byte a = (byte)((1f - k) * s.Color.A);
            batch.DrawCircle(s.Position, r, s.Color.WithAlpha(a), MathF.Max(1f, s.Thickness * (1f - k * 0.5f)), 0.982f);
        }

        // 2. Curved Warcraft III Melee Slash Arcs (Keris / Mandau / Halberd glowing kinetic blade sweeps!)
        for (int i = 0; i < MaxSlashes; i++)
        {
            ref var sl = ref _slashes[i];
            if (!sl.Active || !visibleWorld.Contains(sl.Position)) continue;
            float k = Math.Clamp(sl.Age / sl.Lifetime, 0f, 1f);
            float baseAng = MathF.Atan2(sl.Direction.Y, sl.Direction.X);
            byte a = (byte)((1f - k) * 245);
            Color col = sl.Color.WithAlpha(a);
            Color coreCol = new Color(255, 252, 232, (int)((1f - k) * 220));

            Vector2 prev = Vector2.Zero;
            const int segs = 6;
            for (int j = 0; j <= segs; j++)
            {
                float frac = j / (float)segs - 0.5f;
                float ang = baseAng + frac * 1.75f;
                Vector2 pt = sl.Position + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * sl.Radius;
                if (j > 0)
                {
                    float taper = 1f - MathF.Abs(frac);
                    batch.DrawLine(prev, pt, col, 4.4f * taper, 0.986f);
                    batch.DrawLine(prev, pt, coreCol, 1.8f * taper, 0.987f);
                }
                prev = pt;
            }
        }

        // 3. Towering Vertical Warcraft III Spell Pillars (Flame Strike, Solar Beam, Rift Vortex, Tidal Surge!)
        for (int i = 0; i < MaxSpellPillars; i++)
        {
            ref var pl = ref _pillars[i];
            if (!pl.Active || !Rect.FromCenter(pl.Position, new Vector2(pl.Radius * 3f, pl.Height * 2.2f)).Intersects(visibleWorld)) continue;
            DrawSpellPillar(batch, in pl, time, sprites);
        }

        // 4. Multi-layered Particles
        for (int i = 0; i < MaxParticles; i++)
        {
            ref var p = ref _particles[i];
            if (!p.Active || !visibleWorld.Contains(p.Position)) continue;
            float k = Math.Clamp(p.Age / p.Lifetime, 0f, 1f);
            float sz = MathF.Max(1.0f, p.Size + (p.EndSize - p.Size) * k);
            batch.FillCircle(p.Position, sz, p.Color.WithAlpha((byte)(p.Color.A * (1f - k))), 0.989f);
        }
    }

    private static void DrawSpellPillar(SpriteBatch batch, in SpellPillar pl, float time, SpriteAtlasLoader sprites)
    {
        float k = Math.Clamp(pl.Age / pl.Lifetime, 0f, 1f);
        float env = k < 0.14f ? k / 0.14f : k < 0.66f ? 1f : (1f - k) / 0.34f;
        float baseR = pl.Radius * (0.85f + 0.15f * env);
        float h = pl.Height * MathF.Min(1f, k * 5.0f + 0.4f) * (0.80f + 0.20f * env);
        var p = pl.Position;
        float depth = 0.992f;

        // 1. Soft translucent ground glow halo + sculpted rune ring (never opaque!)
        float haloR = baseR * 1.9f * env;
        batch.Draw(sprites.GlowDisc, new Rect(p.X - haloR, p.Y - haloR * 0.65f, haloR * 2f, haloR * 1.3f),
            pl.OuterColor.WithAlpha((byte)(105 * env)), depth - 0.002f);
        batch.DrawCircle(p, baseR * 1.15f * env, pl.OuterColor.WithAlpha((byte)(175 * env)), 2f, depth - 0.0015f);

        // 2. Painterly tapered wispy fire/magic plumes rising with FlamePlume texture (ZERO hard bubble circles!)
        var plumeRegion = new TextureRegion(sprites.FlamePlume);
        var plumeOrigin = new Vector2(sprites.FlamePlume.Width * 0.5f, sprites.FlamePlume.Height * 0.68f);

        // Subtle dark smoke crown above fiery vortex
        if (pl.Style is 0 or 2)
        {
            for (int s = 0; s < 4; s++)
            {
                float frac = (s + 0.4f) / 4f;
                float sy = p.Y - h * (0.58f + frac * 0.46f);
                float sx = p.X + MathF.Sin(time * 4.5f + s * 2.1f) * (baseR * 0.35f);
                float sc = (baseR * (0.9f + frac * 0.6f)) / sprites.FlamePlume.Width;
                batch.Draw(plumeRegion, new Vector2(sx, sy), new Color(36, 22, 18, (int)(72 * env * (1f - frac * 0.45f))),
                    MathF.Sin(time * 2.5f + s) * 0.15f, plumeOrigin, new Vector2(sc, sc * 1.25f), SpriteEffects.None, depth - 0.001f);
            }
        }

        // 7 translucent ragged painterly flame tongues swirling upward!
        const int tongues = 7;
        for (int l = 0; l < tongues; l++)
        {
            float frac = l / (float)(tongues - 1);
            float cycle = (frac + time * 1.35f) % 1f;
            float y = p.Y - cycle * h;
            float sway = MathF.Sin(time * 9.5f - cycle * 6.0f + l * 1.6f) * (baseR * 0.38f * (0.25f + cycle));
            float wScale = (baseR * (1.75f - cycle * 0.95f)) / sprites.FlamePlume.Width;
            float hScale = wScale * (1.55f + cycle * 0.55f);
            float tilt = MathF.Cos(time * 8f + l) * 0.16f;
            var cPos = new Vector2(p.X + sway, y);

            // Outer fiery/arcane translucent plume
            byte outerA = (byte)Math.Clamp((int)(128 * env * MathF.Sin(cycle * MathF.PI)), 0, 255);
            batch.Draw(plumeRegion, cPos, pl.OuterColor.WithAlpha(outerA), tilt, plumeOrigin,
                new Vector2(wScale, hScale), (l & 1) == 0 ? SpriteEffects.None : SpriteEffects.FlipHorizontally, depth + 0.0002f);

            // Inner glowing core wisp (smaller, airy, incandescent!)
            byte coreA = (byte)Math.Clamp((int)(145 * env * MathF.Sin(cycle * MathF.PI)), 0, 255);
            batch.Draw(plumeRegion, cPos + new Vector2(0, 3f), pl.CoreColor.WithAlpha(coreA), -tilt * 0.6f, plumeOrigin,
                new Vector2(wScale * 0.52f, hScale * 0.62f), SpriteEffects.None, depth + 0.0004f);
        }

        // 3. Twin slender ascending helical fire/lightning ribbons spiraling around the flame spire
        for (int strand = 0; strand < 2; strand++)
        {
            Vector2 prev = Vector2.Zero;
            const int pts = 10;
            for (int j = 0; j <= pts; j++)
            {
                float frac = j / (float)pts;
                float ang = time * 8.5f + frac * 7.6f + strand * MathF.PI;
                float orbitR = baseR * (1.05f - frac * 0.52f);
                var pt = new Vector2(p.X + MathF.Cos(ang) * orbitR, p.Y - frac * h);
                if (j > 0)
                    batch.DrawLine(prev, pt, pl.CoreColor.WithAlpha((byte)(175 * env * (1f - frac * 0.45f))), 1.9f * (1f - frac * 0.45f), depth + 0.0006f);
                prev = pt;
            }
        }

        // 4. Crisp rising fiery ember sparks drifting outward into the night sky
        for (int e = 0; e < 10; e++)
        {
            float eFrac = (time * 1.45f + e * 0.11f) % 1f;
            float eAng = e * 2.399f + time * 3.8f;
            float eRad = baseR * (0.65f + eFrac * 1.15f);
            var ePos = new Vector2(p.X + MathF.Cos(eAng) * eRad, p.Y - eFrac * (h * 1.22f));
            batch.FillCircle(ePos, 2.2f * (1f - eFrac * 0.6f), pl.CoreColor.WithAlpha((byte)(230 * env * (1f - eFrac))), depth + 0.0008f);
        }
    }

    public void DrawFogOfWar(SpriteBatch batch, RtsWorld world, Rect visibleWorld)
    {
        if (world.HumanFog.RevealAll) return;

        var map = world.Map;
        int ts = ArchipelagoMap.TileSize;
        int minX = Math.Clamp((int)MathF.Floor(visibleWorld.X / ts) - 1, 0, map.Width - 1);
        int maxX = Math.Clamp((int)MathF.Ceiling(visibleWorld.Right / ts) + 1, 0, map.Width - 1);
        int minY = Math.Clamp((int)MathF.Floor(visibleWorld.Y / ts) - 1, 0, map.Height - 1);
        int maxY = Math.Clamp((int)MathF.Ceiling(visibleWorld.Bottom / ts) + 1, 0, map.Height - 1);

        var shroud = new Color(10, 9, 12, 248);
        var explored = new Color(12, 15, 22, 126);
        var edgeFeather = new Color(12, 15, 22, 58);

        for (int ty = minY; ty <= maxY; ty++)
        {
            float py = ty * ts;
            for (int tx = minX; tx <= maxX; tx++)
            {
                byte state = world.HumanFog.GetState(tx, ty);
                if (state == FogOfWar.Visible)
                {
                    if (world.HumanFog.GetState(tx, ty - 1) != FogOfWar.Visible) batch.FillRect(new Rect(tx * ts, py, ts, 6), edgeFeather);
                    if (world.HumanFog.GetState(tx, ty + 1) != FogOfWar.Visible) batch.FillRect(new Rect(tx * ts, py + ts - 6, ts, 6), edgeFeather);
                    if (world.HumanFog.GetState(tx - 1, ty) != FogOfWar.Visible) batch.FillRect(new Rect(tx * ts, py, 6, ts), edgeFeather);
                    if (world.HumanFog.GetState(tx + 1, ty) != FogOfWar.Visible) batch.FillRect(new Rect(tx * ts + ts - 6, py, 6, ts), edgeFeather);
                    continue;
                }
                batch.FillRect(new Rect(tx * ts, py, ts, ts), state == FogOfWar.Unexplored ? shroud : explored);
            }
        }
    }

    public void ApplyDynamicLighting(Texture2D framebuffer, Camera2D camera, RtsWorld world, float time, IReadOnlyList<Vector2>? torchPositions = null)
    {
        if (!Lighting.Enabled) return;

        var ambient = world.Environment.GetAmbientLightColor();
        bool needLighting = ambient.R < 236 || ambient.G < 232 || ambient.B < 220;
        if (!needLighting) return;

        Lighting.Ambient = ambient;
        Lighting.AmbientIntensity = 1.0f;

        var visible = camera.VisibleBounds;
        int idx = 0;

        void AddLight(Vector2 pos, Color col, float radius, float intensity)
        {
            if (idx >= MaxLights) return;
            // Prevent HDR light saturation blow-out when multiple sources cluster together!
            for (int k = 0; k < idx; k++)
            {
                if (Vector2.DistanceSquared(_lightPool[k].Position, pos) < 68f * 68f)
                    return;
            }
            var l = _lightPool[idx++];
            l.Position = pos;
            l.Color = col;
            l.Radius = radius;
            l.Intensity = intensity;
            l.Enabled = true;
        }

        // 1. Glowing Retakan Jagat Raya Rifts
        for (int i = 0; i < world.Rifts.Count && idx < MaxLights; i++)
        {
            var r = world.Rifts[i];
            if (r.Active && Rect.FromCenter(r.Position, new Vector2(380)).Intersects(visible))
                AddLight(r.Position, new Color(188, 86, 255), 220f, 0.82f + 0.08f * MathF.Sin(time * 5f + i));
        }

        // 2. Active Roaring Spell Pillars illuminating the dark battlefield (balanced HDR warmth!)
        for (int i = 0; i < MaxSpellPillars && idx < MaxLights; i++)
        {
            ref var pl = ref _pillars[i];
            if (!pl.Active || !Rect.FromCenter(pl.Position, new Vector2(320)).Intersects(visible)) continue;
            float fade = 1f - Math.Clamp(pl.Age / pl.Lifetime, 0f, 1f);
            AddLight(pl.Position, pl.OuterColor, 185f, 0.62f * MathF.Min(1f, fade * 1.8f));
        }

        // 3. Burning Candi Stone Torch Obelisks (ref4 sunken-temple warmth!)
        if (torchPositions != null)
        {
            for (int i = 0; i < torchPositions.Count && idx < MaxLights; i++)
            {
                var tp = torchPositions[i];
                if (!Rect.FromCenter(tp, new Vector2(240)).Intersects(visible)) continue;
                var tt = world.Map.WorldToTile(tp);
                if (!world.HumanFog.IsVisible(tt.X, tt.Y)) continue;
                AddLight(tp, new Color(255, 174, 68), 155f, 0.72f + 0.07f * MathF.Sin(time * 11f + i * 1.9f));
            }
        }

        // 4. Building Torches, Fire Bowls & Burning Damage Fires!
        for (int i = 0; i < world.Buildings.Count && idx < MaxLights; i++)
        {
            var b = world.Buildings[i];
            if (!b.Alive || !Rect.FromCenter(b.Position, new Vector2(320)).Intersects(visible)) continue;
            var bt = world.Map.WorldToTile(b.Position);
            if (!world.HumanFog.IsVisible(bt.X, bt.Y)) continue;

            Color c = b.Hp < b.MaxHp * 0.50f ? new Color(255, 118, 34)
                    : b.TypeId is BuildingTypeId.AltarLautSelatan ? new Color(56, 236, 198)
                    : b.TypeId is BuildingTypeId.KuilRangda or BuildingTypeId.CandiRetakan ? new Color(214, 78, 255)
                    : new Color(255, 196, 98);
            AddLight(b.Position, c, 205f, 1.05f + 0.09f * MathF.Sin(time * 9f + b.Id));
        }

        // 5. Heroes, World Bosses (Batara Kala / Naga Erau) & Fire-Ships!
        for (int i = 0; i < world.Units.Count && idx < MaxLights; i++)
        {
            var u = world.Units[i];
            if (!u.Alive) continue;
            bool emits = u.IsHero || u.Def.Role == UnitRole.WorldBoss || u.TypeId is UnitTypeId.KapalApiMelayu or UnitTypeId.RohCenderawasih or UnitTypeId.Banaspati;
            if (!emits || !Rect.FromCenter(u.Position, new Vector2(280)).Intersects(visible)) continue;

            Color c = u.TypeId == UnitTypeId.NagaErau ? new Color(52, 248, 192)
                    : u.Def.Role == UnitRole.WorldBoss ? new Color(245, 86, 255)
                    : u.TypeId == UnitTypeId.KapalApiMelayu ? new Color(255, 138, 36)
                    : new Color(255, 224, 128);
            AddLight(u.Position, c, 155f, 0.68f);
        }

        // 6. Dynamic Illumination from Flying Fireballs, Naphtha Streams & Lightning!
        for (int i = 0; i < RtsWorld.MaxProjectiles && idx < MaxLights; i++)
        {
            ref var p = ref world.Projectiles[i];
            if (!p.Active || p.Kind is 1 or 6 || !visible.Contains(p.Position)) continue;
            Color c = p.Kind switch
            {
                3 => new Color(46, 238, 206),
                4 => new Color(204, 72, 255),
                5 => new Color(255, 232, 108),
                _ => new Color(255, 142, 42)
            };
            AddLight(p.Position, c, 100f, 0.62f);
        }

        for (int i = idx; i < MaxLights; i++)
            _lightPool[i].Enabled = false;

        Lighting.Apply(framebuffer, camera);
    }

    public void DrawWeatherOverlay(SpriteBatch batch, RtsWorld world, int viewportW, int viewportH, float time)
    {
        if (world.Environment.Weather == WeatherType.BadaiLautSelatan)
        {
            // Organic pseudo-random slanting Warcraft III monsoon rain streaks across the entire viewport (exact ref4 feel!)
            var rainCol1 = new Color(192, 236, 250, 82);
            var rainCol2 = new Color(224, 248, 255, 48);
            for (int i = 0; i < 115; i++)
            {
                uint h1 = (uint)(i * 747796405 + 2891336453);
                h1 = ((h1 >> ((int)((h1 >> 28) + 4))) ^ h1) * 277803737u;
                uint h2 = (uint)(i * 3266489917 + 668265263);
                h2 = ((h2 >> 15) ^ h2) * 2246822519u;
                float rx0 = (h1 & 0xFFFFu) / 65535f;
                float ry0 = (h2 & 0xFFFFu) / 65535f;
                float speedScale = (i & 1) == 0 ? 1.0f : 0.76f;
                float x = ((rx0 * (viewportW + 140) - time * 260f * speedScale) % (viewportW + 140) + (viewportW + 140)) % (viewportW + 140) - 70;
                float y = ((ry0 * (viewportH + 100) + time * 720f * speedScale) % (viewportH + 100)) - 50;
                float len = (i & 1) == 0 ? 26f : 18f;
                batch.DrawLine(new Vector2(x, y), new Vector2(x - len * 0.36f, y + len), (i & 1) == 0 ? rainCol1 : rainCol2, (i & 1) == 0 ? 1.25f : 0.95f);
            }
        }
        else if (world.Environment.Weather == WeatherType.AnginMuson)
        {
            Vector2 wd = world.Environment.WindDirection * 34f;
            var gustCol = new Color(235, 246, 238, 38);
            for (int i = 0; i < 20; i++)
            {
                float x = ((i * 173 + time * wd.X * 6f) % (viewportW + 120) + viewportW + 120) % (viewportW + 120) - 60;
                float y = ((i * 113 + time * wd.Y * 6f) % (viewportH + 120) + viewportH + 120) % (viewportH + 120) - 60;
                batch.DrawLine(new Vector2(x, y), new Vector2(x + wd.X, y + wd.Y), gustCol, 1.4f);
            }
        }
        else if (world.Environment.Weather == WeatherType.KabutRetakan)
        {
            batch.FillRect(new Rect(0, 0, viewportW, viewportH), new Color(120, 48, 185, 22));
        }

        // Ambient golden jungle fireflies at dusk/night OR drifting sunlight motes by day!
        bool night = world.Environment.IsNight || world.Environment.IsDuskOrDawn;
        Color moteCol = night ? new Color(255, 234, 112, 140) : new Color(255, 248, 206, 58);
        for (int i = 0; i < 24; i++)
        {
            float mx = (i * 157f + MathF.Sin(time * 0.7f + i) * 42f + time * 14f) % viewportW;
            float my = (i * 93f + MathF.Cos(time * 0.9f + i * 1.7f) * 32f) % viewportH;
            float blink = 0.5f + 0.5f * MathF.Sin(time * 3.5f + i * 2.1f);
            batch.FillCircle(new Vector2(mx < 0 ? mx + viewportW : mx, my < 0 ? my + viewportH : my), night ? 2.3f : 1.6f, moteCol.WithAlpha((byte)(moteCol.A * blink)));
        }
    }
}
