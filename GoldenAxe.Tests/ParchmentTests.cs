using NUnit.Framework;

namespace GoldenAxe.Tests;

public class ParchmentTests
{
    [TestCase(0, 7, 6)]
    [TestCase(1, 38, 6)]
    [TestCase(2, 8, 8)]
    [TestCase(3, 43, 8)]
    [TestCase(4, 21, 1)]
    public void BrowserMapUsesArcadeTiming(int area, int tiles, int lines)
    {
        var data = new ArcadeData(ArcadeData.AssetDirectory, area);
        using var map = area == ArcadeData.AreaCount - 1 ? VictoryMap.Load(data) : StoryMap.Load(data);
        var output = new int[72 + FighterArtwork.Limit * 10 - 3];
        void Frame(int tick)
        {
            map.SetTime(tick / ArcadeParchment.TicksPerSecond);
            map.WritePresentation(output);
        }

        Frame(0);
        Assert.That(output[1], Is.EqualTo(112));
        Frame(61);
        Assert.That(output[1], Is.Zero);
        Assert.That(output[8], Is.EqualTo(1));
        Frame(64);
        Assert.That(output[8], Is.EqualTo(2));
        Frame(125);
        Assert.That(output[4], Is.Zero);
        Frame(126);
        Assert.That(output[4], Is.EqualTo(1));
        Assert.That(output[2], Is.Not.EqualTo(-100));
        Frame(130);
        Assert.That(output[4], Is.EqualTo(2));

        Frame(area == 4 ? 360 : 540);
        Assert.That(output[2], Is.EqualTo(-100));
        Assert.That(output[4], Is.EqualTo(tiles));
        Assert.That(output[5], Is.EqualTo(tiles));
        Assert.That(output[6], Is.EqualTo(lines));
        var index = 7;
        for (var line = 0; line < lines; line++)
        {
            var length = output[index + 2];
            Assert.That(length, Is.Positive);
            Assert.That(output[index + 1], Is.EqualTo(length));
            index += 3 + length;
        }
        for (var i = 0; i < tiles; i++)
        {
            Assert.That(output[index++], Is.InRange(0, 152));
            Assert.That(output[index++], Is.InRange(0, 216));
        }
        Frame(1000);
        Assert.That(map.Opacity, Is.Zero);
        Assert.That(output[1], Is.EqualTo(112));
    }
}
