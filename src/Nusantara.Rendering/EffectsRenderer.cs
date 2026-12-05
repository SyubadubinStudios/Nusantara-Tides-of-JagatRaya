using System.Numerics;
using Blitz.Net.Graphics;
using Blitz.Net.Graphics.Lighting;
using Blitz.Net.Mathematics;
using Nusantara.Core.Data;
using Nusantara.Core.Simulation;
using Nusantara.Core.World;

namespace Nusantara.Rendering;

/// <summary>
/// Overhauled Warcraft II-style 2D VFX, Shockwave Rings, Curved Melee Slash Arcs,
/// 2,048-particle zero-allocation pool, ambient Nusantara fireflies/petals, soft Fog of War,
/// and Blitz.Net Deferred 2D HDR Lighting (torches, Candi braziers, fireballs, explosions & rifts).
/// </summary>
public sealed class EffectsRenderer
{
    private const int MaxParticles = 2048;
    private const int MaxShockwaves = 64;
    private const int MaxSlashes = 64;
    private const int MaxLights = 44;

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

    private readonly Particle[] _particles = new Particle[MaxParticles];
    private readonly Shockwave[] _shockwaves = new Shockwave[MaxShockwaves];
    private readonly SlashArc[] _slashes = new SlashArc[MaxSlashes];
    private int _pCursor, _swCursor, _slCursor;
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
                SpawnParticleRing(b.Position, 6, b.Radius * 0.8f, 2.5f, 0.22f, b.Color, 0f);
                return;

            case VfxKind.MuzzleFlash:
                SpawnShockwave(b.Position, b.Radius * 1.15f, 2.8f, new Color(255, 220, 112), 0.22f);
                SpawnParticleCone(b.Position, b.Direction, 14, b.Radius * 2.6f, 5.5f, 0.35f, new Color(255, 168, 42));
                SpawnParticleCone(b.Position, b.Direction, 8, b.Radius * 1.5f, 7.5f, 0.65f, new Color(148, 142, 134, 155));
                return;

            case VfxKind.FlameStream:
                SpawnShockwave(b.Position, b.Radius * 1.1f, 3.2f, new Color(255, 128, 28), 0.38f);
                SpawnParticleRing(b.Position, 24, b.Radius * 1.5f, 7.5f, 0.55f, new Color(255, 108, 22), -45f);
                SpawnParticleRing(b.Position, 12, b.Radius * 0.9f, 5f, 0.42f, new Color(255, 232, 98), -30f);
                return;

            case VfxKind.FootDust:
                SpawnParticleRing(b.Position, 3, 18f, 3.5f, 0.38f, b.Color, -8f);
                return;

            case VfxKind.WaterWake:
                SpawnShockwave(b.Position, b.Radius * 1.35f, 1.8f, b.Color, 0.55f);
                return;

            case VfxKind.BuildingSmoke:
                SpawnParticleRing(b.Position, 5, 24f, 8.5f, 0.95f, b.Color, -52f);
                return;

            case VfxKind.BuildingCollapse:
                SpawnShockwave(b.Position, b.Radius * 1.45f, 4.5f, new Color(255, 162, 52), 0.58f);
                SpawnShockwave(b.Position, b.Radius * 0.95f, 3.0f, new Color(255, 238, 152), 0.35f);
                SpawnParticleRing(b.Position, 34, b.Radius * 1.8f, 9f, 0.85f, new Color(255, 128, 32), -48f);
                SpawnParticleRing(b.Position, 24, b.Radius * 1.3f, 11f, 1.15f, new Color(82, 74, 68, 200), -35f);
                return;

            case VfxKind.CannonExplosion:
                SpawnShockwave(b.Position, b.Radius * 1.25f, 3.6f, new Color(255, 182, 62), 0.42f);
                SpawnParticleRing(b.Position, 22, b.Radius * 1.6f, 7f, 0.58f, b.Color, -34f);
                SpawnParticleRing(b.Position, 12, b.Radius * 1.0f, 9f, 0.82f, new Color(78, 72, 68, 175), -26f);
                return;

            case VfxKind.GoldenAura:
            case VfxKind.LevelUp:
                SpawnShockwave(b.Position, b.Radius, 3.8f, new Color(255, 224, 92), 0.65f);
                SpawnShockwave(b.Position, b.Radius * 0.65f, 2.4f, Color.White, 0.45f);
                SpawnParticleRing(b.Position, 28, b.Radius * 1.1f, 4.5f, 0.78f, b.Color, -65f);
                return;

            case VfxKind.WaterSplash:
                SpawnShockwave(b.Position, b.Radius, 3.4f, new Color(72, 246, 220), 0.55f);
                SpawnParticleRing(b.Position, 22, b.Radius * 1.3f, 5.5f, 0.55f, b.Color, 18f);
                return;

            case VfxKind.CurseNova:
            case VfxKind.RiftLightning:
                SpawnShockwave(b.Position, b.Radius, 4.0f, b.Color, 0.62f);
                SpawnShockwave(b.Position, b.Radius * 0.55f, 2.5f, new Color(255, 212, 255), 0.42f);
                SpawnParticleRing(b.Position, 26, b.Radius * 1.4f, 6f, 0.65f, b.Color, -24f);
                return;

