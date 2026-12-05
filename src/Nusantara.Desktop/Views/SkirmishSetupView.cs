using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Nusantara.Core.Data;
using Nusantara.Core.Localization;
using Nusantara.Core.Simulation;
using Nusantara.Desktop.Services;

namespace Nusantara.Desktop.Views;

/// <summary>
/// Custom Skirmish, Conquest, Mythology War, Naval Empire, Survival & Co-op Battle Configuration screen.
/// </summary>
public sealed class SkirmishSetupView : UserControl
{
    public event Action? BackRequested;
    public event Action<MatchConfig>? LaunchBattleRequested;

    private FactionId _playerFaction = FactionId.SuryaNusantara;
    private FactionId _enemyFaction = FactionId.LautSelatan;
    private GameMode _mode = GameMode.Conquest;
    private MapTheme _theme = MapTheme.JawaMajapahit;
    private AiDifficulty _difficulty = AiDifficulty.Ksatria;
    private bool _spawnWorldBoss;

    private readonly Dictionary<FactionId, Button> _playerFacBtns = new();
    private readonly TextBlock _headerTitle = new();
    private readonly TextBlock _facName = new();
    private readonly TextBlock _facDesc = new();
    private readonly TextBlock _facTrait = new();
    private readonly Image _heroPortrait = new() { Width = 86, Height = 86, Stretch = Stretch.UniformToFill };
    private readonly ComboBox _modeBox = new();
    private readonly ComboBox _enemyBox = new();
    private readonly ComboBox _themeBox = new();
    private readonly ComboBox _diffBox = new();
    private readonly CheckBox _bossCheck = new();
    private readonly Button _btnBack = new() { Classes = { "teak-btn" } };
    private readonly Button _btnLaunch = new() { Classes = { "royal-cta" } };

    public SkirmishSetupView()
    {
        BuildLayout();
        SelectPlayerFaction(FactionId.SuryaNusantara);
        Loc.LanguageChanged += _ => RefreshText();
    }

    private void BuildLayout()
    {
        var root = new Grid
        {
            Background = Brush.Parse("#110D09"),
            RowDefinitions = new RowDefinitions("Auto,*")
        };

        var header = new Border
        {
            Background = Brush.Parse("#DD17110B"),
            BorderBrush = Brush.Parse("#77E2AD42"),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(28, 16)
        };
        var hd = new DockPanel();
        _btnBack.Click += (_, _) => BackRequested?.Invoke();
        DockPanel.SetDock(_btnBack, Dock.Left);
        hd.Children.Add(_btnBack);
        _headerTitle.FontFamily = new FontFamily("Georgia, Palatino Linotype, Times New Roman");
        _headerTitle.FontSize = 24;
        _headerTitle.FontWeight = FontWeight.Bold;
        _headerTitle.LetterSpacing = 3;
        _headerTitle.Foreground = Brush.Parse("#F7CE72");
        _headerTitle.Margin = new Thickness(22, 0, 0, 0);
        _headerTitle.VerticalAlignment = VerticalAlignment.Center;
        hd.Children.Add(_headerTitle);
        header.Child = hd;
        Grid.SetRow(header, 0);
        root.Children.Add(header);

        var body = new Grid
        {
            Margin = new Thickness(32, 24, 32, 28),
            ColumnDefinitions = new ColumnDefinitions("1.2*,24,1*")
        };

        // LEFT: Playable Faction Selector Cards (4 Factions with Rodin Emblems!)
        var leftStack = new StackPanel { Spacing = 14 };
        leftStack.Children.Add(new TextBlock
        {
            Text = "PILIH FAKSI NUSANTARA  /  CHOOSE YOUR FACTION",
            FontSize = 12,
            LetterSpacing = 2,
            FontWeight = FontWeight.Bold,
            Foreground = Brush.Parse("#E2AD42")
        });

        var facGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,10,*"),
            RowDefinitions = new RowDefinitions("Auto,8,Auto,8,Auto,8,Auto")
        };

