using System;

namespace GoldenAxe;

internal sealed partial class ArcadeRenderer
{
    // Anchors on the timber posts, gate piers and throne room columns in map pixels.
    private static readonly (int X, int Y)[][] s_sconces =
    [
        [],
        [(967, 371), (1110, 371), (1315, 328), (1450, 328)],
        [(70, 319), (211, 319), (977, 303), (1098, 303), (1292, 252), (1423, 252)],
        [(111, 254), (201, 254)],
        [(1260, 211), (1496, 211)]
    ];

    private void DrawSceneryEffects(PixelScreenData screen, Game game, int u, int v)
    {
        if (game.IsCamp)
            return;
        var tick = game.TickCount;
        if (game.AreaIndex == 0)
            DrawSunbeams(screen, tick, u, v);
        foreach (var (wx, wy) in s_sconces[game.AreaIndex])
        {
            var x = wx - u;
            var y = wy - v;
            if (x < -80 || x > screen.Width + 80 || y < -90 || y > screen.Height + 50)
                continue;

            if (screen.Painting != null && screen.Painting.Coverage(Math.Clamp(x, 0, screen.Width - 1) +
                Math.Clamp(y, 0, screen.Height - 1) * screen.Width) > 80)
                continue;
            var phase = tick * 0.19 + wx;
            var flicker = 0.94 + Math.Sin(phase) * 0.11 + Math.Sin(phase * 2.3) * 0.06;
            // Hammered iron cup, with a bright lip facing the flame.
            for (var row = 0; row < 7; row++)
            {
                var radius = Math.Max(1, 4 - row);
                for (var dx = -radius; dx <= radius; dx++)
                    screen.SetPixel(x + dx, y + row, row == 0 ? m_campfireWood[2] : m_campfireWood[0]);
            }
            var tip = (int)(11 * flicker);
            for (var h = 1; h <= tip; h++)
            {
                var sway = (int)Math.Round(Math.Sin(phase + h * 0.54) * h * 0.23);
                var radius = (tip - h) / 3;
                for (var dx = -radius; dx <= radius; dx++)
                {
                    var color = Math.Abs(dx) == radius ? m_orange : h < 5 ? m_data.White : m_emberCore;
                    screen.SetPixel(x + dx + sway, y - h, color);
                }
            }
            DrawSoftEllipse(screen, x, y - 5, 15, 17, 139 * flicker);
            DrawSoftEllipse(screen, x, y - 4, 49, 45, 80 * flicker);
            DrawSoftEllipse(screen, x, y + 56, 75, 29, 48 * flicker);
        }

        // Windblown pollen follows the world clock, including pauses and replay seeks.
        if (game.AreaIndex > 1)
            return;
        for (var i = 0; i < 80; i++)
        {
            var age = (tick + i * 71) % 303;
            var x = (i * 197 + tick / 5) % 1600 - u - 28 + Math.Sin(i + age * 0.043) * 8;
            var y = 201 + i * 59 % 135 + age * 0.16 - v + Math.Sin(i + age * 0.071) * 3;
            if (x < -5 || x > screen.Width + 5 || y < -5 || y > screen.Height + 5)
                continue;
            var sparkle = Math.Sin(age * Math.PI / 303);
            DrawSoftEllipse(screen, x, y, 4, 4, 28 * sparkle);
            DrawSoftEllipse(screen, x, y, 1.15, 1.15, 185 * sparkle);
        }
    }

    private static void DrawSunbeams(PixelScreenData screen, int tick, int u, int v)
    {
        // The scenery pass precedes all light-attenuating sprites.
        var light = screen.GetLightBuffer();
        // Pair each broad shaft with a fine sliver of light. Both disperse in the mist.
        ReadOnlySpan<int> gaps = [169, 186, 358, 386, 547, 566, 705, 729, 929, 946];
        for (int i = 0; i < gaps.Length; i++)
        {
            var origin = gaps[i] - u + 4 * Math.Sin(tick * 0.012 + i / 2);
            if (origin < -28 || origin > screen.Width + 160)
                continue;
            var intensity = 34 + 11 * Math.Sin(tick * 0.021 + i);
            for (var y = 0; y < screen.Height; y++)
            {
                var depth = (y + v - 192) / 190.0;
                if (depth < 0 || depth >= 1)
                    continue;
                var center = origin - depth * 119;
                var width = (i % 2 == 0 ? 14 : 4) * (1 + depth);
                var brightness = intensity * (1 - depth * depth);
                var end = Math.Min(screen.Width, (int)Math.Ceiling(center + width));
                for (var x = Math.Max(0, (int)(center - width)); x < end; x++)
                {
                    var dx = (x - center) / width;
                    var falloff = 1 - dx * dx;
                    int offset = y * screen.Width + x;
                    light[offset] = (byte)Math.Min(255, light[offset] + (byte)(brightness * falloff * falloff));
                }
            }
        }
    }

    // Follow the lit pixels of the moving sprite rather than the rectangular frame.
    private static void ArcLight(PixelScreenData screen, int x, int y, byte strength)
    {
        var glow = screen.GetMagicLightBuffer();
        for (var dy = Math.Max(-3, -y); dy <= 3 && y + dy < screen.Height; dy++)
        for (var dx = Math.Max(-3, -x); dx <= 3 && x + dx < screen.Width; dx++)
        {
            var falloff = 16 - dx * dx - dy * dy;
            if (falloff <= 0)
                continue;
            var offset = (y + dy) * screen.Width + x + dx;
            glow[offset] = Math.Max(glow[offset], (byte)(strength * falloff * falloff / 384));
        }
    }
}
