using System;
using System.IO;
using SkiaSharp;

namespace GoldenAxe;

/// <summary>World-space crops of the landscape paintings, measured in map pixels.</summary>
internal readonly record struct StagePanel(int Art, int X, int Y, int Width, int Height, int FadeLeft, int FadeRight, int Horizon);

internal sealed class PaintedStage
{
    // Adjacent areas meet at the same location in the panorama.
    private static readonly StagePanel[][] s_panels =
    [
        [new(0, 64, 192, 606, 224, 0, 76, 128), new(1, 1190, 192, 570, 224, 90, 0, 90)],
        [new(1, -346, 192, 720, 224, 0, 94, 90), new(1, 944, 240, 716, 296, 100, 0, 116)],
        [new(1, -240, 240, 586, 280, 0, 94, 116), new(2, 844, 176, 692, 268, 90, 0, 112)],
        [new(2, -174, 178, 552, 260, 0, 90, 111)],
        [new(3, 1104, 115, 448, 296, 50, 0, 129)]
    ];
    // These five panoramas are traced from the terrain, including the stepped
    // eagle platforms and the village pier. Each overlaps the adjacent paintings.
    private static readonly StagePanel[] s_crossings =
    [
        new(0, 504, 192, 880, 224, 82, 102, 0),
        new(1, 240, 192, 880, 392, 36, 134, 0),
        new(2, 168, 176, 880, 392, 72, 100, 0),
        new(3, 256, 48, 1280, 400, 18, 0, 0),
        new(4, 0, 48, 1280, 400, 0, 90, 0)
    ];
    internal StagePanel? Crossing { get; private set; }

    private static readonly StagePanel s_camp = new(0, 0, 0, 672, 224, 0, 0, 101);
    internal static readonly int[] Skyline = [66, 59, 65, 61, 0];
    private readonly int[] m_blend;
    private readonly int[] m_ink;
    private readonly int m_width;
    private readonly bool m_browser;
    private readonly int m_area;
    private readonly int m_length;
    private (int X, int Y, bool Camp)? m_last;
    private readonly SKColor[][] m_sources = new SKColor[2][];
    private SKColor[] m_road;
    private int m_roadWidth;
    private readonly int[] m_stride = new int[2];
    public StagePanel[] Panels { get; }
    public int Count { get; private set; }
    public int Fade { get; private set; }
    public bool Night { get; private set; }
    public int ShiftX { get; set; }
    public int ShiftY { get; set; }

    internal PaintedStage(ArcadeData data, int width, bool browser)
    {
        m_area = data.AreaIndex;
        m_length = data.Stops[^1] - 4096 + ArcadeData.Width;
        m_width = width;
        m_browser = browser;
        Panels = new StagePanel[2];
        m_blend = new int[width * ArcadeData.Height];
        if (!browser) m_ink = new int[m_blend.Length];
    }

    internal void Prepare(int u, int v, bool camp, int fade)
    {
        ShiftX = ShiftY = 0;
        Fade = fade;
        Night = camp;
        if (m_last == (u, v, camp)) return;
        m_last = (u, v, camp);
        Array.Clear(m_blend);
        Count = 0;
        Crossing = null;
        if (RiftCampaign.Includes(m_area))
        {
            Panels[Count++] = camp ? new StagePanel(m_area + 1, 0, 0, m_width, ArcadeData.Height, 0, 0, 0)
                : new StagePanel(m_area, -u, 0, m_length, ArcadeData.Height, 0, 0, 0);
            Array.Fill(m_blend, 255);
            return;
        }
        if (camp)
        {
            for (int x = 0; x < m_width; x += s_camp.Width)
                Add(s_camp with { X = x });
            return;
        }
        foreach (var original in s_panels[m_area])
        {
            var panel = m_browser && m_area == 1 && original.X > 0
                ? new StagePanel(4, 896, 192, 640, 392, 0, 0, 0) : original;
            Add(panel with { X = panel.X - u, Y = panel.Y - v });
        }
        if (!m_browser) return;
        var source = s_crossings[m_area];
        var middle = source with { X = source.X - u, Y = source.Y - v };
        if (middle.X >= m_width || middle.X + middle.Width <= 0) return;
        Crossing = middle;
        // Leave a trace of the original material relief under the new painting.
        // The moving sky, priority sprites and scene lighting remain independent.
        for (int y = Math.Max(0, middle.Y); y < Math.Min(ArcadeData.Height, middle.Y + middle.Height); y++)
        for (int x = Math.Max(0, middle.X); x < Math.Min(m_width, middle.X + middle.Width); x++)
        {
            int i = y * m_width + x;
            m_blend[i] = Math.Max(m_blend[i], 236);
        }
    }