        FactionId[] playables =
        [
            FactionId.SuryaNusantara, FactionId.LautSelatan, FactionId.LeakRangda, FactionId.AliansiHutan,
            FactionId.Sriwijaya, FactionId.KutaiBorneo, FactionId.MalukuTimur
        ];
        for (int i = 0; i < playables.Length; i++)
        {
            var fid = playables[i];
            var f = GameCatalog.Factions[fid];
            var card = new Button
            {
                Classes = { "teak-btn" },
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Padding = new Thickness(10, 8)
            };

            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
            var emb = ArtAssetCache.GetEmblem(f.EmblemKey);
            if (emb != null) row.Children.Add(new Image { Source = emb, Width = 42, Height = 42, Stretch = Stretch.Uniform });

            var txt = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 1 };
            txt.Children.Add(new TextBlock
            {
                Text = f.Name.Id,
                FontFamily = new FontFamily("Georgia"),
                FontSize = 13.5,
                FontWeight = FontWeight.Bold,
                Foreground = Brush.Parse("#F0E6D2")
            });
            txt.Children.Add(new TextBlock
            {
                Text = f.Alliance.Id,
                FontSize = 10.5,
                Foreground = new SolidColorBrush(Color.FromRgb(f.PrimaryColor.R, f.PrimaryColor.G, f.PrimaryColor.B))
            });
            row.Children.Add(txt);
            card.Content = row;

