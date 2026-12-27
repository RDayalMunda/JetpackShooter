#if UNITY_EDITOR || CHEATS
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace JetpackShooter
{
    /// <summary>
    /// Understands and carries out what is typed in the cheat terminal: an action, then who, then
    /// what, for example "give 1 m4a1". It only changes things through the host's match, which
    /// tells the other devices.
    /// </summary>
    public class CheatCommands
    {
        const string Help =
            "Who: me or 0, a number from \"players\", or all\n" +
            "give me m4a1  |  take me m4a1\n" +
            "give 1 mine 3  |  take 1 mine   (also frag, flash)\n" +
            "make me god  |  make me human\n" +
            "give 1 unlimited ammo  |  take 1 unlimited ammo\n" +
            "give 1 unlimited fuel  |  take 1 unlimited fuel\n" +
            "drain 1  |  undrain 1\n" +
            "heal 1,  kill 1,  reset 1\n" +
            "bots dummy   (also easy, normal, hard)\n" +
            "players,  help";

        /// <summary>A command that cannot be carried out, with the reason for the person who typed it.</summary>
        class Mistake : Exception
        {
            public Mistake(string message) : base(message) { }
        }

        readonly Match match;
        /// <summary>Someone's place in this list is their number. It never changes, even when others leave.</summary>
        readonly List<Fighter> numbered = new List<Fighter>();

        public CheatCommands(Match match) => this.match = match;

        /// <summary>Returns what to show in the terminal.</summary>
        public string Run(string line)
        {
            string[] words = line.ToLowerInvariant().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0) return "";
            if (!match.Decides) return "Only the host can use cheats.";
            if (!match.IsPlaying) return "The match is not running.";

            foreach (Fighter fighter in match.Fighters)
                if (!numbered.Contains(fighter)) numbered.Add(fighter);
            try
            {
                return Run(words);
            }
            catch (Mistake mistake)
            {
                return mistake.Message;
            }
        }

        string Run(string[] words)
        {
            switch (words[0])
            {
                case "help": return Help;
                case "players": return ListPlayers();
                case "bots": return SetBots(words);
                case "give": return ForEach(words, "give me m4a1", Give);
                case "take": return ForEach(words, "take me m4a1", Take);
                case "make": return ForEach(words, "make me god", Make);
                case "drain": return ForEach(words, "drain 1", (who, what) => Drain(who, true));
                case "undrain": return ForEach(words, "undrain 1", (who, what) => Drain(who, false));
                case "heal": return ForEach(words, "heal me", Heal);
                case "kill": return ForEach(words, "kill 1", Kill);
                case "reset": return ForEach(words, "reset 1", Reset);
                default: throw new Mistake($"There is no command \"{words[0]}\". Type help for the list.");
            }
        }

        /// <summary>Does something to everyone the second word stands for. One failure does not stop the others.</summary>
        string ForEach(string[] words, string example, Func<Fighter, string[], string> action)
        {
            bool needsMore = example.Split(' ').Length > 2;
            if (words.Length < 2 || (needsMore && words.Length < 3)) throw new Mistake($"Write it like this: {example}");
            if (!needsMore && words.Length > 2) throw new Mistake($"Write it like this: {example}");

            string[] what = words.Skip(2).ToArray();
            var answers = new List<string>();
            foreach (Fighter fighter in FindAll(words[1]))
            {
                try
                {
                    answers.Add(action(fighter, what));
                }
                catch (Mistake mistake)
                {
                    answers.Add(mistake.Message);
                }
            }
            return string.Join("\n", answers.Distinct());
        }

        List<Fighter> FindAll(string who)
        {
            if (who == "all") return match.Fighters.ToList();
            if (who == "me") return new List<Fighter> { match.LocalPlayer };
            if (!int.TryParse(who, out int number)) throw new Mistake($"\"{who}\" is nobody. Use me, a number or all.");
            if (number < 0 || number >= numbered.Count) throw new Mistake($"There is no player {number}. Type players for the list.");
            if (!match.Fighters.Contains(numbered[number])) throw new Mistake($"{numbered[number].DisplayName} has left the match.");
            return new List<Fighter> { numbered[number] };
        }

        string ListPlayers()
        {
            var list = new StringBuilder();
            for (int i = 0; i < numbered.Count; i++)
            {
                Fighter fighter = numbered[i];
                if (!match.Fighters.Contains(fighter)) continue;
                if (list.Length > 0) list.Append('\n');
                list.Append($"{i}  {fighter.DisplayName}");
                if (fighter == match.LocalPlayer) list.Append(" (me)");
                if (fighter.Perks != Perks.None) list.Append($"  [{fighter.Perks}]");
            }
            return list.ToString();
        }

        string SetBots(string[] words)
        {
            if (words.Length != 2 || !Enum.TryParse(words[1], true, out BotDifficulty level) || !Enum.IsDefined(typeof(BotDifficulty), level))
                throw new Mistake("Write it like this: bots dummy. Also easy, normal or hard.");
            List<Fighter> bots = match.Fighters.Where(fighter => fighter.IsBot).ToList();
            if (bots.Count == 0) throw new Mistake("There are no bots in this match.");
            foreach (Fighter bot in bots) bot.GetComponent<BotBrain>().SetDifficulty(level);
            return $"All bots are {level} now.";
        }

        string Give(Fighter who, string[] what)
        {
            if (TryFindPerk(what, out Perks perk)) return SetPerk(who, perk, true);
            if (TryFindThrowable(what, 1, out GrenadeKind kind, out int count))
            {
                RequireInPlay(who);
                int taken = who.Combat.AddGrenades(GrenadeSet.Of(kind, count)).Total;
                return taken > 0 ? $"{who.DisplayName} got {taken} x {kind}." : $"{who.DisplayName} cannot carry more.";
            }
            WeaponDefinition weapon = FindWeapon(what);
            RequireInPlay(who);
            who.Combat.GiveGun(weapon);
            return $"{who.DisplayName} got the {weapon.displayName}.";
        }

        string Take(Fighter who, string[] what)
        {
            if (TryFindPerk(what, out Perks perk)) return SetPerk(who, perk, false);
            if (TryFindThrowable(what, byte.MaxValue, out GrenadeKind kind, out int count))
            {
                RequireInPlay(who);
                int lost = Math.Min(count, who.Combat.Grenades[kind]);
                if (lost == 0) return $"{who.DisplayName} has no {kind}.";
                who.Combat.LoseGrenades(GrenadeSet.Of(kind, lost));
                return $"{who.DisplayName} lost {lost} x {kind}.";
            }
            WeaponDefinition weapon = FindWeapon(what);
            RequireInPlay(who);
            if (who.Combat.SlotOf(weapon) < 0) return $"{who.DisplayName} does not have the {weapon.displayName}.";
            return who.Combat.LoseGun(weapon) ? $"{who.DisplayName} lost the {weapon.displayName}."
                : $"{who.DisplayName} has only the two starting pistols, and keeps them.";
        }

        string Make(Fighter who, string[] what)
        {
            if (what.Length == 1 && what[0] == "god") return SetPerk(who, Perks.God, true);
            if (what.Length == 1 && what[0] == "human") return SetPerk(who, Perks.God, false);
            throw new Mistake("Write it like this: make me god, or make me human.");
        }

        string SetPerk(Fighter who, Perks perk, bool on)
        {
            match.SetPerks(who, on ? who.Perks | perk : who.Perks & ~perk);
            if (perk == Perks.God) return on ? $"{who.DisplayName} is a god." : $"{who.DisplayName} is human.";
            string what = perk == Perks.UnlimitedAmmo ? "unlimited ammo" : "unlimited fuel";
            return on ? $"{who.DisplayName} has {what}." : $"{who.DisplayName} no longer has {what}.";
        }

        string Drain(Fighter who, bool drained)
        {
            RequireInPlay(who);
            match.SetJetBlock(who, drained);
            return drained ? $"{who.DisplayName}'s jetpack is drained." : $"{who.DisplayName}'s jetpack works again.";
        }

        string Heal(Fighter who, string[] what)
        {
            RequireInPlay(who);
            match.HealFully(who);
            return $"{who.DisplayName} has full health.";
        }

        string Kill(Fighter who, string[] what)
        {
            RequireInPlay(who);
            who.Health.Kill(new DamageInfo { Attacker = who.gameObject, Kind = AttackKind.Cheat });
            return $"{who.DisplayName} is dead.";
        }

        string Reset(Fighter who, string[] what)
        {
            match.SetPerks(who, Perks.None);
            if (who.IsInPlay && who.JetBlockLeft > 0f) match.SetJetBlock(who, false);
            return $"{who.DisplayName} has no cheats now.";
        }

        static void RequireInPlay(Fighter who)
        {
            if (!who.IsInPlay) throw new Mistake($"{who.DisplayName} is dead right now. Try again after the respawn.");
        }

        static bool TryFindPerk(string[] what, out Perks perk)
        {
            perk = Perks.None;
            if (what[0] != "unlimited") return false;
            if (what.Length == 2 && what[1] == "ammo") perk = Perks.UnlimitedAmmo;
            else if (what.Length == 2 && what[1] == "fuel") perk = Perks.UnlimitedFuel;
            else throw new Mistake("Unlimited what? Write unlimited ammo or unlimited fuel.");
            return true;
        }

        /// <summary>A kind of throwable, and maybe a number after it.</summary>
        static bool TryFindThrowable(string[] what, int usualCount, out GrenadeKind kind, out int count)
        {
            count = usualCount;
            kind = default;
            switch (what[0])
            {
                case "frag": case "frags": kind = GrenadeKind.Frag; break;
                case "flash": case "flashes": kind = GrenadeKind.Flash; break;
                case "mine": case "mines": kind = GrenadeKind.Mine; break;
                default: return false;
            }
            if (what.Length == 1) return true;
            if (what.Length == 2 && int.TryParse(what[1], out count) && count > 0 && count <= byte.MaxValue) return true;
            throw new Mistake($"Write it like this: {what[0]} 3");
        }

        /// <summary>
        /// Finds a gun by its name or its type, such as "m4a1" or "rifle". Spaces and dashes do not
        /// matter, and the last part is enough when only one gun ends with it.
        /// </summary>
        WeaponDefinition FindWeapon(string[] what)
        {
            string typed = Simple(string.Concat(what));
            IReadOnlyList<WeaponDefinition> all = match.Link.Catalog.Weapons;
            WeaponDefinition exact = all.FirstOrDefault(weapon => Simple(weapon.displayName) == typed || Simple(weapon.name) == typed);
            if (exact != null) return exact;
            List<WeaponDefinition> similar = all.Where(weapon => Simple(weapon.displayName).EndsWith(typed) || Simple(weapon.name).EndsWith(typed)).ToList();
            if (similar.Count == 1) return similar[0];
            throw new Mistake($"There is no \"{string.Join(" ", what)}\". Guns: {string.Join(", ", all.Select(weapon => Simple(weapon.displayName)))}. Throwables: frag, flash, mine.");
        }

        static string Simple(string name) => name.Replace(" ", "").Replace("-", "").ToLowerInvariant();
    }
}
#endif
