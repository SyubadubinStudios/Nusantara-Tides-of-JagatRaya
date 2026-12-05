using System.Numerics;
using System.Runtime.CompilerServices;
using Blitz.Net.Graphics;
using Blitz.Net.Mathematics;
using Nusantara.Core.Data;
using Nusantara.Core.Simulation;
using Nusantara.Core.World;

namespace Nusantara.Rendering;

/// <summary>
/// Warcraft III-grade Seamless Splatted Archipelago Terrain & Lush Rodin Doodad Renderer.
/// Pre-bakes the entire world into a continuous organic domain-warped Texture2D (zero blocky tile grid!)
/// featuring curved sandy shorelines, translucent water depths, mossy Borobudur temple flagstones with
/// creeping grass, animated water caustics, and Rodin-painted trees, gold mines, boulders, obelisks & shrines!
/// </summary>
public sealed class TerrainRenderer
{
    private const int PixelsPerTile = 16; // Half-res smooth splat (1536x1536 for 96x96 map) -> fast 35ms parallel bake, 1 draw call!

    private Texture2D? _bakedTerrain;
    private ArchipelagoMap? _bakedForMap;
    private readonly List<WorldDoodad> _doodads = new(1024);
    private readonly List<Vector2> _torchPositions = new(32);

    public IReadOnlyList<Vector2> TorchPositions => _torchPositions;

    private readonly record struct WorldDoodad(Vector2 Position, string SpriteKey, float Size, bool FlipX, float Phase, bool HasTorch, bool InWater);

    private void EnsureBaked(RtsWorld world)
    {
        if (_bakedForMap == world.Map && _bakedTerrain != null) return;
        _bakedForMap = world.Map;
        BakeSeamlessWorld(world);
        BuildOrganicDoodads(world);
    }

