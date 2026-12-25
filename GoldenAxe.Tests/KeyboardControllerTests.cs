using System.Reflection;
using NUnit.Framework;

namespace GoldenAxe.Tests;

public class KeyboardControllerTests
{
    [Test]
    public void GivenAlternativeActionKeysCheckTapsAndHeldAttack()
    {
        var keyboard = new KeyboardController();
        keyboard.SetKey(Key.A, true);
        keyboard.SetKey(Key.A, false);
        keyboard.SetKey(Key.D, true);
        keyboard.SetKey(Key.D, false);
        keyboard.SetKey(Key.S, true);
        Assert.That(keyboard.Read(), Is.EqualTo(new GameInput(Attack: true, Jump: true, Magic: true, AdvanceDialogue: true)));
        Assert.That(keyboard.Read(), Is.EqualTo(new GameInput(Attack: true)));

        keyboard.SetKey(Key.LeftCtrl, true);
        keyboard.SetKey(Key.S, false);
        keyboard.Read();
        Assert.That(keyboard.Read().Attack, Is.True);
        keyboard.SetKey(Key.LeftCtrl, false);
        keyboard.SetKey(Key.LeftShift, true);
        keyboard.SetKey(Key.D, true);
        Assert.That(keyboard.Read(), Is.EqualTo(new GameInput(Dismount: true)));
    }

    [Test]
    public void BrowserInputChoosesAHeroAndDifficultyAndTogglesPause()
    {
        using var campaign = new Campaign();
        T Field<T>(string name) => (T)typeof(Campaign).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(campaign);
        void Tap(Key key)
        {
            campaign.SetKey(key, true);
            campaign.SetKey(key, false);
        }
        for (var i = 0; i <= Campaign.IntroDurationTicks / 6; i++)
            campaign.Update(0.1);
        Tap(Key.LeftCtrl);
        var selection = Field<HeroSelection>("m_selection");
        Assert.That(selection, Is.Not.Null);
        var initialHero = selection.Hero;
        campaign.SetKey(Key.Right, true);
        campaign.Update(1.0 / 60);
        campaign.SetKey(Key.Right, false);
        Assert.That(selection.Hero, Is.Not.EqualTo(initialHero));
        Tap(Key.Escape);
        Assert.That(Field<HeroSelection>("m_selection"), Is.Null);

        // Reopen and confirm the saved hero, leaving the user's preference intact.
        Tap(Key.LeftCtrl);
        campaign.SetKey(Key.Up, true);
        campaign.Update(1.0 / 60);
        campaign.SetKey(Key.Up, false);
        Tap(Key.LeftCtrl);
        for (var i = 0; i < 12; i++)
            campaign.Update(0.1);
        Assert.That(Field<HeroSelection>("m_selection"), Is.Null);
        Assert.That(Field<double?>("m_titleSeconds"), Is.Null);
        Assert.That(Field<Game>("m_game").Difficulty, Is.EqualTo(Difficulty.Easy));
        Assert.That(Field<Game>("m_game").Hero.Health, Is.EqualTo(48));
        Tap(Key.P);
        campaign.Update(1.0 / 60);
        Assert.That(Field<PauseScreen>("m_pause").Paused, Is.True);
        Tap(Key.P);
        campaign.Update(1.0 / 60);
        Assert.That(Field<PauseScreen>("m_pause").Paused, Is.False);
    }
}
