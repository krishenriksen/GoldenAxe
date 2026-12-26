using System;
using System.Linq;
using NUnit.Framework;

namespace GoldenAxe.Tests;

public class BloodSplashTests
{
    private ArcadeData m_forest;
    [OneTimeSetUp]
    public void Load() => m_forest = new ArcadeData(ArcadeData.AssetDirectory);

    private Game Strike(int health, ActorKind kind = ActorKind.Heninger)
    {
        var game = new Game(m_forest, random: new Random(12));
        var enemy = game.Add(kind, kind == ActorKind.Skeleton ? Moves.Skeleton : Moves.Heninger,
            kind == ActorKind.Skeleton ? 0x71 : 0x18, health, game.Hero.X + 32, game.Hero.Z);
        enemy.Cooldown = 1000;
        for (var t = 0; t < 40 && enemy.Health == enemy.SpawnHealth; t++) game.Tick(new GameInput(Attack:true));
        Assert.That(enemy.Health, Is.LessThan(enemy.SpawnHealth));
        return game;
    }

    [Test]
    public void OrdinaryStrikeProducesOneShortSprayWithoutAPool()
    {
        var game = Strike(24);
        var splash = game.Blood.Single();
        Assert.That(splash.Lethal || splash.Pool, Is.False);
        var screen = new PixelScreenData(320, 224, m_forest.Palette);
        for (int t = 0; t < 6; t++) game.Tick(default);
        splash.Draw(screen, game, [1,2,3,4,5], 255, false);
        Assert.That(screen.Pixels.Count(p => p > 0), Is.GreaterThan(8));
        for (int t = 0; t < 60; t++) game.Tick(default);
        screen.Clear();
        splash.Draw(screen, game, [1,2,3,4,5], 255, false);
        Assert.That(screen.Pixels.Any(p => p != 0), Is.False);
        splash.Draw(screen, game, [1,2,3,4,5], 255, true);
        Assert.That(screen.Pixels.Any(p => p != 0), Is.True);
    }

    [Test]
    public void LethalBlowLeavesAPoolOnlyAfterLanding()
    {
        var game = Strike(1);
        Assert.That(game.Blood.Single().Lethal, Is.True);
        Assert.That(game.Blood.Single().Pool, Is.False);
        for(int i = 0; i < 180 && !game.Blood.Any(b => b.Pool); i++) game.Tick(default);
        Assert.That(game.Blood.Count(b => b.Pool), Is.EqualTo(1));
        typeof(Game).GetProperty(nameof(Game.Complete))!.SetValue(game, true);
        game.StartCamp();
        Assert.That(game.Blood, Is.Empty);
    }

    [Test]
    public void SkeletonsDoNotBleed() => Assert.That(Strike(16, ActorKind.Skeleton).Blood, Is.Empty);
}
