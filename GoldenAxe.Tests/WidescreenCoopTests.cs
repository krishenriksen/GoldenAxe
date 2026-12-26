using System;
using System.Linq;
using NUnit.Framework;

namespace GoldenAxe.Tests;

public class WidescreenCoopTests
{
    private ArcadeData[] m_areas;

    [OneTimeSetUp]
    public void Load() => m_areas = Enumerable.Range(0, ArcadeData.AreaCount)
        .Select(index => new ArcadeData(ArcadeData.AssetDirectory, index)).ToArray();

    [Test]
    public void ExtraColumnsShowSceneryWithoutStretchingOrMovingTheFirstEncounter()
    {
        var data = m_areas[0];
        var game = new Game(data);
        var original = new PixelScreenData(ArcadeData.Width, ArcadeData.Height, data.Palette);
        var wide = new PixelScreenData(ArcadeData.WideWidth, ArcadeData.Height, data.Palette);
        var renderer = new ArcadeRenderer(data);
        renderer.Draw(original, game, effects: false);
        var progress = game.Progress;
        game.ViewWidth = wide.Width;
        renderer.Draw(wide, game, effects: false);
        Assert.That(game.Progress, Is.EqualTo(progress));
        for (var y = 40; y < 190; y++)
            Assert.That(wide.Pixels.AsSpan(y * wide.Width, original.Width)
                .SequenceEqual(original.Pixels.AsSpan(y * original.Width, original.Width)), Is.True);
        Assert.That(wide.Pixels.Where((_, i) => i % wide.Width >= original.Width).Distinct().Count(), Is.GreaterThan(10));
    }

    [Test]
    public void BothEdgesOfEveryAreaRenderInsideTheTileMap()
    {
        foreach (var data in m_areas)
        {
            var game = new Game(data, partners: [1]) { ViewWidth = ArcadeData.WideWidth };
            var screen = new PixelScreenData(game.ViewWidth, ArcadeData.Height, data.Palette);
            var renderer = new ArcadeRenderer(data);
            foreach (var camera in new[] { data.InitialCameraX, -600, 4089 - data.Stops[^1] })
            {
                game.ViewCamera.Reset(camera, data.CameraRange(camera).Low);
                renderer.Draw(screen, game);
                var left = -7 - game.DisplayX;
                Assert.That(left, Is.InRange(data.Foreground.X, data.Foreground.X + data.Foreground.Width * 8 - game.ViewWidth));
                Assert.That(screen.Pixels.Where((_, i) => i % game.ViewWidth >= 320).Distinct().Count(), Is.GreaterThan(5));
            }
        }
    }

    [Test]
    public void PartnerMovesAndCastsIndependently()
    {
        var game = new Game(m_areas[0], partners: [2]);
        var x = game.Hero.X;
        var otherX = game.Players[1].X;
        game.Tick(default, new GameInput(X: 1));
        Assert.That(game.Players[1].X, Is.GreaterThan(otherX));
        Assert.That(game.Hero.X, Is.EqualTo(x));
        game.Tick(default, new GameInput(Magic: true));
        Assert.That(game.Caster, Is.SameAs(game.Players[1]));
        Assert.That(game.Players[1].Potions, Is.Zero);
        Assert.That(game.Potions, Is.EqualTo(1));
        Assert.That(game.MagicEffects, Is.SameAs(m_areas[0].Magic["gilius"]));
        for (int i = 0; i < 400 && game.MagicTick >= 0; i++) game.Tick(default);
        Assert.That(game.Players[1].State, Is.EqualTo(FighterState.Idle));
    }

    [Test]
    public void OneSurvivorContinuesAndPartnerRejoinsAtCamp()
    {
        var game = new Game(m_areas[0], partners: [1], difficulty: Difficulty.Easy);
        typeof(Game).GetProperty(nameof(Game.Lives))!.SetValue(game, 0);
        game.Hero.Health = 0;
        game.Hero.SetState(FighterState.Respawning);
        game.Hero.StateTicks = 90;
        game.Tick(default);
        Assert.That(game.GameOver, Is.False);
        Assert.That(game.Hero.IsGone, Is.True);
        Assert.That(game.Leader, Is.SameAs(game.Players[1]));
        typeof(Game).GetProperty(nameof(Game.Complete))!.SetValue(game, true);
        game.StartCamp();
        Assert.That(game.Hero.Health, Is.EqualTo(48));
        Assert.That(game.Players[1].State, Is.EqualTo(FighterState.Sleeping));
        for (var tick = 0; tick < 1600 && !game.Complete; tick++) game.Tick(default);
        Assert.That(game.Complete, Is.True);
        var next = game.ContinueIn(m_areas[1]);
        Assert.That(next.Players[1].Character, Is.SameAs(game.Players[1].Character));
        Assert.That(next.Players[1].Potions, Is.EqualTo(game.Players[1].Potions));
        Assert.That(next.Lives, Is.Zero);
    }

