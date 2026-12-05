using System.Numerics;
using Blitz.Net.Graphics;
using Blitz.Net.Mathematics;
using Nusantara.Core.Data;
using Nusantara.Core.Simulation;
using Nusantara.Core.World;

namespace Nusantara.Rendering;

/// <summary>
/// Warcraft II-grade painterly archipelago terrain renderer featuring pre-baked textured biomes,
/// 4-frame animated tropical oceans, Edges16 shoreline beach/surf auto-tiling, swaying rainforest
/// canopies, animated Territory Shrines, Resource Nodes, Pusaka Relics, and Retakan Jagat Raya Rifts.
/// </summary>
public sealed class TerrainRenderer
{
    private readonly TerrainTileAtlas _atlas = new();

    public void Draw(SpriteBatch batch, RtsWorld world, Rect visibleWorld, float time, SpriteAtlasLoader sprites)
    {
        var map = world.Map;
        int ts = ArchipelagoMap.TileSize;
        int minX = Math.Clamp((int)MathF.Floor(visibleWorld.X / ts) - 1, 0, map.Width - 1);
        int maxX = Math.Clamp((int)MathF.Ceiling(visibleWorld.Right / ts) + 1, 0, map.Width - 1);
        int minY = Math.Clamp((int)MathF.Floor(visibleWorld.Y / ts) - 1, 0, map.Height - 1);
        int maxY = Math.Clamp((int)MathF.Ceiling(visibleWorld.Bottom / ts) + 1, 0, map.Height - 1);

        int waterFrame = (int)(time * 3.2f) & 3;
        Color themeTint = GetThemeWaterLandTint(map.Theme);

        // Pass 1: Textured Painterly Tiles
        for (int ty = minY; ty <= maxY; ty++)
        {
            float py = ty * ts;
            for (int tx = minX; tx <= maxX; tx++)
            {
                if (!world.HumanFog.IsExplored(tx, ty)) continue;

                var kind = map.GetTile(tx, ty);
                byte v = map.Variant[ty * map.Width + tx];
                float px = tx * ts;

                var tex = _atlas.GetTileTexture(kind, v, (waterFrame + ((tx + ty) & 1)) & 3);
                Color tint = ArchipelagoMap.IsWater(kind) ? themeTint : Color.White;
                batch.Draw(tex, new Vector2(px, py), tint);

                // Animated lava glow pulse
                if (kind == TileKind.LavaRim)
                {
                    float pulse = 0.6f + 0.4f * MathF.Sin(time * 4.2f + tx * 0.9f + ty);
                    batch.Draw(sprites.GlowDisc, new Rect(px - 6, py - 6, ts + 12, ts + 12), new Color(255, (int)(92 + pulse * 75), 24, 110));
                }
            }
        }

        // Pass 2: Warcraft II Auto-Tiled Shorelines (Curved Sand Beaches, Animated Breaking Surf Foam & Grass Fringes!)
        float surfOffset = MathF.Sin(time * 3.4f) * 2.2f;
        for (int ty = minY; ty <= maxY; ty++)
        {
            float py = ty * ts;
            for (int tx = minX; tx <= maxX; tx++)
            {
                if (!world.HumanFog.IsExplored(tx, ty)) continue;
                var kind = map.GetTile(tx, ty);
                float px = tx * ts;

                if (ArchipelagoMap.IsWater(kind) || kind == TileKind.ShallowFord)
                {
                    // Check N/S/E/W land neighbors -> draw rounded beach edge + animated white surf!
                    if (IsDryLand(map.GetTile(tx, ty - 1)))
                    {
                        batch.Draw(_atlas.SandEdgeHorizontal, new Vector2(px, py), Color.White);
                        batch.Draw(_atlas.SurfFoamHorizontal, new Vector2(px, py + 5f + surfOffset), Color.White);
                    }
                    if (IsDryLand(map.GetTile(tx, ty + 1)))
                    {
                        batch.Draw(new TextureRegion(_atlas.SandEdgeHorizontal), new Vector2(px, py + ts - 10), Color.White, 0f, Vector2.Zero, Vector2.One, SpriteEffects.FlipVertically);
                        batch.Draw(_atlas.SurfFoamHorizontal, new Vector2(px, py + ts - 12f - surfOffset), Color.White);
                    }
                    if (IsDryLand(map.GetTile(tx - 1, ty)))
                    {
                        batch.Draw(_atlas.SandEdgeVertical, new Vector2(px, py), Color.White);
                        batch.Draw(_atlas.SurfFoamVertical, new Vector2(px + 5f + surfOffset, py), Color.White);
                    }
                    if (IsDryLand(map.GetTile(tx + 1, ty)))
                    {
                        batch.Draw(new TextureRegion(_atlas.SandEdgeVertical), new Vector2(px + ts - 10, py), Color.White, 0f, Vector2.Zero, Vector2.One, SpriteEffects.FlipHorizontally);
                        batch.Draw(_atlas.SurfFoamVertical, new Vector2(px + ts - 12f - surfOffset, py), Color.White);
                    }
                }
                else if (kind == TileKind.SandBeach)
                {
                    // Soft grass fringe spilling gently onto beaches
                    if (IsGreenTile(map.GetTile(tx, ty - 1))) batch.Draw(_atlas.GrassFringeHorizontal, new Vector2(px, py), Color.White);
                    if (IsGreenTile(map.GetTile(tx, ty + 1))) batch.Draw(new TextureRegion(_atlas.GrassFringeHorizontal), new Vector2(px, py + ts - 8), Color.White, 0f, Vector2.Zero, Vector2.One, SpriteEffects.FlipVertically);
                    if (IsGreenTile(map.GetTile(tx - 1, ty))) batch.Draw(_atlas.GrassFringeVertical, new Vector2(px, py), Color.White);
                    if (IsGreenTile(map.GetTile(tx + 1, ty))) batch.Draw(new TextureRegion(_atlas.GrassFringeVertical), new Vector2(px + ts - 8, py), Color.White, 0f, Vector2.Zero, Vector2.One, SpriteEffects.FlipHorizontally);
                }
            }
        }

        // Pass 3: Swaying Tropical Rainforest Canopies (Overlapping Warcraft II Forest Crowns!)
        for (int ty = minY; ty <= maxY; ty++)
        {
            float py = ty * ts;
            for (int tx = minX; tx <= maxX; tx++)
            {
                if (!world.HumanFog.IsExplored(tx, ty)) continue;
                if (map.GetTile(tx, ty) != TileKind.JungleForest) continue;

                byte v = map.Variant[ty * map.Width + tx];
                float sway = MathF.Sin(time * 1.9f + tx * 0.7f + ty * 0.5f) * 1.5f;
                var canopy = _atlas.JungleCanopies[v & 3];
                float px = tx * ts + 16f + sway;
                float cy = py + 14f;

                batch.Draw(sprites.SoftShadow, new Rect(px - 20f, cy - 8f, 40f, 28f), Color.White);
                batch.Draw(canopy, new Vector2(px - canopy.Width * 0.5f, cy - canopy.Height * 0.5f), Color.White);
            }
        }

        // Pass 4: Maritime Trade Buoys (Animated lantern rings on spice lanes)
        for (int i = 0; i < map.TradeBuoys.Count; i++)
        {
            var bp = map.TradeBuoys[i];
            if (!visibleWorld.Contains(bp)) continue;
            var bt = map.WorldToTile(bp);
            if (!world.HumanFog.IsExplored(bt.X, bt.Y)) continue;

            float bob = MathF.Sin(time * 2.6f + i) * 2.5f;
            float ringR = 14f + (time * 12f + i * 7f) % 14f;
            batch.DrawCircle(bp, ringR, new Color(252, 212, 92, (int)((1f - (ringR - 14f) / 14f) * 140)), 1.5f);
            batch.Draw(sprites.GlowDisc, new Rect(bp.X - 18, bp.Y - 18 + bob, 36, 36), new Color(255, 206, 78, 95));
            batch.FillCircle(bp + new Vector2(0, bob), 7f, new Color(188, 128, 34));
            batch.FillCircle(bp + new Vector2(0, bob - 2), 4f, new Color(255, 242, 168));
        }

        // Pass 5: Territory Shrines (Ornate Candi Sanctuary Plazas)
        for (int i = 0; i < world.Shrines.Count; i++)
        {
            var s = world.Shrines[i];
            if (!Rect.FromCenter(s.Position, new Vector2(180)).Intersects(visibleWorld)) continue;
            var st = map.WorldToTile(s.Position);
            if (!world.HumanFog.IsExplored(st.X, st.Y)) continue;

            Color ownerCol = s.OwnerPlayerId >= 0 ? world.Players[s.OwnerPlayerId].BannerColor : new Color(214, 198, 164);
            float pulse = 0.88f + 0.12f * MathF.Sin(time * 3.8f + i);

            batch.Draw(sprites.GlowDisc, new Rect(s.Position.X - 64 * pulse, s.Position.Y - 64 * pulse, 128 * pulse, 128 * pulse), ownerCol.WithAlpha((byte)55));
            batch.DrawCircle(s.Position, 62f, ownerCol.WithAlpha((byte)155), 2.5f);
            batch.DrawCircle(s.Position, 54f, ownerCol.WithAlpha((byte)75), 1.2f);
            batch.FillCircle(s.Position, 26f, new Color(56, 50, 44, 235));
            batch.DrawCircle(s.Position, 26f, new Color(235, 194, 96), 2.2f);

            if (s.CaptureProgress > 0f && s.CaptureProgress < 100f && s.CapturingPlayerId >= 0)
            {
                var capCol = world.Players[s.CapturingPlayerId].BannerColor;
                float w = 54f * (s.CaptureProgress / 100f);
                batch.FillRect(new Rect(s.Position.X - 27, s.Position.Y + 32, 54, 7), new Color(14, 12, 10, 225));
                batch.FillRect(new Rect(s.Position.X - 26, s.Position.Y + 33, w, 5), capCol);
            }

            // Animated sacred flame brazier
            float fPulse = 8f + MathF.Sin(time * 7f + i) * 2.5f;
            batch.FillCircle(s.Position, fPulse, ownerCol);
            batch.FillCircle(s.Position + new Vector2(0, -3), fPulse * 0.55f, new Color(255, 248, 206));
        }

        // Pass 6: Retakan Jagat Raya (Swirling Dimensional Rift Vortex!)
        for (int i = 0; i < world.Rifts.Count; i++)
        {
            var r = world.Rifts[i];
            if (!r.Active || !Rect.FromCenter(r.Position, new Vector2(180)).Intersects(visibleWorld)) continue;
            var rt = map.WorldToTile(r.Position);
            if (!world.HumanFog.IsExplored(rt.X, rt.Y)) continue;

            float pulse = 0.88f + 0.12f * MathF.Sin(time * 4.8f + i);
            batch.Draw(sprites.GlowDisc, new Rect(r.Position.X - 72 * pulse, r.Position.Y - 72 * pulse, 144 * pulse, 144 * pulse), new Color(164, 56, 255, 145));
            batch.DrawCircle(r.Position, 42f * pulse, new Color(216, 118, 255, 210), 2.8f);
            batch.DrawCircle(r.Position, 26f / pulse, new Color(255, 204, 96, 175), 1.8f);
            batch.FillCircle(r.Position, 16f * pulse, new Color(24, 8, 48, 242));
            batch.FillCircle(r.Position, 7f, new Color(255, 232, 148, 245));
            for (int a = 0; a < 6; a++)
            {
                float ang = time * 2.2f + a * (MathF.PI / 3f);
                var p1 = r.Position + new Vector2(MathF.Cos(ang) * 14f, MathF.Sin(ang) * 14f);
                var pMid = r.Position + new Vector2(MathF.Cos(ang + 0.25f) * 28f, MathF.Sin(ang + 0.25f) * 28f);
                var p2 = r.Position + new Vector2(MathF.Cos(ang + 0.55f) * 44f, MathF.Sin(ang + 0.55f) * 44f);
                batch.DrawLine(p1, pMid, new Color(235, 168, 255, 215), 2.2f);
                batch.DrawLine(pMid, p2, new Color(255, 212, 112, 165), 1.5f);
            }
        }

        // Pass 7: Rich Nusantara Resource Nodes
        for (int i = 0; i < world.ResourceNodes.Count; i++)
        {
            var n = world.ResourceNodes[i];
            if (n.Depleted || !visibleWorld.Contains(n.Position)) continue;
            var nt = map.WorldToTile(n.Position);
            if (!world.HumanFog.IsExplored(nt.X, nt.Y)) continue;
            DrawResourceNode(batch, n, time, sprites);
        }

        // Pass 8: Sacred Artifact Pusaka Relics (Radiant floating golden beacon!)
        for (int i = 0; i < world.Artifacts.Count; i++)
        {
            var a = world.Artifacts[i];
            if (a.Collected || !visibleWorld.Contains(a.Position)) continue;
            var at = map.WorldToTile(a.Position);
            if (!world.HumanFog.IsVisible(at.X, at.Y)) continue;

            float bob = MathF.Sin(time * 4.2f + i) * 4f;
            batch.Draw(sprites.GlowDisc, new Rect(a.Position.X - 30, a.Position.Y - 30, 60, 60), new Color(255, 214, 72, 175));
            batch.FillRect(new Rect(a.Position.X - 3, a.Position.Y - 34, 6, 36), new Color(255, 232, 128, 75)); // vertical relic beam
            batch.DrawCircle(a.Position, 15f + bob * 0.35f, new Color(255, 228, 102, 230), 2f);
            batch.FillTriangle(
                a.Position + new Vector2(0, -13 + bob),
                a.Position + new Vector2(9, 4 + bob),
                a.Position + new Vector2(-9, 4 + bob),
                new Color(255, 206, 62));
            batch.FillCircle(a.Position + new Vector2(0, -3 + bob), 3.5f, Color.White);
        }
    }