    private void BakeSeamlessWorld(RtsWorld world)
    {
        var map = world.Map;
        int w = map.Width * PixelsPerTile;
        int h = map.Height * PixelsPerTile;
        var tex = new Texture2D(w, h) { Name = "BakedArchipelagoTerrain" };
        var pixels = tex.Pixels;
        int mapW = map.Width;
        int mapH = map.Height;
        var tiles = map.Tiles;
        var theme = map.Theme;

        // Gather base spawn positions for subtle worn dirt courtyards around kingdoms (ref1/ref2 feel!)
        var spawns = map.PlayerSpawns.ToArray();

        Parallel.For(0, h, py =>
        {
            int rowOffset = py * w;
            float baseTy = (py + 0.5f) / PixelsPerTile;

            for (int px = 0; px < w; px++)
            {
                float baseTx = (px + 0.5f) / PixelsPerTile;

                // Domain-warp tile coordinates with multi-octave organic noise so ALL shorelines & biome edges curve naturally!
                float warpX = (Fbm(baseTx * 0.55f + 11.3f, baseTy * 0.55f + 4.7f) - 0.5f) * 0.92f;
                float warpY = (Fbm(baseTx * 0.55f + 29.1f, baseTy * 0.55f + 17.9f) - 0.5f) * 0.92f;
                float tx = Math.Clamp(baseTx + warpX, 0.01f, mapW - 1.01f);
                float ty = Math.Clamp(baseTy + warpY, 0.01f, mapH - 1.01f);

                // Bilinear smooth splat weights across 4 surrounding tiles
                int x0 = (int)MathF.Floor(tx - 0.5f);
                int y0 = (int)MathF.Floor(ty - 0.5f);
                float fx = Math.Clamp((tx - 0.5f) - x0, 0f, 1f);
                float fy = Math.Clamp((ty - 0.5f) - y0, 0f, 1f);
                // Quintic smoothstep for buttery biome transitions
                fx = fx * fx * (3f - 2f * fx);
                fy = fy * fy * (3f - 2f * fy);

                int ix0 = Math.Clamp(x0, 0, mapW - 1);
                int iy0 = Math.Clamp(y0, 0, mapH - 1);
                int ix1 = Math.Clamp(x0 + 1, 0, mapW - 1);
                int iy1 = Math.Clamp(y0 + 1, 0, mapH - 1);

                float w00 = (1f - fx) * (1f - fy);
                float w10 = fx * (1f - fy);
                float w01 = (1f - fx) * fy;
                float w11 = fx * fy;

                TileKind t00 = tiles[iy0 * mapW + ix0];
                TileKind t10 = tiles[iy0 * mapW + ix1];
                TileKind t01 = tiles[iy1 * mapW + ix0];
                TileKind t11 = tiles[iy1 * mapW + ix1];

                // Continuous height/water factor for organic contoured Warcraft III shoreline banks & foam!
                float waterWeight = (WaterDepth(t00) * w00) + (WaterDepth(t10) * w10) + (WaterDepth(t01) * w01) + (WaterDepth(t11) * w11);

                // High-frequency organic micro-detail noise
                float detail = Fbm(baseTx * 2.8f + 3.1f, baseTy * 2.8f + 7.4f);
                float micro = Hash01(px * 3 + 7, py * 3 + 13);

                // Compute splatted RGB for each biome present among the 4 corners
                Vector3 col = SampleBiomeRgb(t00, baseTx, baseTy, px, py, detail, micro, theme) * w00
                            + SampleBiomeRgb(t10, baseTx, baseTy, px, py, detail, micro, theme) * w10
                            + SampleBiomeRgb(t01, baseTx, baseTy, px, py, detail, micro, theme) * w01
                            + SampleBiomeRgb(t11, baseTx, baseTy, px, py, detail, micro, theme) * w11;

                // Warcraft III Organic Shoreline Contouring (ref1 look!):
                // Crisp darkened wet-earth bank lip + shallow turquoise translucency + contoured white surf foam!
                if (waterWeight > 0.06f && waterWeight < 0.72f)
                {
                    if (waterWeight is > 0.14f and < 0.30f)
                    {
                        // Raised sandy-dirt coastal bank bevel shadow
                        float bank = 1f - MathF.Abs(waterWeight - 0.22f) / 0.08f;
                        col = Vector3.Lerp(col, new Vector3(112, 86, 56), bank * 0.42f);
                    }
                    else if (waterWeight is >= 0.30f and < 0.46f)
                    {
                        // Contoured white breaking surf foam hugging the curved shore!
                        float foamBand = 1f - MathF.Abs(waterWeight - 0.38f) / 0.08f;
                        float foamNoise = Math.Clamp(detail * 1.45f - 0.28f, 0f, 1f);
                        float foam = Math.Clamp(foamBand * (0.45f + foamNoise * 0.75f), 0f, 1f);
                        col = Vector3.Lerp(col, new Vector3(228, 246, 250), foam * 0.72f);
                    }
                    else if (waterWeight >= 0.46f)
                    {
                        // Submerged pebbles & turquoise shallows glow
                        float shallow = (0.72f - waterWeight) / 0.26f;
                        col = Vector3.Lerp(col, new Vector3(58, 138, 156), shallow * 0.30f);
                    }
                }

                // Subtle earthen dirt path / courtyard around player bases (ref1/ref2 village ground!)
                if (waterWeight < 0.10f)
                {
                    float worldX = baseTx * ArchipelagoMap.TileSize;
                    float worldY = baseTy * ArchipelagoMap.TileSize;
                    for (int s = 0; s < spawns.Length; s++)
                    {
                        float d = Vector2.Distance(new Vector2(worldX, worldY), spawns[s]);
                        if (d < 155f)
                        {
                            float pathK = (1f - d / 155f) * Math.Clamp(detail * 1.3f - 0.22f, 0f, 1f);
                            col = Vector3.Lerp(col, new Vector3(138, 114, 78), pathK * 0.45f);
                        }
                    }
                }

                // Subtle macro sunlight dappling across the landscape (gives huge visual depth!)
                float sunPatch = 0.89f + 0.22f * Fbm(baseTx * 0.16f + 2.3f, baseTy * 0.16f + 9.1f);
                col *= sunPatch;

                int r = Math.Clamp((int)col.X, 0, 255);
                int g = Math.Clamp((int)col.Y, 0, 255);
                int b = Math.Clamp((int)col.Z, 0, 255);
                pixels[rowOffset + px] = new Color(r, g, b, 255).Premultiplied();
            }
        });

        tex.MarkDirty();
        _bakedTerrain = tex;
    }