    [Test]
    public void ThirdPlayerCanCastAndCarryResourcesThroughCamp()
    {
        var game = new Game(m_areas[0], difficulty: Difficulty.Easy, partners: [2, 1]);
        var third = game.Players[2];
        var x = third.X;
        game.Tick(default, default, new GameInput(X: 1));
        Assert.That(third.X, Is.GreaterThan(x));
        game.Tick(default, default, new GameInput(Magic: true));
        Assert.That(game.Caster, Is.SameAs(third));
        Assert.That(game.MagicEffects, Is.SameAs(m_areas[0].Magic["tyris"]));
        Assert.That(game.Players.Select(p => p.Potions), Is.EqualTo(new[] { 1, 1, 0 }));
        for (var i = 0; i < 400 && game.MagicTick >= 0; i++) game.Tick(default);
        third.Potions = 7;
        typeof(Game).GetProperty(nameof(Game.Complete))!.SetValue(game, true);
        game.StartCamp();
        Assert.That(game.Players.All(p => p.State == FighterState.Sleeping), Is.True);
        for (var tick = 0; tick < 1600 && !game.Complete; tick++) game.Tick(default);
        Assert.That(game.Complete, Is.True);
        Assert.That(third.State, Is.Not.EqualTo(FighterState.Sleeping));
        var next = game.ContinueIn(m_areas[1]);
        Assert.That(next.Players[2].Character, Is.SameAs(third.Character));
        Assert.That(next.Players[2].Potions, Is.EqualTo(third.Potions));
    }

    [Test]
    public void ThirdFighterCanFinishTheFightAlone()
    {
        var game = new Game(m_areas[0], partners: [1, 2]);
        typeof(Game).GetProperty(nameof(Game.Lives))!.SetValue(game, 0);
        foreach (var player in game.Players)
        {
            player.Health = 0;
            player.SetState(FighterState.Respawning);
            player.StateTicks = 90;
            game.Tick(default);
            Assert.That(game.GameOver, Is.EqualTo(player.PlayerIndex == 2));
            if (player.PlayerIndex == 1) Assert.That(game.Leader, Is.SameAs(game.Players[2]));
        }
    }

    [TestCase(0)]
    [TestCase(2)]
    [TestCase(RiftCampaign.Foundry)]
    [TestCase(NorthCampaign.Keep)]
    public void PartySizeScalesTheSameEnemyRollExactlyOnce(int area)
    {
        var data = RiftCampaign.Includes(area) ? m_areas[0].RiftArea(area) : m_areas[area];
        foreach (var difficulty in Enum.GetValues<Difficulty>())
        {
            int[] SpawnHealth(params int[] partners)
            {
                var game = new Game(data, random: new Random(715), difficulty: difficulty, partners: partners);
                foreach (var spawn in data.Spawns.Where(s => s.IsEnemy))
                    game.Spawn(spawn);
                Assert.That(game.Players.All(p => p.Health == game.HeroHealthLimit), Is.True);
                Assert.That(game.Actors.Where(a => a.IsMount).All(a => a.Health == 99), Is.True);
                var enemies = game.Actors.Where(a => a.IsEnemy).ToArray();
                Assert.That(enemies, Is.Not.Empty);
                Assert.That(enemies.All(e => e.Health == e.SpawnHealth), Is.True);
                return enemies.Select(e => e.Health).ToArray();
            }

            var solo = SpawnHealth();
            Assert.That(SpawnHealth(1), Is.EqualTo(solo.Select(hp => (int)Math.Ceiling(hp * 1.5))));
            Assert.That(SpawnHealth(1, 2), Is.EqualTo(solo.Select(hp => hp * 2)));
        }
    }

    [TestCase(2)]
    [TestCase(3)]
    public void NetworkReplayMatchesAcrossWidthsAndRenderingRates(int size)
    {
        using var a = new Campaign();
        using var b = new Campaign();
        a.StartOnline(0, 2, 1, 123, size == 3 ? 1 : -1);
        b.StartOnline(0, 2, 1, 123, size == 3 ? 1 : -1);
        b.ResizeView(532);
        var shift = (size - 1) * 9;
        for (var tick = 0; tick < 720; tick++)
        {
            var input = tick switch
            {
                212 or 220 or 230 or 240 => 16 << shift,
                >= 290 and < 360 => 2 << shift,
                370 => 128 << shift,
                >= 550 and < 660 => 2 | (16 << shift),
                670 => 256 << shift,
                _ => 0
            };
            if (tick == 690) b.ResizeView(ArcadeData.WideWidth);
            a.OnlineTick(input, tick % 4 == 0 || tick == 719);
            b.OnlineTick(input, tick % 7 == 0 || tick == 719);
        }
        var first = new int[ArcadeData.WideWidth * ArcadeData.Height];
        var second = new int[first.Length];
        a.CopyFrame(first);
        b.CopyFrame(second);
        var enemies = a.DisplayGame.Actors.Where(f => f.IsEnemy).Select(f => (f.Id, f.SpawnHealth, f.Health)).ToArray();
        Assert.That(enemies, Is.Not.Empty);
        Assert.That(b.DisplayGame.Actors.Where(f => f.IsEnemy).Select(f => (f.Id, f.SpawnHealth, f.Health)),
            Is.EqualTo(enemies));
        Assert.That(first.Distinct().Count(), Is.GreaterThan(50));
        var differences = Enumerable.Range(0, first.Length).Where(i => first[i] != second[i]).ToArray();
        Assert.That(differences, Is.Empty, $"Different pixels: {differences.Length} at " +
            string.Join(", ", differences.Take(10).Select(i => (i % ArcadeData.WideWidth, i / ArcadeData.WideWidth))));
    }
}
