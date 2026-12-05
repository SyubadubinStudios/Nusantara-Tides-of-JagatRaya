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
            Margin = new Thickness(28, 22, 28, 26),
            ColumnDefinitions = new ColumnDefinitions("1.35*,22,1*")
        };

        // LEFT: Cartographic Archipelago Map
        var mapOuter = new Border { Classes = { "bezel-outer" } };
        var mapInner = new Border
        {
            Classes = { "bezel-inner" },
            Padding = new Thickness(0),
            ClipToBounds = true,
            Background = new RadialGradientBrush
            {
                Center = new RelativePoint(0.5, 0.5, RelativeUnit.Relative),
                GradientStops =
                {
                    new GradientStop(Color.Parse("#143B47"), 0),
                    new GradientStop(Color.Parse("#0B202A"), 0.7),
                    new GradientStop(Color.Parse("#08131A"), 1)
                }
            }
        };

        var mapGrid = new Grid();
        // Cartographic gridlines & stylized Indonesian Archipelago silhouettes via Canvas
        var canvas = new Canvas { Width = 720, Height = 520 };
        for (int gx = 90; gx < 720; gx += 90)
            canvas.Children.Add(new Line { StartPoint = new Point(gx, 0), EndPoint = new Point(gx, 520), Stroke = Brush.Parse("#1AE2AD42"), StrokeThickness = 1 });
        for (int gy = 80; gy < 520; gy += 80)
            canvas.Children.Add(new Line { StartPoint = new Point(0, gy), EndPoint = new Point(720, gy), Stroke = Brush.Parse("#1AE2AD42"), StrokeThickness = 1 });
        AddIslandBlob(canvas, 38, 92, 130, 128, "#284B32");    // Sumatra Utara
        AddIslandBlob(canvas, 98, 178, 118, 110, "#2E5436");   // Sumatra Selatan (Sriwijaya)
        AddIslandBlob(canvas, 172, 316, 232, 58, "#38633A");   // Pulau Jawa (Majapahit)
        AddIslandBlob(canvas, 396, 354, 62, 34, "#4C6A36");    // Pulau Bali
        AddIslandBlob(canvas, 290, 118, 168, 146, "#245234");  // Kalimantan (Borneo)
        AddIslandBlob(canvas, 474, 182, 92, 116, "#2F5B3A");   // Sulawesi
        AddIslandBlob(canvas, 574, 224, 120, 92, "#3A543E");   // Maluku & Raja Ampat

        // Sea route dotted golden path connecting Acts 1 -> 7
        var route = new Polyline
        {
            Stroke = Brush.Parse("#99E2AD42"),
            StrokeThickness = 2,
            StrokeDashArray = [5, 4]
        };
        foreach (var act in GameCatalog.CampaignActs)
            route.Points.Add(new Point(act.MapXPercent * 720, act.MapYPercent * 520));
        canvas.Children.Add(route);

        // Clickable Act Medallion Pins (7 Core Acts + 4 Expansion Acts!)
        foreach (var act in GameCatalog.CampaignActs)
        {
            bool isExp = act.ActNumber >= 8;
            var pin = new Button
            {
                Width = act.HasWorldBoss ? 52 : isExp ? 46 : 42,
                Height = act.HasWorldBoss ? 52 : isExp ? 46 : 42,
                CornerRadius = new CornerRadius(26),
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
                    Foreground = Brush.Parse("#FFF4D4")
                }
            };
            int actNum = act.ActNumber;
            pin.Click += (_, _) => SelectAct(actNum);
            Canvas.SetLeft(pin, act.MapXPercent * 720 - pin.Width * 0.5);
            Canvas.SetTop(pin, act.MapYPercent * 520 - pin.Height * 0.5);
            canvas.Children.Add(pin);
            _actButtons[actNum] = pin;

            string pinTag = act.ActNumber switch
            {
                7 => "BATARA KALA",
                8 => "SRIWIJAYA",
                9 => "BORNEO",
                10 => "MALUKU",
                11 => "LEGENDS",
                _ => $"Act {ToRoman(act.ActNumber)}"
            };
            var lbl = new TextBlock
            {
                Text = pinTag,
                FontSize = 10.5,
                FontWeight = FontWeight.Bold,
                Foreground = isExp ? Brush.Parse("#6CF0D5") : act.HasWorldBoss ? Brush.Parse("#D78CFF") : Brush.Parse("#F0E6D2")
            };
            Canvas.SetLeft(lbl, act.MapXPercent * 720 - 26);
            Canvas.SetTop(lbl, act.MapYPercent * 520 + pin.Height * 0.5 + 3);
            canvas.Children.Add(lbl);
        }

        var viewbox = new Viewbox { Child = canvas, Stretch = Stretch.Uniform };
        mapGrid.Children.Add(viewbox);

        // Cartographic compass rose label
        mapGrid.Children.Add(new TextBlock
        {
            Text = "PETA KEPULAUAN NUSANTARA  •  RETAKAN JAGAT RAYA",
            FontFamily = new FontFamily("Georgia"),
            FontSize = 11,
            LetterSpacing = 2.5,
            Foreground = Brush.Parse("#99E2AD42"),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 0, 14)
        });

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

        var vsMid = new StackPanel { Margin = new Thickness(14, 0), VerticalAlignment = VerticalAlignment.Center, Spacing = 4 };
        _heroName.FontSize = 14;
        _heroName.FontWeight = FontWeight.Bold;
        _heroName.Foreground = Brush.Parse("#F0E6D2");
        _enemyName.FontSize = 12.5;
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

    private static void AddIslandBlob(Canvas canvas, double x, double y, double w, double h, string fillHex)
    {
        var el = new Ellipse
        {
            Width = w,
            Height = h,
            Fill = Brush.Parse(fillHex),
            Stroke = Brush.Parse("#66C9B07A"),
            StrokeThickness = 2
        };
        Canvas.SetLeft(el, x);
        Canvas.SetTop(el, y);
        canvas.Children.Add(el);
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
