using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using Nusantara.Core.Data;
using Nusantara.Core.Localization;
using Nusantara.Desktop.Services;

namespace Nusantara.Desktop.Views;

/// <summary>
/// Interactive 7-Act Nusantara Archipelago Campaign War Room.
/// Features clickable gilded pins across the archipelago paired with a Lontar mission dossier.
/// </summary>
public sealed class CampaignView : UserControl
{
    public event Action? BackRequested;
    public event Action<int, AiDifficulty>? LaunchActRequested;

    private int _selectedAct = 1;
    private AiDifficulty _difficulty = AiDifficulty.Ksatria;

    private readonly Dictionary<int, Button> _actButtons = new();
    private readonly TextBlock _headerTitle = new();
    private readonly TextBlock _actTitle = new();
    private readonly TextBlock _actSubtitle = new();
    private readonly TextBlock _actBriefing = new();
    private readonly TextBlock _actObjective = new();
    private readonly TextBlock _heroName = new();
    private readonly TextBlock _enemyName = new();
    private readonly Image _heroPortrait = new() { Width = 78, Height = 78, Stretch = Stretch.UniformToFill };
    private readonly Image _enemyEmblem = new() { Width = 54, Height = 54, Stretch = Stretch.Uniform };
    private readonly Button _btnLaunch = new() { Classes = { "royal-cta" } };
    private readonly Button _btnBack = new() { Classes = { "teak-btn" } };
    private readonly ComboBox _diffCombo = new() { Width = 170 };

    public CampaignView()
    {
        BuildLayout();
        SelectAct(1);
        Loc.LanguageChanged += _ => RefreshText();
    }

    private void BuildLayout()
    {
        var root = new Grid
        {
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                GradientStops =
                {
                    new GradientStop(Color.Parse("#130E0A"), 0),
                    new GradientStop(Color.Parse("#0B161B"), 0.55),
                    new GradientStop(Color.Parse("#150E16"), 1)
                }
            },
            RowDefinitions = new RowDefinitions("Auto,*")
        };

        // Header Bar
        var header = new Border
        {
            Background = Brush.Parse("#DD17110B"),
            BorderBrush = Brush.Parse("#77E2AD42"),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(28, 16)
        };
        var headerDock = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        _btnBack.Click += (_, _) => BackRequested?.Invoke();
        Grid.SetColumn(_btnBack, 0);
        headerDock.Children.Add(_btnBack);

        _headerTitle.FontFamily = new FontFamily("Georgia, Palatino Linotype, Times New Roman");
        _headerTitle.FontSize = 24;
        _headerTitle.FontWeight = FontWeight.Bold;
        _headerTitle.LetterSpacing = 3;
        _headerTitle.Foreground = Brush.Parse("#F7CE72");
        _headerTitle.Margin = new Thickness(22, 0, 0, 0);
        _headerTitle.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(_headerTitle, 1);
        headerDock.Children.Add(_headerTitle);

