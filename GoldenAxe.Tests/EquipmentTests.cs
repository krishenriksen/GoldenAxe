using System;
using System.Linq;
using NUnit.Framework;

namespace GoldenAxe.Tests;

public class EquipmentTests
{
    private ArcadeData m_forest;

    [OneTimeSetUp]
    public void Load() => m_forest = new ArcadeData(ArcadeData.AssetDirectory);

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    public void SoloForestDropsAllThreeSlotsFromActualEncounters(int hero)
    {
        var game = new Game(m_forest, hero, new Random(55), playOpening: true)
            { ViewWidth = ArcadeData.WideWidth };
        var controller = new CodedController();
        var drops = new System.Collections.Generic.List<GearSlot>();
        for (int tick = 0; tick < 18000 && !game.GameOver && !game.Complete; tick++)
        {
            game.Tick(controller.Read(game));
            foreach (var item in game.Drops)
                if (item.Tick == game.TickCount) drops.Add(item.Slot);
        }
        Assert.That(game.Complete, Is.True);
        Assert.That(drops.Take(3), Is.EqualTo(new[] { GearSlot.Weapon, GearSlot.Shield, GearSlot.Armor }));
    }

    private static void Defeat(Game game, Fighter near)
    {
        var enemy = game.Add(ActorKind.Heninger, Moves.Heninger, 0x18, 16, near.X, near.Z);
        enemy.Health = 0;
        enemy.SetState(FighterState.Down);
        enemy.StateTicks = enemy.DownTicks - 1;
    }

    [Test]
    public void GroundDropsLandBeforeCollectionAndCycleThroughThreeSlots()
    {
        var game = new Game(m_forest);
        for (int i = 0; i < 5; i++) Defeat(game, game.Hero);
        game.Tick(default);
        Assert.That(game.Drops.Select(d => d.Slot), Is.EqualTo(new[] { GearSlot.Weapon, GearSlot.Shield, GearSlot.Armor }));
        for (int i = 1; i < GearDrop.Landing; i++) game.Tick(default);
        Assert.That(game.Hero.Gear, Is.EqualTo(default(Equipment)));
        game.Tick(default);
        Assert.That(game.Hero.Gear, Is.EqualTo(new Equipment(1, 1, 1)));
        Assert.That(game.Drops, Is.Empty);
        Assert.That(game.Kills, Is.EqualTo(5));
    }

    [TestCase(400)]
    [TestCase(1024)]
    public void UpgradeWinsOverDuplicateHealingAndCarriesAcrossCampaigns(int width)
    {
        var game = new Game(m_forest, partners: [1, 2]) { ViewWidth = width };
        var first = game.Hero;
        var third = game.Players[2];
        first.Health -= 4;
        first.Gear = new Equipment(1, 1, 0);
        third.X = first.X + 4;
        third.Z = first.Z;
        third.Y = first.Y;
        Defeat(game, first);
        for (int i = 0; i <= GearDrop.Landing; i++) game.Tick(default);
        Assert.That(game.Drops, Is.Empty);
        Assert.That(first.Health, Is.EqualTo(Game.MaxHeroHealth - 4));
        Assert.That(third.Gear.Weapon, Is.EqualTo(1));
        var onward = game.ContinueIn(new ArcadeData(ArcadeData.AssetDirectory, 1))
            .ContinueIn(m_forest.RiftArea(RiftCampaign.Strand))
            .ContinueIn(m_forest.RiftArea(NorthCampaign.Bay));
        Assert.That(onward.Players.Select(p => p.Gear), Is.EqualTo(game.Players.Select(p => p.Gear)));
        Assert.That(onward.Drops, Is.Empty);
    }

