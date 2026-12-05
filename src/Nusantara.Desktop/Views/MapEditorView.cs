using System.Numerics;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Nusantara.Core.Data;
using Nusantara.Core.Localization;
using Nusantara.Core.Simulation;
using Nusantara.Core.World;

namespace Nusantara.Desktop.Views;

/// <summary>
/// EXP-04 Legends of Nusantara: Interactive Archipelago Map Editor.
/// Paint all 10 Nusantara biomes, place Spawns, Shrines & Jagat Raya Rifts, save custom JSON maps,
/// and launch immediately into a live Blitz.Net battle!
/// </summary>
public sealed class MapEditorView : UserControl
{
    public event Action? BackRequested;
    public event Action<ArchipelagoMap>? PlayMapRequested;

    private enum EditorTool { Terrain, Spawn1, Spawn2, Shrine, Rift }

    private ArchipelagoMap _map;
    private TileKind _selectedTile = TileKind.GrassPlains;
    private EditorTool _tool = EditorTool.Terrain;
    private int _brushRadius = 2;
    private bool _painting;

    private readonly Image _mapImage = new() { Stretch = Stretch.Uniform };
    private WriteableBitmap? _previewBmp;
    private readonly TextBox _nameBox = new() { Text = "Kepulauan_Nusantara_Kustom", Width = 220 };
    private readonly TextBlock _statusLabel = new();
    private readonly ComboBox _presetBox = new();
    private readonly Button _btnBack = new() { Classes = { "teak-btn" } };

    public MapEditorView()
    {
        _map = ArchipelagoGenerator.Generate(80, MapTheme.KepulauanMalukuRempah, 2026, 2);
        BuildLayout();
        RenderMapPreview();
    }