            default:
                SpawnParticleRing(b.Position, 9, MathF.Max(28f, b.Radius * 1.3f), 3.6f, 0.35f, b.Color, 10f);
                return;
        }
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
            Lifetime = 0.22f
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
                EndSize = gravityY < -20f ? size * 1.4f : 0.8f,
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
    }

    public void DrawParticles(SpriteBatch batch, Rect visibleWorld)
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

        // 2. Curved Warcraft II Melee Slash Arcs (Keris / Mandau / Halberd blade sweeps!)
        for (int i = 0; i < MaxSlashes; i++)
        {
            ref var sl = ref _slashes[i];
            if (!sl.Active || !visibleWorld.Contains(sl.Position)) continue;
            float k = Math.Clamp(sl.Age / sl.Lifetime, 0f, 1f);
            float baseAng = MathF.Atan2(sl.Direction.Y, sl.Direction.X);
            byte a = (byte)((1f - k) * 245);
            Color col = sl.Color.WithAlpha(a);

            Vector2 prev = Vector2.Zero;
            const int segs = 5;
            for (int j = 0; j <= segs; j++)
            {
                float frac = j / (float)segs - 0.5f;
                float ang = baseAng + frac * 1.65f;
                Vector2 pt = sl.Position + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * sl.Radius;
                if (j > 0) batch.DrawLine(prev, pt, col, 3.6f * (1f - MathF.Abs(frac)), 0.986f);
                prev = pt;
            }
        }

        // 3. Multi-layered Particles
        for (int i = 0; i < MaxParticles; i++)
        {
            ref var p = ref _particles[i];
            if (!p.Active || !visibleWorld.Contains(p.Position)) continue;
            float k = Math.Clamp(p.Age / p.Lifetime, 0f, 1f);
            float sz = MathF.Max(1.0f, p.Size + (p.EndSize - p.Size) * k);
            batch.FillCircle(p.Position, sz, p.Color.WithAlpha((byte)(p.Color.A * (1f - k))), 0.985f);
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
                    // Soft feathered border edge against fogged tiles (eliminates harsh staircase!)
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

    public void ApplyDynamicLighting(Texture2D framebuffer, Camera2D camera, RtsWorld world, float time)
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
                AddLight(r.Position, new Color(188, 86, 255), 255f, 1.05f + 0.12f * MathF.Sin(time * 5f + i));
        }

        // 2. Building Torches, Fire Bowls & Burning Damage Fires!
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
            AddLight(b.Position, c, 215f, 1.22f + 0.10f * MathF.Sin(time * 9f + b.Id));
        }

        // 3. Heroes, World Bosses (Batara Kala / Naga Erau) & Fire-Ships!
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
            AddLight(u.Position, c, 160f, 0.72f);
        }

        // 4. Dynamic Illumination from Flying Fireballs, Naphtha Streams, Lightning & Shockwaves!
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
            AddLight(p.Position, c, 105f, 0.65f);
        }

        for (int i = idx; i < MaxLights; i++)
            _lightPool[i].Enabled = false;

        Lighting.Apply(framebuffer, camera);
    }

    public void DrawWeatherOverlay(SpriteBatch batch, RtsWorld world, int viewportW, int viewportH, float time)
    {
        if (world.Environment.Weather == WeatherType.BadaiLautSelatan)
        {
            var rainCol = new Color(180, 238, 244, 82);
            for (int i = 0; i < 64; i++)
            {
                float x = ((i * 97 + time * 460f) % (viewportW + 90)) - 45;
                float y = ((i * 61 + time * 700f) % (viewportH + 70)) - 35;
                batch.DrawLine(new Vector2(x, y), new Vector2(x - 11, y + 24), rainCol, 1.3f);
            }
        }
        else if (world.Environment.Weather == WeatherType.AnginMuson)
        {
            // Subtle translucent monsoon wind streaks showing sail boost direction!
            Vector2 wd = world.Environment.WindDirection * 32f;
            var gustCol = new Color(235, 245, 238, 36);
            for (int i = 0; i < 18; i++)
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
        Color moteCol = night ? new Color(255, 234, 112, 135) : new Color(255, 248, 206, 55);
        for (int i = 0; i < 22; i++)
        {
            float mx = (i * 157f + MathF.Sin(time * 0.7f + i) * 42f + time * 14f) % viewportW;
            float my = (i * 93f + MathF.Cos(time * 0.9f + i * 1.7f) * 32f) % viewportH;
            float blink = 0.5f + 0.5f * MathF.Sin(time * 3.5f + i * 2.1f);
            batch.FillCircle(new Vector2(mx < 0 ? mx + viewportW : mx, my < 0 ? my + viewportH : my), night ? 2.2f : 1.6f, moteCol.WithAlpha((byte)(moteCol.A * blink)));
        }
    }
}
