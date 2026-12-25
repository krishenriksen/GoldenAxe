using System;

namespace GoldenAxe;

/// <summary>Cosmetic droplets are sampled from the simulation clock, even on skipped frames.</summary>
internal sealed class BloodSplash
{
    internal const int Limit = 32;
    internal int Tick { get; }
    internal int Lifetime { get; }
    internal bool Lethal { get; }
    internal bool Pool { get; }
    private readonly double m_x, m_y, m_z;
    private readonly Drop[] m_drops;
    private const double Gravity = 0.145;
    private readonly record struct Drop(double Vx, double Vy, double Vz, int Land, double Ground, int Size);

    internal BloodSplash(Game game, Fighter enemy, int direction, bool lethal, bool pool = false)
    {
        Tick = game.TickCount;
        Pool = pool;
        Lethal = lethal;
        Lifetime = pool ? 720 : lethal ? 480 : 240;
        var body = enemy.Animation.Current.Body;
        m_x = enemy.X;
        m_z = enemy.Z;
        m_y = pool ? game.Ground(m_x, m_z) : enemy.Y + (body.Length >= 4 && body[2] < body[3]
            ? Math.Clamp((body[2] + body[3]) / 2, -48, -12) : -25);
        var random = new Random(unchecked(Tick * 7919 ^ enemy.Id * 773));
        m_drops = new Drop[pool ? 18 : lethal ? 31 : 13];
        for (int i = 0; i < m_drops.Length; i++)
        {
            var vx = direction * (0.6 + random.NextDouble() * (lethal ? 3.8 : 2.4));
            if (i % 5 == 0) vx *= -0.5;
            var vy = -random.NextDouble() * (lethal ? 3.8 : 2.8);
            var vz = random.NextDouble() * 1.6 - 0.8;
            if (pool)
            {
                m_drops[i] = new Drop(random.Next(-13, 14), 0, random.Next(-6, 7), 0, m_y, random.Next(3, 10));
                continue;
            }
            int t = 0;
            double ground;
            do
            {
                t++;
                ground = game.Ground(m_x + vx * t, m_z + vz * t);
            } while (t < 52 && m_y + t * (vy + Gravity * t) < ground);
            m_drops[i] = new Drop(vx, vy, vz, t, ground, random.Next(1, lethal ? 5 : 4));
        }
    }

    internal void Draw(PixelScreenData screen, Game game, byte[] reds, byte opacity, bool grounded)
    {
        var age = game.TickCount + game.EndStateTicks - Tick;
        if (age < 0 || age >= Lifetime || Pool && !grounded) return;
        var fade = Math.Min(1, (Lifetime - age) / 90.0);
        screen.BeginTranslucentSprite((byte)(opacity * fade * (Pool ? 0.86 : 1)));
        foreach (var drop in m_drops)
        {
            if (grounded != (age >= drop.Land)) continue;
            if (grounded)
            {
                if (drop.Ground is <= 3840 or >= 5248) continue;
                var t = Pool ? Math.Min(1, (age + 4) / 36.0) : drop.Land;
                var point = game.ProjectView(m_x + drop.Vx * t, m_z + drop.Vz * t, drop.Ground);
                var x = ArcadeRenderer.SnapSpriteCoordinate(point.X);
                var y = ArcadeRenderer.SnapSpriteCoordinate(point.Y);
                var r = Pool ? Math.Max(1, (int)(drop.Size * t)) : drop.Size - 1;
                for (var dy = -r / 3; dy <= r / 3; dy++)
                for (var dx = -r; dx <= r; dx++)
                    if (dx * dx + dy * dy * 8 <= r * r)
                        screen.SetPixel(x + dx, y + dy, reds[dy < 0 ? 2 : Pool ? 1 : 2]);
            }
            else
            {
                // Short tapered streaks follow the ballistic trajectory.
                var tail = Math.Min(age, drop.Size * 0.52);
                for (var dt = tail; dt >= 0; dt -= 0.25)
                {
                    var t = age - dt;
                    var point = game.ProjectView(m_x + t * drop.Vx, m_z + t * drop.Vz,
                        m_y + t * (drop.Vy + Gravity * t));
                    int x = ArcadeRenderer.SnapSpriteCoordinate(point.X), y = ArcadeRenderer.SnapSpriteCoordinate(point.Y);
                    screen.SetPixel(x, y, reds[dt > tail * 0.6 ? 2 : 3]);
                    if (drop.Size >= 2 && dt < 0.65)
                    {
                        screen.SetPixel(x, y + 1, reds[1]);
                        screen.SetPixel(x + 1, y, reds[4]);
                    }
                }
            }
        }
        screen.EndTranslucentSprite();
    }
}