        var studioNote = new TextBlock
        {
            Text = "✦  Ariana Mischa Fadhila — Syubadubin Studios",
            FontSize = 12,
            Foreground = Brush.Parse("#D6B678"),
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(studioNote, 2);
        headerDock.Children.Add(studioNote);
        header.Child = headerDock;
        Grid.SetRow(header, 0);
        root.Children.Add(header);

        // Main Split: Left Archipelago Cartography Map, Right Lontar Dossier
        var body = new Grid
        {
            Margin = new Thickness(24, 18, 24, 22),
            ColumnDefinitions = new ColumnDefinitions("1.65*,18,1*")
        };

        // LEFT: Hand-Painted Rodin Cartographic Archipelago War Map (1536x1024 -> 900x600 coordinate space!)
        var mapOuter = new Border { Classes = { "bezel-outer" } };
        var mapInner = new Border
        {
            Classes = { "bezel-inner" },
            Padding = new Thickness(0),
            ClipToBounds = true,
            Background = Brush.Parse("#08151D")
        };

        const double mapW = 900.0;
        const double mapH = 600.0;
        var mapGrid = new Grid();
        var canvas = new Canvas { Width = mapW, Height = mapH };

        // Base Rodin-Painted Indonesian Archipelago Cartography Artwork!
        var paintedMap = ArtAssetCache.GetCampaignMap();
        if (paintedMap != null)
        {
            var mapImg = new Image
            {
                Source = paintedMap,
                Width = mapW,
                Height = mapH,
                Stretch = Stretch.Fill
            };
            Canvas.SetLeft(mapImg, 0);
            Canvas.SetTop(mapImg, 0);
            canvas.Children.Add(mapImg);
        }

        // Core Campaign Sea Route (Acts I -> VII): shadow line + glowing gilded dashed route
        var coreActs = GameCatalog.CampaignActs.Where(a => a.ActNumber <= 7).OrderBy(a => a.ActNumber).ToList();
        var routeShadow = new Polyline
        {
            Stroke = Brush.Parse("#AA0A0806"),
            StrokeThickness = 4.5,
            StrokeDashArray = [6, 5]
        };
        var routeGold = new Polyline
        {
            Stroke = Brush.Parse("#DDF7CE72"),
            StrokeThickness = 2.4,
            StrokeDashArray = [6, 5]
        };
        foreach (var act in coreActs)
        {
            var pt = new Point(act.MapXPercent * mapW, act.MapYPercent * mapH);
            routeShadow.Points.Add(pt);
            routeGold.Points.Add(pt);
        }
        canvas.Children.Add(routeShadow);
        canvas.Children.Add(routeGold);

        // Expansion Maritime Route (Acts VIII -> XI): luminous emerald-jade dashed path!
        var expActs = GameCatalog.CampaignActs.Where(a => a.ActNumber >= 8).OrderBy(a => a.ActNumber).ToList();
        var expRoute = new Polyline
        {
            Stroke = Brush.Parse("#BB42F5D4"),
            StrokeThickness = 2.2,
            StrokeDashArray = [4, 5]
        };
        foreach (var act in expActs)
            expRoute.Points.Add(new Point(act.MapXPercent * mapW, act.MapYPercent * mapH));
        canvas.Children.Add(expRoute);

        // Clickable Ornate Embossed Act Medallion Pins (7 Core Acts + 4 Expansion Acts!)
        foreach (var act in GameCatalog.CampaignActs)
        {
            bool isExp = act.ActNumber >= 8;
            double cx = act.MapXPercent * mapW;
            double cy = act.MapYPercent * mapH;
            double sz = act.HasWorldBoss ? 48 : isExp ? 42 : 38;

            // Radiant outer glow ring beneath the medallion
            var glowRing = new Ellipse
            {
                Width = sz + 14,
                Height = sz + 14,
                Fill = new RadialGradientBrush
                {
                    GradientStops =
                    {
                        new GradientStop(Color.Parse(act.HasWorldBoss ? "#99C95CFF" : isExp ? "#8824E8C4" : "#88F7CE72"), 0),
                        new GradientStop(Color.Parse("#00000000"), 1)
                    }
                },
                IsHitTestVisible = false
            };
            Canvas.SetLeft(glowRing, cx - glowRing.Width * 0.5);
            Canvas.SetTop(glowRing, cy - glowRing.Height * 0.5);
            canvas.Children.Add(glowRing);

            var pin = new Button
            {
                Width = sz,
                Height = sz,
                CornerRadius = new CornerRadius(sz * 0.5),
                Padding = new Thickness(0),
                HorizontalContentAlignment = HorizontalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center,
                Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand),
                Content = new TextBlock
                {
                    Text = isExp ? $"E{act.ActNumber - 7}" : act.HasWorldBoss ? "★" : ToRoman(act.ActNumber),
                    FontFamily = new FontFamily("Georgia"),
                    FontWeight = FontWeight.Bold,
                    FontSize = act.HasWorldBoss && !isExp ? 20 : 13,
                    Foreground = Brush.Parse("#FFF6DC")
                }
            };
            int actNum = act.ActNumber;
            pin.Click += (_, _) => SelectAct(actNum);
            Canvas.SetLeft(pin, cx - sz * 0.5);
            Canvas.SetTop(pin, cy - sz * 0.5);
            canvas.Children.Add(pin);
            _actButtons[actNum] = pin;

            string pinTag = act.ActNumber switch
            {
                1 => "I • MAJAPAHIT",
                2 => "II • SELAT MALAKA",
                3 => "III • LAUT SELATAN",
                4 => "IV • BALI",
                5 => "V • SULAWESI",
                6 => "VI • BROMO",
                7 => "★ BATARA KALA",
                8 => "E1 • SRIWIJAYA",
                9 => "E2 • BORNEO",
                10 => "E3 • MALUKU",
                11 => "E4 • DANAU TOBA",
                _ => $"Act {ToRoman(act.ActNumber)}"
            };
            var tagPill = new Border
            {
                Background = Brush.Parse("#D8110C08"),
                BorderBrush = Brush.Parse(isExp ? "#9924D8B4" : act.HasWorldBoss ? "#AACB6BFF" : "#99E2AD42"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(6, 2),
                IsHitTestVisible = false,
                Child = new TextBlock
                {
                    Text = pinTag,
                    FontFamily = new FontFamily("Georgia"),
                    FontSize = 10,
                    FontWeight = FontWeight.Bold,
                    Foreground = isExp ? Brush.Parse("#7CF7DE") : act.HasWorldBoss ? Brush.Parse("#E3A4FF") : Brush.Parse("#FFE6A8")
                }
            };
            Canvas.SetLeft(tagPill, cx - Math.Max(34, pinTag.Length * 3.4));
            Canvas.SetTop(tagPill, cy + sz * 0.5 + 3);
            canvas.Children.Add(tagPill);
        }

        var viewbox = new Viewbox { Child = canvas, Stretch = Stretch.Uniform };
        mapGrid.Children.Add(viewbox);

        // Cartographic compass banner badge at bottom center
        var mapTitlePill = new Border
        {
            Background = Brush.Parse("#CC120D08"),
            BorderBrush = Brush.Parse("#88E2AD42"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(16, 4),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 0, 10),
            Child = new TextBlock
            {
                Text = "✦  PETA PERANG KEPULAUAN NUSANTARA  •  11 BABAK KAMPANYE  ✦",
                FontFamily = new FontFamily("Georgia"),
                FontSize = 11,
                LetterSpacing = 2,
                FontWeight = FontWeight.Bold,
                Foreground = Brush.Parse("#F7CE72")
            }
        };
        mapGrid.Children.Add(mapTitlePill);

        mapInner.Child = mapGrid;
        mapOuter.Child = mapInner;
        Grid.SetColumn(mapOuter, 0);
        body.Children.Add(mapOuter);

        // RIGHT: Royal Mission Dossier
        var dossierOuter = new Border { Classes = { "bezel-outer" } };
        var dossierInner = new Border { Classes = { "bezel-inner" }, Padding = new Thickness(22) };
        var dossierGrid = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,*,Auto,Auto") };

        // Act Heading
        var headStack = new StackPanel { Spacing = 4 };
        _actTitle.FontFamily = new FontFamily("Georgia, Palatino Linotype, Times New Roman");
        _actTitle.FontSize = 22;
        _actTitle.FontWeight = FontWeight.Bold;
        _actTitle.Foreground = Brush.Parse("#F7CE72");
        _actTitle.TextWrapping = TextWrapping.Wrap;

        _actSubtitle.FontSize = 13.5;
        _actSubtitle.FontWeight = FontWeight.SemiBold;
        _actSubtitle.Foreground = Brush.Parse("#24B89B");
        headStack.Children.Add(_actTitle);
        headStack.Children.Add(_actSubtitle);
        Grid.SetRow(headStack, 0);
        dossierGrid.Children.Add(headStack);

        // Hero vs Enemy Matchup Banner
        var vsBorder = new Border
        {
            Margin = new Thickness(0, 14, 0, 14),
            Padding = new Thickness(12),
            Background = Brush.Parse("#CC130E0A"),
            BorderBrush = Brush.Parse("#667C5D24"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8)
        };
        var vsGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };

        var heroFrame = new Border
        {
            CornerRadius = new CornerRadius(8),
            BorderBrush = Brush.Parse("#E2AD42"),
            BorderThickness = new Thickness(2),
            ClipToBounds = true,
            Child = _heroPortrait
        };
        Grid.SetColumn(heroFrame, 0);
        vsGrid.Children.Add(heroFrame);

        var vsMid = new StackPanel { Margin = new Thickness(12, 0), VerticalAlignment = VerticalAlignment.Center, Spacing = 4 };
        _heroName.FontSize = 13.5;
        _heroName.FontWeight = FontWeight.Bold;
        _heroName.TextWrapping = TextWrapping.Wrap;
        _heroName.Foreground = Brush.Parse("#F0E6D2");
        _enemyName.FontSize = 12;
        _enemyName.TextWrapping = TextWrapping.Wrap;
        _enemyName.Foreground = Brush.Parse("#E48472");
        vsMid.Children.Add(_heroName);
        vsMid.Children.Add(_enemyName);
        Grid.SetColumn(vsMid, 1);
        vsGrid.Children.Add(vsMid);

        Grid.SetColumn(_enemyEmblem, 2);
        vsGrid.Children.Add(_enemyEmblem);
        vsBorder.Child = vsGrid;
        Grid.SetRow(vsBorder, 1);
        dossierGrid.Children.Add(vsBorder);

        // Lore Briefing + Objectives
        var loreScroll = new ScrollViewer();
        var loreStack = new StackPanel { Spacing = 14 };
        _actBriefing.FontSize = 13.5;
        _actBriefing.LineHeight = 21;
        _actBriefing.TextWrapping = TextWrapping.Wrap;
        _actBriefing.Foreground = Brush.Parse("#E4D8C1");
        loreStack.Children.Add(_actBriefing);