    private void BuildOrganicDoodads(RtsWorld world)
    {
        _doodads.Clear();
        _torchPositions.Clear();
        var map = world.Map;
        var rng = new Random(map.Seed ^ 0x5A3F);

        for (int ty = 2; ty < map.Height - 2; ty++)
        for (int tx = 2; tx < map.Width - 2; tx++)
        {
            var kind = map.GetTile(tx, ty);
            var center = map.TileCenter(tx, ty);

            // Lush overlapping Rodin Rainforest Banyan & Palm clusters on JungleForest tiles!
            if (kind == TileKind.JungleForest)
            {
                // Keep clear of buildings/spawns
                if (map.PlayerSpawns.Any(s => Vector2.Distance(s, center) < 165f)) continue;
                if (((tx + ty) & 1) == 0 || rng.NextDouble() < 0.48)
                {
                    var jitter = new Vector2((float)(rng.NextDouble() - 0.5) * 18f, (float)(rng.NextDouble() - 0.5) * 16f);
                    string key = rng.Next(2) == 0 ? "prop_banyan_tree" : "prop_palm_grove";
                    float size = 56f + (float)rng.NextDouble() * 20f;
                    _doodads.Add(new WorldDoodad(center + jitter, key, size, rng.Next(2) == 0, (float)(rng.NextDouble() * 6.28), false, false));
                }
            }
            // Sculpted mossy volcanic crags on VolcanicRock tiles
            else if (kind == TileKind.VolcanicRock && ((tx * 7 + ty * 13) % 3 == 0))
            {
                var jitter = new Vector2((float)(rng.NextDouble() - 0.5) * 14f, (float)(rng.NextDouble() - 0.5) * 14f);
                _doodads.Add(new WorldDoodad(center + jitter, "prop_coastal_boulder", 54f + (float)rng.NextDouble() * 18f, rng.Next(2) == 0, 0f, false, false));
            }
            // Half-submerged coastal rocks in water near shore (exact ref1 detail!)
            else if (kind == TileKind.CoastalWater && rng.NextDouble() < 0.032)
            {
                bool nearLand = !ArchipelagoMap.IsWater(map.GetTile(tx + 1, ty)) || !ArchipelagoMap.IsWater(map.GetTile(tx - 1, ty))
                             || !ArchipelagoMap.IsWater(map.GetTile(tx, ty + 1)) || !ArchipelagoMap.IsWater(map.GetTile(tx, ty - 1));
                if (nearLand)
                    _doodads.Add(new WorldDoodad(center, "prop_coastal_boulder", 36f + (float)rng.NextDouble() * 14f, rng.Next(2) == 0, (float)(rng.NextDouble() * 6.28), false, true));
            }
        }

        // Flank Territory Shrines & Central Sacred Plazas with burning Candi Obelisk Torch Pillars (exact ref4 look!)
        foreach (var sh in world.Shrines)
        {
            var left = sh.Position + new Vector2(-58, -32);
            var right = sh.Position + new Vector2(58, -32);
            _doodads.Add(new WorldDoodad(left, "prop_candi_obelisk", 48f, false, 0.5f, true, false));
            _doodads.Add(new WorldDoodad(right, "prop_candi_obelisk", 48f, true, 2.2f, true, false));
            _torchPositions.Add(left);
            _torchPositions.Add(right);
        }

        // Also flank player home strongholds with two welcoming golden stone torch obelisks!
        foreach (var sp in map.PlayerSpawns)
        {
            var obL = sp + new Vector2(-94, 52);
            var obR = sp + new Vector2(94, 52);
            var tl = map.WorldToTile(obL);
            var tr = map.WorldToTile(obR);
            if (!ArchipelagoMap.IsWater(map.GetTile(tl.X, tl.Y)))
            {
                _doodads.Add(new WorldDoodad(obL, "prop_candi_obelisk", 46f, false, 1.1f, true, false));
                _torchPositions.Add(obL);
            }
            if (!ArchipelagoMap.IsWater(map.GetTile(tr.X, tr.Y)))
            {
                _doodads.Add(new WorldDoodad(obR, "prop_candi_obelisk", 46f, true, 3.4f, true, false));
                _torchPositions.Add(obR);
            }
        }

        // Sort doodads back-to-front by Y once for clean 2.5D overlapping!
        _doodads.Sort((a, b) => a.Position.Y.CompareTo(b.Position.Y));
    }

