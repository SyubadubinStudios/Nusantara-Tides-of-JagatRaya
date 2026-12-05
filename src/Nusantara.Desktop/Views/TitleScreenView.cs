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
/// Full-bleed epic Title Screen grounded in Nusantara Keraton Lontar & Majapahit Gold design.
/// Features Rodin key art, asymmetric teak veil, bilingual toggle, faction crests, and Syubadubin Studios credit plaque.
/// </summary>
public sealed class TitleScreenView : UserControl
{
    public event Action? CampaignRequested;
    public event Action? SkirmishRequested;
    public event Action? MapEditorRequested;
    public event Action? CodexRequested;
    public event Action? LoadRequested;
    public event Action? CreditsRequested;
    public event Action? QuitRequested;

    private readonly Button _btnCampaign = new() { Classes = { "royal-cta" } };
    private readonly Button _btnSkirmish = new() { Classes = { "teak-btn" } };
    private readonly Button _btnEditor = new() { Classes = { "teak-btn" } };
    private readonly Button _btnCodex = new() { Classes = { "teak-btn" } };
    private readonly Button _btnLoad = new() { Classes = { "teak-btn" } };
    private readonly Button _btnCredits = new() { Classes = { "teak-btn" } };
    private readonly Button _btnQuit = new() { Classes = { "teak-btn" } };
    private readonly Button _btnLang = new() { Classes = { "teak-btn" } };

    private readonly TextBlock _taglineText = new();
    private readonly TextBlock _eyebrowText = new();
    private readonly TextBlock _creditsMain = new();
    private readonly TextBlock _creditsSub = new();

    public TitleScreenView()
    {
        BuildLayout();
        ApplyLocalization();
        Loc.LanguageChanged += _ => ApplyLocalization();
    }

