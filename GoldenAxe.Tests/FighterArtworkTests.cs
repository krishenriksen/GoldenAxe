using System;
using System.IO;
using System.Linq;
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
    public void AlbumRequestsOneFramedCropEvenWhenTheBrowserSkipsTicks()
    {
        var game = new Game(m_forest) { ViewWidth = 480 };
        var screen = new PixelScreenData(game.ViewWidth, ArcadeData.Height, m_forest.Palette);
        var renderer = new ArcadeRenderer(m_forest) { BrowserPresentation = true };
        var album = new VictoryAlbum(new Random(5));
        var data = new int[VictoryAlbum.PresentationSize];
        album.WritePresentation(data, 0, default, -1, 1);
        Assert.That(data[0], Is.Negative);
        for (int tick = 0; tick < 37; tick++) game.Tick(default);
        renderer.Draw(screen, game);
        var crop = album.Consider(game, screen, renderer);
        Assert.That(crop.Contains(renderer.PhotoBounds(game, game.Hero)), Is.True);
        album.WritePresentation(data, 0, crop, -1, 1);
        Assert.That(data[..6], Is.EqualTo(new[] { 1, -1, crop.X, crop.Y, crop.Width, crop.Height }));
        Assert.That(album.Consider(game, screen, renderer).IsEmpty, Is.True);

        album.WritePresentation(data, 4, default, 12.5, 0.5);
        Assert.That(data[..3], Is.EqualTo(new[] { 0, 12500, 128 }));
        Assert.That(data[3], Is.InRange(77, 103));
        album.WritePresentation(data, RiftCampaign.Strand, default, -1, 1);
        Assert.That(data[0], Is.Negative);
    }

    [Test]
    public void IdleHeroesBreatheIndependentlyAndOnlyOnSimulationTicks()
    {
        var game = new Game(m_forest, partners: [1, 2]) { ViewWidth = 480 };
        var screen = new PixelScreenData(game.ViewWidth, ArcadeData.Height, m_forest.Palette);
        var renderer = new ArcadeRenderer(m_forest) { BrowserPresentation = true };
        DisplayPose[] Capture()
        {
            renderer.Draw(screen, game);
            return renderer.Poses.Where(p => p.Art.Sheet == 0).OrderBy(p => p.Art.Row).ToArray();
        }

        var start = Capture();
        Assert.That(start.Select(p => p.Breath), Is.EqualTo(new byte[3]));
        for (int tick = 0; tick < 50; tick++) game.Tick(default);
        var held = Capture();
        Assert.That(held.Select(p => p.Breath).Distinct().Count(), Is.EqualTo(3));
        Assert.That(held.Select(p => p.Bounds), Is.EqualTo(start.Select(p => p.Bounds)));
        Assert.That(Capture(), Is.EqualTo(held));
        game.Tick(new GameInput(X: 1));
        Assert.That(Capture().Single(p => p.Art.Row == 0).Breath, Is.Zero);
        game.Tick(default);
        Assert.That(Capture().Single(p => p.Art.Row == 0).Breath, Is.Zero);
    }

    [Test]
    public void EnemyHealthTracksASwingAndFadesTheLostPortionOnGameTicks()
    {
        foreach (var difficulty in new[] { Difficulty.Easy, Difficulty.Arcade, Difficulty.Hard })
        {
            var game = new Game(m_forest, random: new Random(0), difficulty: difficulty);
            var knight = game.Add(ActorKind.Knight, Moves.Knight, 0x86, 48, game.Hero.X + 43, game.Hero.Z);
            knight.Cooldown = 1000;
            int full = knight.Health;
            Assert.That(EnemyBar.For(knight, 0), Is.EqualTo(new EnemyBar(255, 255)));
            for (int tick = 0; tick < 30 && knight.Health == full; tick++)
                game.Tick(new GameInput(Attack: true));
            Assert.That(knight.Health, Is.InRange(1, full - 1));
            var bar = EnemyBar.For(knight, game.TickCount);
            Assert.That(bar.Health, Is.EqualTo(knight.Health * 255 / full));
            Assert.That(bar.Trail, Is.EqualTo(255));
            Assert.That(EnemyBar.For(knight, game.TickCount + 12).Trail, Is.InRange(bar.Health + 1, 254));
            Assert.That(EnemyBar.For(knight, game.TickCount + 21).Trail, Is.EqualTo(bar.Health));
            knight.Health = 0;
            Assert.That(EnemyBar.For(knight, game.TickCount), Is.EqualTo(default(EnemyBar)));
        }
    }

    [TestCase(0)]
    [TestCase(10)]
    [TestCase(13)]
    public void OnlyLivingEnemiesWithoutNamedMetersGetOverheadBars(int area)
    {
        var data = area == 0 ? m_forest : m_forest.RiftArea(area);
        var game = new Game(data, partners: [1, 2]);
        var screen = new PixelScreenData(game.ViewWidth, ArcadeData.Height, data.Palette);
        var renderer = new ArcadeRenderer(data) { BrowserPresentation = true };
        var kind = area switch { 0 => ActorKind.Heninger, 10 => ActorKind.ReefRaider, _ => ActorKind.TuskMariner };
        var enemy = game.Add(kind, Moves.Heninger, 0x18, 12, game.Hero.X + 80, game.Hero.Z);
        enemy.Health = 6;
        renderer.Draw(screen, game);
        Assert.That(renderer.Poses.Single(p => p.Bar.Health > 0).Bar.Health, Is.EqualTo(6 * 255 / enemy.SpawnHealth));
        enemy.BossHealthLimit = enemy.SpawnHealth;
        renderer.Draw(screen, game);
        Assert.That(renderer.Poses.All(p => p.Bar.Health == 0), Is.True);
    }

    [Test]
    public void BreathingExcludesSkeletonsAndFallenEnemies()
    {
        var game = new Game(m_forest);
        var soldier = game.Add(ActorKind.Heninger, Moves.Heninger, 0x18, 12, game.Hero.X + 80, game.Hero.Z);
        var skeleton = game.Add(ActorKind.Skeleton, Moves.Skeleton, 0x72, 12, game.Hero.X + 140, game.Hero.Z);
        var screen = new PixelScreenData(game.ViewWidth, ArcadeData.Height, m_forest.Palette);
        var renderer = new ArcadeRenderer(m_forest) { BrowserPresentation = true };
        soldier.StateTicks = skeleton.StateTicks = 60;
        renderer.Draw(screen, game);
        Assert.That(renderer.Poses.Single(p => p.Breath > 0).Bounds, Is.EqualTo(renderer.PhotoBounds(game, soldier)));
        soldier.SetState(FighterState.Down, Moves.Heninger.GetUp);
        soldier.Animation.Seek(1);
        soldier.StateTicks = 60;
        renderer.Draw(screen, game);
        Assert.That(renderer.Poses.All(p => p.Breath == 0), Is.True);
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
        Assert.That(poses.Select(p => p.Art.Sheet), Is.EqualTo(new[] { 25, character == 0 ? 23 : 9 }));
        Assert.That(poses[1].Grounded, Is.False);
        Assert.That(poses[1].Bounds.Top, Is.LessThan(poses[0].Bounds.Top));
        Assert.That(System.Drawing.Rectangle.Union(poses[0].Bounds, poses[1].Bounds),
            Is.EqualTo(renderer.PhotoBounds(game, hero)));
        dragon.StateTicks = 60;
        renderer.Draw(screen, game);
        Assert.That(poses[0].Breath, Is.Zero);
        Assert.That(poses[1].Breath, Is.Positive);
        dragon.SetState(FighterState.Attacking, dragon.Moves.Attacks[0]);
        dragon.StateTicks = 60;
        renderer.Draw(screen, game);
        Assert.That(poses[1].Breath, Is.Zero);
    }

    [Test]
    public void AxUsesTheSameRiderArtworkOnEveryMount()
    {
        var ax = HeroDefinition.All[0];
        foreach (var moves in new[] { ax.MountedMoves, ax.DragonMoves, ax.RedDragonMoves })
        {
            foreach (int address in new[] { moves.Idle, moves.Walk, moves.WalkUp, moves.Run, moves.Jump, moves.Hurt }.Concat(moves.Attacks))
            foreach (var rider in m_forest.Riders[address])
            {
                Assert.That(FighterArtwork.Find(rider[0], out var art), Is.True);
                Assert.That(art.Sheet, Is.EqualTo(23), $"Rider frame {rider[0]}");
            }
        }
        for (int i = 0; i < 11; i++)
        {
            Assert.That(FighterArtwork.Find(278 + i, out var art), Is.True);
            Assert.That(art, Is.EqualTo(new FighterArtwork(23, i / 4, i % 4)));
        }
    }

    [TestCase(1)]
    [TestCase(-1)]
    public void RestingDragonAndPetrifiedSkeletonUseWidePosesAndShallowShadows(int facing)
    {
        var game = new Game(m_forest) { ViewWidth = 400 };
        var renderer = new ArcadeRenderer(m_forest) { BrowserPresentation = true };
        var screen = new PixelScreenData(game.ViewWidth, ArcadeData.Height, m_forest.Palette);
        var hero = game.Hero;
        var dragon = game.Add(ActorKind.BlueDragon, Moves.BlueDragon, 0x43, 99, hero.X + 115, hero.Z);
        dragon.Facing = facing;
        var skeleton = game.Add(ActorKind.Skeleton, Moves.Skeleton, 0x72, 12, hero.X + 230, hero.Z);
        skeleton.Facing = -facing;
        skeleton.SetState(FighterState.Petrified, Moves.Skeleton.GetUp);
        skeleton.Animation.Seek(1);
        skeleton.PetrifiedTick = game.TickCount - 120;
        renderer.Draw(screen, game);
        var resting = renderer.Poses.Single(p => p.Art == new FighterArtwork(22, 1, 0));
        var stone = renderer.Poses.Single(p => p.Art == new FighterArtwork(22, 0, 0));
        Assert.That(resting.Prone && resting.Grounded && stone.Prone && stone.Grounded, Is.True);
        Assert.That(renderer.Poses.Single(p => p.Art.Sheet == 0).Prone, Is.False);
        Assert.That(resting.Facing, Is.EqualTo(facing));
        Assert.That(stone.Facing, Is.EqualTo(-facing));
        Assert.That(resting.Bounds, Is.EqualTo(renderer.PhotoBounds(game, dragon)));
        Assert.That(stone.Bounds, Is.EqualTo(renderer.PhotoBounds(game, skeleton)));
        Assert.That(stone.Stone, Is.EqualTo(255));

        var shaded = new int[screen.Pixels.Length];
        screen.CopyToBgra(shaded);
        game.Actors.Remove(dragon);
        game.Actors.Remove(skeleton);
        renderer.Draw(screen, game);
        var bare = new int[screen.Pixels.Length];
        screen.CopyToBgra(bare);
        foreach (var pose in new[] { resting, stone })
        {
            var index = pose.Bounds.Bottom * screen.Width + pose.Bounds.X + pose.Bounds.Width / 2;
            Assert.That((shaded[index] >>> 24) - (bare[index] >>> 24), Is.InRange(20, 120));
            index += 6 * screen.Width;
            Assert.That(shaded[index], Is.EqualTo(bare[index]));
        }
    }

    [TestCase(10, 20)]
    [TestCase(13, 21)]
    public void ExpansionShadowsFollowThePaintedBodyAndDisappearWithIt(int area, int sheet)
    {
        var data = m_forest.RiftArea(area);
        var game = new Game(data) { ViewWidth = 400 };
        var screen = new PixelScreenData(game.ViewWidth, ArcadeData.Height, data.Palette);
        var renderer = new ArcadeRenderer(data) { BrowserPresentation = true };
        var kind = area == 10 ? ActorKind.ReefRaider : ActorKind.TuskMariner;
        var enemy = game.Add(kind, Moves.Heninger, 0x18, 12, game.Hero.X + 145, game.Hero.Z);
        enemy.SetState(FighterState.Down, Moves.Heninger.GetUp);
        enemy.Animation.Seek(1);
        var feet = game.ProjectView(enemy.X, enemy.Z, enemy.Y);
        int index = (int)feet.Y * screen.Width + (int)feet.X;
        int ShadowAlpha()
        {
            renderer.Draw(screen, game);
            var pixels = new int[screen.Pixels.Length];
            screen.CopyToBgra(pixels);
            return pixels[index] >>> 24;
        }

        int down = ShadowAlpha();
        var pose = renderer.Poses.Single(p => p.Art.Sheet == sheet && p.Prone);
        Assert.That(pose.Art.Column, Is.EqualTo(5));
        Assert.That(pose.Bounds.Bottom, Is.EqualTo((int)feet.Y));
        // Tick zero is an invisible frame in the death blink.
        enemy.SetState(FighterState.Dying);
        int hidden = ShadowAlpha();
        Assert.That(renderer.Poses.Any(p => p.Prone), Is.False);
        game.Actors.Remove(enemy);
        int bare = ShadowAlpha();
        Assert.That(hidden, Is.EqualTo(bare));
        Assert.That(down - bare, Is.InRange(20, 120));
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
            ("others",8,5), ("spells",8,6), ("summon",2,2), ("finale",7,8),
            ("rift-foes",6,3), ("north-foes",6,4), ("fallen",1,2), ("ax-rider",4,3),
            ("dragon-stride",3,4), ("dragon-combat",3,4)
        ];
        for (int sheet = 0; sheet < sheets.Length; sheet++)
        {
            var (name, columns, rows) = sheets[sheet];
            string file = name + (sheet >= 22 ? ".webp" : ".png");
            using var image = SKBitmap.Decode(Path.Combine(ArcadeData.AssetDirectory, "Art", file));
            Assert.That(image, Is.Not.Null, file);
            var pixels = image.Pixels;
            // Expansion foes are selected by state instead of arcade frame number.
            bool expansion = sheet is 20 or 21;
            int count = expansion ? columns * rows : m_forest.Frames.Length;
            for (int frame = 0; frame < count; frame++)
            {
                FighterArtwork art;
                if (expansion) art = new FighterArtwork(sheet, frame / columns, frame % columns);
                else if (!FighterArtwork.Find(frame, out art) || art.Sheet != sheet) continue;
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