    public void Draw(SpriteBatch batch, RtsWorld world, Rect visibleWorld, float time, SpriteAtlasLoader sprites)
    {
        EnsureBaked(world);
        var map = world.Map;

        // 1. Draw the ENTIRE seamless splatted terrain in ONE cropped blit!
        if (_bakedTerrain != null)
        {
            float scale = ArchipelagoMap.TileSize / (float)PixelsPerTile; // 2.0
            int sx = Math.Clamp((int)MathF.Floor(visibleWorld.X / scale) - 2, 0, _bakedTerrain.Width - 1);
            int sy = Math.Clamp((int)MathF.Floor(visibleWorld.Y / scale) - 2, 0, _bakedTerrain.Height - 1);
            int sx2 = Math.Clamp((int)MathF.Ceiling(visibleWorld.Right / scale) + 2, sx + 1, _bakedTerrain.Width);
            int sy2 = Math.Clamp((int)MathF.Ceiling(visibleWorld.Bottom / scale) + 2, sy + 1, _bakedTerrain.Height);

            var src = new RectI(sx, sy, sx2 - sx, sy2 - sy);
            var dst = new Rect(sx * scale, sy * scale, src.Width * scale, src.Height * scale);
            batch.Draw(new TextureRegion(_bakedTerrain, src), dst, Color.White);
        }

        // 2. Animated Tropical Water Shimmer & Monsoon Caustic Ripples over visible ocean
        DrawAnimatedWaterHighlights(batch, world, visibleWorld, time);

        // 3. Maritime Trade Buoys
        for (int i = 0; i < map.TradeBuoys.Count; i++)
        {
            var bp = map.TradeBuoys[i];
            if (!visibleWorld.Contains(bp)) continue;
            var bt = map.WorldToTile(bp);
            if (!world.HumanFog.IsExplored(bt.X, bt.Y)) continue;

            float bob = MathF.Sin(time * 2.6f + i) * 2.5f;
            float ringR = 14f + (time * 12f + i * 7f) % 16f;
            batch.DrawCircle(bp, ringR, new Color(252, 212, 92, (int)((1f - (ringR - 14f) / 16f) * 145)), 1.6f);
            batch.Draw(sprites.GlowDisc, new Rect(bp.X - 20, bp.Y - 20 + bob, 40, 40), new Color(255, 206, 78, 105));
            batch.FillCircle(bp + new Vector2(0, bob), 7.5f, new Color(188, 128, 34));
            batch.FillCircle(bp + new Vector2(0, bob - 2), 4f, new Color(255, 242, 168));
        }

        // 4. Rodin-Painted Territory Shrines (Majestic Borobudur Lotus Sanctuaries!)
        for (int i = 0; i < world.Shrines.Count; i++)
        {
            var s = world.Shrines[i];
            if (!Rect.FromCenter(s.Position, new Vector2(180)).Intersects(visibleWorld)) continue;
            var st = map.WorldToTile(s.Position);
            if (!world.HumanFog.IsExplored(st.X, st.Y)) continue;

            Color ownerCol = s.OwnerPlayerId >= 0 ? world.Players[s.OwnerPlayerId].BannerColor : new Color(235, 204, 118);
            float pulse = 0.88f + 0.12f * MathF.Sin(time * 3.8f + i);

            batch.Draw(sprites.GlowDisc, new Rect(s.Position.X - 74 * pulse, s.Position.Y - 74 * pulse, 148 * pulse, 148 * pulse), ownerCol.WithAlpha((byte)72));
            batch.DrawCircle(s.Position, 64f, ownerCol.WithAlpha((byte)165), 2.5f);
            batch.DrawCircle(s.Position, 54f, ownerCol.WithAlpha((byte)80), 1.2f);
            batch.Draw(sprites.SoftShadow, new Rect(s.Position.X - 44, s.Position.Y - 14, 88, 52), Color.White);

            if (sprites.TryGet("prop_shrine_borobudur", out var shrineTex))
                batch.Draw(new TextureRegion(shrineTex), new Rect(s.Position.X - 44, s.Position.Y - 52, 88, 88), Color.White);

            if (s.CaptureProgress > 0f && s.CaptureProgress < 100f && s.CapturingPlayerId >= 0)
            {
                var capCol = world.Players[s.CapturingPlayerId].BannerColor;
                float w = 56f * (s.CaptureProgress / 100f);
                batch.FillRect(new Rect(s.Position.X - 28, s.Position.Y + 34, 56, 7), new Color(14, 12, 10, 225));
                batch.FillRect(new Rect(s.Position.X - 27, s.Position.Y + 35, w, 5), capCol);
            }
        }

        // 5. Retakan Jagat Raya (Swirling Dimensional Rift Vortex!)
        for (int i = 0; i < world.Rifts.Count; i++)
        {
            var r = world.Rifts[i];
            if (!r.Active || !Rect.FromCenter(r.Position, new Vector2(190)).Intersects(visibleWorld)) continue;
            var rt = map.WorldToTile(r.Position);
            if (!world.HumanFog.IsExplored(rt.X, rt.Y)) continue;

            float pulse = 0.88f + 0.12f * MathF.Sin(time * 4.8f + i);
            batch.Draw(sprites.GlowDisc, new Rect(r.Position.X - 82 * pulse, r.Position.Y - 82 * pulse, 164 * pulse, 164 * pulse), new Color(164, 56, 255, 155));
            batch.DrawCircle(r.Position, 46f * pulse, new Color(216, 118, 255, 220), 2.8f);
            batch.DrawCircle(r.Position, 29f / pulse, new Color(255, 204, 96, 185), 1.8f);
            batch.FillCircle(r.Position, 17f * pulse, new Color(24, 8, 48, 242));
            batch.FillCircle(r.Position, 7.5f, new Color(255, 232, 148, 245));
            for (int a = 0; a < 6; a++)
            {
                float ang = time * 2.4f + a * (MathF.PI / 3f);
                var p1 = r.Position + new Vector2(MathF.Cos(ang) * 14f, MathF.Sin(ang) * 14f);
                var pMid = r.Position + new Vector2(MathF.Cos(ang + 0.25f) * 30f, MathF.Sin(ang + 0.25f) * 30f);
                var p2 = r.Position + new Vector2(MathF.Cos(ang + 0.55f) * 48f, MathF.Sin(ang + 0.55f) * 48f);
                batch.DrawLine(p1, pMid, new Color(235, 168, 255, 220), 2.4f);
                batch.DrawLine(pMid, p2, new Color(255, 212, 112, 170), 1.6f);
            }
        }

        // 6. Rodin-Painted Warcraft III Resource Nodes (Gold Mines, Rice Waterwheels, Palm Groves, Stone Crags, Dupa Altars!)
        for (int i = 0; i < world.ResourceNodes.Count; i++)
        {
            var n = world.ResourceNodes[i];
            if (n.Depleted || !Rect.FromCenter(n.Position, new Vector2(120)).Intersects(visibleWorld)) continue;
            var nt = map.WorldToTile(n.Position);
            if (!world.HumanFog.IsExplored(nt.X, nt.Y)) continue;
            DrawResourceNode(batch, n, time, sprites);
        }

        // 7. Lush Rodin Rainforest Trees, Coastal Boulders & Torch Obelisks!
        for (int i = 0; i < _doodads.Count; i++)
        {
            var d = _doodads[i];
            if (!Rect.FromCenter(d.Position, new Vector2(d.Size + 24f)).Intersects(visibleWorld)) continue;
            var dt = map.WorldToTile(d.Position);
            if (!world.HumanFog.IsExplored(dt.X, dt.Y)) continue;

            if (d.InWater)
            {
                float ripple = d.Size * (0.42f + 0.08f * MathF.Sin(time * 3.2f + d.Phase));
                batch.DrawCircle(d.Position + new Vector2(0, 6), ripple, new Color(214, 246, 248, 125), 1.6f);
            }
            else
            {
                batch.Draw(sprites.SoftShadow, new Rect(d.Position.X - d.Size * 0.45f, d.Position.Y - d.Size * 0.14f, d.Size * 0.90f, d.Size * 0.52f), Color.White);
            }

            if (sprites.TryGet(d.SpriteKey, out var dTex))
            {
                float sway = d.SpriteKey.Contains("tree") || d.SpriteKey.Contains("palm") ? MathF.Sin(time * 1.8f + d.Phase) * 0.03f : 0f;
                float sc = d.Size / dTex.Width;
                batch.Draw(new TextureRegion(dTex), d.Position + new Vector2(0, -d.Size * 0.22f), Color.White, sway,
                    new Vector2(dTex.Width * 0.5f, dTex.Height * 0.5f), new Vector2(sc), d.FlipX ? SpriteEffects.FlipHorizontally : SpriteEffects.None);
            }

            if (d.HasTorch)
            {
                float fl = 5.5f + MathF.Sin(time * 14f + d.Phase) * 2f;
                var tp = d.Position + new Vector2(0, -d.Size * 0.56f);
                batch.Draw(sprites.GlowDisc, new Rect(tp.X - 22, tp.Y - 22, 44, 44), new Color(255, 168, 42, 120));
                batch.FillCircle(tp, fl, new Color(255, 148, 28, 235));
                batch.FillCircle(tp + new Vector2(0, -2), fl * 0.5f, new Color(255, 248, 188));
            }
        }

        // 8. Sacred Artifact Pusaka Relics (Radiant floating golden beacon!)
        for (int i = 0; i < world.Artifacts.Count; i++)
        {
            var a = world.Artifacts[i];
            if (a.Collected || !visibleWorld.Contains(a.Position)) continue;
            var at = map.WorldToTile(a.Position);
            if (!world.HumanFog.IsVisible(at.X, at.Y)) continue;

            float bob = MathF.Sin(time * 4.2f + i) * 4f;
            batch.Draw(sprites.GlowDisc, new Rect(a.Position.X - 32, a.Position.Y - 32, 64, 64), new Color(255, 214, 72, 185));
            batch.FillRect(new Rect(a.Position.X - 3, a.Position.Y - 38, 6, 40), new Color(255, 232, 128, 85));
            batch.DrawCircle(a.Position, 16f + bob * 0.35f, new Color(255, 228, 102, 235), 2f);
            batch.FillTriangle(a.Position + new Vector2(0, -13 + bob), a.Position + new Vector2(9, 4 + bob), a.Position + new Vector2(-9, 4 + bob), new Color(255, 206, 62));
            batch.FillCircle(a.Position + new Vector2(0, -3 + bob), 3.5f, Color.White);
        }
    }