    [Test]
    public void WeakerGearHealsWithoutDowngrading()
    {
        var game = new Game(m_forest);
        game.Hero.Health--;
        game.Hero.Gear = new Equipment(3, 0, 0);
        Defeat(game, game.Hero);
        for (int i = 0; i <= GearDrop.Landing; i++) game.Tick(default);
        Assert.That(game.Hero.Gear.Weapon, Is.EqualTo(3));
        Assert.That(game.Hero.Health, Is.EqualTo(game.HeroHealthLimit));
        Assert.That(game.Drops, Is.Empty);
    }

    [TestCase(RiftCampaign.Strand, 2)]
    [TestCase(NorthCampaign.Bay, 3)]
    public void FinalWaveUpgradeSurvivesStageClearAndCamp(int area, int tier)
    {
        var data = m_forest.RiftArea(area);
        var game = new Game(data);
        var right = new GameInput(1);
        for (int tick = 0; tick < 1600 && !game.Complete; tick++)
        {
            bool lastGate = game.Progress >= data.Stops[^1];
            game.Tick(lastGate ? default : right);
            foreach (var enemy in game.Actors.Where(a => a.IsEnemy && !a.IsGone && a.Health > 0))
            {
                if (game.Progress < data.Stops[^1])
                    enemy.SetState(FighterState.Gone);
                else
                {
                    enemy.X = game.Progress + 280;
                    enemy.Health = 0;
                    enemy.SetState(FighterState.Down);
                    enemy.StateTicks = enemy.DownTicks - 1;
                }
            }
        }
        Assert.That(game.Complete, Is.True);
        Assert.That(game.Hero.Gear.Weapon, Is.EqualTo(tier));
        if (data.HasCamp)
        {
            game.StartCamp();
            Assert.That(game.Hero.Gear.Weapon, Is.EqualTo(tier));
            Assert.That(game.Drops, Is.Empty);
        }
    }

    [Test]
    public void WeaponAddsDamageToAnActualSwing()
    {
        int Strike(int level)
        {
            var game = new Game(m_forest, random: new Random(0));
            game.Hero.Gear = new Equipment(level, 0, 0);
            var knight = game.Add(ActorKind.Knight, Moves.Knight, 0x86, 48, game.Hero.X + 43, game.Hero.Z);
            knight.Cooldown = 1000;
            for (var tick = 0; tick < 30 && knight.Health == knight.SpawnHealth; tick++)
                game.Tick(new GameInput(Attack: true));
            Assert.That(knight.Health, Is.LessThan(knight.SpawnHealth));
            return knight.SpawnHealth - knight.Health;
        }
        Assert.That(Strike(3), Is.EqualTo(Strike(0) + 3));
    }

    [Test]
    public void ShieldBlocksOnlyFromTheFrontAndArmorMitigatesUnblockedHits()
    {
        int Strike(int facing, int armor, int cooldown)
        {
            var game = new Game(m_forest, random: new Random(0));
            var hero = game.Hero;
            hero.Facing = facing;
            hero.Gear = new Equipment(0, 2, armor);
            hero.ShieldReadyTick = cooldown;
            var soldier = game.Add(ActorKind.Heninger, Moves.Heninger, 0x1b, 16, hero.X + 32, hero.Z);
            soldier.SetState(FighterState.Attacking, soldier.Moves.Attacks[0], attack: true);
            soldier.Animation.Seek(m_forest.Attacks[soldier.Animation.Address][2]);
            game.Tick(default);
            Assert.That(soldier.Connected, Is.True);
            if (facing == 1 && cooldown == 0)
                Assert.That(hero.ShieldReadyTick, Is.EqualTo(game.TickCount + 360));
            else
                Assert.That(hero.ShieldReadyTick, Is.EqualTo(cooldown));
            return game.HeroHealthLimit - hero.Health;
        }
        Assert.That(Strike(1, 0, 0), Is.Zero);
        int hit = Strike(-1, 0, 0);
        Assert.That(hit, Is.Positive);
        Assert.That(Strike(1, 0, 90), Is.EqualTo(hit));
        Assert.That(Strike(1, 3, 90), Is.InRange(1, hit - 1));
    }
}