    private void BuildLayout()
    {
        var root = new Grid
        {
            Background = Brush.Parse("#110D09"),
            RowDefinitions = new RowDefinitions("Auto,*")
        };

        // Header
        var header = new Border
        {
            Background = Brush.Parse("#DD17110B"),
            BorderBrush = Brush.Parse("#88E2AD42"),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(24, 14)
        };
        var hd = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        _btnBack.Content = "←  Kembali / Back";
        _btnBack.Click += (_, _) => BackRequested?.Invoke();
        Grid.SetColumn(_btnBack, 0);
        hd.Children.Add(_btnBack);

        var title = new TextBlock
        {
            Text = "EDITOR PETA KEPULAUAN NUSANTARA  (EXP-04)",
            FontFamily = new FontFamily("Georgia, Palatino Linotype, Times New Roman"),
            FontSize = 21,
            FontWeight = FontWeight.Bold,
            LetterSpacing = 2.5,
            Foreground = Brush.Parse("#F7CE72"),
            Margin = new Thickness(18, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(title, 1);
        hd.Children.Add(title);

        var credit = new TextBlock
        {
            Text = "✦  Ariana Mischa Fadhila — Syubadubin Studios",
            FontSize = 12,
            Foreground = Brush.Parse("#D6B678"),
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(credit, 2);
        hd.Children.Add(credit);
        header.Child = hd;
        Grid.SetRow(header, 0);
        root.Children.Add(header);

        // Main Split: Left Canvas Preview, Right Brush Palette & Actions
        var body = new Grid
        {
            Margin = new Thickness(24, 14, 24, 18),
            ColumnDefinitions = new ColumnDefinitions("1.4*,18,378")
        };

        // LEFT: Interactive Map Paint Surface
        var canvasOuter = new Border { Classes = { "bezel-outer" } };
        var canvasInner = new Border
        {
            Classes = { "bezel-inner" },
            Background = Brush.Parse("#08131A"),
            Padding = new Thickness(8)
        };

        var paintHost = new Border
        {
            Background = Brushes.Transparent,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Child = _mapImage,
            Cursor = new Cursor(StandardCursorType.Cross)
        };
        paintHost.PointerPressed += OnPaintPressed;
        paintHost.PointerMoved += OnPaintMoved;
        paintHost.PointerReleased += (_, _) => _painting = false;

        canvasInner.Child = paintHost;
        canvasOuter.Child = canvasInner;
        Grid.SetColumn(canvasOuter, 0);
        body.Children.Add(canvasOuter);

        // RIGHT: Palette & Tools
        var toolOuter = new Border { Classes = { "bezel-outer" } };
        var toolInner = new Border { Classes = { "bezel-inner" }, Padding = new Thickness(14, 10) };
        var scroll = new ScrollViewer();
        var stack = new StackPanel { Spacing = 7 };

        stack.Children.Add(SectionLabel("1. KUAS BIOMA NUSANTARA / BIOME BRUSH"));

        var biomeGrid = new WrapPanel { Orientation = Orientation.Horizontal };
        (TileKind kind, string label, string hex)[] brushes =
        [
            (TileKind.DeepOcean, "Laut Dalam", "#103E62"),
            (TileKind.CoastalWater, "Pesisir", "#1D768E"),
            (TileKind.ShallowFord, "Arungan", "#439E96"),
            (TileKind.SandBeach, "Pantai", "#CEB782"),
            (TileKind.GrassPlains, "Padang", "#4F863B"),
            (TileKind.RiceTerrace, "Sawah", "#84AE42"),
            (TileKind.JungleForest, "Rimba", "#27582A"),
            (TileKind.VolcanicRock, "Vulkanik", "#544944"),
            (TileKind.SacredStone, "Candi", "#887B68"),
            (TileKind.LavaRim, "Lava", "#D84D1D")
        ];

        foreach (var br in brushes)
        {
            var b = new Button
            {
                Classes = { "teak-btn" },
                Width = 104,
                Padding = new Thickness(7, 4),
                Margin = new Thickness(0, 0, 5, 5),
                Content = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 6,
                    Children =
                    {
                        new Border { Width = 12, Height = 12, CornerRadius = new CornerRadius(3), Background = Brush.Parse(br.hex) },
                        new TextBlock { Text = br.label, FontSize = 11 }
                    }
                }
            };
            var k = br.kind;
            b.Click += (_, _) => { _tool = EditorTool.Terrain; _selectedTile = k; SetStatus($"Kuas Bioma: {br.label}"); };
            biomeGrid.Children.Add(b);
        }
        stack.Children.Add(biomeGrid);

        // Brush Size Row
        var sizeRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        foreach (int r in new[] { 1, 2, 4 })
        {
            int rad = r;
            var btn = new Button { Classes = { "teak-btn" }, Content = $"Ukuran {r * 2 - 1}×{r * 2 - 1}", Padding = new Thickness(10, 5), FontSize = 11.5 };
            btn.Click += (_, _) => { _brushRadius = rad; SetStatus($"Ukuran Kuas: {rad * 2 - 1}×{rad * 2 - 1}"); };
            sizeRow.Children.Add(btn);
        }
        stack.Children.Add(sizeRow);

        // Strategic Markers
        stack.Children.Add(SectionLabel("2. PENANDA STRATEGIS / MARKERS"));
        var markerWrap = new WrapPanel();
        markerWrap.Children.Add(MakeMarkerBtn("👑 Markas P1", () => { _tool = EditorTool.Spawn1; SetStatus("Klik peta untuk memindah Markas P1"); }));
        markerWrap.Children.Add(MakeMarkerBtn("⚔ Markas Musuh", () => { _tool = EditorTool.Spawn2; SetStatus("Klik peta untuk memindah Markas Musuh"); }));
        markerWrap.Children.Add(MakeMarkerBtn("⛩ +Candi", () => { _tool = EditorTool.Shrine; SetStatus("Klik peta untuk menambah Candi Wilayah"); }));
        markerWrap.Children.Add(MakeMarkerBtn("🌀 +Retakan", () => { _tool = EditorTool.Rift; SetStatus("Klik peta untuk menambah Retakan Jagat"); }));
        stack.Children.Add(markerWrap);

        // Preset Generator
        stack.Children.Add(SectionLabel("3. TEMPLATE WILAYAH / PRESET"));
        _presetBox.HorizontalAlignment = HorizontalAlignment.Stretch;
        _presetBox.ItemsSource = Enum.GetNames<MapTheme>();
        _presetBox.SelectedIndex = (int)MapTheme.KepulauanMalukuRempah;
        stack.Children.Add(_presetBox);

        var genBtn = new Button { Classes = { "teak-btn" }, Content = "🎲 Hasilkan Ulang Kepulauan / Regenerate", HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center };
        genBtn.Click += (_, _) =>
        {
            var theme = (MapTheme)Math.Max(0, _presetBox.SelectedIndex);
            _map = ArchipelagoGenerator.Generate(80, theme, Environment.TickCount & 0x7FFF, 2);
            RenderMapPreview();
            SetStatus($"Peta baru dibuat: {theme}");
        };
        stack.Children.Add(genBtn);

        // Save & Play-Test!
        stack.Children.Add(SectionLabel("4. SIMPAN & MAINKAN / SAVE & PLAY"));
        stack.Children.Add(_nameBox);

        var saveBtn = new Button { Classes = { "teak-btn" }, Content = "💾 Simpan Peta JSON / Save Custom Map", HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center };
        saveBtn.Click += (_, _) =>
        {
            _map.RebuildNavGrids();
            string path = CustomMapStorage.SaveMap(_map, _nameBox.Text ?? "Nusantara_Custom");
            SetStatus($"Tersimpan: {Path.GetFileName(path)}");
        };
        stack.Children.Add(saveBtn);

        var playBtn = new Button { Classes = { "royal-cta" }, Content = "⚔  MAINKAN PETA INI SEKARANG!", Padding = new Thickness(16, 9), HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(0, 2, 0, 0) };
        playBtn.Click += (_, _) =>
        {
            _map.RebuildNavGrids();
            PlayMapRequested?.Invoke(_map);
        };
        stack.Children.Add(playBtn);

        _statusLabel.FontSize = 11.5;
        _statusLabel.Foreground = Brush.Parse("#24B89B");
        _statusLabel.TextWrapping = TextWrapping.Wrap;
        _statusLabel.Text = "Siap melukis kepulauan Nusantara!";
        stack.Children.Add(_statusLabel);

        scroll.Content = stack;
        toolInner.Child = scroll;
        toolOuter.Child = toolInner;
        Grid.SetColumn(toolOuter, 2);
        body.Children.Add(toolOuter);

        Grid.SetRow(body, 1);
        root.Children.Add(body);
        Content = root;
    }

    private static TextBlock SectionLabel(string text) => new()
    {
        Text = text,
        FontSize = 11,
        FontWeight = FontWeight.Bold,
        LetterSpacing = 1.4,
        Foreground = Brush.Parse("#E2AD42"),
        Margin = new Thickness(0, 4, 0, 0)
    };

    private static Button MakeMarkerBtn(string text, Action onClick)
    {
        var b = new Button { Classes = { "teak-btn" }, Content = text, Padding = new Thickness(9, 6), FontSize = 11, Margin = new Thickness(0, 0, 6, 6) };
        b.Click += (_, _) => onClick();
        return b;
    }

    private void OnPaintPressed(object? sender, PointerPressedEventArgs e)
    {
        _painting = true;
        ApplyBrushAt(e.GetPosition(_mapImage));
    }

    private void OnPaintMoved(object? sender, PointerEventArgs e)
    {
        if (!_painting || _tool != EditorTool.Terrain) return;
        ApplyBrushAt(e.GetPosition(_mapImage));
    }

    private void ApplyBrushAt(Point p)
    {
        if (_mapImage.Bounds.Width <= 0 || _mapImage.Bounds.Height <= 0) return;
        int tx = Math.Clamp((int)(p.X / _mapImage.Bounds.Width * _map.Width), 2, _map.Width - 3);
        int ty = Math.Clamp((int)(p.Y / _mapImage.Bounds.Height * _map.Height), 2, _map.Height - 3);

        switch (_tool)
        {
            case EditorTool.Terrain:
                int r = _brushRadius - 1;
                for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    if (dx * dx + dy * dy > r * r + 1) continue;
                    int x = tx + dx, y = ty + dy;
                    if (_map.InBounds(x, y))
                        _map.SetTile(x, y, _selectedTile, 1, (byte)((x * 31 + y * 17) & 3));
                }
                break;

            case EditorTool.Spawn1:
                if (_map.PlayerSpawns.Count > 0) _map.PlayerSpawns[0] = _map.TileCenter(tx, ty);
                SetStatus($"Markas P1 dipindah ke ({tx}, {ty})");
                break;

            case EditorTool.Spawn2:
                if (_map.PlayerSpawns.Count > 1) _map.PlayerSpawns[1] = _map.TileCenter(tx, ty);
                SetStatus($"Markas Musuh dipindah ke ({tx}, {ty})");
                break;

            case EditorTool.Shrine:
                _map.ShrinePositions.Add(_map.TileCenter(tx, ty));
                SetStatus($"Candi Wilayah ditambahkan di ({tx}, {ty})");
                break;

            case EditorTool.Rift:
                _map.RiftAnchorPoints.Add(_map.TileCenter(tx, ty));
                SetStatus($"Retakan Jagat Raya ditambahkan di ({tx}, {ty})");
                break;
        }
        RenderMapPreview();
    }

    private void RenderMapPreview()
    {
        int w = _map.Width * 6;
        int h = _map.Height * 6;
        if (_previewBmp == null || _previewBmp.PixelSize.Width != w || _previewBmp.PixelSize.Height != h)
        {
            _previewBmp?.Dispose();
            _previewBmp = new WriteableBitmap(new PixelSize(w, h), new Avalonia.Vector(96, 96), PixelFormat.Rgba8888, AlphaFormat.Premul);
            _mapImage.Source = _previewBmp;
        }

        using var fb = _previewBmp.Lock();
        unsafe
        {
            uint* ptr = (uint*)fb.Address;
            int stride = fb.RowBytes / 4;

            for (int ty = 0; ty < _map.Height; ty++)
            for (int tx = 0; tx < _map.Width; tx++)
            {
                uint c = PreviewTileColor(_map.GetTile(tx, ty));
                for (int py = 0; py < 6; py++)
                for (int px = 0; px < 6; px++)
                    ptr[(ty * 6 + py) * stride + (tx * 6 + px)] = c;
            }

            // Plot Spawns (Gold & Crimson), Shrines (Jade) & Rifts (Violet)
            for (int i = 0; i < _map.PlayerSpawns.Count; i++)
            {
                var t = _map.WorldToTile(_map.PlayerSpawns[i]);
                DrawDot(ptr, stride, w, h, t.X * 6 + 3, t.Y * 6 + 3, 6, i == 0 ? 0xFF38C8FFu : 0xFF3842F0u);
            }
            foreach (var sh in _map.ShrinePositions)
            {
                var t = _map.WorldToTile(sh);
                DrawDot(ptr, stride, w, h, t.X * 6 + 3, t.Y * 6 + 3, 4, 0xFF9BE824u);
            }
            foreach (var rf in _map.RiftAnchorPoints)
            {
                var t = _map.WorldToTile(rf);
                DrawDot(ptr, stride, w, h, t.X * 6 + 3, t.Y * 6 + 3, 5, 0xFFFF58C4u);
            }
        }
        _mapImage.InvalidateVisual();
    }

    private static unsafe void DrawDot(uint* ptr, int stride, int w, int h, int cx, int cy, int r, uint rgba)
    {
        for (int dy = -r; dy <= r; dy++)
        for (int dx = -r; dx <= r; dx++)
        {
            if (dx * dx + dy * dy > r * r) continue;
            int x = cx + dx, y = cy + dy;
            if ((uint)x < (uint)w && (uint)y < (uint)h)
                ptr[y * stride + x] = rgba;
        }
    }

    private static uint PreviewTileColor(TileKind k) => k switch
    {
        TileKind.DeepOcean => 0xFF5C3A10u,
        TileKind.CoastalWater => 0xFF88741Eu,
        TileKind.ShallowFord => 0xFF989E44u,
        TileKind.SandBeach => 0xFF7CB2C8u,
        TileKind.GrassPlains => 0xFF3C824Eu,
        TileKind.RiceTerrace => 0xFF44AA82u,
        TileKind.JungleForest => 0xFF285826u,
        TileKind.VolcanicRock => 0xFF42464Eu,
        TileKind.SacredStone => 0xFF6E8292u,
        TileKind.LavaRim => 0xFF2054DCu,
        _ => 0xFF447744u
    };

    private void SetStatus(string msg) => _statusLabel.Text = msg;
}