        var objBox = new Border
        {
            Background = Brush.Parse("#AA221911"),
            BorderBrush = Brush.Parse("#8824B89B"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(7),
            Padding = new Thickness(12)
        };
        _actObjective.FontSize = 13;
        _actObjective.FontWeight = FontWeight.SemiBold;
        _actObjective.TextWrapping = TextWrapping.Wrap;
        _actObjective.Foreground = Brush.Parse("#9FF2DF");
        objBox.Child = _actObjective;
        loreStack.Children.Add(objBox);
        loreScroll.Content = loreStack;
        Grid.SetRow(loreScroll, 2);
        dossierGrid.Children.Add(loreScroll);

        // Difficulty Row
        var diffRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, Margin = new Thickness(0, 14, 0, 12), VerticalAlignment = VerticalAlignment.Center };
        diffRow.Children.Add(new TextBlock { Text = "Tingkat Kesulitan / AI:", VerticalAlignment = VerticalAlignment.Center, Foreground = Brush.Parse("#B5A58B"), FontSize = 12.5 });
        _diffCombo.ItemsSource = new[] { "Muda (Easy)", "Ksatria (Normal)", "Senopati (Hard)", "Mahapatih (Brutal)" };
        _diffCombo.SelectedIndex = 1;
        _diffCombo.SelectionChanged += (_, _) => _difficulty = (AiDifficulty)Math.Max(0, _diffCombo.SelectedIndex);
        diffRow.Children.Add(_diffCombo);
        Grid.SetRow(diffRow, 3);
        dossierGrid.Children.Add(diffRow);

        // Launch Button
        _btnLaunch.HorizontalAlignment = HorizontalAlignment.Stretch;
        _btnLaunch.Click += (_, _) => LaunchActRequested?.Invoke(_selectedAct, _difficulty);
        Grid.SetRow(_btnLaunch, 4);
        dossierGrid.Children.Add(_btnLaunch);

        dossierInner.Child = dossierGrid;
        dossierOuter.Child = dossierInner;
        Grid.SetColumn(dossierOuter, 2);
        body.Children.Add(dossierOuter);

        Grid.SetRow(body, 1);
        root.Children.Add(body);
        Content = root;
    }

    public void SelectAct(int actNumber)
    {
        _selectedAct = Math.Clamp(actNumber, 1, GameCatalog.CampaignActs.Count);
        foreach (var kv in _actButtons)
        {
            bool active = kv.Key == _selectedAct;
            bool isExp = kv.Key >= 8;
            bool isBoss = kv.Key is 7 or 9 or 11;
            kv.Value.Background = active
                ? Brush.Parse(isExp ? "#1E8F78" : isBoss ? "#9D42FF" : "#C9412E")
                : Brush.Parse(isExp ? "#124247" : isBoss ? "#5A2185" : "#2B2014");
            kv.Value.BorderBrush = active ? Brush.Parse("#FFF2B8") : Brush.Parse(isExp ? "#24B89B" : "#E2AD42");
            kv.Value.BorderThickness = new Thickness(active ? 3 : 1.5);
        }
        RefreshText();
    }

    private void RefreshText()
    {
        var act = GameCatalog.CampaignActs[_selectedAct - 1];
        _headerTitle.Text = Loc.Campaign.Current.ToUpperInvariant();
        _btnBack.Content = "←  " + Loc.Back.Current;
        _actTitle.Text = act.Title.Current;
        _actSubtitle.Text = act.Subtitle.Current;
        _actBriefing.Text = act.Briefing.Current;
        _actObjective.Text = Loc.T("Sasaran: ", "Objective: ") + act.ObjectiveSummary.Current;

        var heroDef = GameCatalog.Units[act.PlayerHero];
        var enemyDef = GameCatalog.Factions[act.EnemyFaction];
        _heroName.Text = Loc.T("Pahlawan: ", "Hero: ") + heroDef.Name.Current;
        _enemyName.Text = Loc.T("Lawan: ", "Opponent: ") + enemyDef.Name.Current + (act.HasWorldBoss ? " + BATARA KALA" : "");
        _heroPortrait.Source = ArtAssetCache.GetPortrait(heroDef.PortraitKey);
        _enemyEmblem.Source = ArtAssetCache.GetEmblem(enemyDef.EmblemKey);
        _btnLaunch.Content = $"⚔  {Loc.PlayAct.Current} {ToRoman(act.ActNumber)}";
    }

    private static string ToRoman(int n) => n switch
    {
        1 => "I", 2 => "II", 3 => "III", 4 => "IV", 5 => "V", 6 => "VI", 7 => "VII",
        8 => "VIII", 9 => "IX", 10 => "X", 11 => "XI", _ => n.ToString()
    };
}