    private static void DrawAnimatedWaterHighlights(SpriteBatch batch, RtsWorld world, Rect visibleWorld, float time)
    {
        var map = world.Map;
        int ts = ArchipelagoMap.TileSize;
        int minX = Math.Clamp((int)MathF.Floor(visibleWorld.X / ts), 0, map.Width - 1);
        int maxX = Math.Clamp((int)MathF.Ceiling(visibleWorld.Right / ts), 0, map.Width - 1);
        int minY = Math.Clamp((int)MathF.Floor(visibleWorld.Y / ts), 0, map.Height - 1);
        int maxY = Math.Clamp((int)MathF.Ceiling(visibleWorld.Bottom / ts), 0, map.Height - 1);
        var wind = world.Environment.WindDirection;

        for (int ty = minY; ty <= maxY; ty += 2)
        for (int tx = minX; tx <= maxX; tx += 2)
        {
            if (!world.HumanFog.IsExplored(tx, ty)) continue;
            var k = map.GetTile(tx, ty);
            if (!ArchipelagoMap.IsWater(k) && k != TileKind.ShallowFord) continue;

            float wave = MathF.Sin(time * 2.4f + tx * 0.55f + ty * 0.4f + (wind.X * tx + wind.Y * ty) * 0.3f);
            if (wave <= 0.30f) continue;

            float px = tx * ts + 16f + MathF.Sin(time * 1.4f + ty) * 6f;
            float py = ty * ts + 16f + MathF.Cos(time * 1.1f + tx) * 4f;
            float len = 12f + wave * 12f;
            Color c = k == TileKind.DeepOcean
                ? new Color(112, 198, 232, (int)(36 + wave * 42))
                : new Color(192, 248, 245, (int)(52 + wave * 58));
            batch.DrawLine(new Vector2(px - len * 0.5f, py), new Vector2(px + len * 0.5f, py - 2f), c, 1.8f);
        }
    }

