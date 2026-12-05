using Blitz.Net.Graphics;
using Blitz.Net.Mathematics;
using Nusantara.Core.Data;
using Nusantara.Core.Simulation;
using Nusantara.Core.World;

namespace Nusantara.Rendering;

/// <summary>
/// Fast offscreen Texture2D rasterizer for the live Nusantara tactical minimap.
/// </summary>
public sealed class MinimapRenderer
{
    public const int Size = 160;
    public Texture2D Texture { get; } = new(Size, Size) { Name = "Minimap" };

    private int _frameSkip;

    public void Update(RtsWorld world, Camera2D camera, float time, bool force = false)
    {
        if (!force && ++_frameSkip < 3) return;
        _frameSkip = 0;

        var map = world.Map;
        var pixels = Texture.Pixels;
        float sx = map.Width / (float)Size;
        float sy = map.Height / (float)Size;

        // 1. Terrain + Fog of War
        for (int y = 0; y < Size; y++)
        {
            int ty = Math.Clamp((int)(y * sy), 0, map.Height - 1);
            int row = y * Size;
            for (int x = 0; x < Size; x++)
            {
                int tx = Math.Clamp((int)(x * sx), 0, map.Width - 1);
                byte fog = world.HumanFog.GetState(tx, ty);
                if (fog == FogOfWar.Unexplored)
                {
                    pixels[row + x] = new Color(14, 12, 10, 255).Premultiplied();
                    continue;
                }

                Color c = MinimapTileColor(map.GetTile(tx, ty));
                if (fog == FogOfWar.Explored)
                    c = new Color(c.R / 2, c.G / 2, c.B / 2, 255);
                pixels[row + x] = c.Premultiplied();
            }
        }

        // 2. Territory Shrines (gold diamonds)
        for (int i = 0; i < world.Shrines.Count; i++)
        {
            var s = world.Shrines[i];
            int mx = (int)(s.Position.X / map.WorldWidth * Size);
            int my = (int)(s.Position.Y / map.WorldHeight * Size);
            Color col = s.OwnerPlayerId >= 0 ? world.Players[s.OwnerPlayerId].BannerColor : new Color(255, 224, 96);
            PlotRect(mx - 2, my - 2, 5, 5, col);
        }

        // 3. Buildings
        for (int i = 0; i < world.Buildings.Count; i++)
        {
            var b = world.Buildings[i];
            if (!b.Alive) continue;
            var bt = map.WorldToTile(b.Position);
            if (b.PlayerId != world.HumanPlayerId && !world.HumanFog.IsExplored(bt.X, bt.Y)) continue;

            int mx = (int)(b.Position.X / map.WorldWidth * Size);
            int my = (int)(b.Position.Y / map.WorldHeight * Size);
            PlotRect(mx - 1, my - 1, 3, 3, world.Players[b.PlayerId].BannerColor);
        }

        // 4. Units
        for (int i = 0; i < world.Units.Count; i++)
        {
            var u = world.Units[i];
            if (!u.Alive) continue;
            var ut = map.WorldToTile(u.Position);
            if (u.PlayerId != world.HumanPlayerId && !world.HumanFog.IsVisible(ut.X, ut.Y)) continue;

            int mx = (int)(u.Position.X / map.WorldWidth * Size);
            int my = (int)(u.Position.Y / map.WorldHeight * Size);
            int sz = u.IsHero || u.Def.Role == UnitRole.WorldBoss ? 3 : 2;
            Color col = u.Def.Role == UnitRole.WorldBoss ? new Color(245, 76, 255) : world.Players[u.PlayerId].BannerColor;
            PlotRect(mx, my, sz, sz, col);
        }

        // 5. Pulsing Alert Pings
        for (int i = 0; i < world.ActivePings.Count; i++)
        {
            var ping = world.ActivePings[i];
            int mx = (int)(ping.WorldPos.X / map.WorldWidth * Size);
            int my = (int)(ping.WorldPos.Y / map.WorldHeight * Size);
            int r = 3 + (int)((MathF.Sin(time * 12f) * 0.5f + 0.5f) * 4f);
            PlotBoxOutline(mx - r, my - r, r * 2, r * 2, ping.Color);
        }

        // 6. Camera Viewport Box
        var vis = camera.VisibleBounds;
        int vx0 = Math.Clamp((int)(vis.X / map.WorldWidth * Size), 0, Size - 1);
        int vy0 = Math.Clamp((int)(vis.Y / map.WorldHeight * Size), 0, Size - 1);
        int vw = Math.Clamp((int)(vis.Width / map.WorldWidth * Size), 4, Size - vx0);
        int vh = Math.Clamp((int)(vis.Height / map.WorldHeight * Size), 4, Size - vy0);
        PlotBoxOutline(vx0, vy0, vw, vh, new Color(255, 240, 185));

        Texture.MarkDirty();
    }

    private void PlotRect(int x0, int y0, int w, int h, Color c)
    {
        uint pm = c.Premultiplied();
        for (int y = Math.Max(0, y0); y < Math.Min(Size, y0 + h); y++)
        for (int x = Math.Max(0, x0); x < Math.Min(Size, x0 + w); x++)
            Texture.Pixels[y * Size + x] = pm;
    }

    private void PlotBoxOutline(int x0, int y0, int w, int h, Color c)
    {
        uint pm = c.Premultiplied();
        int x1 = Math.Clamp(x0 + w - 1, 0, Size - 1);
        int y1 = Math.Clamp(y0 + h - 1, 0, Size - 1);
        x0 = Math.Clamp(x0, 0, Size - 1);
        y0 = Math.Clamp(y0, 0, Size - 1);
        for (int x = x0; x <= x1; x++)
        {
            Texture.Pixels[y0 * Size + x] = pm;
            Texture.Pixels[y1 * Size + x] = pm;
        }
        for (int y = y0; y <= y1; y++)
        {
            Texture.Pixels[y * Size + x0] = pm;
            Texture.Pixels[y * Size + x1] = pm;
        }
    }

    private static Color MinimapTileColor(TileKind kind) => kind switch
    {
        TileKind.DeepOcean => new Color(16, 58, 92),
        TileKind.CoastalWater => new Color(28, 114, 134),
        TileKind.ShallowFord => new Color(68, 158, 152),
        TileKind.SandBeach => new Color(196, 174, 122),
        TileKind.GrassPlains => new Color(76, 126, 58),
        TileKind.RiceTerrace => new Color(128, 168, 68),
        TileKind.JungleForest => new Color(36, 84, 40),
        TileKind.VolcanicRock => new Color(78, 68, 64),
        TileKind.SacredStone => new Color(148, 132, 108),
        TileKind.LavaRim => new Color(218, 76, 28),
        _ => new Color(64, 96, 58)
    };
}
