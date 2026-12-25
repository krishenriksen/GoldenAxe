using System;

namespace GoldenAxe;

/// <summary>The Hollow Sun. Each even-numbered camp belongs to the battle before it.</summary>
internal static class NorthCampaign
{
    internal const int Bay = 13, Wood = 15, Pass = 17, Glacier = 19, Keep = 21;
    internal const int FirstPage = 4, LastPage = 9;
    internal const int Mariner = -6, Duelist = -7, Veyra = -8, Aurel = -9;
    internal const int StrikeTick = 48, StormRadius = 31, SunHalfWidth = 12;

    internal static bool Includes(int area) => area is Bay or Wood or Pass or Glacier or Keep;
    internal static bool HasCamp(int area) => Includes(area) && area != Keep;

    internal static int[] Stops(int area) => area switch
    {
        Bay => [4096, 4312, 4520, 4720, 4896],
        Wood => [4096, 4280, 4504, 4776, 4984],
        Pass => [4096, 4296, 4528, 4736, 4952],
        Glacier => [4096, 4288, 4480, 4672, 4864],
        Keep => [4096, 4304, 4488, 4688, 4904],
        _ => throw new ArgumentOutOfRangeException(nameof(area))
    };

    internal static SpawnDefinition[] Waves(int area, int[] stops)
    {
        SpawnDefinition At(int gate, int kind, int x, int depth, int health = 0) =>
            new(stops[gate], stops[gate] + x, 4096 + depth, health, kind);
        const int bottle = RiftCampaign.Bottle, food = RiftCampaign.Food;
        const int raider = RiftCampaign.Raider, wraith = RiftCampaign.Wraith;
        return area switch
        {
            Bay => [
                At(0, Mariner, 248, 156, 20), At(0, raider, 295, 182, 14),
                At(1, raider, 30, 144, 14), At(1, Mariner, 266, 176, 20), At(1, bottle, 218, 154),
                At(2, Mariner, 280, 137, 18), At(2, Mariner, 228, 185, 18),
                At(3, raider, 33, 166, 16), At(3, raider, 279, 147, 16), At(3, food, 220, 174),
                At(4, Mariner, 282, 169, 30), At(4, Duelist, 241, 130, 16)
            ],
            Wood => [
                At(0, Duelist, 236, 148, 14), At(0, Duelist, 290, 180, 14),
                At(1, wraith, 285, 172, 16), At(1, Duelist, 31, 148, 18),
                At(2, Mariner, 256, 150, 22), At(2, Duelist, 290, 180, 16), At(2, bottle, 210, 169),
                At(3, Duelist, 27, 180, 16), At(3, wraith, 275, 136, 18), At(3, food, 230, 160),
                At(4, Duelist, 262, 152, 26), At(4, Duelist, 30, 172, 18), At(4, wraith, 290, 184, 16)
            ],
            Pass => [
                At(0, Mariner, 254, 184, 22), At(0, Duelist, 284, 140, 16),
                At(1, Mariner, 33, 143, 18), At(1, Mariner, 274, 177, 22), At(1, bottle, 206, 154),
                At(2, Duelist, 232, 150, 16), At(2, Duelist, 288, 180, 18), At(2, Duelist, 29, 138, 14),
                At(3, Mariner, 275, 156, 22), At(3, food, 200, 176),
                At(4, Veyra, 283, 158, 72), At(4, bottle, 42, 136)
            ],
            Glacier => [
                At(0, wraith, 277, 156, 16), At(0, Duelist, 235, 182, 18),
                At(1, Mariner, 265, 172, 24), At(1, raider, 34, 144, 20),
                At(2, Mariner, 253, 155, 20), At(2, wraith, 290, 183, 18), At(2, bottle, 196, 137),
                At(3, Duelist, 31, 157, 16), At(3, Duelist, 280, 187, 18), At(3, food, 213, 176),
                At(4, Mariner, 270, 180, 28), At(4, wraith, 242, 141, 18), At(4, Mariner, 27, 154, 20)
            ],
            Keep => [
                At(0, Duelist, 236, 138, 18), At(0, Mariner, 283, 180, 24),
                At(1, wraith, 286, 145, 18), At(1, Mariner, 32, 180, 22), At(1, bottle, 214, 154),
                At(2, Duelist, 32, 139, 16), At(2, Duelist, 242, 184, 16), At(2, Mariner, 288, 153, 22),
                At(3, Mariner, 268, 144, 20), At(3, Duelist, 235, 183, 20), At(3, food, 190, 160),
                At(4, Aurel, 274, 156, 104), At(4, bottle, 33, 138)
            ],
            _ => throw new ArgumentOutOfRangeException(nameof(area))
        };
    }

    // Use the existing theft, wake-up, chase and escape rules. The two sides
    // alternate which thief carries food. Later camps add a third thief.
    internal static SpawnDefinition[] Camp(int area, int end)
    {
        if (!HasCamp(area)) return [];
        bool west = area is Bay or Pass;
        SpawnDefinition Thief(bool left, bool food, int depth) =>
            new(0, end + (left ? -20 : 340), 4096 + depth, food ? 0x1000 : 0x2000, food ? 0x17d00 : 0x17c7c);
        var spot = new SpawnDefinition(0, end + (west ? 112 : 142), 4272, 0, 0x2b0ae);
        var first = Thief(west, false, 188);
        var second = Thief(!west, true, 209);
        return area < Pass ? [spot, first, second] : [spot, first, second, Thief(!west, false, 174)];
    }

    internal static int Inset(int area, int column) => area switch
    {
        Bay => column % 40 is >= 12 and < 23 ? 2 : 0,
        Wood => column % 32 < 9 ? 2 : 1,
        Pass => column is > 24 and < 98 ? 2 : 0,
        Glacier => Math.Max(0, 2 - Math.Abs(column % 30 - 15) / 4),
        Keep => column % 24 < 5 ? 2 : 0,
        _ => throw new ArgumentOutOfRangeException(nameof(area))
    };

    internal static bool InStrike(Fighter boss, Fighter player)
    {
        double x = player.X - boss.TargetX, z = player.Z - boss.TargetZ;
        return boss.Kind == ActorKind.Stormcaller
            ? x * x + z * z <= StormRadius * StormRadius
            : Math.Abs(x) <= SunHalfWidth || Math.Abs(z) <= SunHalfWidth;
    }
}