            card.Click += (_, _) => SelectPlayerFaction(fid);
            Grid.SetColumn(card, (i % 2) * 2);
            Grid.SetRow(card, (i / 2) * 2);
            facGrid.Children.Add(card);
            _playerFacBtns[fid] = card;
        }
        leftStack.Children.Add(facGrid);

        // Selected Faction Detail Box
        var detailOuter = new Border { Classes = { "bezel-outer" } };
        var detailInner = new Border { Classes = { "bezel-inner" }, Padding = new Thickness(18) };
        var detailGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,16,*") };

        var pFrame = new Border
        {
            CornerRadius = new CornerRadius(10),
            BorderBrush = Brush.Parse("#E2AD42"),
            BorderThickness = new Thickness(2),
            ClipToBounds = true,
            VerticalAlignment = VerticalAlignment.Top,
            Child = _heroPortrait
        };
        Grid.SetColumn(pFrame, 0);
        detailGrid.Children.Add(pFrame);

        var dText = new StackPanel { Spacing = 6 };
        _facName.FontFamily = new FontFamily("Georgia");
        _facName.FontSize = 19;
        _facName.FontWeight = FontWeight.Bold;
        _facName.Foreground = Brush.Parse("#F7CE72");
        _facDesc.FontSize = 13;
        _facDesc.LineHeight = 19;
        _facDesc.TextWrapping = TextWrapping.Wrap;
        _facDesc.Foreground = Brush.Parse("#E4D8C1");
        _facTrait.FontSize = 12.5;
        _facTrait.FontWeight = FontWeight.SemiBold;
        _facTrait.TextWrapping = TextWrapping.Wrap;
        _facTrait.Foreground = Brush.Parse("#24B89B");
        dText.Children.Add(_facName);
        dText.Children.Add(_facDesc);
        dText.Children.Add(_facTrait);
        Grid.SetColumn(dText, 2);
        detailGrid.Children.Add(dText);

        detailInner.Child = detailGrid;
        detailOuter.Child = detailInner;
        leftStack.Children.Add(detailOuter);

        Grid.SetColumn(leftStack, 0);
        body.Children.Add(leftStack);

        // RIGHT: Battle Mode, Archipelago Map, Opponent & Launch
        var cfgOuter = new Border { Classes = { "bezel-outer" } };
        var cfgInner = new Border { Classes = { "bezel-inner" }, Padding = new Thickness(22) };
        var cfgStack = new StackPanel { Spacing = 14 };

        cfgStack.Children.Add(new TextBlock
        {
            Text = "ATUR MEDAN PERANG  /  BATTLE CONFIGURATION",
            FontSize = 12,
            LetterSpacing = 2,
            FontWeight = FontWeight.Bold,
            Foreground = Brush.Parse("#E2AD42")
        });

        _modeBox.HorizontalAlignment = HorizontalAlignment.Stretch;
        _modeBox.ItemsSource = new[]
        {
            "Conquest — Kuasai Candi Wilayah",
            "Mythology War — Perang 4 Faksi & Bos Dunia",
            "Naval Empire — Supremasi Armada Laut",
            "Survival — Bertahan dari Legiun Kegelapan",
            "Co-op Campaign — Aliansi Panglima Sekutu",
            "Legends Raid (EXP-04) — Trio Legenda vs Batara Kala & Naga Erau!"
        };
        _modeBox.SelectedIndex = 0;
        _modeBox.SelectionChanged += (_, _) => _mode = _modeBox.SelectedIndex switch
        {
            0 => GameMode.Conquest,
            1 => GameMode.MythologyWar,
            2 => GameMode.NavalEmpire,
            3 => GameMode.Survival,
            4 => GameMode.CoopCampaign,
            _ => GameMode.LegendsRaid
        };
        cfgStack.Children.Add(Labeled("Mode Permainan / Game Mode", _modeBox));

        _enemyBox.HorizontalAlignment = HorizontalAlignment.Stretch;
        _enemyBox.ItemsSource = new[]
        {
            "Kerajaan Laut Selatan (Nyai Roro Kidul)",
            "Pasukan Leak & Rangda (Bali Kegelapan)",
            "Kerajaan Surya Nusantara (Majapahit Baru)",
            "Aliansi Hutan Nusantara (Dayak & Baduy)",
            "Kemaharajaan Sriwijaya (EXP-01)",
            "Kerajaan Kutai & Borneo (EXP-02)",
            "Kesultanan Maluku & Timur (EXP-03)"
        };
        _enemyBox.SelectedIndex = 0;
        _enemyBox.SelectionChanged += (_, _) => _enemyFaction = _enemyBox.SelectedIndex switch
        {
            0 => FactionId.LautSelatan,
            1 => FactionId.LeakRangda,
            2 => FactionId.SuryaNusantara,
            3 => FactionId.AliansiHutan,
            4 => FactionId.Sriwijaya,
            5 => FactionId.KutaiBorneo,
            _ => FactionId.MalukuTimur
        };
        cfgStack.Children.Add(Labeled("Faksi Lawan Utama / Primary Enemy", _enemyBox));

        _themeBox.HorizontalAlignment = HorizontalAlignment.Stretch;
        _themeBox.ItemsSource = new[]
        {
            "Jawa & Majapahit Baru (Terraced Sawah)",
            "Selat Malaka — Jalur Rempah (Naval Straits)",
            "Pantai Laut Selatan — Parangtritis",
            "Pulau Dewata — Bali Kuno",
            "Raja Ampat & Rimba Kalimantan",
            "Kaldera Gunung Bromo — Gerbang Roh",
            "Singgasana Retakan Jagat Raya",
            "Sungai Musi & Palembang (EXP-01 Sriwijaya)",
            "Sungai Mahakam & Borneo (EXP-02 Kutai)",
            "Kepulauan Maluku & Laut Banda (EXP-03)",
            "Kaldera Danau Toba & Samosir (EXP-04 Legends)"
        };
        _themeBox.SelectedIndex = 0;
        _themeBox.SelectionChanged += (_, _) => _theme = (MapTheme)Math.Max(0, _themeBox.SelectedIndex);
        cfgStack.Children.Add(Labeled("Wilayah Kepulauan / Archipelago Region", _themeBox));

        _diffBox.HorizontalAlignment = HorizontalAlignment.Stretch;
        _diffBox.ItemsSource = new[] { "Muda (Easy)", "Ksatria (Normal)", "Senopati (Hard)", "Mahapatih (Brutal)" };
        _diffBox.SelectedIndex = 1;
        _diffBox.SelectionChanged += (_, _) => _difficulty = (AiDifficulty)Math.Max(0, _diffBox.SelectedIndex);
        cfgStack.Children.Add(Labeled("Kecerdasan AI / AI Commander", _diffBox));

        _bossCheck.Content = "Bangkitkan Bos Dunia Batara Kala (World Boss)";
        _bossCheck.Foreground = Brush.Parse("#D99BFF");
        _bossCheck.IsCheckedChanged += (_, _) => _spawnWorldBoss = _bossCheck.IsChecked == true;
        cfgStack.Children.Add(_bossCheck);

        _btnLaunch.HorizontalAlignment = HorizontalAlignment.Stretch;
        _btnLaunch.Margin = new Thickness(0, 14, 0, 0);
        _btnLaunch.Click += (_, _) => LaunchCustomBattle();
        cfgStack.Children.Add(_btnLaunch);

        cfgInner.Child = cfgStack;
        cfgOuter.Child = cfgInner;
        Grid.SetColumn(cfgOuter, 2);
        body.Children.Add(cfgOuter);

        Grid.SetRow(body, 1);
        root.Children.Add(body);
        Content = root;
        RefreshText();
    }

    private static StackPanel Labeled(string label, Control ctrl)
    {
        var sp = new StackPanel { Spacing = 5 };
        sp.Children.Add(new TextBlock { Text = label, FontSize = 12, Foreground = Brush.Parse("#B5A58B") });
        sp.Children.Add(ctrl);
        return sp;
    }

    private void SelectPlayerFaction(FactionId fid)
    {
        _playerFaction = fid;
        foreach (var kv in _playerFacBtns)
        {
            bool active = kv.Key == fid;
            kv.Value.BorderBrush = active ? Brush.Parse("#F7CE72") : Brush.Parse("#887C5D24");
            kv.Value.BorderThickness = new Thickness(active ? 2 : 1);
            kv.Value.Background = active ? Brush.Parse("#FF332517") : Brush.Parse("#CC221912");
        }
        RefreshText();
    }

    private void RefreshText()
    {
        _headerTitle.Text = Loc.Skirmish.Current.ToUpperInvariant();
        _btnBack.Content = "←  " + Loc.Back.Current;
        _btnLaunch.Content = "⚔  " + Loc.LaunchBattle.Current;

        var f = GameCatalog.Factions[_playerFaction];
        _facName.Text = f.Name.Current;
        _facDesc.Text = f.Description.Current;
        _facTrait.Text = "✦ " + f.Trait.Current;
        var hero = GameCatalog.Units[f.StartingHero];
        _heroPortrait.Source = ArtAssetCache.GetPortrait(hero.PortraitKey);
    }

    private void LaunchCustomBattle()
    {
        var cfg = new MatchConfig
        {
            Mode = _mode,
            MapTheme = _theme,
            PlayerFaction = _playerFaction,
            EnemyFaction = _enemyFaction,
            SecondEnemyFaction = _mode is GameMode.MythologyWar or GameMode.LegendsRaid ? FactionId.LeakRangda : null,
            AllyFaction = _mode is GameMode.CoopCampaign or GameMode.LegendsRaid ? FactionId.AliansiHutan : null,
            Difficulty = _difficulty,
            MapSize = _mode is GameMode.NavalEmpire or GameMode.LegendsRaid ? 112 : 96,
            Seed = Environment.TickCount & 0x7FFF,
            SpawnWorldBoss = _spawnWorldBoss || _mode is GameMode.MythologyWar or GameMode.LegendsRaid,
            TargetShrinesToWin = 3
        };
        LaunchBattleRequested?.Invoke(cfg);
    }
}
