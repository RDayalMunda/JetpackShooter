using UnityEngine;

namespace JetpackShooter
{
    /// <summary>Puts a death into words: who did it, to whom, and with what.</summary>
    public static class KillMessage
    {
        /// <summary>For everyone, for example "Ram killed Bot 2 with Rifle".</summary>
        public static string ForAll(Fighter victim)
        {
            Fighter killer = victim.LastKiller;
            if (killer == null) return $"{victim.DisplayName} fell out of the arena";
            if (victim.LastDamage.Kind == AttackKind.Cheat) return $"{victim.DisplayName} was killed by a cheat";
            if (killer == victim) return $"{victim.DisplayName} was killed by their own {Weapon(victim.LastDamage)}";
            return victim.LastDamage.Kind == AttackKind.Execute
                ? $"{killer.DisplayName} executed {victim.DisplayName}"
                : $"{killer.DisplayName} killed {victim.DisplayName} with {Weapon(victim.LastDamage)}";
        }

        /// <summary>For the one who died.</summary>
        public static string ForVictim(Fighter victim)
        {
            Fighter killer = victim.LastKiller;
            if (killer == null) return "You fell";
            if (victim.LastDamage.Kind == AttackKind.Cheat) return "Killed by a cheat";
            if (killer == victim) return $"Killed by your own {Weapon(victim.LastDamage)}";
            return victim.LastDamage.Kind == AttackKind.Execute
                ? $"Executed by {killer.DisplayName}"
                : $"Killed by {killer.DisplayName} with {Weapon(victim.LastDamage)}";
        }

        static string Weapon(in DamageInfo damage) => damage.Kind switch
        {
            AttackKind.Melee => "a melee hit",
            AttackKind.Grenade => damage.Grenade switch
            {
                GrenadeKind.Mine => "Proximity Mine",
                GrenadeKind.Launched => "Grenade Launcher",
                _ => "Frag Grenade"
            },
            _ when damage.Weapon == null => "a gun",
            _ => damage.Headshot ? $"{damage.Weapon.displayName} (Headshot)" : damage.Weapon.displayName
        };
    }
}