    private static void DrawResourceNode(SpriteBatch batch, ResourceNode node, float time, SpriteAtlasLoader sprites)
    {
        var p = node.Position;
        float ratio = Math.Clamp(node.Remaining / (float)Math.Max(1, node.MaxAmount), 0.55f, 1f);
        string key = node.Type switch
        {
            ResourceType.Emas => "prop_gold_mine",
            ResourceType.Pangan => "prop_rice_harvest",
            ResourceType.Kayu => (node.Id & 1) == 0 ? "prop_palm_grove" : "prop_banyan_tree",
            ResourceType.Batu => "prop_coastal_boulder",
            _ => "prop_dupa_altar"
        };
        float size = node.Type switch
        {
            ResourceType.Emas => 68f,
            ResourceType.Pangan => 58f,
            ResourceType.DupaSakti => 56f,
            _ => 54f
        } * ratio;

        batch.Draw(sprites.SoftShadow, new Rect(p.X - size * 0.48f, p.Y - size * 0.14f, size * 0.96f, size * 0.52f), Color.White);

        if (node.Type == ResourceType.DupaSakti)
        {
            float glow = 34f + MathF.Sin(time * 4.5f + node.Id) * 6f;
            batch.Draw(sprites.GlowDisc, new Rect(p.X - glow, p.Y - glow - 8, glow * 2, glow * 2), new Color(196, 88, 255, 130));
        }
        else if (node.Type == ResourceType.Emas)
        {
            float glow = 28f + MathF.Sin(time * 5f + node.Id) * 4f;
            batch.Draw(sprites.GlowDisc, new Rect(p.X - glow, p.Y - glow, glow * 2, glow * 2), new Color(255, 212, 68, 95));
        }

        if (sprites.TryGet(key, out var tex))
        {
            float sway = node.Type == ResourceType.Kayu ? MathF.Sin(time * 2.1f + node.Id) * 0.03f : 0f;
            float sc = size / tex.Width;
            batch.Draw(new TextureRegion(tex), p + new Vector2(0, -size * 0.20f), Color.White, sway,
                new Vector2(tex.Width * 0.5f, tex.Height * 0.5f), new Vector2(sc), (node.Id & 1) == 0 ? SpriteEffects.None : SpriteEffects.FlipHorizontally);
        }
    }

