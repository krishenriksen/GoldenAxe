using System;
using System.Linq;
using NUnit.Framework;

namespace GoldenAxe.Tests;

public class SceneryLightingTests
{
    private ArcadeData m_forest;

    [OneTimeSetUp]
    public void Load() => m_forest = new ArcadeData(ArcadeData.AssetDirectory);

    [TestCase(420, 64)]
    [TestCase(838, 0)]
    [TestCase(1024, 420)]
    public void PaintedFrameMatchesSeparateLightingAndContrastPasses(int width, int camera)
    {
        var screen = new PixelScreenData(width, ArcadeData.Height, m_forest.Palette);
        var game = new Game(m_forest, partners: [1, 2]) { ViewWidth = width };
        game.ViewCamera.Reset(-camera, m_forest.CameraY);
        var renderer = new ArcadeRenderer(m_forest) { BrowserPresentation = true };
        renderer.Draw(screen, game);
        Assert.That(screen.Painting.Fade, Is.EqualTo(255));
        var curve = Enumerable.Range(0, 256).Select(i => (byte)(i * i / 255)).ToArray();
        screen.OutputColorCurve = curve;

        // Exercise both solid paintings and the partially covered crossing
        // with overlapping lighting, shadows, particles and sprite pixels.
        screen.MagicLightColor = new Rgb(100, 160, 255);
        var magic = screen.GetMagicLightBuffer();
        for (int i = 0; i < magic.Length; i++)
        {
            if (i % 7 == 0) magic[i] = (byte)i;
            if (i % 11 == 0) screen.ShadePixel(i, (byte)(i >> 2));
            if (i % 13 == 0) screen.SmokePixel(i, 101, 42);
            if (i % 17 == 0) screen.LightPixel(i, 90);
            if (i % 23 == 0) screen.DustPixel(i, m_forest.White, 127);
            if (i % 31 == 0) screen.SetPixelAtOffset(i, m_forest.White);
            if (i % 41 == 0) screen.RefractPixel(i, i / 2, 94);
        }

        var expected = new int[screen.Pixels.Length];
        var actual = new int[expected.Length];
        screen.CopyToBgra(expected, applyOutputCurve: false);
        for (int i = 0; i < expected.Length; i++)
        {
            int pixel = expected[i];
            expected[i] = (pixel & unchecked((int)0xff000000)) | curve[(pixel >> 16) & 255] << 16 |
                curve[(pixel >> 8) & 255] << 8 | curve[pixel & 255];
        }
        screen.CopyToBgra(actual);
        Assert.That(actual.AsSpan().SequenceEqual(expected), Is.True);
    }

    [Test]
    public void LightIsAppliedBeforeOverlaysAndRespectsBlackFades()
    {
        var screen = new PixelScreenData(2, 1, [Rgb.Black, Rgb.White]);
        var pixels = new int[2];
        var surfaces = screen.BeginScenery(255);
        surfaces[0] = surfaces[1] = new SurfaceLight(64, 30, 20, 10);
        screen.SetPixel(1, 0, 1);
        screen.CopyToBgra(pixels);
        Assert.That(pixels[0] & 0xffffff, Is.EqualTo(0x1e140a));
        Assert.That(pixels[1] & 0xffffff, Is.EqualTo(0xffffff));
        screen.Clear();
        screen.BeginScenery(0)[0] = new SurfaceLight(128, 30, 20, 10);
        screen.CopyToBgra(pixels);
        Assert.That(pixels.All(p => (p & 0xffffff) == 0), Is.True);
    }

    [Test]
    public void GroundTextureAndLightStayWithTheMapWhenTheCameraMoves()
    {
        var game = new Game(m_forest) { ViewWidth = ArcadeData.WideWidth };
        game.Actors.Clear();
        var renderer = new ArcadeRenderer(m_forest);
        var screen = new PixelScreenData(game.ViewWidth, ArcadeData.Height, m_forest.Palette);
        int[] Frame(int camera)
        {
            game.ViewCamera.Reset(camera, m_forest.CameraY);
            renderer.Draw(screen, game);
            var result = new int[screen.Pixels.Length];
            screen.CopyToBgra(result);
            return result;
        }
        var a = Frame(-180);
        var x = (int)game.DisplayX;
        var b = Frame(-193);
        var dx = x - (int)game.DisplayX;
        Assert.That(dx, Is.GreaterThan(0));
        for (var y = 150; y < 190; y++)
        {
            var start = y * screen.Width + 12;
            var count = screen.Width - dx - 24;
            Assert.That(a.AsSpan(start + dx, count).SequenceEqual(b.AsSpan(start, count)), Is.True, $"row {y}");
        }
        Assert.That(Frame(-180).SequenceEqual(a), Is.True);
    }

    [Test]
    public void RenderingCampDoesNotChangeTheForestPaletteOrCachedDaylight()
    {
        var day = new Game(m_forest);
        var camp = new Game(m_forest, startInCamp: true);
        var renderer = new ArcadeRenderer(m_forest);
        var screen = new PixelScreenData(ArcadeData.Width, ArcadeData.Height, m_forest.Palette);
        var palette = m_forest.Palette.ToArray();
        int[] Draw(Game game)
        {
            renderer.Draw(screen, game);
            var frame = new int[screen.Pixels.Length];
            screen.CopyToBgra(frame);
            return frame;
        }
        var before = Draw(day);
        Assert.That(Draw(camp).SequenceEqual(before), Is.False);
        Assert.That(Draw(day).SequenceEqual(before), Is.True);
        Assert.That(m_forest.Palette, Is.EqualTo(palette));
    }
}
