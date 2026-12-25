using System;
using System.IO;
using System.Linq;
using DTC.Core;
using NUnit.Framework;
using SkiaSharp;

namespace GoldenAxe.Tests;

public class FighterArtworkTests
{
    private ArcadeData m_forest;

    [OneTimeSetUp]
    public void Load() => m_forest = new ArcadeData(ArcadeData.AssetDirectory);

    [Test]
    public void BrowserDrawsTheThreeHeroesInDepthOrderWithoutChangingTheirBounds()
    {
        var game = new Game(m_forest, partners: [1, 2]) { ViewWidth = 480 };
        var screen = new PixelScreenData(game.ViewWidth, ArcadeData.Height, m_forest.Palette);
        var renderer = new ArcadeRenderer(m_forest) { BrowserPresentation = true };
        game.Players[2].Z -= 8;
        var expected = game.Players.OrderBy(p => p.Z).ThenByDescending(p => p.Y)
            .Select(p => renderer.PhotoBounds(game, p)).ToArray();
        renderer.Draw(screen, game);
        Assert.That(renderer.Poses.Select(p => p.Bounds), Is.EqualTo(expected));
        Assert.That(renderer.Poses.Select(p => p.Art.Row), Is.EquivalentTo(new[] { 0, 1, 2 }));
        renderer.Draw(screen, game, effects: false);
        Assert.That(renderer.Poses, Is.Empty);
    }

    [Test]
    public void ForegroundOverlapFollowsDepthAndCameraShakeThenClears()
    {
        var screen = new PixelScreenData(8, 8, [Rgb.Black, Rgb.White]);
        screen.MarkPose(1);
        screen.SetPixel(1, 2, 1);
        screen.MarkPose(2);
        screen.SetPixel(2, 2, 1);
        screen.OffsetScene(2, 1);
        Assert.That(screen.PoseDepth[3 * 8 + 3], Is.EqualTo(1));
        Assert.That(screen.PoseDepth[3 * 8 + 4], Is.EqualTo(2));
        screen.Clear();
        Assert.That(screen.PoseDepth, Is.All.Zero);
    }

    [Test]
    public void ForestSunProjectsTheHeroToTheLowerLeft()
    {
        var game = new Game(m_forest) { ViewWidth = 400 };
        var renderer = new ArcadeRenderer(m_forest) { BrowserPresentation = true };
        var screen = new PixelScreenData(game.ViewWidth, ArcadeData.Height, m_forest.Palette);
        var hero = game.Hero;
        var feet = game.ProjectView(hero.X, hero.Z, hero.Y);
        int[] Capture()
        {
            renderer.Draw(screen, game);
            var result = new int[screen.Pixels.Length];
            screen.CopyToBgra(result);
            return result;
        }
        var cast = Capture();
        game.Actors.Remove(hero);
        var bare = Capture();
        int dark = 0;
        for (int y = (int)feet.Y + 6; y < Math.Min(screen.Height, feet.Y + 20); y++)
        for (int x = Math.Max(0, (int)feet.X - 65); x < feet.X - 20; x++)
        {
            int i = y * screen.Width + x;
            if ((cast[i] >>> 24) > (bare[i] >>> 24) + 60) dark++;
        }
        Assert.That(dark, Is.GreaterThan(30));
    }

    [Test]
    public void EachMappedPoseContainsVisibleInkAndTransparentSpace()
    {
        (string Name, int Columns, int Rows)[] sheets =
        [
            ("walk",7,3), ("strikes",8,3), ("enemies",8,3), ("combos",9,3),
            ("recovery",9,6), ("running",9,5), ("special",9,6), ("throws",12,3)
        ];
        for (int sheet = 0; sheet < sheets.Length; sheet++)
        {
            var (name, columns, rows) = sheets[sheet];
            using var image = SKBitmap.Decode(Path.Combine(ArcadeData.AssetDirectory, "Art", name + ".png"));
            var pixels = image.Pixels;
            for (int frame = 0; frame < m_forest.Frames.Length; frame++)
            {
                if (!FighterArtwork.Find(frame, out var art) || art.Sheet != sheet) continue;
                var visible = 0;
                for (int y = art.Row * image.Height / rows; y < (art.Row+1) * image.Height / rows; y++)
                for (int x = art.Column * image.Width / columns; x < (art.Column+1) * image.Width / columns; x++)
                    if (pixels[y * image.Width + x].Alpha >= 128) visible++;
                Assert.That(visible, Is.InRange(500, image.Width * image.Height / (columns * rows) * 3 / 4),
                    $"{name} frame {frame}");
            }
        }
    }
}
