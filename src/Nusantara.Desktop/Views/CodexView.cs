using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Nusantara.Core.Data;
using Nusantara.Core.Localization;
using Nusantara.Desktop.Services;

namespace Nusantara.Desktop.Views;

/// <summary>
/// Interactive Nusantara Encyclopedia showcasing Factions, Heroes & World Boss,
/// Units & Warships, Sacred Artifact Pusaka, and Future Expansions.
/// </summary>
public sealed class CodexView : UserControl
{
    public event Action? BackRequested;

    private readonly TextBlock _title = new();
    private readonly Button _btnBack = new() { Classes = { "teak-btn" } };
    private readonly StackPanel _contentHost = new() { Spacing = 14 };
    private int _activeTab;

    public CodexView()
    {
        BuildLayout();
        ShowTab(0);
        Loc.LanguageChanged += _ => ShowTab(_activeTab);
    }

    private void BuildLayout()
    {
        var root = new Grid
        {
            Background = Brush.Parse("#110D09"),
            RowDefinitions = new RowDefinitions("Auto,Auto,*")
        };

        // Header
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
        _title.FontFamily = new FontFamily("Georgia, Palatino Linotype, Times New Roman");
        _title.FontSize = 24;
        _title.FontWeight = FontWeight.Bold;
        _title.LetterSpacing = 3;
        _title.Foreground = Brush.Parse("#F7CE72");
        _title.Margin = new Thickness(22, 0, 0, 0);
        _title.VerticalAlignment = VerticalAlignment.Center;
        hd.Children.Add(_title);
        header.Child = hd;
        Grid.SetRow(header, 0);
        root.Children.Add(header);

        // Tab Bar
        var tabBar = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10,
            Margin = new Thickness(28, 16, 28, 6)
        };
        string[] tabLabels =
        [
            "Faksi Nusantara",
            "Pahlawan & Batara Kala",
            "Pasukan & Armada Laut",
            "Artefak Pusaka",
            "Ekspansi Masa Depan"
        ];
        for (int i = 0; i < tabLabels.Length; i++)
        {
            int idx = i;
            var btn = new Button
            {
                Classes = { "teak-btn" },
                Content = tabLabels[i],
                Padding = new Thickness(16, 8)
            };
            btn.Click += (_, _) => ShowTab(idx);
            tabBar.Children.Add(btn);
        }
        Grid.SetRow(tabBar, 1);
        root.Children.Add(tabBar);

        var scroll = new ScrollViewer
        {
            Margin = new Thickness(28, 10, 28, 24),
            Content = _contentHost
        };
        Grid.SetRow(scroll, 2);
        root.Children.Add(scroll);

