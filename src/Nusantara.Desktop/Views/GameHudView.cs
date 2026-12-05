using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Blitz.Net.Avalonia;
using Nusantara.Core.Data;
using Nusantara.Core.Localization;
using Nusantara.Core.Simulation;
using Nusantara.Core.World;
using Nusantara.Desktop.Controls;
using Nusantara.Desktop.Services;
using Nusantara.Rendering;

namespace Nusantara.Desktop.Views;

/// <summary>
/// Warcraft II-inspired Royal Nusantara Tactical HUD wrapping Blitz.Net's live BlitzView viewport.
/// Synchronizes cleanly at throttled intervals from BlitzView.Ticked with zero layout jank.
/// </summary>
public sealed class GameHudView : UserControl
{
    public event Action? ReturnToTitleRequested;

    public BlitzView GameView { get; }
    public NusantaraGame? Game => GameView.Game as NusantaraGame;

    private readonly MinimapControl _minimap = new() { Width = 148, Height = 148 };

    // Top Ribbon Resource & Status TextBlocks
    private readonly TextBlock _resFood = new();
    private readonly TextBlock _resWood = new();
    private readonly TextBlock _resStone = new();
    private readonly TextBlock _resGold = new();
    private readonly TextBlock _resDupa = new();
    private readonly TextBlock _resPop = new();
    private readonly TextBlock _envBadge = new();
    private readonly TextBlock _shrineBadge = new();
    private readonly TextBlock _perfBadge = new();
    private readonly Button _btnMute = new() { Classes = { "teak-btn" } };
    private readonly Button _btnLang = new() { Classes = { "teak-btn" } };

    // Top-Right Objective & Event Feed + Warcraft III Top-Center Celestial Dial & Top-Left Hero Quick-Select Column
    private readonly TextBlock _objectiveText = new();
    private readonly StackPanel _eventFeed = new() { Spacing = 3 };
    private readonly StackPanel _heroQuickBar = new() { Spacing = 7 };
    private readonly Border _celestialOrb = new();
    private readonly TextBlock _celestialGlyph = new();
    private readonly TextBlock _celestialTimeTag = new();

    // Bottom-Center Selection Inspector + Warcraft III 2x3 Pusaka Inventory Grid
    private readonly Image _selPortrait = new() { Width = 78, Height = 78, Stretch = Stretch.UniformToFill };
    private readonly TextBlock _selPortraitHp = new();
    private readonly TextBlock _selPortraitMp = new();
    private readonly TextBlock _selName = new();
    private readonly TextBlock _selSubtitle = new();
    private readonly TextBlock _selStats = new();
    private readonly ProgressBar _selHpBar = new() { Height = 9, Minimum = 0, Maximum = 100 };
    private readonly ProgressBar _selManaOrXpBar = new() { Height = 6, Minimum = 0, Maximum = 100 };
    private readonly Border _pusakaGridContainer = new() { IsVisible = false };
    private readonly Border[] _pusakaSlots = new Border[6];
    private readonly TextBlock[] _pusakaSlotIcons = new TextBlock[6];
    private readonly Button _btnOpenSkillTree = new() { Classes = { "royal-cta" }, Padding = new Thickness(10, 4), FontSize = 11 };
    private readonly WrapPanel _multiSelectPanel = new();

    // Bottom-Right 3x4 Command Card
    private readonly Grid _commandGrid = new();
    private readonly TextBlock _commandHeader = new();
    private readonly TextBlock _cursorHint = new();

    // Overlays (Skill Tree, Pause, Victory/Defeat)
    private readonly Border _skillTreeOverlay = new() { IsVisible = false };
    private readonly TextBlock _stHeroHeader = new();
    private readonly TextBlock _stPointsText = new();
    private readonly TextBlock _stWarText = new();
    private readonly TextBlock _stMysText = new();
    private readonly TextBlock _stCmdText = new();

    private readonly Border _pauseOverlay = new() { IsVisible = false };
    private readonly Border _outcomeOverlay = new() { IsVisible = false };
    private readonly TextBlock _outcomeTitle = new();
    private readonly TextBlock _outcomeReason = new();
    private readonly TextBlock _outcomeStats = new();

    private int _hudTickDivider;
    private string _lastCommandSignature = "";
    private bool _showingBuildSubmenu;

    public GameHudView()
    {
        GameView = new BlitzView
        {
            ScaleMode = ScaleMode.Resize,
            PixelScale = 1,
            IsRunning = true
        };
        GameView.Ticked += OnGameTicked;

        _minimap.LeftClickNormalized += (nx, ny) => Game?.JumpCameraNormalized(nx, ny);
        _minimap.RightClickNormalized += (nx, ny) => Game?.IssueMinimapOrderNormalized(nx, ny);

        BuildLayout();
        Loc.LanguageChanged += _ =>
        {
            _lastCommandSignature = "";
            SyncHud(forceRebuildCommands: true);
        };
    }

    public void AttachGame(NusantaraGame game)
    {
        var old = GameView.Game;
        GameView.Game = game;
        old?.Dispose();

        _minimap.SourceTexture = game.Minimap.Texture;
        _minimap.RefreshIfDirty();
        _pauseOverlay.IsVisible = false;
        _skillTreeOverlay.IsVisible = false;
        _outcomeOverlay.IsVisible = false;
        _showingBuildSubmenu = false;
        _lastCommandSignature = "";
        GameView.IsRunning = true;
        GameView.Focus();
        SyncHud(forceRebuildCommands: true);
    }

    public void ShowSkillTreeModal(bool show)
    {
        _skillTreeOverlay.IsVisible = show;
        if (show) RefreshSkillTreeModal();
    }

    private void BuildLayout()
    {
        var root = new Grid();

        // Layer 0: Full-bleed Live Blitz.Net 2D Viewport!
        root.Children.Add(GameView);

        // Layer 1: Floating Royal Tactical HUD Chrome (Top Ribbon + Right Feed + Bottom Command Dock)
        var hudGrid = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,*,Auto")
        };

        // ---- TOP ROYAL RESOURCE & ATMOSPHERE RIBBON ----
        var topBar = new Border
        {
            Background = Brush.Parse("#EB140F0B"),
            BorderBrush = Brush.Parse("#99E2AD42"),
            BorderThickness = new Thickness(0, 0, 0, 1.5),
            Padding = new Thickness(14, 6)
        };
        var topDock = new DockPanel();

