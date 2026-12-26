using System;
using System.Collections.Generic;

namespace GoldenAxe;

internal enum GearSlot { Weapon, Shield, Armor }

internal readonly record struct Equipment(int Weapon, int Shield, int Armor)
{
    internal bool IsValid => Weapon is >= 0 and <= 3 && Shield is >= 0 and <= 3 && Armor is >= 0 and <= 3;
    internal int ShieldRecharge => (10 - Shield * 2) * 60;

    internal int Level(GearSlot slot) => slot switch
    {
        GearSlot.Weapon => Weapon,
        GearSlot.Shield => Shield,
        _ => Armor
    };

    internal Equipment Equip(GearSlot slot, int level) => slot switch
    {
        GearSlot.Weapon => this with { Weapon = level },
        GearSlot.Shield => this with { Shield = level },
        _ => this with { Armor = level }
    };

    internal int Absorb(int damage) => Armor == 0 || damage <= 1 ? damage :
        Math.Max(1, damage - Math.Max(1, (damage * (5 + 10 * Armor) + 50) / 100));
}

internal readonly record struct GearDrop(GearSlot Slot, int Level, double X, double Z, double Y, int Tick)
{
    internal const int Limit = 12, Lifetime = 720, Landing = 24;
}

internal sealed partial class Game
{
    private readonly List<GearDrop> m_drops = [];
    private int m_defeated, m_dropped;
    internal IReadOnlyList<GearDrop> Drops => m_drops;

    private void DropEquipment(Fighter enemy)
    {
        // Keep the drop sequence independent of rendering, viewport and AI random rolls.
        if (IsCamp) return;
        bool elite = enemy.BossHealthLimit > 0 || enemy.Kind is ActorKind.Knight or ActorKind.BadBrother or ActorKind.DeathAdder;
        if (++m_defeated % 2 == 0 && !elite) return;
        int tier = m_data.StageNumber >= 13 ? 3 : m_data.StageNumber >= 7 ? 2 : 1;
        // Keep knockback drops inside the playable lane. Never place gear over a pit.
        double x = Math.Clamp(enemy.X, Progress + 16, Progress + 300);
        double z = FindFloor(x, enemy.Z);
        double floor = Ground(x, z);
        if (floor is <= 3840 or >= 5248) return;
        var slot = (GearSlot)(m_dropped++ % 3);
        if (m_drops.Count == GearDrop.Limit) m_drops.RemoveAt(0);
        m_drops.Add(new GearDrop(slot, tier, x, z, floor, TickCount));
        EmitSound(ArcadeSound.ItemDrop, enemy);
    }

    private void CollectEquipment(bool clearing = false)
    {
        for (int i = m_drops.Count - 1; i >= 0; i--)
        {
            var drop = m_drops[i];
            int age = TickCount - drop.Tick;
            if (age >= GearDrop.Lifetime || drop.X < Progress - 16)
            {
                m_drops.RemoveAt(i);
                continue;
            }
            if (!clearing && age < GearDrop.Landing) continue;

            // Prefer a real upgrade over healing, then the nearest player.
            // Equal distances keep player order, even on different co-op screens.
            Fighter collector = null;
            double nearest = double.MaxValue;
            bool upgrade = false;
            foreach (var player in Players)
            {
                if (player.Health <= 0 || player.State == FighterState.Respawning) continue;
                double dx = drop.X - player.X, dz = drop.Z - player.Z;
                // Sixteen depth units project to twelve pixels, the pickup radius.
                if (!clearing && (Math.Abs(dx) > 17 || Math.Abs(dz) > 16 || Math.Abs(drop.Y - player.Y) >= 8)) continue;
                bool better = player.Gear.Level(drop.Slot) < drop.Level;
                if (!better && (clearing || upgrade || player.Health >= HeroHealthLimit)) continue;
                double distance = dx * dx + dz * dz;
                if (better == upgrade && distance >= nearest) continue;
                nearest = distance;
                collector = player;
                upgrade = better;
            }
            if (collector == null) continue;
            if (upgrade)
            {
                collector.Gear = collector.Gear.Equip(drop.Slot, drop.Level);
                collector.GearNotice = (int)drop.Slot + 1;
                if (drop.Slot == GearSlot.Shield) collector.ShieldReadyTick = 0;
            }
            else
            {
                int heal = Math.Min(HeroHealthLimit - collector.Health, 2);
                collector.Health += heal;
                collector.GearNotice = -heal;
            }
            collector.GearPickupTick = TickCount;

            EmitSound(ArcadeSound.Pickup, collector);
            m_drops.RemoveAt(i);
        }
    }

    private bool BlockStrike(Fighter hero, Fighter attacker)
    {
        if (!hero.IsHero || hero.Gear.Shield == 0 || TickCount < hero.ShieldReadyTick ||
            !attacker.IsEnemy || (attacker.X - hero.X) * hero.Facing < 0 || hero.HeldBy != null)
            return false;
        hero.ShieldReadyTick = TickCount + hero.Gear.ShieldRecharge;
        EmitSound(ArcadeSound.SkeletonHit, hero);
        return true;
    }
}
