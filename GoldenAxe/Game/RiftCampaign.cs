using System;

namespace GoldenAxe;

/// <summary>The browser's second campaign uses stage numbers as checkpoint IDs.
/// The original five areas, including the camps between them, keep IDs 0–4.</summary>
internal static class RiftCampaign
{
    internal const int Strand = 10, Vault = 11, Foundry = 12;
    internal const int CameraY = -704;
    internal const int QuakeTick = 42, QuakeRadius = 81;
    internal const int Raider = -1, Wraith = -2, Guardian = -3, Bottle = -4, Food = -5;

    internal static bool Includes(int area) => area is >= Strand and <= Foundry || NorthCampaign.Includes(area);
    internal static int PageAfter(int area) => NorthCampaign.Includes(area)
        ? NorthCampaign.FirstPage + (area - NorthCampaign.Bay) / 2 + 1
        : area - Strand + 1;

    internal static int[] Stops(int area) => area switch
    {
        Strand => [4096, 4344, 4608, 4840],
        Vault => [4096, 4304, 4512, 4704, 4928],
        Foundry => [4096, 4320, 4592, 4880],
        _ => NorthCampaign.Stops(area)
    };

    // Depth is measured across the walkable strip. Each gate must be cleared
    // before the next trigger can scroll into view.
    internal static SpawnDefinition[] Waves(int area, int[] stops)
    {
        SpawnDefinition At(int gate, int kind, int x, int depth, int health = 0) =>
            new(stops[gate], stops[gate] + x, 4096 + depth, health, kind);
        return area switch
        {
            Strand => [
                At(0, Raider, 255, 146, 14), At(0, Raider, 293, 180, 14),
                At(1, Raider, 24, 164, 16), At(1, Raider, 275, 134, 16), At(1, Bottle, 224, 172),
                At(2, Raider, 272, 184, 20), At(2, Wraith, 230, 126, 14), At(2, Food, 195, 154),
                At(3, Raider, 278, 152, 32), At(3, Raider, 38, 178, 18), At(3, Wraith, 240, 128, 16)
            ],
            Vault => [
                At(0, Wraith, 248, 132, 16), At(0, Wraith, 293, 185, 16),
                At(1, Wraith, 36, 161, 18), At(1, Raider, 282, 181, 22), At(1, Bottle, 217, 134),
                At(2, Wraith, 230, 152, 16), At(2, Wraith, 289, 186, 16), At(2, Wraith, 34, 128, 14),
                At(3, Raider, 279, 146, 22), At(3, Food, 225, 172),
                At(4, Wraith, 246, 128, 24), At(4, Guardian, 285, 172, 44)
            ],
            Foundry => [
                At(0, Guardian, 264, 164, 36), At(0, Bottle, 190, 132),
                At(1, Raider, 232, 136, 20), At(1, Raider, 290, 182, 20), At(1, Wraith, 24, 157, 18),
                At(2, Guardian, 267, 155, 40), At(2, Wraith, 36, 183, 20), At(2, Food, 206, 164),
                At(3, Guardian, 270, 156, 88), At(3, Bottle, 45, 136)
            ],
            _ => NorthCampaign.Waves(area, stops)
        };
    }

    // One column per eight world units. The outer walls curve inward at the
    // rocks, archway and furnace. Keep a continuous central lane for the party.
    internal static byte[] Floor(int area)
    {
        var heights = new byte[256 * 64];
        for (int column = 0; column < 256; column++)
        {
            int inset = area switch
            {
                Strand => Math.Max(0, 2 - Math.Abs(column % 36 - 18) / 5),
                Vault => column % 32 is < 6 or > 26 ? 2 : 0,
                Foundry => column is > 40 and < 63 or > 92 and < 110 ? 2 : 0,
                _ => NorthCampaign.Inset(area, column)
            };
            // Floor Y = 4848, projected feet range from 126 to 198.
            Array.Fill(heights, (byte)158, column * 64 + 29 + inset, 12 - inset);
        }
        return heights;
    }

    internal static void Spawn(Game game, SpawnDefinition entry)
    {
        if (entry.Routine is Bottle or Food)
        {
            bool meal = entry.Routine == Food;
            var pickup = game.Add(meal ? ActorKind.Food : ActorKind.Potion, Moves.Thief,
                meal ? 0x7f : 0x4a, 1, entry.X, entry.Z);
            pickup.Animation.Play(meal ? 0x18722 : 0x1870a);
            return;
        }

        // Reuse the proven collision and recovery scripts for similarly built
        // fighters. The attacks, spacing and visual poses are selected separately.
        var (kind, moves, palette) = entry.Routine switch
        {
            NorthCampaign.Mariner => (ActorKind.TuskMariner, Moves.Heninger, 0x1b),
            NorthCampaign.Duelist => (ActorKind.FoxDuelist, Moves.Amazon, 0x63),
            NorthCampaign.Veyra => (ActorKind.Stormcaller, Moves.Amazon, 0x63),
            NorthCampaign.Aurel => (ActorKind.HollowKing, Moves.Brother, 0x38),
            Raider => (ActorKind.ReefRaider, Moves.Heninger, 0x1b),
            Wraith => (ActorKind.ThornWraith, Moves.Amazon, 0x63),
            Guardian => (ActorKind.ForgeBull, Moves.Brother, 0x38),
            _ => throw new ArgumentOutOfRangeException(nameof(entry))
        };
        var hp = entry.Parameter * (game.Players.Length + 3) / 4;
        var enemy = game.Add(kind, moves, palette, hp, entry.X, entry.Z);
        enemy.Facing = entry.X < game.Leader.X ? 1 : -1;
        enemy.NextSpecial = 48 + enemy.Id * 7;
        if (game.Boss && kind is ActorKind.ForgeBull or ActorKind.Stormcaller or ActorKind.HollowKing)
        {
            enemy.BossHealthLimit = enemy.Health;
            enemy.NextSpecial = kind == ActorKind.ForgeBull ? 55 : 28;
        }
    }
}

/// <summary>Page zero follows the album. The last page closes the adventure.</summary>
internal sealed class RiftMap(int page) : IArcadeMap
{
    internal int Page { get; } = page;
    internal const double Duration = 9;
    internal double Time { get; private set; }
    public bool AdvanceTo(double seconds) => seconds < Duration;
    public void Draw(PixelScreenData screen, int[] shades, double elapsedSeconds)
    {
        Time = Math.Clamp(elapsedSeconds, 0, Duration);
        screen.ClearBgraFrame();
    }
    public void Dispose() { }
}