    private void BuildLayout()
    {
        var root = new Grid();

        // Full-bleed Rodin Key Art backdrop
        var keyArt = ArtAssetCache.GetKeyArt();
        if (keyArt != null)
        {
            root.Children.Add(new Image
            {
                Source = keyArt,
                Stretch = Stretch.UniformToFill,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch
            });
        }

        // Deliberate asymmetric dark teak gradient veil (preserves full splendor of Nyai Roro Kidul & Jong ships on right!)
        root.Children.Add(new Border
        {
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0.5, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 0.5, RelativeUnit.Relative),
                GradientStops =
                {
                    new GradientStop(Color.Parse("#F5100C08"), 0.0),
                    new GradientStop(Color.Parse("#DF130E0A"), 0.36),
                    new GradientStop(Color.Parse("#66100C08"), 0.62),
                    new GradientStop(Color.Parse("#18100C08"), 1.0)
                }
            }
        });

        // Bottom vignette for crisp footer readability
        root.Children.Add(new Border
        {
            VerticalAlignment = VerticalAlignment.Bottom,
            Height = 120,
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0.5, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(0.5, 1, RelativeUnit.Relative),
                GradientStops =
                {
                    new GradientStop(Color.Parse("#00100C08"), 0.0),
                    new GradientStop(Color.Parse("#E6100C08"), 1.0)
                }
            }
        });

        // Main Foreground Content Grid
        var content = new Grid
        {
            Margin = new Thickness(48, 32, 48, 28),
            RowDefinitions = new RowDefinitions("Auto,*,Auto")
        };

        // TOP BAR: Eyebrow + Language Toggle Seal
        var topBar = new DockPanel();
        var eyebrowPill = new Border { Classes = { "eyebrow" } };
        _eyebrowText.FontSize = 11;
        _eyebrowText.FontWeight = FontWeight.SemiBold;
        _eyebrowText.LetterSpacing = 2.2;
        _eyebrowText.Foreground = Brush.Parse("#F7CE72");
        eyebrowPill.Child = _eyebrowText;
        DockPanel.SetDock(eyebrowPill, Dock.Left);
        topBar.Children.Add(eyebrowPill);

        _btnLang.Padding = new Thickness(14, 6);
        _btnLang.HorizontalAlignment = HorizontalAlignment.Right;
        _btnLang.Click += (_, _) => Loc.Toggle();
        DockPanel.SetDock(_btnLang, Dock.Right);
        topBar.Children.Add(_btnLang);
        Grid.SetRow(topBar, 0);
        content.Children.Add(topBar);

        // CENTER-LEFT: Monumental Title & War-Room Menu
        var leftCol = new StackPanel
        {
            Width = 445,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            Spacing = 14
        };

        var titleStack = new StackPanel { Spacing = 4 };
        titleStack.Children.Add(new TextBlock
        {
            Text = "NUSANTARA",
            FontFamily = new FontFamily("Georgia, Palatino Linotype, Times New Roman"),
            FontSize = 54,
            FontWeight = FontWeight.Bold,
            LetterSpacing = 6,
            Foreground = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
                GradientStops =
                {
                    new GradientStop(Color.Parse("#FFF2C2"), 0.0),
                    new GradientStop(Color.Parse("#E2AD42"), 0.55),
                    new GradientStop(Color.Parse("#A6721F"), 1.0)
                }
            }
        });

        titleStack.Children.Add(new TextBlock
        {
            Text = "TIDES OF JAGAT RAYA",
            FontFamily = new FontFamily("Georgia, Palatino Linotype, Times New Roman"),
            FontSize = 18,
            FontWeight = FontWeight.SemiBold,
            LetterSpacing = 5.5,
            Foreground = Brush.Parse("#24B89B")
        });

        // Engraved gold divider rule
        titleStack.Children.Add(new Border
        {
            Height = 2,
            Width = 260,
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 8, 0, 4),
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
                GradientStops =
                {
                    new GradientStop(Color.Parse("#E2AD42"), 0.0),
                    new GradientStop(Color.Parse("#00E2AD42"), 1.0)
                }
            }
        });

        _taglineText.FontSize = 13.5;
        _taglineText.LineHeight = 20;
        _taglineText.TextWrapping = TextWrapping.Wrap;
        _taglineText.Foreground = Brush.Parse("#E4D8C1");
        _taglineText.MaxWidth = 420;
        titleStack.Children.Add(_taglineText);
        leftCol.Children.Add(titleStack);

        // Double-Bezel Command Menu Panel
        var menuOuter = new Border { Classes = { "bezel-outer" }, Margin = new Thickness(0, 10, 0, 0) };
        var menuInner = new Border { Classes = { "bezel-inner" }, Padding = new Thickness(14) };
        var btnList = new StackPanel { Spacing = 8 };

        _btnCampaign.HorizontalAlignment = HorizontalAlignment.Stretch;
        _btnCampaign.Click += (_, _) => CampaignRequested?.Invoke();

        _btnSkirmish.HorizontalAlignment = HorizontalAlignment.Stretch;
        _btnSkirmish.Click += (_, _) => SkirmishRequested?.Invoke();

        _btnEditor.HorizontalAlignment = HorizontalAlignment.Stretch;
        _btnEditor.Click += (_, _) => MapEditorRequested?.Invoke();

        _btnCodex.HorizontalAlignment = HorizontalAlignment.Stretch;
        _btnCodex.Click += (_, _) => CodexRequested?.Invoke();

        _btnLoad.HorizontalAlignment = HorizontalAlignment.Stretch;
        _btnLoad.Click += (_, _) => LoadRequested?.Invoke();

        var bottomRow = new Grid { ColumnDefinitions = new ColumnDefinitions("*,8,*") };
        _btnCredits.HorizontalAlignment = HorizontalAlignment.Stretch;
        _btnCredits.HorizontalContentAlignment = HorizontalAlignment.Center;
        _btnCredits.Click += (_, _) => CreditsRequested?.Invoke();
        Grid.SetColumn(_btnCredits, 0);

        _btnQuit.HorizontalAlignment = HorizontalAlignment.Stretch;
        _btnQuit.HorizontalContentAlignment = HorizontalAlignment.Center;
        _btnQuit.Click += (_, _) => QuitRequested?.Invoke();
        Grid.SetColumn(_btnQuit, 2);

        bottomRow.Children.Add(_btnCredits);
        bottomRow.Children.Add(_btnQuit);

        btnList.Children.Add(_btnCampaign);
        btnList.Children.Add(_btnSkirmish);
        btnList.Children.Add(_btnEditor);
        btnList.Children.Add(_btnCodex);
        btnList.Children.Add(_btnLoad);
        btnList.Children.Add(bottomRow);

        menuInner.Child = btnList;
        menuOuter.Child = menuInner;
        leftCol.Children.Add(menuOuter);

        Grid.SetRow(leftCol, 1);
        content.Children.Add(leftCol);

        // BOTTOM BAR: Faction Crests + Syubadubin Studios Credit Plaque
        var footer = new DockPanel();

        // Left: Credit Plaque (explicitly required in app!)
        var creditBox = new Border
        {
            Background = Brush.Parse("#CC18120C"),
            BorderBrush = Brush.Parse("#88E2AD42"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(14, 8)
        };
        var creditStack = new StackPanel { Spacing = 2 };
        _creditsMain.FontSize = 13;
        _creditsMain.FontWeight = FontWeight.SemiBold;
        _creditsMain.Foreground = Brush.Parse("#F7CE72");
        _creditsSub.FontSize = 11;
        _creditsSub.Foreground = Brush.Parse("#B5A58B");
        creditStack.Children.Add(_creditsMain);
        creditStack.Children.Add(_creditsSub);
        creditBox.Child = creditStack;
        DockPanel.SetDock(creditBox, Dock.Left);
        footer.Children.Add(creditBox);

        // Right: All 7 Playable Faction Emblem Medallions (Core + 4 Expansions!)
        var emblemStrip = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center
        };
        FactionId[] playable =
        [
            FactionId.SuryaNusantara, FactionId.LautSelatan, FactionId.LeakRangda, FactionId.AliansiHutan,
            FactionId.Sriwijaya, FactionId.KutaiBorneo, FactionId.MalukuTimur
        ];
        foreach (var fid in playable)
        {
            var f = GameCatalog.Factions[fid];
            var badge = new Border
            {
                Width = 46,
                Height = 46,
                CornerRadius = new CornerRadius(23),
                Background = Brush.Parse("#DD19130D"),
                BorderBrush = new SolidColorBrush(Color.FromRgb(f.PrimaryColor.R, f.PrimaryColor.G, f.PrimaryColor.B)),
                BorderThickness = new Thickness(1.5),
                Padding = new Thickness(4)
            };
            ToolTip.SetTip(badge, f.Name.Current);
            var emb = ArtAssetCache.GetEmblem(f.EmblemKey);
            if (emb != null) badge.Child = new Image { Source = emb, Stretch = Stretch.Uniform };
            emblemStrip.Children.Add(badge);
        }
        DockPanel.SetDock(emblemStrip, Dock.Right);
        footer.Children.Add(emblemStrip);

        Grid.SetRow(footer, 2);
        content.Children.Add(footer);

        root.Children.Add(content);
        Content = root;
    }

    private void ApplyLocalization()
    {
        _eyebrowText.Text = Loc.T("COMPLETE EXPANSIONS EDITION  •  7 FAKSI • 11 BABAK • BLITZ.NET", "COMPLETE EXPANSIONS EDITION  •  7 FACTIONS • 11 ACTS • BLITZ.NET");
        _taglineText.Text = Loc.Tagline.Current;
        _btnCampaign.Content = Loc.T("⚔  KAMPANYE & 4 EKSPANSI (11 BABAK)", "⚔  CAMPAIGN & 4 EXPANSIONS (11 ACTS)");
        _btnSkirmish.Content = Loc.T("⛵  Skirmish, Conquest, Naval & Legends Raid", "⛵  Skirmish, Conquest, Naval & Legends Raid");
        _btnEditor.Content = Loc.T("🗺  Editor Peta Kepulauan Nusantara (EXP-04)", "🗺  Archipelago Map Editor (EXP-04)");
        _btnCodex.Content = Loc.T("📜  Ensiklopedia Nusantara (7 Faksi, 14 Hero & Pusaka)", "📜  Nusantara Codex (7 Factions, 14 Heroes & Relics)");
        bool hasSave = File.Exists(SaveLoadSystem.DefaultSavePath);
        _btnLoad.Content = hasSave
            ? Loc.T("💾  Muat Permainan Tersimpan", "💾  Continue Saved Chronicle")
            : Loc.T("💾  Muat Permainan (Belum Ada Save)", "💾  Load Chronicle (No Save Yet)");
        _btnLoad.IsEnabled = hasSave;
        _btnCredits.Content = Loc.Credits.Current;
        _btnQuit.Content = Loc.Quit.Current;
        _btnLang.Content = Loc.Current == Language.Indonesian ? "🌐 Bahasa: Indonesia → EN" : "🌐 Language: English → ID";
        _creditsMain.Text = "✦  " + Loc.CreditsLine.Current;
        _creditsSub.Text = Loc.T("Syubadubin Studios  •  Edisi Lengkap 4 Ekspansi v2.0", "Syubadubin Studios  •  Complete 4-Expansions Edition v2.0");
    }

    public void RefreshSaveState() => ApplyLocalization();
}
