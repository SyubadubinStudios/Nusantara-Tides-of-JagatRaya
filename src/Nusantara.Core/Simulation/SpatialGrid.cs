using System.Numerics;
using System.Runtime.CompilerServices;

namespace Nusantara.Core.Simulation;

/// <summary>
/// Zero-allocation flat bucketed spatial hash grid supporting O(1) radius queries
/// for combat targeting, AoE hero skills, and boid separation across 500–1,000+ units.
/// </summary>
public sealed class SpatialGrid
{
    public const float CellSize = 96f;
    private readonly int _cols;
    private readonly int _rows;
    private readonly int[] _heads;
    private int[] _next;

    public SpatialGrid(float worldWidth, float worldHeight, int initialCapacity = 1536)
    {
        _cols = Math.Max(1, (int)MathF.Ceiling(worldWidth / CellSize));
        _rows = Math.Max(1, (int)MathF.Ceiling(worldHeight / CellSize));
        _heads = new int[_cols * _rows];
        _next = new int[initialCapacity];
        Array.Fill(_heads, -1);
    }

    public void Clear(int entityCapacity)
    {
        Array.Fill(_heads, -1);
        if (_next.Length < entityCapacity)
            _next = new int[Math.Max(entityCapacity, _next.Length * 2)];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Insert(int entityIndex, Vector2 position)
    {
        int cx = Math.Clamp((int)(position.X / CellSize), 0, _cols - 1);
        int cy = Math.Clamp((int)(position.Y / CellSize), 0, _rows - 1);
        int cell = cy * _cols + cx;
        _next[entityIndex] = _heads[cell];
        _heads[cell] = entityIndex;
    }

    /// <summary>
    /// Writes indices of candidate entities in cells overlapping the bounding circle into <paramref name="results"/>.
    /// Zero heap allocation when passed a stackalloc or pooled Span.
    /// </summary>
    public int QueryCircle(Vector2 center, float radius, Span<int> results)
    {
        int minX = Math.Clamp((int)((center.X - radius) / CellSize), 0, _cols - 1);
        int maxX = Math.Clamp((int)((center.X + radius) / CellSize), 0, _cols - 1);
        int minY = Math.Clamp((int)((center.Y - radius) / CellSize), 0, _rows - 1);
        int maxY = Math.Clamp((int)((center.Y + radius) / CellSize), 0, _rows - 1);

        int count = 0;
        int cap = results.Length;

        for (int y = minY; y <= maxY; y++)
        {
            int row = y * _cols;
            for (int x = minX; x <= maxX; x++)
            {
                int idx = _heads[row + x];
                while (idx != -1)
                {
                    if (count < cap) results[count++] = idx;
                    else return count;
                    idx = _next[idx];
                }
            }
        }
        return count;
    }
}
