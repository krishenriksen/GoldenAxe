using System;
using System.Drawing;

namespace GoldenAxe;

/// <summary>Selects one character-focused photograph from each area of this campaign.</summary>
internal sealed class VictoryAlbum
{
    private const int Width = 92, Height = 68;
    internal const int PresentationSize = 3 + ArcadeData.AreaCount * 3;
    private readonly int[] m_scores = new int[ArcadeData.AreaCount];
    private bool m_hasPhotos;
    private int m_lastStage = -1, m_lastSample;
    private readonly (int X, int Y, double Angle)[] m_places = new (int, int, double)[ArcadeData.AreaCount];

    public VictoryAlbum(Random random = null)
    {
        random ??= Random.Shared;
        for (var i = 0; i < m_places.Length; i++)
            m_places[i] = (90 + i * 34 + random.Next(-13, 14), 137 + random.Next(-15, 16),
                random.NextDouble() * 0.42 - 0.21);
    }

    public Rectangle Consider(Game game, PixelScreenData screen, ArcadeRenderer renderer)
    {
        // A slower browser or co-op catch-up can miss every tick divisible by four.
        // Sample the next available frame instead of requiring a particular tick.
        int stage = game.AreaIndex * 2 + (game.IsCamp ? 1 : 0);
        if (stage == m_lastStage && game.TickCount - m_lastSample < 4) return Rectangle.Empty;
        m_lastStage = stage;
        m_lastSample = game.TickCount;
        if (game.TickCount < 36 || game.Opening != null ||
            game.GameOver || game.Complete || game.MagicTargetsFlashing || game.Hero.Health <= 0 ||
            game.Hero.Flash > 0 || ArcadeRenderer.ActorFade(game, game.Hero) < 1) return Rectangle.Empty;

        var hero = game.Hero;
        var feet = game.ProjectView(hero.X, hero.Z, hero.Y);
        if (feet.X < 14 || feet.X > screen.Width - 14 || feet.Y is < 60 or > 210) return Rectangle.Empty;
        Fighter subject = null;
        double nearest = 96;
        foreach (var actor in game.Actors)
        {
            if ((!actor.IsEnemy && actor.Kind != ActorKind.Thief) || actor.IsGone ||
                actor.Health <= 0 || actor.Flash > 0 || ArcadeRenderer.ActorFade(game, actor) < 1) continue;
            if (hero.Victim != null && actor != hero.Victim) continue;
            var point = game.ProjectView(actor.X, actor.Z, actor.Y);
            if (point.X < 12 || point.X > screen.Width - 12 || point.Y is < 55 or > 214) continue;
            var distance = Math.Abs(point.X - feet.X) + Math.Abs(point.Y - feet.Y);
            if (distance >= nearest) continue;
            nearest = distance;
            subject = actor;
        }
        var score = subject == null ? 1 : 3;
        if (hero.State == FighterState.Attacking && subject != null) score += 3;
        if (hero.Mount != null) score += 4;
        if (hero.State == FighterState.Throwing && subject != null) score += 7;
        if (hero.State == FighterState.Magic && subject != null) score += 4;
        if (game.IsCamp && subject != null) score += 3;
        if (subject?.Kind == ActorKind.DeathAdder) score += 15;
        // Favor a readable exchange over a tangle of overlapping bodies.
        if (subject != null && Math.Abs(subject.X - hero.X) >= 32) score += 4;
        var area = game.AreaIndex;
        if ((score + 1) * 100 <= m_scores[area]) return Rectangle.Empty;
        var bounds = renderer.PhotoBounds(game, hero);
        if (subject != null)
            bounds = Rectangle.Union(bounds, renderer.PhotoBounds(game, subject));
        // Leave enough space around weapons, raised arms and the mount in the current pose.
        var scale = Math.Max(1.0, Math.Max((bounds.Width + 16.0) / Width, (bounds.Height + 14.0) / Height));
        int cropWidth = (int)Math.Ceiling(scale * Width), cropHeight = (int)Math.Ceiling(scale * Height);
        const int topMargin = 23, bottomMargin = 19;
        if (cropWidth > screen.Width || cropHeight > ArcadeData.Height - topMargin - bottomMargin) return Rectangle.Empty;
        int idealLeft = bounds.Left + (bounds.Width - cropWidth) / 2;
        int idealTop = bounds.Top + (bounds.Height - cropHeight) / 2;
        int left = Math.Clamp(idealLeft, 0, screen.Width - cropWidth);
        int top = Math.Clamp(idealTop, topMargin, ArcadeData.Height - cropHeight - bottomMargin);
        int offset = Math.Abs(left - idealLeft) + Math.Abs(top - idealTop);
        if (offset > 12 || bounds.Left < left || bounds.Right > left + cropWidth ||
            bounds.Top < top || bounds.Bottom > top + cropHeight) return Rectangle.Empty;
        score = score * 100 + 99 - offset;
        if (score <= m_scores[area]) return Rectangle.Empty;
        m_scores[area] = score;
        m_hasPhotos = true;
        return new Rectangle(left, top, cropWidth, cropHeight);
    }

    // Only the browser has all three HD layers. Send the crop on the winning
    // frame, then the seeded layout and the campaign clock during playback.
    internal void WritePresentation(Span<int> output, int area, Rectangle crop, double seconds, double brightness)
    {
        // Negative clears old prints on a new run, load or departure for the island.
        output[0] = !m_hasPhotos || area >= ArcadeData.AreaCount ? -1 : crop.IsEmpty ? 0 : area + 1;
        output[1] = seconds < 0 ? -1 : (int)(seconds * 1000);
        if (!crop.IsEmpty)
        {
            output[2] = crop.X;
            output[3] = crop.Y;
            output[4] = crop.Width;
            output[5] = crop.Height;
        }
        else if (seconds >= 0)
        {
            output[2] = (int)Math.Round(brightness * 255);
            int j = 3;
            foreach (var place in m_places)
            {
                output[j++] = place.X;
                output[j++] = place.Y;
                output[j++] = (int)Math.Round(place.Angle * 10000);
            }
        }
    }
}
