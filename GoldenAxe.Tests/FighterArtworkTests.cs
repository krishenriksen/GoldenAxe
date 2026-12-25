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

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    public void DragonAndRiderHaveIndependentBounds(int character)
    {
        var game = new Game(m_forest, character);
        var hero = game.Hero;
        var dragon = game.Add(ActorKind.BlueDragon, game.Character.DragonMoves, 0x43, 99, hero.X, hero.Z);
        dragon.Rider = hero;
        hero.Mount = dragon;
        var renderer = new ArcadeRenderer(m_forest) { BrowserPresentation = true };
        var screen = new PixelScreenData(game.ViewWidth, ArcadeData.Height, m_forest.Palette);
        renderer.Draw(screen, game);
        var poses = renderer.Poses;
        Assert.That(poses.Select(p => p.Art.Sheet), Is.EqualTo(new[] { 8, 9 }));
        Assert.That(poses[1].Grounded, Is.False);
        Assert.That(poses[1].Bounds.Top, Is.LessThan(poses[0].Bounds.Top));
        Assert.That(System.Drawing.Rectangle.Union(poses[0].Bounds, poses[1].Bounds),
            Is.EqualTo(renderer.PhotoBounds(game, hero)));
    }

    [Test]
    public void CombatAnimationsAndRidersHavePaintedFrames()
    {
        var moves = typeof(Moves).GetFields().Where(f => f.FieldType == typeof(Moves))
            .Select(f => (Moves)f.GetValue(null)).Where(m => m != Moves.Lightning);
        var heroes = HeroDefinition.All;
        moves = moves.Concat(heroes.SelectMany(h => new[] { h.Moves, h.MountedMoves, h.DragonMoves, h.RedDragonMoves }));
        var scripts = moves.SelectMany(m => new[] { m.Idle, m.Walk, m.WalkUp, m.Run, m.Hurt,
            m.Fly, m.GetUp, m.Jump, m.JumpAttack, m.Dash, m.FollowUpHurt, m.OpeningHitRecovery, m.Collapse }
            .Concat(m.Attacks))
            .Concat(heroes.SelectMany(h => new[] { h.Knee, h.Magic, h.Throw, h.Back, h.Dash, h.Plunge, h.ThrownByKnight }))
            .Concat(new[] { Moves.BrotherAttackRun, Moves.BrotherChargeImpact, Moves.KnightThrow, Moves.DeathAdderCast,
                Moves.ThiefEmptyRun, Moves.ThiefEmptyHurt, SkeletonEmergence.Animation, SkeletonEmergence.CastleAnimation })
            .Where(address => address != 0).Distinct();
        var frames = scripts.SelectMany(address => m_forest.Animations[address]).Select(step => step.Frame)
            .Concat(m_forest.Riders.Values.SelectMany(row => row).Select(p => p[0]));
        Assert.That(frames.Distinct().Where(frame => frame > 1 && !FighterArtwork.Find(frame, out _)), Is.Empty);
    }

    [TestCase(0, 6)]
    [TestCase(1, 9)]
    [TestCase(2, 4)]
    public void EveryPotionCountReachesTheEffectLayer(int character, int capacity)
    {
        var renderer = new ArcadeRenderer(m_forest) { BrowserPresentation = true };
        var screen = new PixelScreenData(ArcadeData.WideWidth, ArcadeData.Height, m_forest.Palette);
        for (int potions = 1; potions <= capacity; potions++)
        {
            var game = new Game(m_forest, character) { ViewWidth = screen.Width };
            game.Hero.Potions = potions;
            game.Tick(new GameInput(Magic: true));
            var found = false;
            for (int tick = 0; tick < 210 && game.MagicTick >= 0; tick++)
            {
                if (tick >= 48 && tick % 8 == 0)
                {
                    renderer.Draw(screen, game);
                    found = renderer.Poses.Any(p => p.Opacity > 0 && (p.Art.Sheet >= 17 ||
                        p.Art.Sheet < 0 && p.Art.Column != 0x4a && p.Effect?.Length > 0));
                    if (found) break;
                }
                game.Tick(default);
            }
            Assert.That(found, Is.True, $"Hero {character}, {potions} potions");
        }
    }

    [Test]
    public void SleepingAndPetrifiedFightersKeepTheirArtwork()
    {
        var renderer = new ArcadeRenderer(m_forest) { BrowserPresentation = true };
        var screen = new PixelScreenData(ArcadeData.WideWidth, ArcadeData.Height, m_forest.Palette);
        var game = new Game(m_forest, startInCamp: true) { ViewWidth = screen.Width };
        renderer.Draw(screen, game);
        Assert.That(renderer.Poses.Any(p => p.Art.Sheet == 16 && p.Art.Row == 4), Is.True);
        Assert.That(renderer.Poses.Any(p => p.Art.Sheet == -2), Is.True);

        game = new Game(m_forest) { ViewWidth = screen.Width };
        var enemy = game.Add(ActorKind.Heninger, Moves.Heninger, 0x18, 12, game.Hero.X + 55, game.Hero.Z);
        enemy.SetState(FighterState.Petrified);
        enemy.Animation.HoldFrame(158);
        enemy.PetrifiedTick = game.TickCount - 120;
        renderer.Draw(screen, game);
        Assert.That(renderer.Poses.Any(p => p.Stone == 255 && p.Art.Sheet == 6), Is.True);
    }

    [Test]
    public void EachMappedPoseContainsVisibleInkAndTransparentSpace()
    {
        (string Name, int Columns, int Rows)[] sheets =
        [
            ("walk",7,3), ("strikes",8,3), ("enemies",8,3), ("combos",9,3),
            ("recovery",9,6), ("running",9,5), ("special",9,6), ("throws",12,3),
            ("beasts",6,8),
            ("saddles",8,6),
            ("amazon",8,6),
            ("giants",9,6),
            ("bones",8,8),
            ("armor",7,5),
            ("warlord",8,6),
            ("town",8,6),
            ("others",8,5), ("spells",8,6), ("summon",2,2), ("finale",7,8)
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
