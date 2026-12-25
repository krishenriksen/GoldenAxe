using System;
using System.Globalization;
using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace GoldenAxe;

/// <summary>Draw the restored cards in arcade coordinates at the window's resolution.</summary>
internal sealed class MenuArtwork : Control, IDisposable
{
    private readonly Bitmap m_intro, m_title, m_skull, m_figures;
    private static readonly IBrush s_gold = new SolidColorBrush(Color.Parse("#ffdc50"));
    private static readonly IBrush s_ink = new SolidColorBrush(Color.Parse("#ffe8b6"));
    private static readonly string[] s_levels = ["EASY", "ARCADE", "HARD"];
    private readonly HeroSelection.Figure[] m_order = new HeroSelection.Figure[3];
    private Campaign.Card m_card;
    private double m_subtitle, m_brightness;
    private int m_difficulty;

    public MenuArtwork()
    {
        IsHitTestVisible = IsVisible = false;
        static Bitmap Load(string file)
        {
            var path = Path.Combine(ArcadeData.AssetDirectory, "Art", file);
            return File.Exists(path) ? new Bitmap(path) : null;
        }
        m_intro = Load("intro.jpg");
        m_title = Load("title.jpg");
        m_skull = Load("select.jpg");
        m_figures = Load("figures.png");
    }

    private Bitmap BackgroundImage => m_card switch
    {
        Campaign.Card.Intro => m_intro,
        Campaign.Card.Title => m_title,
        Campaign.Card.Select when m_figures != null => m_skull,
        _ => null
    };

    public void Update(Campaign campaign)
    {
        (m_card, m_brightness) = campaign.Artwork;
        IsVisible = BackgroundImage != null && (m_card != Campaign.Card.Title || m_brightness > 0);
        if (!IsVisible) return;
        Opacity = m_card == Campaign.Card.Title ? m_brightness : 1;
        m_subtitle = AnimatedTitle.SubtitleOpacity(campaign.TitleTick);
        if (campaign.Selection is { } selection)
        {
            selection.Project(m_order);
            m_difficulty = selection.Demo ? -1 : (int)selection.Difficulty;
        }
        InvalidateVisual();
    }

    public override void Render(DrawingContext dc)
    {
        if (BackgroundImage == null || Bounds.Width <= 0 || Bounds.Height <= 0) return;
        double scale = Math.Min(Bounds.Width / ArcadeData.WideWidth, Bounds.Height / ArcadeData.Height);
        var left = (Bounds.Width - ArcadeData.Width * scale) / 2;
        var top = (Bounds.Height - ArcadeData.Height * scale) / 2;
        Rect Box(double x, double y, double w, double h) => new(left+x*scale, top+y*scale, w*scale, h*scale);
        void Text(string content, double x, double y, double size, IBrush brush)
        {
            var line = new FormattedText(content, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface("monospace", weight: FontWeight.Bold), size * scale, Brushes.Black);
            var position = new Point(left + x*scale - line.Width/2, top + y*scale - line.Height/2);
            dc.DrawText(line, position + new Vector(scale, scale));
            line.SetForegroundBrush(brush);
            dc.DrawText(line, position);
        }
        dc.FillRectangle(Brushes.Black, new Rect(Bounds.Size));
        dc.DrawImage(BackgroundImage, Box(0, 0, ArcadeData.Width, ArcadeData.Height));
        if (m_card == Campaign.Card.Title && m_subtitle > 0)
        {
            using var fade = dc.PushOpacity(m_subtitle);
            Text("REVISITED", 160, 195, 13, Brushes.LightSkyBlue);
        }
        if (m_card == Campaign.Card.Select)
        {
            double sw = m_figures.Size.Width / 3;
            foreach (var figure in m_order)
            {
                double h = 85 * figure.Scale, w = h * sw / m_figures.Size.Height;
                using var opacity = dc.PushOpacity(figure.Opacity / 255.0);
                dc.DrawImage(m_figures, new Rect(figure.Hero * sw, 0, sw, m_figures.Size.Height),
                    Box(figure.X - w/2, figure.Feet - h, w, h));
            }
            if (m_difficulty >= 0)
            {
                Text("DIFFICULTY", 240, 87, 12, s_ink);
                for (int i = 0; i < s_levels.Length; i++)
                    Text(s_levels[i], 240, 112 + i*22, 12, i == m_difficulty ? s_gold : s_ink);
                Text(">", 204, 112 + m_difficulty*22, 12, s_gold);
                Text("LEFT/RIGHT", 72, 216, 10, s_ink);
                Text("UP/DOWN", 240, 216, 10, s_ink);
            }
        }
        if (m_card != Campaign.Card.Title && m_brightness < 1)
        {
            using var fade = dc.PushOpacity(1 - m_brightness);
            dc.FillRectangle(Brushes.Black, new Rect(Bounds.Size));
        }
    }

    public void Dispose()
    {
        m_figures?.Dispose();
        m_skull?.Dispose();
        m_title?.Dispose();
        m_intro?.Dispose();
    }
}