    private static void DrawResourceNode(SpriteBatch batch, ResourceNode node, float time, SpriteAtlasLoader sprites)
    {
        var p = node.Position;
        float ratio = Math.Clamp(node.Remaining / (float)Math.Max(1, node.MaxAmount), 0.35f, 1f);
        batch.Draw(sprites.SoftShadow, new Rect(p.X - 18 * ratio, p.Y - 6 * ratio, 36 * ratio, 22 * ratio), Color.White);

        switch (node.Type)
        {
            case ResourceType.Pangan:
                batch.FillCircle(p, 13f * ratio, new Color(196, 156, 42));
                batch.FillCircle(p + new Vector2(-4, -4), 7f * ratio, new Color(246, 218, 86));
                batch.FillCircle(p + new Vector2(5, 1), 6f * ratio, new Color(214, 198, 56));
                batch.FillCircle(p + new Vector2(0, -7), 4f * ratio, new Color(255, 240, 138));
                break;

            case ResourceType.Kayu:
                float sway = MathF.Sin(time * 2.2f + node.Id) * 1.3f;
                batch.FillRect(new Rect(p.X - 3.5f, p.Y - 1, 7, 11), new Color(92, 56, 30));
                batch.FillCircle(p + new Vector2(sway, -7), 14f * ratio, new Color(28, 96, 40));
                batch.FillCircle(p + new Vector2(-5 + sway, -10), 8f * ratio, new Color(68, 146, 58));
                batch.FillCircle(p + new Vector2(5 + sway, -6), 7f * ratio, new Color(42, 118, 48));
                break;

            case ResourceType.Batu:
                batch.FillTriangle(p + new Vector2(-15, 8), p + new Vector2(-2, -13), p + new Vector2(14, 8), new Color(118, 124, 134));
                batch.FillTriangle(p + new Vector2(-2, -13), p + new Vector2(14, 8), p + new Vector2(3, 8), new Color(172, 180, 192));
                batch.FillTriangle(p + new Vector2(-11, 8), p + new Vector2(-6, -5), p + new Vector2(2, 8), new Color(92, 98, 108));
                break;

            case ResourceType.Emas:
                float sparkle = 0.5f + 0.5f * MathF.Sin(time * 5.2f + node.Id);
                batch.FillTriangle(p + new Vector2(-15, 9), p + new Vector2(0, -14), p + new Vector2(15, 9), new Color(122, 92, 34));
                batch.FillTriangle(p + new Vector2(0, -14), p + new Vector2(15, 9), p + new Vector2(4, 9), new Color(168, 128, 44));
                batch.FillCircle(p + new Vector2(-4, -2), 6f * ratio, new Color(255, 212, 54));
                batch.FillCircle(p + new Vector2(5, 2), 4.5f * ratio, new Color(255, 236, 112));
                if (sparkle > 0.7f) batch.FillCircle(p + new Vector2(-2, -5), 3f, Color.White);
                break;

            case ResourceType.DupaSakti:
                float glow = 16f + MathF.Sin(time * 4.5f + node.Id) * 3f;
                batch.Draw(sprites.GlowDisc, new Rect(p.X - glow, p.Y - glow, glow * 2, glow * 2), new Color(188, 86, 255, 135));
                batch.FillCircle(p, 8.5f, new Color(84, 42, 126));
                batch.FillCircle(p + new Vector2(0, -4), 4.5f, new Color(242, 182, 255));
                break;
        }
    }

    private static bool IsDryLand(TileKind t) =>
        t is TileKind.SandBeach or TileKind.GrassPlains or TileKind.RiceTerrace or TileKind.JungleForest or TileKind.VolcanicRock or TileKind.SacredStone or TileKind.LavaRim;

    private static bool IsGreenTile(TileKind t) =>
        t is TileKind.GrassPlains or TileKind.RiceTerrace or TileKind.JungleForest;

    private static Color GetThemeWaterLandTint(MapTheme theme) => theme switch
    {
        MapTheme.LautSelatan => new Color(210, 255, 242),
        MapTheme.SungaiMahakamBorneo => new Color(205, 245, 224),
        MapTheme.KepulauanMalukuRempah => new Color(224, 252, 255),
        MapTheme.DanauTobaLegenda => new Color(208, 228, 255),
        _ => Color.White
    };
}
