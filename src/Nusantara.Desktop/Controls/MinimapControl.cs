using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Blitz.Net.Graphics;

namespace Nusantara.Desktop.Controls;

/// <summary>
/// Interactive Avalonia control presenting the live Blitz.Net Minimap Texture2D.
/// Left-click/drag pans the RTS camera; Right-click dispatches selected forces directly on the map.
/// </summary>
public sealed class MinimapControl : Control
{
    private WriteableBitmap? _bitmap;
    private int _lastVersion = -1;
    private bool _dragging;

    public Texture2D? SourceTexture { get; set; }

    public event Action<float, float>? LeftClickNormalized;
    public event Action<float, float>? RightClickNormalized;

    public MinimapControl()
    {
        ClipToBounds = true;
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.None);
    }

    public void RefreshIfDirty()
    {
        var tex = SourceTexture;
        if (tex == null) return;
        if (_bitmap == null || _bitmap.PixelSize.Width != tex.Width || _bitmap.PixelSize.Height != tex.Height)
        {
            _bitmap?.Dispose();
            _bitmap = new WriteableBitmap(new PixelSize(tex.Width, tex.Height), new Vector(96, 96), PixelFormat.Rgba8888, AlphaFormat.Premul);
            _lastVersion = -1;
        }
        if (_lastVersion == tex.Version) return;
        _lastVersion = tex.Version;

        using var fb = _bitmap.Lock();
        unsafe
        {
            var src = MemoryMarshal.AsBytes(tex.Pixels.AsSpan());
            int rowBytes = tex.Width * 4;
            byte* dst = (byte*)fb.Address;
            for (int y = 0; y < tex.Height; y++)
            {
                src.Slice(y * rowBytes, rowBytes).CopyTo(new Span<byte>(dst + y * fb.RowBytes, rowBytes));
            }
        }
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        if (_bitmap != null && Bounds.Width > 0 && Bounds.Height > 0)
            context.DrawImage(_bitmap, new Rect(0, 0, Bounds.Width, Bounds.Height));
        else
            context.FillRectangle(new SolidColorBrush(Color.FromRgb(18, 14, 10)), new Rect(Bounds.Size));
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var pt = e.GetCurrentPoint(this);
        var (nx, ny) = ToNorm(pt.Position);
        if (pt.Properties.IsRightButtonPressed)
        {
            RightClickNormalized?.Invoke(nx, ny);
        }
        else if (pt.Properties.IsLeftButtonPressed)
        {
            _dragging = true;
            e.Pointer.Capture(this);
            LeftClickNormalized?.Invoke(nx, ny);
        }
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (!_dragging) return;
        var (nx, ny) = ToNorm(e.GetPosition(this));
        LeftClickNormalized?.Invoke(nx, ny);
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_dragging)
        {
            _dragging = false;
            e.Pointer.Capture(null);
        }
    }

    private (float nx, float ny) ToNorm(Point p) =>
        (Math.Clamp((float)(p.X / Math.Max(1, Bounds.Width)), 0f, 1f),
         Math.Clamp((float)(p.Y / Math.Max(1, Bounds.Height)), 0f, 1f));
}
