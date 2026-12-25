using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Avalonia.Input;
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
            Assert.That(renderer.Poses.Count(p => p.Art.Sheet == 20), Is.EqualTo(enemies.Length));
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

    [Test]
    public void BrowserCheckpointsRestoreTheCorrectChapter()
    {
        var dir = Path.Combine(TestContext.CurrentContext.WorkDirectory, Guid.NewGuid().ToString("N"));
        var store = new SaveGameStore(Path.Combine(dir, "save.json"));
        try
        {
            using var campaign = new Campaign(false, store, browser: true);
            foreach (int area in new[] { 10, 11, 12, 0 })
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
    public void ThreePlayerRoomContinuesAfterAlbumAndFinishesAfterEpilogue()
    {
        using var campaign = new Campaign(false, browser: true);
        campaign.StartOnline(2, 0, (int)Difficulty.Hard, 715, 1);
        const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        var type = typeof(Campaign);
        void Call(string method, params object[] args) => type.GetMethod(method, hidden)!.Invoke(campaign, args);
        Game Current() => (Game)type.GetField("m_game", hidden)!.GetValue(campaign);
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
        for (int page = 0; page < 4; page++)
        {
            Assert.That(campaign.Crossing?.Page, Is.EqualTo(page));
            Assert.That(campaign.OnlineFinished, Is.False);
            campaign.OnlineTick(1 << (18 + 4), true);
            campaign.OnlineTick(0, true);
            if (page == 3) break;
            var game = Current();
            Assert.That(game.AreaIndex, Is.EqualTo(page + 10));
            Assert.That(game.Difficulty, Is.EqualTo(Difficulty.Hard));
            Assert.That(game.Players.Select(p => p.Character), Is.EqualTo(new[]{HeroDefinition.All[2],HeroDefinition.All[0],HeroDefinition.All[1]}));
            FinishStage();
        }
        Assert.That(campaign.OnlineFinished, Is.True);
    }
}