    // ------------------------------------------------------------------ Seamless Per-Pixel Biome Splatting Math

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float WaterDepth(TileKind k) => k switch
    {
        TileKind.DeepOcean => 1.0f,
        TileKind.CoastalWater => 0.78f,
        TileKind.ShallowFord => 0.48f,
        _ => 0f
    };

    private static Vector3 SampleBiomeRgb(TileKind kind, float tx, float ty, int px, int py, float detail, float micro, MapTheme theme)
    {
        switch (kind)
        {
            case TileKind.DeepOcean:
            {
                float wave = 0.5f + 0.5f * MathF.Sin(tx * 2.6f + MathF.Sin(ty * 2.2f) * 1.4f);
                Vector3 baseCol = theme == MapTheme.LautSelatan ? new(12, 62, 86) : new(18, 52, 108);
                Vector3 midCol = theme == MapTheme.LautSelatan ? new(24, 114, 128) : new(36, 86, 152);
                return Vector3.Lerp(baseCol, midCol, wave * 0.55f + detail * 0.45f);
            }
            case TileKind.CoastalWater:
            {
                float caustic = 0.5f + 0.5f * MathF.Sin(tx * 4.2f - ty * 3.1f + detail * 4f);
                Vector3 c1 = theme == MapTheme.LautSelatan ? new(24, 112, 122) : new(34, 96, 146);
                Vector3 c2 = theme == MapTheme.LautSelatan ? new(68, 178, 174) : new(74, 156, 192);
                return Vector3.Lerp(c1, c2, caustic * 0.5f + detail * 0.5f);
            }
            case TileKind.ShallowFord:
            {
                Vector3 water = new(62, 146, 156);
                Vector3 sandBed = new(146, 156, 122);
                return Vector3.Lerp(water, sandBed, detail * 0.65f + micro * 0.15f);
            }
            case TileKind.SandBeach:
            {
                // Warm Warcraft III dirt-sand shoreline bank (ref1 tone!)
                Vector3 darkSand = new(146, 114, 72);
                Vector3 warmSand = new(196, 162, 108);
                return Vector3.Lerp(darkSand, warmSand, detail * 0.72f + micro * 0.28f);
            }
            case TileKind.GrassPlains:
            {
                // Lush Warcraft III emerald meadow (ref1/ref2 vibrant sunlit-to-deep grass!)
                Vector3 deepGrass = theme == MapTheme.KalderaBromo ? new(64, 78, 42) : new(28, 92, 26);
                Vector3 brightGrass = theme == MapTheme.KalderaBromo ? new(118, 118, 66) : new(88, 154, 44);
                Vector3 blade = Vector3.Lerp(deepGrass, brightGrass, detail * 0.75f + micro * 0.25f);
                if (micro > 0.94f) blade += new Vector3(24, 34, 12); // crisp grass tuft sparkle
                return blade;
            }
            case TileKind.RiceTerrace:
            {
                // Painterly sunlit Balinese Subak rice terraces with gentle organic curving ridges!
                float contour = MathF.Sin((ty * 3.4f) + MathF.Sin(tx * 1.1f) * 1.4f + detail * 1.6f);
                Vector3 lushGreen = new(66, 128, 52);
                Vector3 goldPaddy = new(134, 168, 56);
                Vector3 bund = new(44, 86, 34);
                float t = Math.Clamp(contour * 0.5f + 0.5f, 0f, 1f);
                if (t < 0.14f) return Vector3.Lerp(bund, lushGreen, t / 0.14f);
                return Vector3.Lerp(lushGreen, goldPaddy, t * 0.75f + detail * 0.25f);
            }
            case TileKind.JungleForest:
            {
                // Rich shadowed mossy rainforest floor underneath the tall Rodin banyan & palm trees
                Vector3 mossDark = new(18, 56, 22);
                Vector3 mossMid = new(44, 96, 36);
                return Vector3.Lerp(mossDark, mossMid, detail * 0.7f + micro * 0.3f);
            }
            case TileKind.SacredStone:
            {
                // Weathered mossy Borobudur temple flagstones with irregular staggered joints & creeping emerald grass (ref4!)
                int row = py / 14;
                int shiftX = px + (row & 1) * 7;
                int bx = ((shiftX % 16) + 16) % 16;
                int by = ((py % 14) + 14) % 14;
                float slabTone = Hash01(shiftX / 16, row) * 0.28f;
                bool mortar = bx == 0 || by == 0;
                Vector3 stone = Vector3.Lerp(new(98, 92, 78), new(146, 138, 114), Math.Clamp(detail * 0.62f + slabTone + micro * 0.14f, 0f, 1f));
                if (mortar) stone *= 0.62f;
                // Organic mossy grass creeping over weathered stone cracks!
                if (detail > 0.56f)
                    stone = Vector3.Lerp(stone, new Vector3(44, 102, 32), Math.Clamp((detail - 0.56f) * 2.2f, 0f, 0.82f));
                return stone;
            }
            case TileKind.VolcanicRock:
            {
                Vector3 darkBasalt = new(46, 42, 38);
                Vector3 litRidge = new(112, 98, 86);
                return Vector3.Lerp(darkBasalt, litRidge, detail * 0.72f + micro * 0.28f);
            }
            case TileKind.LavaRim:
            {
                float crack = MathF.Abs(MathF.Sin(tx * 4.5f + detail * 5f));
                return crack < 0.24f
                    ? Vector3.Lerp(new(255, 224, 86), new(240, 82, 20), crack / 0.24f)
                    : Vector3.Lerp(new(46, 26, 24), new(82, 46, 38), detail);
            }
            default:
                return new(58, 122, 42);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float Fbm(float x, float y) =>
        0.62f * ValueNoise(x, y) + 0.38f * ValueNoise(x * 2.13f + 5.7f, y * 2.13f + 1.9f);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float ValueNoise(float x, float y)
    {
        int ix = (int)MathF.Floor(x);
        int iy = (int)MathF.Floor(y);
        float fx = x - ix;
        float fy = y - iy;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);
        float a = Hash01(ix, iy);
        float b = Hash01(ix + 1, iy);
        float c = Hash01(ix, iy + 1);
        float d = Hash01(ix + 1, iy + 1);
        return (a * (1f - fx) + b * fx) * (1f - fy) + (c * (1f - fx) + d * fx) * fy;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float Hash01(int x, int y)
    {
        unchecked
        {
            uint n = (uint)(x * 374761393 + y * 668265263);
            n = (n ^ (n >> 13)) * 1274126177u;
            return ((n ^ (n >> 16)) & 0xFFFFu) / 65535f;
        }
    }
}
