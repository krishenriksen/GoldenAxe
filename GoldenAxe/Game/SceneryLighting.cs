using System;

namespace GoldenAxe;

/// <summary>
/// A material modifies the composed tile color, so the forest and sunset palettes can
/// still crossfade. Zero exposure is reserved for unlit pixels such as HUD artwork.
/// </summary>
internal readonly record struct SurfaceLight(byte Exposure, short Red, short Green, short Blue)
{
    public PixelColor Apply(PixelColor color, int fade) => new(
        Channel(color.R, Red, fade), Channel(color.G, Green, fade), Channel(color.B, Blue, fade));

    private byte Channel(int channel, int light, int fade) =>
        (byte)Math.Clamp((channel * Exposure + (light * fade >> 1)) >> 7, 0, 255);
}

/// <summary>
/// Bake light and relief once per visible map texel. The two planes scroll independently,
/// so a tree revealed by parallax samples the same texture on every visit.
/// </summary>
internal sealed class SceneryLighting
{
    private readonly ArcadeData m_data;
    public bool Camp { get; }
    private readonly SurfaceLight[] m_near, m_far;
    private readonly byte[] m_luma = new byte[1024];

    public SceneryLighting(ArcadeData data, bool camp)
    {
        m_data = data;
        Camp = camp;
        m_near = new SurfaceLight[data.Foreground.Cells.Length * 64];
        m_far = new SurfaceLight[data.Background.Cells.Length * 64];
        var palette = data.TilePalettes[camp ? "0" : data.DayPalette];
        for (int i = 0; i < palette.Length; i++)
        {
            var c = data.Palette[palette[i]];
            m_luma[i] = (byte)((c.R + 2 * c.G + c.B) / 4);
        }
    }

    public SurfaceLight[] Plane(TileLayer layer) => ReferenceEquals(layer, m_data.Foreground) ? m_near : m_far;

    public SurfaceLight Bake(TileLayer layer, int x, int y, int group, int pen)
    {
        var near = ReferenceEquals(layer, m_data.Foreground);
        var wx = x + layer.X;
        var wy = y + layer.Y;
        var area = m_data.AreaIndex;
        var sky = !near && (area == 0 && group == 93 ||
            area == 1 && pen == 0 && group is >= 72 and <= 92 && wy < 330);
        if (sky)
            return Horizon(wx, wy - 192, Camp);

        // A grazing light catches raised edges, even across 8x8 tile boundaries.
        int luma = m_luma[group * 8 + pen];
        var slope = Math.Clamp(Sample(layer, x - 1, y + 1, luma) - Sample(layer, x + 1, y - 1, luma), -42, 42);
        var grain = Noise(wx, wy, 2) - 128;
        var patch = Noise(wx, wy * 2, 5) - 128;
        var relief = slope * 0.27 + grain * 0.043 + patch * 0.087;
        var beam = Beam(wx, wy);
        if (Camp)
            return Light(0.69 + patch * 0.0007, relief - 3, relief + 7, relief + 30);

        if (area == 0 && !near && group is 90 or 91 or 92)
        {
            var depth = Math.Clamp((wy - 192) / 94.0, 0, 1);
            // Preserve the receding arcade trunks. The gaps reveal another band of firs.
            var mist = pen < 5 ? Pines(wx, wy - 192) : 0;
            var sun = beam * 46 + depth * 40 - mist;
            return Light(0.55 + depth * 0.16, sun - 14, sun * 0.84 + 24, sun * 0.49 + 29);
        }

        if (area == 0)
        {
            var floor = group is >= 73 and <= 77;
            if (floor && wy > 341 && Leaf(wx, wy) is { } leaf)
                return leaf;
            var moss = Math.Max(0, Noise(wx, wy * 2, 4) + patch / 2 - 136) * (floor ? 0.19 : 0.33);
            var canopy = Noise(wx + wy / 2, wy * 2, 4) * 0.0028 + grain * 0.0007;
            var sun = Math.Clamp((beam + canopy - 0.53) * 1.15, 0, 1);
            var warmth = sun * (floor ? 38 : 32);
            return Light(0.74 + sun * 0.37, relief + warmth - 11 - moss * 0.54,
                relief + warmth * 0.80 + 7 + moss * 0.54, relief + 20 - moss * 0.35 + beam * 9);
        }

        // Higher elevations catch more amber sunlight. Stone streets and the keep
        // have a cooler blue fill, with narrow pools of light between buildings.
        var stone = area switch
        {
            2 => group is >= 108 and <= 114,
            3 => group is 64 or 67 or 68 or 69 or 94 or 96 or 97 or 101 or 102 or 103 or 105,
            4 => group is 65 or 70 or 89 or 90 or 92 or 94 or 95 or 97 or 98 or 99 or 100,
            _ => false
        };
        if (stone)
        {
            var light = Math.Max(0, beam - 0.35);
            return Light(0.87 + light * 0.35, relief + light * 35 - 4,
                relief + light * 20 + 4, relief + 22 + light * 6);
        }

        var glint = beam * 26 + patch * 0.09;
        return Light(0.88 + beam * 0.25, relief + glint + 2,
            relief + glint * 0.74 + 3, relief + 16 - glint * 0.16);
    }