    private void Add(StagePanel p)
    {
        if (p.X >= m_width || p.X + p.Width <= 0) return;
        var index = p.Art == 0 ? 0 : 1;
        if (!m_browser && m_sources[index] == null)
        {
            var path = Path.Combine(ArcadeData.AssetDirectory, "Art", index == 0 ? "forest.jpg" : "realms.jpg");
            if (!File.Exists(path)) return;
            using var bitmap = SKBitmap.Decode(path);
            m_stride[index] = bitmap.Width;
            m_sources[index] = bitmap.Pixels;
            if (index == 0)
            {
                var road = Path.Combine(ArcadeData.AssetDirectory, "Art", "ground.jpg");
                if (File.Exists(road))
                {
                    using var stones = SKBitmap.Decode(road);
                    m_roadWidth = stones.Width;
                    m_road = stones.Pixels;
                }
            }
        }
        Panels[Count++] = p;
        for (int x = Math.Max(0, p.X); x < Math.Min(m_width, p.X + p.Width); x++)
        {
            int dx = x - p.X;
            int alpha = 255;
            if (dx < p.FadeLeft) alpha = dx * 255 / p.FadeLeft;
            if (p.Width - dx < p.FadeRight) alpha = (p.Width - dx) * 255 / p.FadeRight;
            var t = alpha / 255.0;
            alpha = (int)Math.Round(255 * t * t * (3 - 2 * t));
            int sx = dx * m_stride[index] / p.Width;
            for (int y = Math.Max(0, p.Y); y < Math.Min(ArcadeData.Height, p.Y + p.Height); y++)
            {
                int i = y * m_width + x;
                m_blend[i] = alpha;
                if (m_browser) continue;
                int h = m_sources[index].Length / m_stride[index] / (index == 0 ? 1 : 3);
                int split = h * Skyline[p.Art] / 100;
                int dy = y - p.Y;
                int sy = Math.Max(0, p.Art - 1) * h + (dy < p.Horizon
                    ? 2 + dy * (split - 2) / p.Horizon
                    : split + (dy - p.Horizon) * (h - 2 - split) / (p.Height - p.Horizon));
                var c = m_sources[index][sy * m_stride[index] + sx];
                if (p.Art == 0 && dy >= p.Horizon && m_road != null)
                {
                    int ry = (dy - p.Horizon) * (m_road.Length / m_roadWidth) / (p.Height - p.Horizon);
                    c = m_road[ry * m_roadWidth + dx * m_roadWidth / p.Width];
                }
                m_ink[i] = Night ? c.Red / 3 << 16 | c.Green * 2 / 5 << 8 | c.Blue / 2 : c.Red << 16 | c.Green << 8 | c.Blue;
            }
        }
    }

    internal int Coverage(int i) => m_blend[i];

    // In the browser the remaining alpha reveals the full resolution painting underneath.
    // Native output flattens those same layers into the desktop framebuffer.
    internal int Composite(int i, int original, int weight, int shade, int glow, PixelColor light)
    {
        if (m_browser && weight == 255 && glow == 0)
            return (255 - (255 - shade) * Fade / 255) << 24;
        int baseWeight = 255 - weight;
        int illuminated = glow * weight / 255;
        int backdrop = weight * (255 - shade) / 255 * (255 - glow) / 255 * Fade / 255;
        int opacity = m_browser ? 255 - backdrop : 255;
        if (opacity == 0) return 0;
        int art = m_browser ? 0 : m_ink[i];
        int Channel(int shift, int tint) => Math.Min(255, (((original >> shift) & 255) * baseWeight +
            tint * illuminated + ((art >> shift) & 255) * backdrop) / opacity);
        return (opacity << 24) | (Channel(16, light.R) << 16) | (Channel(8, light.G) << 8) | Channel(0, light.B);
    }
}