        // Left: 5 Nusantara Resources + Supply
        var resStrip = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, VerticalAlignment = VerticalAlignment.Center };
        resStrip.Children.Add(MakeResourceChip("🌾", _resFood, "#F2CE56", "Pangan / Food"));
        resStrip.Children.Add(MakeResourceChip("🪵", _resWood, "#8AC65C", "Kayu / Timber"));
        resStrip.Children.Add(MakeResourceChip("🪨", _resStone, "#BDC4D0", "Batu / Stone"));
        resStrip.Children.Add(MakeResourceChip("🪙", _resGold, "#FFCA36", "Emas / Gold"));
        resStrip.Children.Add(MakeResourceChip("🔥", _resDupa, "#D286FF", "Dupa Sakti / Sacred Incense"));
        resStrip.Children.Add(MakeResourceChip("⚔", _resPop, "#24B89B", "Pasukan / Population"));
        DockPanel.SetDock(resStrip, Dock.Left);
        topDock.Children.Add(resStrip);

        // Right: Utility Buttons
        var rightTools = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center };

        var btnFog = MakeMiniToolButton("👁 Fog", () =>
        {
            if (Game is { } g) { g.World.HumanFog.RevealAll = !g.World.HumanFog.RevealAll; g.World.UpdateFogOfWar(); }
        });
        var btnTime = MakeMiniToolButton("🌗 Siang/Malam", () =>
        {
            if (Game is { } g) g.World.Environment.TimeOfDay = g.World.Environment.IsNight ? 0.50f : 0.90f;
        });
        _btnMute.Content = "🔊";
        _btnMute.Padding = new Thickness(9, 4);
        _btnMute.FontSize = 11.5;
        _btnMute.Click += (_, _) =>
        {
            if (Game is { } g)
            {
                g.Audio.Muted = !g.Audio.Muted;
                _btnMute.Content = g.Audio.Muted ? "🔇" : "🔊";
            }
        };
        _btnLang.Content = "ID/EN";
        _btnLang.Padding = new Thickness(9, 4);
        _btnLang.FontSize = 11.5;
        _btnLang.Click += (_, _) => Loc.Toggle();

        var btnSave = MakeMiniToolButton("💾 Save", () =>
        {
            if (Game is { } g)
            {
                SaveLoadSystem.SaveToFile(g.World);
                g.World.LogEvent("Permainan disimpan ke arsip Nusantara!", "Chronicle saved successfully!", new Blitz.Net.Mathematics.Color(92, 238, 178));
            }
        });
        var btnMenu = MakeMiniToolButton("☰ Menu", TogglePause);

        rightTools.Children.Add(btnFog);
        rightTools.Children.Add(btnTime);
        rightTools.Children.Add(_btnMute);
        rightTools.Children.Add(_btnLang);
        rightTools.Children.Add(btnSave);
        rightTools.Children.Add(btnMenu);
        DockPanel.SetDock(rightTools, Dock.Right);
        topDock.Children.Add(rightTools);

        // Center: Weather, Monsoon Wind, Shrine Control & FPS
        var midStrip = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 12,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        _envBadge.FontSize = 11.5;
        _envBadge.Foreground = Brush.Parse("#E4D8C1");
        _shrineBadge.FontSize = 11.5;
        _shrineBadge.FontWeight = FontWeight.Bold;
        _shrineBadge.Foreground = Brush.Parse("#F7CE72");
        _perfBadge.FontFamily = new FontFamily("Cascadia Mono, Consolas");
        _perfBadge.FontSize = 11;
        _perfBadge.Foreground = Brush.Parse("#9AA89F");
        midStrip.Children.Add(_envBadge);
        midStrip.Children.Add(_shrineBadge);
        midStrip.Children.Add(_perfBadge);
        topDock.Children.Add(midStrip);

        topBar.Child = topDock;
        Grid.SetRow(topBar, 0);
        hudGrid.Children.Add(topBar);

        // ---- MIDDLE ROW: Warcraft III Top-Left Hero Quick-Select Column, Top-Center Sun/Moon Celestial Dial & Top-Right Chronicle ----
        var midOverlay = new Grid();

        // 1. Top-Left Friendly Hero Quick-Select Column (exact ref1/ref2/ref4 layout!)
        _heroQuickBar.HorizontalAlignment = HorizontalAlignment.Left;
        _heroQuickBar.VerticalAlignment = VerticalAlignment.Top;
        _heroQuickBar.Margin = new Thickness(12, 10, 0, 0);
        midOverlay.Children.Add(_heroQuickBar);

        // 2. Top-Center Ornate Sun/Moon Celestial Day-Night Clock Medallion (exact Warcraft III signature!)
        var clockBtn = new Button
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, -4, 0, 0),
            Padding = new Thickness(0),
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand)
        };
        ToolTip.SetTip(clockBtn, "Jam Surya & Rembulan — Klik untuk ubah Siang / Malam");
        clockBtn.Click += (_, _) =>
        {
            if (Game is { } g) g.World.Environment.TimeOfDay = g.World.Environment.IsNight ? 0.50f : 0.90f;
            SyncHud(false);
        };

        var clockHolder = new Border
        {
            Background = Brush.Parse("#EE1A120B"),
            BorderBrush = Brush.Parse("#E2AD42"),
            BorderThickness = new Thickness(2.2),
            CornerRadius = new CornerRadius(0, 0, 34, 34),
            Padding = new Thickness(12, 4, 12, 6),
            Child = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                Spacing = 2,
                Children =
                {
                    new Border
                    {
                        Width = 44,
                        Height = 44,
                        CornerRadius = new CornerRadius(22),
                        BorderBrush = Brush.Parse("#F7CE72"),
                        BorderThickness = new Thickness(2),
                        Padding = new Thickness(2),
                        Background = Brush.Parse("#140E0A"),
                        Child = _celestialOrb
                    },
                    _celestialTimeTag
                }
            }
        };
        _celestialOrb.CornerRadius = new CornerRadius(20);
        _celestialOrb.Child = _celestialGlyph;
        _celestialGlyph.FontSize = 20;
        _celestialGlyph.HorizontalAlignment = HorizontalAlignment.Center;
        _celestialGlyph.VerticalAlignment = VerticalAlignment.Center;
        _celestialTimeTag.FontFamily = new FontFamily("Georgia");
        _celestialTimeTag.FontSize = 9.5;
        _celestialTimeTag.FontWeight = FontWeight.Bold;
        _celestialTimeTag.Foreground = Brush.Parse("#F7CE72");
        _celestialTimeTag.HorizontalAlignment = HorizontalAlignment.Center;
        clockBtn.Content = clockHolder;
        midOverlay.Children.Add(clockBtn);

        // 3. Top-Right Mission & Chronicle Card
        var missionCard = new Border
        {
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 10, 12, 0),
            Width = 276,
            Background = Brush.Parse("#CC16100B"),
            BorderBrush = Brush.Parse("#88E2AD42"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(11, 8),
            IsHitTestVisible = false
        };
        var mStack = new StackPanel { Spacing = 5 };
        mStack.Children.Add(new TextBlock
        {
            Text = "✦  SASARAN & KRONIK NUSANTARA",
            FontFamily = new FontFamily("Georgia"),
            FontSize = 10.5,
            LetterSpacing = 1.5,
            FontWeight = FontWeight.Bold,
            Foreground = Brush.Parse("#F7CE72")
        });
        _objectiveText.FontSize = 11.5;
        _objectiveText.TextWrapping = TextWrapping.Wrap;
        _objectiveText.Foreground = Brush.Parse("#9CF0DC");
        mStack.Children.Add(_objectiveText);
        mStack.Children.Add(new Border { Height = 1, Background = Brush.Parse("#44E2AD42"), Margin = new Thickness(0, 2) });
        mStack.Children.Add(_eventFeed);
        missionCard.Child = mStack;
        midOverlay.Children.Add(missionCard);

        Grid.SetRow(midOverlay, 1);
        hudGrid.Children.Add(midOverlay);

        // ---- BOTTOM ROYAL 3-ZONE COMMAND DOCK ----
        var bottomDock = new Border
        {
            Background = Brush.Parse("#F0140E0A"),
            BorderBrush = Brush.Parse("#AAE2AD42"),
            BorderThickness = new Thickness(0, 2, 0, 0),
            Padding = new Thickness(12, 8),
            Height = 180
        };

        var dockGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,12,*,12,378")
        };

        // ZONE 1: Brass-Framed Interactive Minimap + Quick Camera Buttons
        var mapZone = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        var mapFrame = new Border
        {
            BorderBrush = Brush.Parse("#E2AD42"),
            BorderThickness = new Thickness(2),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(2),
            Background = Brush.Parse("#0B0907"),
            VerticalAlignment = VerticalAlignment.Center,
            Child = _minimap
        };
        mapZone.Children.Add(mapFrame);

        var mapTools = new StackPanel { Spacing = 5, VerticalAlignment = VerticalAlignment.Center, Width = 78 };
        mapTools.Children.Add(MakeCompactBtn("🏛 Base", () => Game?.CenterOnHomeBase()));
        mapTools.Children.Add(MakeCompactBtn("👑 Hero", () => Game?.CenterOnHero()));
        mapTools.Children.Add(MakeCompactBtn("⚔ +100", () =>
        {
            if (Game is { } g)
            {
                g.World.SpawnEpicArmyStressTest(50);
                g.World.LogEvent("100 pasukan besar dikerahkan ke tengah kepulauan!", "100-unit clash deployed to the central island!", new Blitz.Net.Mathematics.Color(255, 206, 82));
                g.JumpCameraNormalized(0.5f, 0.5f);
            }
        }));
        mapTools.Children.Add(new TextBlock
        {
            Text = "Syubadubin\nStudios",
            FontSize = 9.5,
            TextAlignment = TextAlignment.Center,
            Foreground = Brush.Parse("#8A7759"),
            Margin = new Thickness(0, 4, 0, 0)
        });
        mapZone.Children.Add(mapTools);
        Grid.SetColumn(mapZone, 0);
        dockGrid.Children.Add(mapZone);

        // ZONE 2: Warcraft III Center Selection Portrait (w/ HP & MP beneath), Stats, XP Bar & 2x3 Pusaka Inventory Grid!
        var selOuter = new Border { Classes = { "bezel-outer" }, Padding = new Thickness(3) };
        var selInner = new Border { Classes = { "bezel-inner" }, Padding = new Thickness(10, 7) };
        var selGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,10,*,10,Auto") };

        // Portrait + Warcraft III HP/MP numbers underneath
        var portraitCol = new StackPanel { Spacing = 2, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        var pBox = new Border
        {
            Width = 82, Height = 82,
            CornerRadius = new CornerRadius(8),
            BorderBrush = Brush.Parse("#E2AD42"),
            BorderThickness = new Thickness(2),
            Background = Brush.Parse("#100C08"),
            ClipToBounds = true,
            Child = _selPortrait
        };
        _selPortraitHp.FontFamily = new FontFamily("Cascadia Mono, Consolas");
        _selPortraitHp.FontSize = 10.5;
        _selPortraitHp.FontWeight = FontWeight.Bold;
        _selPortraitHp.Foreground = Brush.Parse("#5AF28B");
        _selPortraitHp.HorizontalAlignment = HorizontalAlignment.Center;

        _selPortraitMp.FontFamily = new FontFamily("Cascadia Mono, Consolas");
        _selPortraitMp.FontSize = 10;
        _selPortraitMp.FontWeight = FontWeight.Bold;
        _selPortraitMp.Foreground = Brush.Parse("#74C2FF");
        _selPortraitMp.HorizontalAlignment = HorizontalAlignment.Center;

        portraitCol.Children.Add(pBox);
        portraitCol.Children.Add(_selPortraitHp);
        portraitCol.Children.Add(_selPortraitMp);
        Grid.SetColumn(portraitCol, 0);
        selGrid.Children.Add(portraitCol);

        // Middle Stats & XP Inspector
        var selInfo = new StackPanel { Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
        var nameRow = new Grid { ColumnDefinitions = new ColumnDefinitions("*,6,Auto") };
        _selName.FontFamily = new FontFamily("Georgia");
        _selName.FontSize = 14.5;
        _selName.FontWeight = FontWeight.Bold;
        _selName.TextTrimming = TextTrimming.CharacterEllipsis;
        _selName.VerticalAlignment = VerticalAlignment.Center;
        _selName.Foreground = Brush.Parse("#F7CE72");
        Grid.SetColumn(_selName, 0);
        nameRow.Children.Add(_selName);

        _btnOpenSkillTree.Content = "★ Skill Tree";
        _btnOpenSkillTree.IsVisible = false;
        _btnOpenSkillTree.Click += (_, _) => ShowSkillTreeModal(true);
        Grid.SetColumn(_btnOpenSkillTree, 2);
        nameRow.Children.Add(_btnOpenSkillTree);
        selInfo.Children.Add(nameRow);

        _selSubtitle.FontSize = 11;
        _selSubtitle.Foreground = Brush.Parse("#24B89B");
        selInfo.Children.Add(_selSubtitle);

        _selHpBar.Foreground = Brush.Parse("#4CE07B");
        _selHpBar.Background = Brush.Parse("#33000000");
        _selManaOrXpBar.Foreground = Brush.Parse("#B574FF");
        _selManaOrXpBar.Background = Brush.Parse("#33000000");
        selInfo.Children.Add(_selHpBar);
        selInfo.Children.Add(_selManaOrXpBar);

        _selStats.FontFamily = new FontFamily("Cascadia Mono, Consolas");
        _selStats.FontSize = 11;
        _selStats.Foreground = Brush.Parse("#E4D8C1");
        selInfo.Children.Add(_selStats);
        selInfo.Children.Add(_multiSelectPanel);

        Grid.SetColumn(selInfo, 2);
        selGrid.Children.Add(selInfo);

        // Right Column: Warcraft III 2x3 Sculpted Pusaka Relic Inventory Grid (exact ref2/ref3/ref4 slot grid!)
        _pusakaGridContainer.Background = Brush.Parse("#C4100B08");
        _pusakaGridContainer.BorderBrush = Brush.Parse("#887C5D24");
        _pusakaGridContainer.BorderThickness = new Thickness(1);
        _pusakaGridContainer.CornerRadius = new CornerRadius(6);
        _pusakaGridContainer.Padding = new Thickness(6, 4);
        _pusakaGridContainer.VerticalAlignment = VerticalAlignment.Center;

        var invStack = new StackPanel { Spacing = 3 };
        invStack.Children.Add(new TextBlock
        {
            Text = "PUSAKA",
            FontFamily = new FontFamily("Georgia"),
            FontSize = 9.5,
            FontWeight = FontWeight.Bold,
            LetterSpacing = 1.5,
            Foreground = Brush.Parse("#D6B678"),
            HorizontalAlignment = HorizontalAlignment.Center
        });
        var invGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("30,4,30"),
            RowDefinitions = new RowDefinitions("30,4,30,4,30")
        };
        for (int s = 0; s < 6; s++)
        {
            var iconTxt = new TextBlock
            {
                Text = "·",
                FontSize = 13,
                FontWeight = FontWeight.Bold,
                Foreground = Brush.Parse("#554632"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            var slot = new Border
            {
                Width = 30,
                Height = 30,
                CornerRadius = new CornerRadius(4),
                Background = Brush.Parse("#D918110B"),
                BorderBrush = Brush.Parse("#667C5D24"),
                BorderThickness = new Thickness(1.2),
                Child = iconTxt
            };
            _pusakaSlots[s] = slot;
            _pusakaSlotIcons[s] = iconTxt;
            Grid.SetColumn(slot, (s % 2) * 2);
            Grid.SetRow(slot, (s / 2) * 2);
            invGrid.Children.Add(slot);
        }
        invStack.Children.Add(invGrid);
        _pusakaGridContainer.Child = invStack;
        Grid.SetColumn(_pusakaGridContainer, 4);
        selGrid.Children.Add(_pusakaGridContainer);

        selInner.Child = selGrid;
        selOuter.Child = selInner;
        Grid.SetColumn(selOuter, 2);
        dockGrid.Children.Add(selOuter);

        // ZONE 3: Context-Aware 3x4 Engraved Command Card
        var cmdOuter = new Border { Classes = { "bezel-outer" }, Padding = new Thickness(3) };
        var cmdInner = new Border { Classes = { "bezel-inner" }, Padding = new Thickness(8, 6) };
        var cmdRoot = new Grid { RowDefinitions = new RowDefinitions("Auto,*") };

        var cmdTop = new DockPanel { Margin = new Thickness(2, 0, 2, 4) };
        _commandHeader.FontSize = 10.5;
        _commandHeader.FontWeight = FontWeight.Bold;
        _commandHeader.LetterSpacing = 1.5;
        _commandHeader.Foreground = Brush.Parse("#E2AD42");
        cmdTop.Children.Add(_commandHeader);

        _cursorHint.FontSize = 10.5;
        _cursorHint.Foreground = Brush.Parse("#24B89B");
        _cursorHint.HorizontalAlignment = HorizontalAlignment.Right;
        DockPanel.SetDock(_cursorHint, Dock.Right);
        cmdTop.Children.Add(_cursorHint);
        Grid.SetRow(cmdTop, 0);
        cmdRoot.Children.Add(cmdTop);

        _commandGrid.ColumnDefinitions = new ColumnDefinitions("*,4,*,4,*,4,*");
        _commandGrid.RowDefinitions = new RowDefinitions("*,4,*,4,*");
        Grid.SetRow(_commandGrid, 1);
        cmdRoot.Children.Add(_commandGrid);

        cmdInner.Child = cmdRoot;
        cmdOuter.Child = cmdInner;
        Grid.SetColumn(cmdOuter, 4);
        dockGrid.Children.Add(cmdOuter);

        bottomDock.Child = dockGrid;
        Grid.SetRow(bottomDock, 2);
        hudGrid.Children.Add(bottomDock);

        root.Children.Add(hudGrid);

        // Layer 2: Modal Overlays
        BuildSkillTreeOverlay();
        BuildPauseOverlay();
        BuildOutcomeOverlay();
        root.Children.Add(_skillTreeOverlay);
        root.Children.Add(_pauseOverlay);
        root.Children.Add(_outcomeOverlay);

        Content = root;
    }

    private void BuildSkillTreeOverlay()
    {
        _skillTreeOverlay.Background = Brush.Parse("#BB0B0806");
        var outer = new Border
        {
            Classes = { "bezel-outer" },
            Width = 660,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        var inner = new Border { Classes = { "bezel-inner" }, Padding = new Thickness(24) };
        var stack = new StackPanel { Spacing = 14 };

        _stHeroHeader.FontFamily = new FontFamily("Georgia");
        _stHeroHeader.FontSize = 22;
        _stHeroHeader.FontWeight = FontWeight.Bold;
        _stHeroHeader.Foreground = Brush.Parse("#F7CE72");
        _stPointsText.FontSize = 13.5;
        _stPointsText.FontWeight = FontWeight.SemiBold;
        _stPointsText.Foreground = Brush.Parse("#24B89B");

        stack.Children.Add(_stHeroHeader);
        stack.Children.Add(_stPointsText);

        var cols = new Grid { ColumnDefinitions = new ColumnDefinitions("*,12,*,12,*") };
        cols.Children.Add(MakeBranchCard(0, "⚔ Keprajuritan", "Warfare (+8 ATK, +40 HP)", _stWarText, SkillBranch.Warfare));
        cols.Children.Add(MakeBranchCard(2, "✦ Kesaktian", "Mysticism (+18% Skill, -8% CD)", _stMysText, SkillBranch.Mysticism));
        cols.Children.Add(MakeBranchCard(4, "👑 Panglima", "Command (+2 ARM, +4 Aura)", _stCmdText, SkillBranch.Command));
        stack.Children.Add(cols);

        var closeBtn = new Button
        {
            Classes = { "teak-btn" },
            Content = "Tutup / Close",
            HorizontalAlignment = HorizontalAlignment.Right,
            Padding = new Thickness(20, 8)
        };
        closeBtn.Click += (_, _) => _skillTreeOverlay.IsVisible = false;
        stack.Children.Add(closeBtn);

        inner.Child = stack;
        outer.Child = inner;
        _skillTreeOverlay.Child = outer;
    }

    private Border MakeBranchCard(int col, string title, string desc, TextBlock rankText, SkillBranch branch)
    {
        var b = new Border
        {
            Background = Brush.Parse("#CC16100B"),
            BorderBrush = Brush.Parse("#88E2AD42"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(14)
        };
        var sp = new StackPanel { Spacing = 8 };
        sp.Children.Add(new TextBlock { Text = title, FontFamily = new FontFamily("Georgia"), FontSize = 15, FontWeight = FontWeight.Bold, Foreground = Brush.Parse("#F7CE72") });
        sp.Children.Add(new TextBlock { Text = desc, FontSize = 12, TextWrapping = TextWrapping.Wrap, Foreground = Brush.Parse("#DFD2BA") });
        rankText.FontFamily = new FontFamily("Cascadia Mono, Consolas");
        rankText.FontSize = 13;
        rankText.Foreground = Brush.Parse("#24B89B");
        sp.Children.Add(rankText);

        var btn = new Button
        {
            Classes = { "royal-cta" },
            Content = "+ Tingkat / Upgrade",
            Padding = new Thickness(10, 7),
            FontSize = 12,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        btn.Click += (_, _) =>
        {
            if (Game?.TryUpgradeHeroBranch(branch) == true)
                RefreshSkillTreeModal();
        };
        sp.Children.Add(btn);
        b.Child = sp;
        Grid.SetColumn(b, col);
        return b;
    }

    private void BuildPauseOverlay()
    {
        _pauseOverlay.Background = Brush.Parse("#C40B0806");
        var outer = new Border
        {
            Classes = { "bezel-outer" },
            Width = 380,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        var inner = new Border { Classes = { "bezel-inner" }, Padding = new Thickness(24) };
        var sp = new StackPanel { Spacing = 10 };
        sp.Children.Add(new TextBlock
        {
            Text = "JEDA PERTEMPURAN",
            FontFamily = new FontFamily("Georgia"),
            FontSize = 21,
            FontWeight = FontWeight.Bold,
            LetterSpacing = 2,
            HorizontalAlignment = HorizontalAlignment.Center,
            Foreground = Brush.Parse("#F7CE72")
        });

        var btnResume = new Button { Classes = { "royal-cta" }, Content = "Lanjutkan Pertempuran / Resume", HorizontalAlignment = HorizontalAlignment.Stretch };
        btnResume.Click += (_, _) => TogglePause();

        var btnSave = new Button { Classes = { "teak-btn" }, Content = "💾 Simpan Permainan / Save Chronicle", HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center };
        btnSave.Click += (_, _) =>
        {
            if (Game is { } g) SaveLoadSystem.SaveToFile(g.World);
            TogglePause();
        };

        var btnQuit = new Button { Classes = { "teak-btn" }, Content = "← Kembali ke Layar Utama / Main Menu", HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center };
        btnQuit.Click += (_, _) =>
        {
            GameView.IsRunning = false;
            ReturnToTitleRequested?.Invoke();
        };

        sp.Children.Add(btnResume);
        sp.Children.Add(btnSave);
        sp.Children.Add(btnQuit);
        sp.Children.Add(new TextBlock
        {
            Text = Loc.CreditsLine.Id,
            FontSize = 11,
            HorizontalAlignment = HorizontalAlignment.Center,
            Foreground = Brush.Parse("#9E8D72"),
            Margin = new Thickness(0, 8, 0, 0)
        });

        inner.Child = sp;
        outer.Child = inner;
        _pauseOverlay.Child = outer;
    }

    private void BuildOutcomeOverlay()
    {
        _outcomeOverlay.Background = Brush.Parse("#D00B0806");
        var outer = new Border
        {
            Classes = { "bezel-outer" },
            Width = 480,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        var inner = new Border { Classes = { "bezel-inner" }, Padding = new Thickness(28) };
        var sp = new StackPanel { Spacing = 12 };

        _outcomeTitle.FontFamily = new FontFamily("Georgia");
        _outcomeTitle.FontSize = 28;
        _outcomeTitle.FontWeight = FontWeight.Bold;
        _outcomeTitle.LetterSpacing = 2.5;
        _outcomeTitle.HorizontalAlignment = HorizontalAlignment.Center;
        _outcomeReason.FontSize = 14;
        _outcomeReason.TextWrapping = TextWrapping.Wrap;
        _outcomeReason.TextAlignment = TextAlignment.Center;
        _outcomeReason.Foreground = Brush.Parse("#E4D8C1");
        _outcomeStats.FontFamily = new FontFamily("Cascadia Mono, Consolas");
        _outcomeStats.FontSize = 12.5;
        _outcomeStats.TextAlignment = TextAlignment.Center;
        _outcomeStats.Foreground = Brush.Parse("#24B89B");

        var btnHome = new Button { Classes = { "royal-cta" }, Content = "Kembali ke Beranda Nusantara", HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(0, 10, 0, 0) };
        btnHome.Click += (_, _) =>
        {
            GameView.IsRunning = false;
            ReturnToTitleRequested?.Invoke();
        };

        sp.Children.Add(_outcomeTitle);
        sp.Children.Add(_outcomeReason);
        sp.Children.Add(_outcomeStats);
        sp.Children.Add(btnHome);

        inner.Child = sp;
        outer.Child = inner;
        _outcomeOverlay.Child = outer;
    }

    private void TogglePause()
    {
        if (Game is not { } g) return;
        g.Paused = !g.Paused;
        _pauseOverlay.IsVisible = g.Paused;
    }

    private void RefreshSkillTreeModal()
    {
        var hero = Game?.PrimarySelectedHero;
        if (hero == null) { _skillTreeOverlay.IsVisible = false; return; }
        _stHeroHeader.Text = $"{hero.Def.Name.Current}  —  Level {hero.Level}";
        _stPointsText.Text = Loc.T($"Poin Kemampuan Tersedia: {hero.SkillPoints}", $"Available Skill Points: {hero.SkillPoints}");
        _stWarText.Text = $"Rank {hero.WarfareRank}";
        _stMysText.Text = $"Rank {hero.MysticismRank}";
        _stCmdText.Text = $"Rank {hero.CommandRank}";
    }

    private void OnGameTicked(Blitz.Net.Game _)
    {
        _minimap.RefreshIfDirty();
        if (++_hudTickDivider >= 6)
        {
            _hudTickDivider = 0;
            SyncHud(forceRebuildCommands: false);
        }
    }

    public void SyncHud(bool forceRebuildCommands)
    {
        if (Game is not { } g) return;
        var w = g.World;
        var hp = w.HumanPlayer;

        // Top Bar
        _resFood.Text = hp.Resources.Pangan.ToString();
        _resWood.Text = hp.Resources.Kayu.ToString();
        _resStone.Text = hp.Resources.Batu.ToString();
        _resGold.Text = hp.Resources.Emas.ToString();
        _resDupa.Text = hp.Resources.DupaSakti.ToString();
        _resPop.Text = $"{hp.SupplyUsed}/{hp.SupplyCap}";

        _envBadge.Text = $"☀ {w.Environment.GetTimeLabel()}  •  🧭 {w.Environment.GetWeatherLabel()} ({w.Environment.GetCompassLabel()})";
        _shrineBadge.Text = $"⛩ Candi: {hp.ShrinesControlled}/{w.Shrines.Count}";
        _perfBadge.Text = $"{w.ActiveUnitCount}u  {g.Stats.Fps:0}fps";

        // Update Top-Center Warcraft III Celestial Sun/Moon Day-Night Clock Medallion!
        SyncCelestialClock(w.Environment);

        // Update Top-Left Friendly Hero Quick-Select Portrait Column!
        SyncHeroQuickBar(g);

        // Mission & Event Feed
        _objectiveText.Text = w.Config.SpawnWorldBoss
            ? Loc.T("Kalahkan Bos Dunia BATARA KALA di pusat Retakan Jagat Raya!", "Vanquish World Boss BATARA KALA at the Jagat Raya Rift!")
            : w.Config.Mode == GameMode.Survival
                ? Loc.T($"Bertahan hidup! Gelombang #{w.SurvivalWave} / 8", $"Survive the onslaught! Wave #{w.SurvivalWave} / 8")
                : Loc.T($"Kuasai {w.Config.TargetShrinesToWin} Candi Wilayah atau hancurkan markas lawan.", $"Capture {w.Config.TargetShrinesToWin} Territory Shrines or destroy enemy bases.");

        _eventFeed.Children.Clear();
        int start = Math.Max(0, w.EventLog.Count - 3);
        for (int i = start; i < w.EventLog.Count; i++)
        {
            var ev = w.EventLog[i];
            _eventFeed.Children.Add(new TextBlock
            {
                Text = "• " + (Loc.Current == Language.Indonesian ? ev.MessageId : ev.MessageEn),
                FontSize = 10.5,
                TextWrapping = TextWrapping.Wrap,
                Foreground = new SolidColorBrush(Color.FromRgb(ev.Accent.R, ev.Accent.G, ev.Accent.B))
            });
        }

        // Victory / Defeat Check
        if (w.Outcome != MatchOutcome.Ongoing && !_outcomeOverlay.IsVisible)
        {
            _outcomeOverlay.IsVisible = true;
            _outcomeTitle.Text = w.Outcome == MatchOutcome.Victory ? Loc.Victory.Current : Loc.Defeat.Current;
            _outcomeTitle.Foreground = w.Outcome == MatchOutcome.Victory ? Brush.Parse("#F7CE72") : Brush.Parse("#E85D4A");
            _outcomeReason.Text = Loc.Current == Language.Indonesian ? w.OutcomeReasonId : w.OutcomeReasonEn;
            _outcomeStats.Text = $"Waktu: {TimeSpan.FromSeconds(w.ElapsedTime):mm\\:ss}  •  Pasukan Dilatih: {hp.UnitsTrained}  •  Musuh Gugur: {hp.EnemiesSlain}  •  Candi: {hp.ShrinesControlled}";
        }

        // Selection Inspector
        SyncSelectionInspector(g);

        // Command Card (only rebuild controls when selection or submenu changes!)
        string sig = BuildCommandSignature(g);
        _cursorHint.Text = g.CursorMode switch
        {
            CommandCursorMode.AttackMove => Loc.T("Klik target Serang-Gerak", "Click Attack-Move target"),
            CommandCursorMode.Patrol => Loc.T("Klik titik Patroli", "Click Patrol destination"),
            CommandCursorMode.BuildPlacement => Loc.T($"Tempatkan {GameCatalog.Buildings[g.PendingBuildType].Name.Current}", $"Place {GameCatalog.Buildings[g.PendingBuildType].Name.Current}"),
            _ => Loc.T("Klik Kiri: Pilih | Klik Kanan: Perintah", "LMB: Select | RMB: Order")
        };

        if (forceRebuildCommands || sig != _lastCommandSignature)
        {
            _lastCommandSignature = sig;
            RebuildCommandCard(g);
        }
    }

    private void SyncCelestialClock(WorldEnvironment env)
    {
        bool night = env.IsNight;
        bool dusk = env.IsDuskOrDawn;
        _celestialGlyph.Text = night ? "☾" : "☀";
        _celestialGlyph.Foreground = Brush.Parse(night ? "#DDEAFF" : dusk ? "#FFB75A" : "#FFF3B0");
        _celestialTimeTag.Text = env.GetTimeLabel().ToUpperInvariant();
        _celestialOrb.Background = new RadialGradientBrush
        {
            Center = new RelativePoint(0.5, 0.4, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(Color.Parse(night ? "#2D468A" : dusk ? "#EB7E34" : "#F9C74F"), 0),
                new GradientStop(Color.Parse(night ? "#0D1633" : dusk ? "#4A1E3E" : "#1D6FA5"), 1)
            }
        };
    }

    private void SyncHeroQuickBar(NusantaraGame g)
    {
        _heroQuickBar.Children.Clear();
        int count = 0;
        for (int i = 0; i < g.World.Units.Count && count < 4; i++)
        {
            var hero = g.World.Units[i];
            if (!hero.Alive || !hero.IsHero || hero.PlayerId != g.World.HumanPlayerId) continue;
            count++;

            var capturedHero = hero;
            bool sel = hero.Selected;
            var img = new Image
            {
                Width = 48,
                Height = 48,
                Stretch = Stretch.UniformToFill,
                Source = ArtAssetCache.GetPortrait(hero.Def.PortraitKey) ?? ArtAssetCache.GetSprite(hero.Def.SpriteKey)
            };

            var imgBox = new Grid { Width = 48, Height = 48 };
            imgBox.Children.Add(img);
            var lvBadge = new Border
            {
                Background = Brush.Parse("#E616100A"),
                BorderBrush = Brush.Parse("#F7CE72"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(4, 0),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 2, 2),
                Child = new TextBlock
                {
                    Text = hero.Level.ToString(),
                    FontFamily = new FontFamily("Cascadia Mono, Consolas"),
                    FontSize = 9.5,
                    FontWeight = FontWeight.Bold,
                    Foreground = Brush.Parse("#FFE694")
                }
            };
            imgBox.Children.Add(lvBadge);

            double hpPct = Math.Clamp(hero.Hp / (double)Math.Max(1, hero.MaxHp), 0, 1);
            double mpPct = Math.Clamp(hero.Mana / (double)Math.Max(1, hero.MaxMana), 0, 1);

            var hpBar = new Border
            {
                Width = 48, Height = 4.5,
                Background = Brush.Parse("#CC0C0A08"),
                Child = new Border
                {
                    Width = 48 * hpPct,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Background = Brush.Parse(hpPct > 0.5 ? "#46E878" : hpPct > 0.25 ? "#F5C242" : "#EB4A3F")
                }
            };
            var mpBar = new Border
            {
                Width = 48, Height = 3.5,
                Background = Brush.Parse("#CC0A0D18"),
                Child = new Border
                {
                    Width = 48 * mpPct,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Background = Brush.Parse("#4EA6FF")
                }
            };

            var card = new Border
            {
                Background = Brush.Parse("#EB16100B"),
                BorderBrush = Brush.Parse(sel ? "#FFF099" : "#AAE2AD42"),
                BorderThickness = new Thickness(sel ? 2.4 : 1.6),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(3),
                Child = new StackPanel
                {
                    Spacing = 2,
                    Children =
                    {
                        new Border { CornerRadius = new CornerRadius(4), ClipToBounds = true, Child = imgBox },
                        hpBar,
                        mpBar
                    }
                }
            };

            var btn = new Button
            {
                Padding = new Thickness(0),
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand),
                Content = card
            };
            ToolTip.SetTip(btn, $"{hero.Def.Name.Current} (Lv.{hero.Level}) — Klik untuk fokus");
            btn.Click += (_, _) =>
            {
                g.SelectAndFocusUnit(capturedHero);
                SyncHud(true);
                GameView.Focus();
            };
            _heroQuickBar.Children.Add(btn);
        }
    }

    private void SyncSelectionInspector(NusantaraGame g)
    {
        _multiSelectPanel.Children.Clear();
        _btnOpenSkillTree.IsVisible = false;
        _pusakaGridContainer.IsVisible = false;
        _selPortraitHp.IsVisible = false;
        _selPortraitMp.IsVisible = false;

        if (g.SelectedUnits.Count > 0)
        {
            var lead = g.PrimarySelectedHero ?? g.SelectedUnits[0];
            var def = lead.Def;
            _selPortrait.Source = ArtAssetCache.GetPortrait(def.PortraitKey) ?? ArtAssetCache.GetSprite(def.SpriteKey);
            _selPortraitHp.IsVisible = true;
            _selPortraitHp.Text = $"{lead.Hp}/{lead.MaxHp}";
            if (lead.MaxMana > 0)
            {
                _selPortraitMp.IsVisible = true;
                _selPortraitMp.Text = $"{(int)lead.Mana}/{lead.MaxMana}";
            }

            _selName.Text = g.SelectedUnits.Count == 1
                ? def.Name.Current
                : $"{def.Name.Current}  (+{g.SelectedUnits.Count - 1})";
            _selSubtitle.Text = lead.IsHero
                ? $"Level {lead.Level}  •  XP {lead.Xp}/{lead.XpToNextLevel}  •  {def.Domain}"
                : $"{GameCatalog.Factions[def.Faction].Name.Current}  •  {def.Domain}";

            _selHpBar.Maximum = Math.Max(1, lead.MaxHp);
            _selHpBar.Value = Math.Clamp(lead.Hp, 0, lead.MaxHp);

            _selManaOrXpBar.IsVisible = lead.IsHero;
            if (lead.IsHero)
            {
                _selManaOrXpBar.Maximum = Math.Max(1, lead.XpToNextLevel);
                _selManaOrXpBar.Value = Math.Clamp(lead.Xp, 0, lead.XpToNextLevel);
                _btnOpenSkillTree.IsVisible = true;
                _btnOpenSkillTree.Content = lead.SkillPoints > 0
                    ? $"★ Skill (+{lead.SkillPoints})"
                    : "★ Skill Tree";

                // Populate Warcraft III 2x3 Pusaka Relic Inventory Slots!
                _pusakaGridContainer.IsVisible = true;
                var equipped = lead.Artifacts.Where(a => a != ArtifactId.None).ToArray();
                for (int s = 0; s < 6; s++)
                {
                    if (s < equipped.Length)
                    {
                        var art = GameCatalog.Artifacts[equipped[s]];
                        _pusakaSlots[s].Background = Brush.Parse("#DD382410");
                        _pusakaSlots[s].BorderBrush = Brush.Parse("#F7CE72");
                        _pusakaSlotIcons[s].Text = "✦";
                        _pusakaSlotIcons[s].Foreground = Brush.Parse("#FFE684");
                        ToolTip.SetTip(_pusakaSlots[s], $"{art.Name.Current}\n{art.EffectSummary.Current}");
                    }
                    else
                    {
                        _pusakaSlots[s].Background = Brush.Parse("#D916100A");
                        _pusakaSlots[s].BorderBrush = Brush.Parse("#557C5D24");
                        _pusakaSlotIcons[s].Text = "·";
                        _pusakaSlotIcons[s].Foreground = Brush.Parse("#4C3D2B");
                        ToolTip.SetTip(_pusakaSlots[s], Loc.T("Slot Pusaka Kosong", "Empty Pusaka Relic Slot"));
                    }
                }
            }

            _selStats.Text = $"⚔ ATK {lead.EffectiveAttack}   🛡 ARM {lead.EffectiveArmor}   👟 SPD {lead.EffectiveMoveSpeed:0}";

            if (g.SelectedUnits.Count > 1)
            {
                int cap = Math.Min(8, g.SelectedUnits.Count);
                for (int i = 0; i < cap; i++)
                {
                    var unit = g.SelectedUnits[i];
                    var pill = new Border
                    {
                        Background = Brush.Parse("#CC271E15"),
                        BorderBrush = Brush.Parse("#99E2AD42"),
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(4),
                        Padding = new Thickness(5, 1),
                        Margin = new Thickness(0, 2, 4, 0),
                        Child = new TextBlock { Text = unit.Def.Name.Id.Split(' ')[0], FontSize = 10, Foreground = Brush.Parse("#F0E6D2") }
                    };
                    _multiSelectPanel.Children.Add(pill);
                }
            }
        }
        else if (g.SelectedBuilding is { } b)
        {
            var def = b.Def;
            _selPortrait.Source = ArtAssetCache.GetSprite(def.SpriteKey);
            _selPortraitHp.IsVisible = true;
            _selPortraitHp.Text = $"{b.Hp}/{b.MaxHp}";
            _selName.Text = def.Name.Current;
            _selSubtitle.Text = b.IsComplete
                ? (b.TrainQueue.Count > 0 ? Loc.T($"Melatih: {GameCatalog.Units[b.TrainQueue.Peek()].Name.Current} ({b.TrainQueue.Count})", $"Training: {GameCatalog.Units[b.TrainQueue.Peek()].Name.Current} ({b.TrainQueue.Count})") : def.Description.Current)
                : Loc.T($"Membangun... {(int)(b.BuildProgress * 100)}%", $"Constructing... {(int)(b.BuildProgress * 100)}%");
            _selHpBar.Maximum = Math.Max(1, b.MaxHp);
            _selHpBar.Value = Math.Clamp(b.Hp, 0, b.MaxHp);
            _selManaOrXpBar.IsVisible = b.TrainQueue.Count > 0;
            _selManaOrXpBar.Maximum = 100;
            _selManaOrXpBar.Value = b.TrainProgress * 100;
            _selStats.Text = $"🛡 ARM {def.Armor}   ⚔ Supply +{def.SupplyProvided}";
        }
        else
        {
            var fac = GameCatalog.Factions[g.World.HumanPlayer.Faction];
            _selPortrait.Source = ArtAssetCache.GetEmblem(fac.EmblemKey);
            _selName.Text = fac.Name.Current;
            _selSubtitle.Text = fac.Motto.Current;
            _selHpBar.Maximum = 100; _selHpBar.Value = 100;
            _selManaOrXpBar.IsVisible = false;
            _selStats.Text = Loc.T("Pilih pasukan, pekerja, pahlawan, atau bangunan Anda.", "Select your warriors, workers, heroes, or structures.");
        }
    }

    private string BuildCommandSignature(NusantaraGame g)
    {
        if (g.SelectedUnits.Count > 0)
        {
            var lead = g.PrimarySelectedHero ?? g.SelectedUnits[0];
            bool hasWorker = g.SelectedUnits.Any(u => u.Def.Role == UnitRole.Worker);
            string cd = lead.IsHero ? $"{(int)lead.SkillCooldowns[0]}-{(int)lead.SkillCooldowns[1]}-{(int)lead.SkillCooldowns[2]}" : "";
            return $"U:{lead.TypeId}:{hasWorker}:{_showingBuildSubmenu}:{cd}";
        }
        if (g.SelectedBuilding is { } b)
            return $"B:{b.TypeId}:{b.IsComplete}:{g.World.HumanPlayer.WeaponUpgradeLevel}:{g.World.HumanPlayer.ArmorUpgradeLevel}";
        return "NONE";
    }

    private void RebuildCommandCard(NusantaraGame g)
    {
        _commandGrid.Children.Clear();

        void Put(int slot, string title, string sub, Action onClick, bool highlight = false)
        {
            int col = (slot % 4) * 2;
            int row = (slot / 4) * 2;
            if (row > 4) return;

            var btn = new Button { Classes = { "cmd-tile" } };
            if (highlight) btn.BorderBrush = Brush.Parse("#F7CE72");
            var sp = new StackPanel { Spacing = 1, HorizontalAlignment = HorizontalAlignment.Center };
            sp.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 10.5,
                FontWeight = FontWeight.Bold,
                TextAlignment = TextAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Foreground = Brush.Parse("#F0E6D2")
            });
            if (!string.IsNullOrEmpty(sub))
            {
                sp.Children.Add(new TextBlock
                {
                    Text = sub,
                    FontFamily = new FontFamily("Cascadia Mono, Consolas"),
                    FontSize = 9,
                    TextAlignment = TextAlignment.Center,
                    Foreground = Brush.Parse("#E2AD42")
                });
            }
            btn.Content = sp;
            btn.Click += (_, _) => { onClick(); GameView.Focus(); };
            Grid.SetColumn(btn, col);
            Grid.SetRow(btn, row);
            _commandGrid.Children.Add(btn);
        }

        if (g.SelectedUnits.Count > 0)
        {
            bool hasWorker = g.SelectedUnits.Any(u => u.Def.Role == UnitRole.Worker);
            if (hasWorker && _showingBuildSubmenu)
            {
                _commandHeader.Text = Loc.BuildMenu.Current.ToUpperInvariant();
                var list = GameCatalog.GetFactionBuildings(g.World.HumanPlayer.Faction);
                for (int i = 0; i < Math.Min(11, list.Length); i++)
                {
                    var bt = list[i];
                    var def = GameCatalog.Buildings[bt];
                    string costStr = $"W:{def.Cost.Kayu} G:{def.Cost.Emas}" + (def.Cost.Batu > 0 ? $" S:{def.Cost.Batu}" : "");
                    Put(i, def.Name.Id.Split(' ')[0] + (def.RequiresCoast ? " ⚓" : ""), costStr, () => g.SetBuildMode(bt));
                }
                Put(11, "← Kembali", "ESC", () => { _showingBuildSubmenu = false; SyncHud(true); });
                return;
            }

            _commandHeader.Text = Loc.T("PERINTAH PASUKAN", "ARMY ORDERS");
            Put(0, "⚔ Serang", "[A]", () => g.SetCursorMode(CommandCursorMode.AttackMove));
            Put(1, "🛡 Bertahan", "[H]", () => g.IssueHoldToSelected());
            Put(2, "🔄 Patroli", "[P]", () => g.SetCursorMode(CommandCursorMode.Patrol));
            Put(3, "✋ Henti", "[X]", () => g.IssueStopToSelected());

            if (hasWorker)
                Put(4, "🏗 Bangun", "Struktur", () => { _showingBuildSubmenu = true; SyncHud(true); }, highlight: true);

            if (g.PrimarySelectedHero is { } hero && hero.Def.HeroSkills is { } skills)
            {
                for (int s = 0; s < Math.Min(3, skills.Length); s++)
                {
                    int idx = s;
                    var sk = skills[s];
                    float cd = hero.SkillCooldowns[s];
                    string sub = cd > 0.5f ? $"{cd:0}s" : $"[{sk.Hotkey}] 🔥{sk.DupaCost}";
                    Put(4 + s, sk.Name.Id.Split(' ')[0], sub, () => g.TryCastHeroSkill(idx), highlight: cd <= 0.1f);
                }
                Put(7, "★ Skill Tree", $"+{hero.SkillPoints} pts", () => ShowSkillTreeModal(true), highlight: hero.SkillPoints > 0);
            }
            return;
        }

        if (g.SelectedBuilding is { } b && b.IsComplete)
        {
            _commandHeader.Text = Loc.TrainUnits.Current.ToUpperInvariant();
            var trains = GameCatalog.GetBuildingTrainList(b.TypeId, g.World.HumanPlayer.Faction);
            for (int i = 0; i < Math.Min(10, trains.Length); i++)
            {
                var ut = trains[i];
                var uDef = GameCatalog.Units[ut];
                string cost = $"G:{uDef.Cost.Emas} F:{uDef.Cost.Pangan}" + (uDef.Cost.DupaSakti > 0 ? $" 🔥{uDef.Cost.DupaSakti}" : "");
                Put(i, uDef.Name.Id.Length > 13 ? uDef.Name.Id[..12] + "…" : uDef.Name.Id, cost, () => g.TryQueueUnitFromSelected(ut));
            }
            if (b.TypeId is BuildingTypeId.PandaiBesiKeraton or BuildingTypeId.PendopoAgung or BuildingTypeId.IstanaSurya)
            {
                Put(10, $"⚔ Tempa Lv.{g.World.HumanPlayer.WeaponUpgradeLevel + 1}", "+3 ATK", () => g.World.TryResearchUpgrade(g.World.HumanPlayerId, true));
                Put(11, $"🛡 Zirah Lv.{g.World.HumanPlayer.ArmorUpgradeLevel + 1}", "+2 ARM", () => g.World.TryResearchUpgrade(g.World.HumanPlayerId, false));
            }
            return;
        }

        _commandHeader.Text = Loc.T("KONTROL CEPAT", "QUICK COMMAND");
        Put(0, "👑 Pahlawan", "[F1]", () => g.CenterOnHero(), highlight: true);
        Put(1, "🏛 Pendopo", "[SPACE]", () => g.CenterOnHomeBase());
        Put(2, "⛵ Dermaga", "Cari Laut", () =>
        {
            var dock = g.World.Buildings.FirstOrDefault(x => x.Alive && x.PlayerId == g.World.HumanPlayerId && x.TypeId == BuildingTypeId.DermagaNusantara);
            if (dock != null) { g.ClearSelection(); dock.Selected = true; g.Camera.Position = dock.Position; SyncHud(true); }
        });
        Put(3, "⚔ Balai", "Latih", () =>
        {
            var bar = g.World.Buildings.FirstOrDefault(x => x.Alive && x.PlayerId == g.World.HumanPlayerId && x.TypeId is BuildingTypeId.BalaiPrajurit or BuildingTypeId.AltarLautSelatan or BuildingTypeId.KuilRangda or BuildingTypeId.BalaiRimba or BuildingTypeId.KratonSriwijaya or BuildingTypeId.LaminKutai or BuildingTypeId.BentengRempahMaluku);
            if (bar != null) { g.ClearSelection(); bar.Selected = true; g.Camera.Position = bar.Position; SyncHud(true); }
        });
    }

    private static Border MakeResourceChip(string icon, TextBlock valBlock, string hexColor, string tooltip)
    {
        valBlock.FontFamily = new FontFamily("Cascadia Mono, Consolas");
        valBlock.FontSize = 13;
        valBlock.FontWeight = FontWeight.Bold;
        valBlock.Foreground = Brush.Parse(hexColor);
        valBlock.Text = "0";

        var chip = new Border
        {
            Background = Brush.Parse("#AA221A12"),
            BorderBrush = Brush.Parse("#667C5D24"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(8, 3),
            Child = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 5,
                Children =
                {
                    new TextBlock { Text = icon, FontSize = 12, VerticalAlignment = VerticalAlignment.Center },
                    valBlock
                }
            }
        };
        ToolTip.SetTip(chip, tooltip);
        return chip;
    }

    private static Button MakeMiniToolButton(string text, Action onClick)
    {
        var b = new Button
        {
            Classes = { "teak-btn" },
            Content = text,
            Padding = new Thickness(9, 4),
            FontSize = 11.5
        };
        b.Click += (_, _) => onClick();
        return b;
    }

    private static Button MakeCompactBtn(string text, Action onClick)
    {
        var b = new Button
        {
            Classes = { "teak-btn" },
            Content = text,
            Padding = new Thickness(6, 5),
            FontSize = 11,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Center
        };
        b.Click += (_, _) => onClick();
        return b;
    }
}