    private int Sample(TileLayer layer, int x, int y, int fallback)
    {
        if ((uint)x >= layer.Width * 8 || (uint)y >= layer.Height * 8)
            return fallback;
        var cell = layer.Cells[y / 8 * layer.Width + x / 8];
        if (cell == uint.MaxValue)
            return fallback;
        var tile = (int)(cell & 65535);
        var pen = m_data.TilePens[(tile / 128 * 8 + y % 8) * m_data.TileStride + tile % 128 * 8 + x % 8];
        if (pen == 0 && ReferenceEquals(layer, m_data.Foreground))
            return fallback;
        return m_luma[(cell >> 16 & 127) * 8 + pen];
    }

    private static SurfaceLight Light(double exposure, double r, double g, double b) =>
        new((byte)(exposure * 128), (short)r, (short)g, (short)b);

    // Bands of sunlight split by small gaps in the canopy.
    private static double Beam(int x, int y)
    {
        var axis = x + (y * 5 >> 3);
        var broad = Noise(axis, 39, 6);
        var thin = Noise(axis, 14, 3);
        return Math.Clamp((broad + thin * 0.32 - 84) / 154, 0, 1);
    }

    // Sparse curled leaves, with a bright vein and a one-pixel contact shadow.
    private static SurfaceLight? Leaf(int x, int y)
    {
        var seed = Hash(x / 14, y / 9);
        if (seed > 57)
            return null;
        var dx = x % 14 - seed % 9;
        var dy = y % 9 - seed / 10;
        if (dx is < 0 or > 4)
            return null;
        if ((seed & 1) != 0)
            dx = 4 - dx;
        dy -= (4 - dx) / 3;
        if (dy == 2 && dx < 4)
            return Light(0.61, 0, 0, 3);
        if (dy < 0 || dy > 1 || dx is 0 or 4 && dy == 1)
            return null;
        var vein = dy == 0 ? 22 : 0;
        return (seed & 2) != 0
            ? Light(0.46, 75 + vein, 30 + vein, -4)
            : Light(0.46, 39 + vein, 51 + vein, 1);
    }

    private static int Pines(int x, int y)
    {
        var dx = Math.Abs(x % 19 - 6 - Hash(x / 19, 53) % 7);
        var h = y - 17 - Hash(x / 19, 17) % 38;
        var spread = h / 7 + h % 9 / 3 + Hash(x, y) % 3;
        return h > 0 && dx < spread ? Math.Max(0, 34 - h / 2) : 0;
    }

    private static SurfaceLight Horizon(int x, int y, bool night)
    {
        var haze = Math.Clamp(y / 78.0, 0, 1);
        var cloud = Math.Max(0, Noise(x, y * 4, 5) + Noise(x, y * 3, 3) * 0.28 - 157);
        var ridge = 14 + Noise(x, 96, 6) / 8 + Noise(x, 32, 4) / 16 + Noise(x, 0, 2) / 48;
        var foothills = 37 + Noise(x, 212, 5) / 10 + Noise(x, 49, 3) / 26;
        if (night)
        {
            var stars = Hash(x, y) > 253 && y < ridge ? 117 : 0;
            return Light(0.4, 6 + stars, 10 + stars + haze * 18, 19 + stars + haze * 31);
        }
        var distance = y >= foothills ? 82 - (y - foothills) * 0.6 :
            y >= ridge ? 41 - (y - ridge) * 0.55 : 0;
        if (distance > 0)
            cloud *= 0.15;
        var glow = cloud * 0.54 - distance;
        return Light(0.28, 27 + haze * 157 + glow, 78 + haze * 99 + glow * 0.83,
            129 + haze * 26 + glow * 0.45);
    }

    private static int Hash(int x, int y)
    {
        var n = unchecked((uint)(x * 374761393 + y * 668265263));
        return (int)(unchecked((n ^ (n >> 13)) * 1274126177u) >> 24);
    }

    private static int Noise(int x, int y, int shift)
    {
        var mask = (1 << shift) - 1;
        var dx = x & mask;
        var dy = y & mask;
        x >>= shift;
        y >>= shift;
        int Row(int row)
        {
            int a = Hash(x, row);
            return a + ((Hash(x + 1, row) - a) * dx >> shift);
        }
        int top = Row(y);
        return top + ((Row(y + 1) - top) * dy >> shift);
    }
}
