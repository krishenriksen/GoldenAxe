using System;
using System.Globalization;
using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace GoldenAxe;

/// <summary>Present the title and fighter selection at window resolution.</summary>
internal sealed class MenuArtwork : Control, IDisposable
{
    private readonly Bitmap m_title, m_faces;
    private static readonly IBrush s_gold = new SolidColorBrush(Color.Parse("#ffda8b"));
    private static readonly IBrush s_dim = new SolidColorBrush(Color.Parse("#bd04101a"));
    private HeroSelection m_selection;
    private int m_intro;

    public MenuArtwork()
    {
        IsHitTestVisible = IsVisible = false;
        var folder = Path.Combine(ArcadeData.AssetDirectory, "Art");
        if (!File.Exists(Path.Combine(folder, "crown.jpg")) || !File.Exists(Path.Combine(folder, "heroes.jpg")))
            return;
        m_title = new Bitmap(Path.Combine(folder, "crown.jpg"));
        m_faces = new Bitmap(Path.Combine(folder, "heroes.jpg"));
    }

    public void Update(Campaign campaign)
    {
        IsVisible = campaign.AtTitle && m_title != null;
        if (!IsVisible) return;
        m_selection = campaign.Selection;
        m_intro = campaign.IntroRemaining;
        InvalidateVisual();
    }

    public override void Render(DrawingContext dc)
    {
        if (m_title == null || Bounds.Width <= 0 || Bounds.Height <= 0) return;
        double scale = Math.Min(Bounds.Width / 1200, Bounds.Height / 672);
        var left = (Bounds.Width - 1200 * scale) / 2;
        var top = (Bounds.Height - 672 * scale) / 2;
        Rect Box(double x, double y, double w, double h) => new(left+x*scale, top+y*scale, w*scale, h*scale);
        void Text(string content, double x, double y, double size, IBrush brush)
        {
            var line = new FormattedText(content, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface("Georgia", weight: FontWeight.Bold), size * scale, brush);
            dc.DrawText(line, new Point(left + x*scale - line.Width/2, top + y*scale - line.Height/2));
        }
        dc.FillRectangle(Brushes.Black, new Rect(Bounds.Size));
        using var fade = dc.PushOpacity(m_selection?.Brightness ??
            Math.Clamp((Campaign.IntroDurationTicks - m_intro) / 30f, 0, 1));
        dc.DrawImage(m_title, Box(0, 0, 1200, 672));
        if (m_selection == null)
        {
            Text("GOLDEN", 296, 221, 110, s_gold);
            Text("AXE", 296, 353, 166, s_gold);
            Text(m_intro > 0 ? "◆" : "PRESS ANY KEY", 296, 505, 26, Brushes.Bisque);
            return;
        }

        dc.FillRectangle(s_dim, Box(0, 0, 1200, 672));
        Text("CHOOSE YOUR FIGHTER", 600, 73, 43, s_gold);
        var width = m_faces.Size.Width / 3;
        for (int i = 0; i < 3; i++)
        {
            int x = 132 + i*322;
            var active = m_selection.Hero == i;
            using var shade = dc.PushOpacity(active ? 1 : 0.6);
            dc.DrawRectangle(Brushes.Black, new Pen(s_gold, (active ? 3 : 1)*scale), Box(x, 138, 292, 354));
            dc.DrawImage(m_faces, new Rect(i*width, 0, width, m_faces.Size.Height), Box(x, 138, 292, 292));
            Text(HeroDefinition.All[i].Name, x+146, 461, 20, s_gold);
        }
        Text($"↑   {m_selection.Difficulty.ToString().ToUpperInvariant()}   ↓", 600, 548, 27, s_gold);
        Text("←  →   FIGHTER         ATTACK   CONFIRM         ESC   BACK", 600, 611, 19, Brushes.Bisque);
    }

    public void Dispose()
    {
        m_faces?.Dispose();
        m_title?.Dispose();
    }
}
