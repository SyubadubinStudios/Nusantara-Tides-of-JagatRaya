namespace Nusantara.Core.World;

/// <summary>
/// Allocation-free three-state Fog of War grid (0 = Unexplored Shroud, 1 = Explored Fog, 2 = Active Vision).
/// </summary>
public sealed class FogOfWar
{
    public const byte Unexplored = 0;
    public const byte Explored = 1;
    public const byte Visible = 2;

    public int Width { get; }
    public int Height { get; }
    public byte[] Cells { get; }
    public bool RevealAll { get; set; }

    public FogOfWar(int width, int height)
    {
        Width = width;
        Height = height;
        Cells = new byte[width * height];
    }

    public void BeginVisionUpdate()
    {
        if (RevealAll)
        {
            Array.Fill(Cells, Visible);
            return;
        }

        var span = Cells.AsSpan();
        for (int i = 0; i < span.Length; i++)
        {
            if (span[i] == Visible) span[i] = Explored;
        }
    }

    public void StampVision(int centerTileX, int centerTileY, int radiusTiles)
    {
        if (RevealAll) return;
        int r2 = radiusTiles * radiusTiles;
        int minX = Math.Max(0, centerTileX - radiusTiles);
        int maxX = Math.Min(Width - 1, centerTileX + radiusTiles);
        int minY = Math.Max(0, centerTileY - radiusTiles);
        int maxY = Math.Min(Height - 1, centerTileY + radiusTiles);

        for (int y = minY; y <= maxY; y++)
        {
            int dy = y - centerTileY;
            int dy2 = dy * dy;
            int row = y * Width;
            for (int x = minX; x <= maxX; x++)
            {
                int dx = x - centerTileX;
                if (dx * dx + dy2 <= r2)
                    Cells[row + x] = Visible;
            }
        }
    }

    public byte GetState(int tx, int ty)
    {
        if (RevealAll) return Visible;
        if ((uint)tx >= (uint)Width || (uint)ty >= (uint)Height) return Unexplored;
        return Cells[ty * Width + tx];
    }

    public bool IsVisible(int tx, int ty) => GetState(tx, ty) == Visible;
    public bool IsExplored(int tx, int ty) => GetState(tx, ty) != Unexplored;
}