        Content = root;
    }

    public void ShowTab(int tab)
    {
        _activeTab = tab;
        _title.Text = Loc.Codex.Current.ToUpperInvariant();
        _btnBack.Content = "←  " + Loc.Back.Current;
        _contentHost.Children.Clear();

        switch (tab)
        {
            case 0: PopulateFactions(); break;
            case 1: PopulateHeroes(); break;
            case 2: PopulateUnits(); break;
            case 3: PopulateArtifacts(); break;
            default: PopulateExpansions(); break;
        }
    }

    private void PopulateFactions()
    {
        foreach (var f in GameCatalog.Factions.Values)
        {
            var outer = new Border { Classes = { "bezel-outer" } };
            var inner = new Border { Classes = { "bezel-inner" }, Padding = new Thickness(16) };
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,18,*") };
            var emb = ArtAssetCache.GetEmblem(f.EmblemKey);
            if (emb != null)
            {
                var img = new Image { Source = emb, Width = 78, Height = 78, Stretch = Stretch.Uniform };
                Grid.SetColumn(img, 0);
                g.Children.Add(img);
            }
            var sp = new StackPanel { Spacing = 4 };
            sp.Children.Add(new TextBlock
            {
                Text = $"{f.Name.Current}  —  {f.Alliance.Current}",
                FontFamily = new FontFamily("Georgia"),
                FontSize = 18,
                FontWeight = FontWeight.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(f.PrimaryColor.R, f.PrimaryColor.G, f.PrimaryColor.B))
            });
            sp.Children.Add(new TextBlock { Text = $"\"{f.Motto.Current}\"", FontStyle = FontStyle.Italic, FontSize = 12.5, Foreground = Brush.Parse("#B5A58B") });
            sp.Children.Add(new TextBlock { Text = f.Description.Current, FontSize = 13, TextWrapping = TextWrapping.Wrap, Foreground = Brush.Parse("#E4D8C1") });
            sp.Children.Add(new TextBlock { Text = "✦ " + f.Trait.Current, FontSize = 12.5, FontWeight = FontWeight.SemiBold, Foreground = Brush.Parse("#24B89B") });
            Grid.SetColumn(sp, 2);
            g.Children.Add(sp);
            inner.Child = g;
            outer.Child = inner;
            _contentHost.Children.Add(outer);
        }
    }

    private void PopulateHeroes()
    {
        var wrap = new WrapPanel { Orientation = Orientation.Horizontal };
        foreach (var u in GameCatalog.Units.Values.Where(u => u.Role is UnitRole.Hero or UnitRole.WorldBoss))
        {
            var card = new Border
            {
                Classes = { "bezel-outer" },
                Width = 376,
                Margin = new Thickness(0, 0, 14, 14)
            };
            var inner = new Border { Classes = { "bezel-inner" }, Padding = new Thickness(14) };
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,14,*") };
            var bmp = ArtAssetCache.GetPortrait(u.PortraitKey);
            if (bmp != null)
            {
                var frame = new Border
                {
                    Width = 84, Height = 84,
                    CornerRadius = new CornerRadius(8),
                    BorderBrush = u.Role == UnitRole.WorldBoss ? Brush.Parse("#A864FF") : Brush.Parse("#E2AD42"),
                    BorderThickness = new Thickness(2),
                    ClipToBounds = true,
                    VerticalAlignment = VerticalAlignment.Top,
                    Child = new Image { Source = bmp, Stretch = Stretch.UniformToFill }
                };
                Grid.SetColumn(frame, 0);
                g.Children.Add(frame);
            }
            var sp = new StackPanel { Spacing = 4 };
            sp.Children.Add(new TextBlock
            {
                Text = u.Name.Current,
                FontFamily = new FontFamily("Georgia"),
                FontSize = 15.5,
                FontWeight = FontWeight.Bold,
                Foreground = u.Role == UnitRole.WorldBoss ? Brush.Parse("#D78CFF") : Brush.Parse("#F7CE72")
            });
            sp.Children.Add(new TextBlock
            {
                Text = $"HP {u.MaxHp} • ATK {u.AttackDamage} • ARM {u.Armor} • {u.Domain}",
                FontFamily = new FontFamily("Cascadia Mono, Consolas"),
                FontSize = 10.5,
                TextWrapping = TextWrapping.Wrap,
                Foreground = Brush.Parse("#24B89B")
            });
            sp.Children.Add(new TextBlock { Text = u.Lore.Current, FontSize = 12, TextWrapping = TextWrapping.Wrap, Foreground = Brush.Parse("#DFD2BA") });
            if (u.HeroSkills != null)
            {
                string skillNames = string.Join("  •  ", u.HeroSkills.Select(s => $"[{s.Hotkey}] {s.Name.Current}"));
                sp.Children.Add(new TextBlock { Text = skillNames, FontSize = 11, Foreground = Brush.Parse("#F7CE72"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 0, 0) });
            }
            Grid.SetColumn(sp, 2);
            g.Children.Add(sp);
            inner.Child = g;
            card.Child = inner;
            wrap.Children.Add(card);
        }
        _contentHost.Children.Add(wrap);
    }

    private void PopulateUnits()
    {
        var wrap = new WrapPanel { Orientation = Orientation.Horizontal };
        foreach (var u in GameCatalog.Units.Values.Where(u => u.Role is not (UnitRole.Hero or UnitRole.WorldBoss)))
        {
            var card = new Border { Classes = { "bezel-outer" }, Width = 285, Margin = new Thickness(0, 0, 12, 12) };
            var inner = new Border { Classes = { "bezel-inner" }, Padding = new Thickness(12) };
            var sp = new StackPanel { Spacing = 4 };
            var top = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
            var spr = ArtAssetCache.GetSprite(u.SpriteKey);
            if (spr != null) top.Children.Add(new Image { Source = spr, Width = 44, Height = 44, Stretch = Stretch.Uniform });
            var hdr = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            hdr.Children.Add(new TextBlock { Text = u.Name.Current, FontWeight = FontWeight.Bold, FontSize = 13.5, Foreground = Brush.Parse("#F0E6D2") });
            hdr.Children.Add(new TextBlock { Text = $"{GameCatalog.Factions[u.Faction].Name.Current} • {u.Domain}", FontSize = 10.5, Foreground = Brush.Parse("#E2AD42") });
            top.Children.Add(hdr);
            sp.Children.Add(top);
            sp.Children.Add(new TextBlock
            {
                Text = $"HP {u.MaxHp} | ATK {u.AttackDamage} | RNG {u.AttackRange:0} | ARM {u.Armor}",
                FontFamily = new FontFamily("Cascadia Mono, Consolas"),
                FontSize = 11,
                Foreground = Brush.Parse("#24B89B")
            });
            sp.Children.Add(new TextBlock { Text = u.Lore.Current, FontSize = 11.5, TextWrapping = TextWrapping.Wrap, Foreground = Brush.Parse("#C9BAA0") });
            inner.Child = sp;
            card.Child = inner;
            wrap.Children.Add(card);
        }
        _contentHost.Children.Add(wrap);
    }

    private void PopulateArtifacts()
    {
        var wrap = new WrapPanel { Orientation = Orientation.Horizontal };
        foreach (var a in GameCatalog.Artifacts.Values)
        {
            var card = new Border { Classes = { "bezel-outer" }, Width = 365, Margin = new Thickness(0, 0, 14, 14) };
            var inner = new Border { Classes = { "bezel-inner" }, Padding = new Thickness(16) };
            var sp = new StackPanel { Spacing = 5 };
            sp.Children.Add(new TextBlock { Text = "✦  " + a.Name.Current, FontFamily = new FontFamily("Georgia"), FontSize = 16, FontWeight = FontWeight.Bold, Foreground = Brush.Parse("#F7CE72") });
            sp.Children.Add(new TextBlock { Text = a.Origin.Current, FontSize = 11.5, Foreground = Brush.Parse("#B5A58B") });
            sp.Children.Add(new TextBlock { Text = a.EffectSummary.Current, FontSize = 13, FontWeight = FontWeight.SemiBold, Foreground = Brush.Parse("#24B89B") });
            inner.Child = sp;
            card.Child = inner;
            wrap.Children.Add(card);
        }
        _contentHost.Children.Add(wrap);
    }

    private void PopulateExpansions()
    {
        foreach (var exp in GameCatalog.Expansions)
        {
            var card = new Border { Classes = { "bezel-outer" } };
            var inner = new Border { Classes = { "bezel-inner" }, Padding = new Thickness(18) };
            var sp = new StackPanel { Spacing = 6 };
            sp.Children.Add(new TextBlock
            {
                Text = $"{exp.Code}  •  {exp.Title.Current}  ({exp.EraTag.Current})",
                FontFamily = new FontFamily("Georgia"),
                FontSize = 17.5,
                FontWeight = FontWeight.Bold,
                Foreground = Brush.Parse("#F7CE72")
            });
            sp.Children.Add(new TextBlock { Text = exp.Summary.Current, FontSize = 13, TextWrapping = TextWrapping.Wrap, Foreground = Brush.Parse("#E4D8C1") });
            sp.Children.Add(new TextBlock { Text = "▸ " + exp.Highlights.Current, FontSize = 12, FontWeight = FontWeight.SemiBold, Foreground = Brush.Parse("#24B89B") });
            inner.Child = sp;
            card.Child = inner;
            _contentHost.Children.Add(card);
        }
    }
}
