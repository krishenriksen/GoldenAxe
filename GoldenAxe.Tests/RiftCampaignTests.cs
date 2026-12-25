using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace GoldenAxe.Tests;

public class RiftCampaignTests
{
    private ArcadeData m_base;

    [OneTimeSetUp]
    public void Load() => m_base = new ArcadeData(ArcadeData.AssetDirectory);

    [TestCase(10)]
    [TestCase(11)]
    [TestCase(12)]
    [TestCase(13)]
    [TestCase(15)]
    [TestCase(17)]
    [TestCase(19)]
    [TestCase(21)]
    public void EachGateSpawnsOnSolidGroundAndOpensForTheWholeParty(int area)
    {
        var data = m_base.RiftArea(area);
        var game = new Game(data, partners: [1, 2]) { ViewWidth = ArcadeData.MaxViewWidth };
        var screen = new PixelScreenData(game.ViewWidth, ArcadeData.Height, data.Palette);
        var renderer = new ArcadeRenderer(data) { BrowserPresentation = true };
        var gates = 0;
        var right = new GameInput(1);
        for (int tick = 0; tick < 1600 && !game.Complete; tick++)
        {
            game.Tick(right, right, right);
            var enemies = game.Actors.Where(a => a.IsEnemy && !a.IsGone).ToArray();
            if (enemies.Length == 0) continue;
            Assert.That(game.Progress, Is.EqualTo(data.Stops[gates++]));
            Assert.That(game.CanAdvance, Is.False);
            renderer.Draw(screen, game);
            Assert.That(screen.Painting.Panels[0].Art, Is.EqualTo(area));
            Assert.That(renderer.Poses.Count(p => p.Art.Sheet is 20 or 21), Is.EqualTo(enemies.Length));
            if (game.Boss && area is 12 or 17 or 21)
            {
                var boss = enemies.Single(a => a.BossHealthLimit > 0);
                Assert.That(boss.Kind, Is.EqualTo(area switch
                {
                    12 => ActorKind.ForgeBull,
                    17 => ActorKind.Stormcaller,
                    _ => ActorKind.HollowKing
                }));
                Assert.That(boss.BossHealthLimit, Is.EqualTo(boss.Health));
            }
            foreach (var actor in enemies)
            {
                Assert.That(actor.Y, Is.EqualTo(4848));
                actor.SetState(FighterState.Gone);
            }
        }
        Assert.That(game.Complete, Is.True);
        Assert.That(game.RescuingCaptives, Is.False);
        Assert.That(gates, Is.EqualTo(data.Stops.Length));
        Assert.That(m_base.AreaIndex, Is.Zero);
        if (!NorthCampaign.HasCamp(area)) return;
        // The camp has its own centered camera even when the previous battle
        // ended at the same camera coordinates and width.
        game.StartCamp();
        renderer.Draw(screen, game);
        Assert.That(screen.Painting.Panels[0].Art, Is.EqualTo(area + 1));
        var hero = game.Hero;
        var center = game.ProjectView(hero.X, hero.Z, hero.Y).X - game.ViewWidth / 2;
        game.ViewWidth = ArcadeData.WideWidth;
        Assert.That(game.ProjectView(hero.X, hero.Z, hero.Y).X - game.ViewWidth / 2, Is.EqualTo(center));
        Assert.That(game.SpellOffset, Is.EqualTo((ArcadeData.WideWidth - ArcadeData.Width) / 2));
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    public void EachHeroCanFightThroughTheIsland(int hero)
    {
        var game = new Game(m_base, hero, new Random(3));
        for (int area = RiftCampaign.Strand; area <= RiftCampaign.Foundry; area++)
        {
            game = game.ContinueIn(m_base.RiftArea(area));
            var controller = new CodedController();
            for (int t = 0; t < 18000 && !game.GameOver && !game.Complete; t++)
                game.Tick(controller.Read(game));
            Assert.That(game.Complete, Is.True, $"Hero {hero} in stage {area} at {game.Progress}");
        }
    }

    [Test]
    public void ReefRaiderRushConnectsOnceInTheSameLane()
    {
        var game = new Game(m_base.RiftArea(10));
        game.Tick(default);
        var raider = game.Actors.First(a => a.Kind == ActorKind.ReefRaider);
        game.Actors.RemoveAll(a => a.IsEnemy && a != raider);
        raider.NextSpecial = 0;
        raider.X = game.Hero.X + 70;
        raider.Z = game.Hero.Z;
        game.Tick(default);
        Assert.That(raider.State, Is.EqualTo(FighterState.Dashing));
        for (int i = 0; i < 18; i++) game.Tick(default);
        Assert.That(raider.Struck.Count, Is.EqualTo(1));
        Assert.That(game.Hero.Health, Is.LessThan(game.HeroHealthLimit));
    }

    [Test]
    public void WraithCanCrossTheLaneAndLeavesTimeToCounter()
    {
        var game = new Game(m_base.RiftArea(11));
        game.Tick(default);
        var spirit = game.Actors.First(a => a.Kind == ActorKind.ThornWraith);
        spirit.NextSpecial = 0;
        game.Tick(default);
        Assert.That(spirit.X, Is.LessThan(game.Hero.X));
        Assert.That(spirit.Cooldown, Is.Positive);
        Assert.That(spirit.Y, Is.EqualTo(game.Ground(spirit.X, spirit.Z)));
    }

    [Test]
    public void ShockWaveHitsGroundedPlayersButCanBeJumped()
    {
        var game = new Game(m_base.RiftArea(12), partners: [1, 2]);
        game.Tick(default);
        var bull = game.Actors.Single(a => a.Kind == ActorKind.ForgeBull);
        bull.X = game.Hero.X + 32;
        bull.Z = game.Hero.Z;
        bull.SetState(FighterState.Quaking, bull.Moves.Idle);
        bull.StateTicks = RiftCampaign.QuakeTick - 1;
        var jumper = game.Players[1];
        jumper.SetState(FighterState.Jumping, jumper.Moves.Jump);
        jumper.Y -= 25;
        game.Players[2].X += 100;
        game.Tick(default);
        Assert.That(game.Hero.Health, Is.LessThan(game.HeroHealthLimit));
        Assert.That(jumper.Health, Is.EqualTo(game.HeroHealthLimit));
        Assert.That(game.Players[2].Health, Is.EqualTo(game.HeroHealthLimit));
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    public void EachHeroCanFightThroughTheNorth(int hero)
    {
        var game = new Game(m_base, hero, new Random(3));
        for (int area = 13; area <= 21; area += 2)
        {
            game = game.ContinueIn(m_base.RiftArea(area));
            var controller = new CodedController();
            for (int t = 0; t < 18000 && !game.GameOver && !game.Complete; t++)
                game.Tick(controller.Read(game));
            Assert.That(game.Complete, Is.True, $"Hero {hero} in stage {area} at {game.Progress}");
            if (area == 21) break;
            game.StartCamp();
            Assert.That(game.IsCamp, Is.True);
            bool thieves = false;
            for (int t = 0; t < 1500 && !game.Complete; t++)
            {
                game.Tick(controller.Read(game));
                thieves |= game.Actors.Any(a => a.Kind == ActorKind.Thief);
            }
            Assert.That(thieves && game.Complete, Is.True, $"Camp {area + 1}");
        }
    }

    [TestCase(13)]
    [TestCase(15)]
    public void NorthernOpeningAttacksCommitToTheLane(int area)
    {
        var game = new Game(m_base.RiftArea(area));
        game.Tick(default);
        var attacker = game.Actors.First(a => a.IsEnemy);
        game.Actors.RemoveAll(a => a.IsEnemy && a != attacker);
        attacker.NextSpecial = 0;
        attacker.X = game.Hero.X + 70;
        attacker.Z = game.Hero.Z;
        game.Tick(default);
        Assert.That(attacker.State, Is.EqualTo(area == 13 ? FighterState.Dashing : FighterState.Crouching));
        for (int tick = 0; tick < 18; tick++) game.Tick(default);
        if (area == 15) Assert.That(attacker.State, Is.EqualTo(FighterState.Jumping));
        else Assert.That(game.Hero.Health, Is.LessThan(game.HeroHealthLimit));
        Assert.That(attacker.X, Is.LessThan(game.Hero.X + 70));
    }

    [TestCase(17)]
    [TestCase(21)]
    public void NorthernBossSpellLocksPositionAndHitsOnlyGroundedTargets(int area)
    {
        var data = m_base.RiftArea(area);
        var game = new Game(data, partners: [1, 2]);
        game.Tick(default);
        game.Actors.RemoveAll(a => a.IsEnemy);
        game.Spawn(data.Spawns.Single(s => s.Routine is NorthCampaign.Veyra or NorthCampaign.Aurel) with { X = 4350 });
        var boss = game.Actors.Single(a => a.IsEnemy);
        boss.NextSpecial = 0;
        game.Tick(default);
        Assert.That(boss.State, Is.EqualTo(FighterState.Channeling));
        var jumper = game.Players[1];
        jumper.SetState(FighterState.Jumping, jumper.Moves.Jump);
        jumper.X = boss.TargetX;
        jumper.Z = boss.TargetZ;
        jumper.Y -= 25;
        game.Hero.X = boss.TargetX + (area == 17 ? 30 : 80);
        game.Hero.Z = boss.TargetZ;
        game.Players[2].X = boss.TargetX + 55;
        game.Players[2].Z = boss.TargetZ + (area == 17 ? 0 : 20);
        boss.StateTicks = NorthCampaign.StrikeTick - 2;
        game.Tick(default);
        Assert.That(game.Hero.Health, Is.EqualTo(game.HeroHealthLimit));
        game.Tick(default);
        Assert.That(game.Hero.Health, Is.LessThan(game.HeroHealthLimit));
        Assert.That(jumper.Health, Is.EqualTo(game.HeroHealthLimit));
        Assert.That(game.Players[2].Health, Is.EqualTo(game.HeroHealthLimit));
    }

    [Test]
    public void BrowserCheckpointsRestoreTheCorrectChapter()
    {
        var dir = Path.Combine(TestContext.CurrentContext.WorkDirectory, Guid.NewGuid().ToString("N"));
        var store = new SaveGameStore(Path.Combine(dir, "save.json"));
        try
        {
            using var campaign = new Campaign(store);
            foreach (int area in new[] { 10, 11, 12, 13, 15, 17, 19, 21, 0 })
            {
                var checkpoint = new AreaCheckpoint(area, 1, 24, 1, 2, Difficulty.Hard);
                Assert.That(store.Save(checkpoint), Is.True);
                campaign.SetKey(Key.F9, true);
                campaign.SetKey(Key.F9, false);
                campaign.Update(1.0 / 60);
                Assert.That(campaign.DisplayGame.CreateCheckpoint(), Is.EqualTo(checkpoint));
            }
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Test]
    public void DemoPlaysAllStagesAndReturnsToTheTitle()
    {
        using var campaign = new Campaign();
        const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        var type = typeof(Campaign);
        var advance = type.GetMethod("UpdateScene", hidden)!.CreateDelegate<Action<double, bool>>(campaign);
        Game Current() => (Game)type.GetField("m_game", hidden)!.GetValue(campaign);

        // Let the title time out and the carousel confirm without any input.
        for (int i = 0; i < 250; i++) advance(0.1, false);
        Assert.That(campaign.Selection, Is.Null);
        Assert.That(Current().UnlimitedLives, Is.True);

        // Replay a fixed run that exhausts the usual spare lives before the island.
        var start = new Game(m_base, 2, new Random(55), playOpening: true);
        type.GetMethod("BeginArea", hidden)!.Invoke(campaign, [start]);
        int lastStage = 0;
        bool sawEpilogue = false, sawFinale = false;
        for (int i = 0; i < 60000 && Current().UnlimitedLives; i++)
        {
            var game = Current();
            if (game.AreaIndex == NorthCampaign.Keep)
            {
                sawEpilogue |= campaign.Crossing?.Page == NorthCampaign.LastPage;
                sawFinale |= sawEpilogue && campaign.Parchment != null;
            }
            var stage = (game.AreaIndex < ArcadeData.AreaCount ? game.AreaIndex * 2 + 1 : game.AreaIndex)
                + (game.IsCamp ? 1 : 0);
            if (stage != lastStage)
            {
                Assert.That(stage, Is.EqualTo(lastStage + 1));
                Assert.That(game.Lives, Is.EqualTo(Game.StartingLives));
                lastStage = stage;
            }
            advance(0.1, false);
        }
        Assert.That(lastStage, Is.EqualTo(21));
        Assert.That(sawFinale, Is.True);
        Assert.That(Current().UnlimitedLives, Is.False);
        Assert.That(Current().AreaIndex, Is.Zero);
        Assert.That(campaign.Artwork.Art, Is.EqualTo(Campaign.Card.Title));
    }

    [Test]
    public void ThreePlayerRoomContinuesAfterAlbumAndFinishesAfterVictoryParchment()
    {
        using var campaign = new Campaign();
        campaign.StartOnline(2, 0, (int)Difficulty.Hard, 715, 1);
        const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        var type = typeof(Campaign);
        void Call(string method, params object[] args) => type.GetMethod(method, hidden)!.Invoke(campaign, args);
        Game Current() => (Game)type.GetField("m_game", hidden)!.GetValue(campaign);
        Assert.That(Current().UnlimitedLives, Is.False);
        void FinishStage()
        {
            typeof(Game).GetProperty(nameof(Game.Complete))!.SetValue(Current(), true);
            type.GetField("m_endTicks", hidden)!.SetValue(campaign, Campaign.EndDelayTicks(Current()) - 1);
            campaign.OnlineTick(0, true);
        }
        Call("LoadArea", 4);
        var last = Current().ContinueIn((ArcadeData)type.GetField("m_data", hidden)!.GetValue(campaign));
        Call("BeginArea", last);
        FinishStage();
        Assert.That(campaign.Parchment, Is.Not.Null);
        for (var i = 0; i < 3540; i++) campaign.OnlineTick(0, false);
        for (int page = 0; page <= 9; page++)
        {
            Assert.That(campaign.Crossing?.Page, Is.EqualTo(page));
            Assert.That(campaign.OnlineFinished, Is.False);
            campaign.OnlineTick(1 << (18 + 4), true);
            campaign.OnlineTick(0, true);
            if (page == 9) break;
            if (page == 3) continue;
            var game = Current();
            Assert.That(game.AreaIndex, Is.EqualTo(page < 3 ? page + 10 : 13 + 2 * (page - 4)));
            Assert.That(game.Difficulty, Is.EqualTo(Difficulty.Hard));
            Assert.That(game.Players.Select(p => p.Character), Is.EqualTo(new[]{HeroDefinition.All[2],HeroDefinition.All[0],HeroDefinition.All[1]}));
            FinishStage();
            if (NorthCampaign.HasCamp(game.AreaIndex))
            {
                Assert.That(game.IsCamp, Is.True);
                for (int tick = 0; tick < 1600 && campaign.Crossing == null; tick++)
                    campaign.OnlineTick(0, tick % 30 == 0);
                Assert.That(campaign.Crossing, Is.Not.Null);
            }
        }
        Assert.That(campaign.OnlineFinished, Is.False);
        Assert.That(campaign.Parchment, Is.Not.Null);
        // The third player's epilogue skip must not also dismiss the celebration.
        for (int tick = 0; tick < 300; tick++) campaign.OnlineTick(0, tick == 299);
        var data = new int[128];
        campaign.WriteParchment(data);
        Assert.That(data[4], Is.EqualTo(21));
        var party = 10 + data[9] + 2 * data[4];
        Assert.That(data[party..(party + 4)], Is.EqualTo(new[] { 3, 2, 0, 1 }));
        campaign.OnlineTick(1 << (9 + 4), true);
        Assert.That(campaign.OnlineFinished, Is.True);
    }
}
