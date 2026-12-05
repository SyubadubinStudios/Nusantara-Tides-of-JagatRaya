using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Nusantara.Core.Localization;
using Nusantara.Desktop.Services;

namespace Nusantara.Desktop.Views;

/// <summary>
/// Dedicated Royal Credits & Studio Showcase highlighting Ariana Mischa Fadhila of Syubadubin Studios.
/// </summary>
public sealed class AboutOverlay : UserControl
{
    public event Action? CloseRequested;

    public AboutOverlay()
    {
        var backdrop = new Border { Background = Brush.Parse("#CC0A0806") };

        var outer = new Border
        {
            Classes = { "bezel-outer" },
            Width = 560,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        var inner = new Border { Classes = { "bezel-inner" }, Padding = new Thickness(28) };
        var sp = new StackPanel { Spacing = 14 };

        var emb = ArtAssetCache.GetEmblem("surya_nusantara");
        if (emb != null)
            sp.Children.Add(new Image { Source = emb, Width = 86, Height = 86, HorizontalAlignment = HorizontalAlignment.Center });

        sp.Children.Add(new TextBlock
        {
            Text = "NUSANTARA: TIDES OF JAGAT RAYA",
            FontFamily = new FontFamily("Georgia, Palatino Linotype, Times New Roman"),
            FontSize = 22,
            FontWeight = FontWeight.Bold,
            LetterSpacing = 2.5,
            HorizontalAlignment = HorizontalAlignment.Center,
            Foreground = Brush.Parse("#F7CE72")
        });

        sp.Children.Add(new Border
        {
            Background = Brush.Parse("#CC231910"),
            BorderBrush = Brush.Parse("#AAE2AD42"),
            BorderThickness = new Thickness(1.5),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(18, 14),
            Child = new StackPanel
            {
                Spacing = 4,
                Children =
                {
                    new TextBlock
                    {
                        Text = "Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios",
                        FontFamily = new FontFamily("Georgia"),
                        FontSize = 15.5,
                        FontWeight = FontWeight.Bold,
                        TextAlignment = TextAlignment.Center,
                        TextWrapping = TextWrapping.Wrap,
                        Foreground = Brush.Parse("#FFF2C8")
                    },
                    new TextBlock
                    {
                        Text = "Created by Ariana Mischa Fadhila of Syubadubin Studios",
                        FontSize = 12.5,
                        TextAlignment = TextAlignment.Center,
                        Foreground = Brush.Parse("#24B89B")
                    }
                }
            }
        });

        sp.Children.Add(new TextBlock
        {
            Text = "Epic 2D Real-Time Strategy terinspirasi Warcraft II: Tides of Darkness, dibangun menggunakan .NET 10, Avalonia UI, Blitz.Net 2D Game Engine (SpriteBatch, LightingSystem, NavGrid A*, AudioMixer OpenAL), dan 2D Game Art buatan Rodin MCP (GPT Image Flare).",
            FontSize = 13,
            LineHeight = 20,
            TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Center,
            Foreground = Brush.Parse("#DFD2BA")
        });

        sp.Children.Add(new TextBlock
        {
            Text = "✦ 4 Playable Factions  •  7 Campaign Acts + Batara Kala World Boss  •  6 Game Modes\n✦ 500–1,000 Unit Spatial Engine  •  Dynamic Monsoon Naval Warfare  •  Bilingual ID / EN",
            FontFamily = new FontFamily("Cascadia Mono, Consolas"),
            FontSize = 11,
            TextAlignment = TextAlignment.Center,
            Foreground = Brush.Parse("#B5A58B")
        });

        var closeBtn = new Button
        {
            Classes = { "royal-cta" },
            Content = Loc.T("Tutup / Close", "Close"),
            Width = 180,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 6, 0, 0)
        };
        closeBtn.Click += (_, _) => CloseRequested?.Invoke();
        sp.Children.Add(closeBtn);

        inner.Child = sp;
        outer.Child = inner;
        backdrop.Child = outer;
        Content = backdrop;
    }
}
