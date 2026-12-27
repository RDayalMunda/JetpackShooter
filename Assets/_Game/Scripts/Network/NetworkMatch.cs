using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace JetpackShooter
{
    /// <summary>
    /// Carries a match between devices. "Tell" goes from the host to the guests, "Ask" from a
    /// guest to the host, and "Send" from whoever does something to everyone else. It holds no
    /// rules: those are in <see cref="Match"/>.
    /// </summary>
    public class NetworkMatch : NetworkBehaviour
    {
        /// <summary>Stands for no fighter, for example as the attacker of someone who fell.</summary>
        public const byte Nobody = 255;

        const float MaxCloseDistance = 5f, MaxTakeDistance = 5f;

        [SerializeField] WeaponCatalog catalog;
        [SerializeField] float messagesPerSecond = 30f;

        // Only on the host: who is in the arena, and who asked before the host's arena was ready.
        readonly Dictionary<ulong, Fighter> guests = new Dictionary<ulong, Fighter>();
        readonly List<ulong> entered = new List<ulong>();
        readonly List<ulong> waiting = new List<ulong>();
        NetworkSession session;
        BaseRpcTarget audience;
        Match match;
        bool following;
        float untilSend;

        public WeaponCatalog Catalog => catalog;
        bool HasAudience => IsSpawned && IsServer && match != null && audience != null;
        bool CanAsk => IsSpawned && !IsServer && following;

        public override void OnNetworkSpawn() => session = NetworkManager.GetComponent<NetworkSession>();

        public override void OnNetworkDespawn()
        {
            Close();
            waiting.Clear();
        }

        /// <summary>Host: the match has begun, so guests can come in.</summary>
        public void Open(Match newMatch)
        {
            match = newMatch;
            foreach (ulong id in waiting.ToArray()) LetIn(id);
            waiting.Clear();
        }

        /// <summary>Guest: the arena is loaded, so ask for the match.</summary>
        public void Enter(Match newMatch)
        {
            match = newMatch;
            match.Prepare(this);
            EnterRpc();
        }

        /// <summary>The arena is about to be unloaded.</summary>
        public void Close()
        {
            match = null;
            following = false;
            guests.Clear();
            entered.Clear();
            UpdateAudience();
        }

        void UpdateAudience()
        {
            audience?.Dispose();
            audience = entered.Count > 0 ? RpcTarget.Group(entered.ToArray(), RpcTargetUse.Persistent) : null;
        }

        /// <summary>Host: someone is gone.</summary>
        public void RemovePlayer(ulong client)
        {
            waiting.Remove(client);
            if (entered.Remove(client)) UpdateAudience();
            if (guests.Remove(client, out Fighter fighter) && match != null) match.Remove(fighter);
        }

        // ---- Coming in ----

        [Rpc(SendTo.Server)]
        void EnterRpc(RpcParams info = default)
        {
            ulong client = info.Receive.SenderClientId;
            if (match == null) waiting.Add(client);
            else LetIn(client);
        }

        void LetIn(ulong client)
        {
            RoomMember member = session.Room.Find(client);
            if (member == null || entered.Contains(client)) return;

            // During the results there is nothing left to play, only to see.
            Fighter guest = match.IsPlaying ? match.AddGuest(member.Name) : null;
            WelcomeRpc(Describe(guest), RpcTarget.Single(client, RpcTargetUse.Temp));
            entered.Add(client);
            UpdateAudience();
            if (guest == null) return;
            guests[client] = guest;
            match.SpawnNow(guest);
        }

        MatchInfo Describe(Fighter guest)
        {
            var fighters = new FighterInfo[match.Fighters.Count];
            for (int i = 0; i < fighters.Length; i++) fighters[i] = Describe(match.Fighters[i], catalog);
            var items = new ItemInfo[match.Pickups.Items.Count];
            for (int i = 0; i < items.Length; i++) items[i] = Describe(match.Pickups.Items[i]);
            var circles = new float[match.Pickups.Circles.Count];
            for (int i = 0; i < circles.Length; i++) circles[i] = match.Pickups.Circles[i].EmptyLeft;
            var packs = new float[match.HealthPacks.Count];
            for (int i = 0; i < packs.Length; i++) packs[i] = match.HealthPacks[i].AwayLeft;
            var mines = new List<MineInfo>();
            foreach (Fighter fighter in match.Fighters)
                foreach (Grenade grenade in fighter.Combat.Flying)
                    if (grenade is Mine { IsStuck: true } mine) mines.Add(Describe(mine));
            return new MatchInfo
            {
                TimeLeft = match.TimeLeft,
                ResultsLeft = match.IsPlaying ? 0f : Mathf.Max(0.1f, match.ResultLeft),
                YourId = guest != null ? guest.Id : Nobody,
                Fighters = fighters, Items = items, Mines = mines.ToArray(), Circles = circles, Packs = packs
            };
        }

        static MineInfo Describe(Mine mine) => new MineInfo
        {
            Owner = mine.Owner.Id, Number = mine.Number, Position = mine.transform.position, Rotation = mine.transform.rotation
        };

        static FighterInfo Describe(Fighter fighter, WeaponCatalog catalog) => new FighterInfo
        {
            Id = fighter.Id, Life = fighter.Life, Name = fighter.DisplayName, Kills = fighter.Kills, Deaths = fighter.Deaths,
            InPlay = fighter.IsInPlay, Health = fighter.Health.Current, RespawnLeft = fighter.RespawnLeft,
            Weapon = catalog.NumberOf(fighter.Combat.CurrentWeapon),
            Position = fighter.transform.position, Yaw = fighter.transform.eulerAngles.y
        };

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        void WelcomeRpc(MatchInfo info, RpcParams target)
        {
            if (match == null) return;
            foreach (FighterInfo fighter in info.Fighters) Show(fighter, fighter.Id == info.YourId);
            for (int i = 0; i < info.Circles.Length; i++) match.Pickups.Circles[i].EmptyLeft = info.Circles[i];
            for (int i = 0; i < info.Packs.Length; i++) match.HealthPacks[i].StayAway(info.Packs[i]);
            foreach (ItemInfo item in info.Items) Show(item);
            foreach (MineInfo mine in info.Mines) match.Find(mine.Owner)?.Combat.ShowMine(mine.Number, mine.Position, mine.Rotation);
            following = true;
            match.Continue(info.TimeLeft, info.ResultsLeft);
        }

        void Show(in FighterInfo info, bool isLocal)
        {
            Fighter fighter = isLocal ? match.AddLocal(info.Id, info.Name) : match.AddRemote(info.Id, info.Name);
            fighter.Kills = info.Kills;
            fighter.Deaths = info.Deaths;
            fighter.RespawnLeft = info.RespawnLeft;
            fighter.Life = info.Life;
            if (!info.InPlay) return;
            fighter.Appear(info.Position, info.Yaw, info.Life, info.Health);
            ShowWeapon(fighter, info.Weapon);
        }

        void ShowWeapon(Fighter fighter, byte weapon)
        {
            WeaponDefinition definition = catalog.Find(weapon);
            if (definition != null) fighter.Combat.MirrorWeapon(definition);
        }

        // ---- Movement, many times a second ----

        void LateUpdate()
        {
            untilSend -= Time.unscaledDeltaTime;
            if (untilSend > 0f || match == null || !match.IsPlaying) return;
            untilSend = Mathf.Max(0f, untilSend + 1f / messagesPerSecond);
            if (HasAudience) SendSnapshot();
            else if (CanAsk && match.LocalPlayer.IsInPlay) MotionRpc(match.LocalPlayer.Motion, Pack(match.LocalPlayer.Combat));
        }

        void SendSnapshot()
        {
            int count = 0;
            foreach (Fighter fighter in match.Fighters)
            {
                if (!fighter.IsInPlay || !fighter.HasMotion || count == Snapshot.Entries.Length) continue;
                Snapshot.Entries[count++] = new Snapshot.Entry
                {
                    Id = fighter.Id, Weapon = catalog.NumberOf(fighter.Combat.CurrentWeapon), Motion = fighter.Motion
                };
            }
            SnapshotRpc(new Snapshot { TimeLeft = match.TimeLeft, Count = count }, audience);
        }

        [Rpc(SendTo.SpecifiedInParams, Delivery = RpcDelivery.Unreliable, InvokePermission = RpcInvokePermission.Server)]
        void SnapshotRpc(Snapshot snapshot, RpcParams target)
        {
            if (!following) return;
            match.SetTimeLeft(snapshot.TimeLeft);
            for (int i = 0; i < snapshot.Count; i++)
            {
                Snapshot.Entry entry = Snapshot.Entries[i];
                Fighter fighter = match.Find(entry.Id);
                if (fighter == null || !fighter.IsRemote) continue;
                fighter.Move(entry.Motion);
                ShowWeapon(fighter, entry.Weapon);
            }
        }

        [Rpc(SendTo.Server, Delivery = RpcDelivery.Unreliable)]
        void MotionRpc(Motion motion, PackedLoadout loadout, RpcParams info = default)
        {
            if (!TryGetGuest(info, out Fighter fighter) || motion.Life != fighter.Life) return;
            fighter.Move(motion);
            Mirror(fighter.Combat, loadout);
        }

        PackedLoadout Pack(PlayerCombat combat) => new PackedLoadout
        {
            First = catalog.Pack(combat.GunIn(0)), Second = catalog.Pack(combat.GunIn(1)),
            Slot = (byte)combat.CurrentSlot, Grenades = combat.Grenades, GiftCount = combat.GiftCount
        };

        /// <summary>Skips a message that does not know about the newest gift yet.</summary>
        bool Mirror(PlayerCombat combat, in PackedLoadout loadout)
        {
            if (loadout.GiftCount != combat.GiftCount) return false;
            Gun first = catalog.Unpack(loadout.First), second = catalog.Unpack(loadout.Second);
            if (first.Definition == null || second.Definition == null) return false;
            combat.Mirror(first, second, Mathf.Min(1, loadout.Slot), loadout.Grenades);
            return true;
        }

        bool TryGetGuest(RpcParams info, out Fighter fighter)
        {
            fighter = null;
            return match != null && guests.TryGetValue(info.Receive.SenderClientId, out fighter) && match.IsPlaying;
        }

        // ---- Who is here, life and death ----

        public void TellAdded(Fighter fighter)
        {
            if (HasAudience) AddedRpc(Describe(fighter, catalog), audience);
        }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        void AddedRpc(FighterInfo info, RpcParams target)
        {
            if (following) Show(info, false);
        }

        public void TellRemoved(Fighter fighter)
        {
            if (HasAudience) RemovedRpc(fighter.Id, audience);
        }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        void RemovedRpc(byte id, RpcParams target)
        {
            if (TryFind(id, out Fighter fighter)) match.Remove(fighter);
        }

        public void TellSpawned(Fighter fighter, byte place)
        {
            if (HasAudience) SpawnedRpc(fighter.Id, place, fighter.Life, audience);
        }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        void SpawnedRpc(byte id, byte place, byte life, RpcParams target)
        {
            if (TryFind(id, out Fighter fighter)) match.SpawnAt(fighter, place, life);
        }

        public void TellHurt(Fighter victim, Fighter attacker, in DamageInfo damage)
        {
            if (HasAudience) HurtRpc(victim.Id, attacker != null ? attacker.Id : Nobody, victim.Health.Current, damage.Amount, damage.Point, damage.Push, Pack(damage), audience);
        }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        void HurtRpc(byte victimId, byte attackerId, float healthLeft, float amount, Vector3 point, Vector3 push, PackedCause cause, RpcParams target)
        {
            if (!TryFind(victimId, out Fighter victim) || !victim.IsInPlay) return;
            Fighter attacker = match.Find(attackerId);
            var damage = new DamageInfo { Amount = amount, Point = point, Push = push, Attacker = attacker != null ? attacker.gameObject : null };
            Unpack(cause, ref damage);
            victim.Health.Apply(damage, healthLeft);
        }

        PackedCause Pack(in DamageInfo damage) => new PackedCause
        {
            Kind = damage.Kind, Grenade = damage.Grenade, Weapon = catalog.NumberOf(damage.Weapon), Headshot = (byte)(damage.Headshot ? 1 : 0)
        };

        void Unpack(in PackedCause cause, ref DamageInfo damage)
        {
            damage.Kind = cause.Kind;
            damage.Grenade = cause.Grenade;
            damage.Weapon = catalog.Find(cause.Weapon);
            damage.Headshot = cause.Headshot != 0;
        }

        public void TellFinished(float secondsToShow)
        {
            if (HasAudience) FinishedRpc(secondsToShow, audience);
        }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        void FinishedRpc(float secondsToShow, RpcParams target)
        {
            if (following) match.Finish(secondsToShow);
        }

        bool TryFind(byte id, out Fighter fighter)
        {
            fighter = following ? match.Find(id) : null;
            return fighter != null;
        }

        // ---- Attacks ----

        public void SendShot(Fighter fighter, in Shot shot)
        {
            if (CanAsk) ShotRpc(Pack(shot));
            else if (HasAudience) ShowShotRpc(fighter.Id, Pack(shot), audience);
        }

        PackedShot Pack(in Shot shot) => new PackedShot
        {
            Weapon = catalog.NumberOf(shot.Weapon), Muzzle = shot.Muzzle, Pitch = shot.Pitch, Yaw = shot.Yaw,
            Spread = shot.Spread, Seed = shot.Seed, Scoped = (byte)(shot.Scoped ? 1 : 0)
        };

        [Rpc(SendTo.Server, Delivery = RpcDelivery.Unreliable)]
        void ShotRpc(PackedShot shot, RpcParams info = default)
        {
            if (!TryGetGuest(info, out Fighter fighter)) return;
            Play(fighter, shot);
            ShowShotRpc(fighter.Id, shot, audience);
        }

        [Rpc(SendTo.SpecifiedInParams, Delivery = RpcDelivery.Unreliable, InvokePermission = RpcInvokePermission.Server)]
        void ShowShotRpc(byte id, PackedShot shot, RpcParams target)
        {
            // Whoever fired has seen it already.
            if (TryFind(id, out Fighter fighter) && fighter.IsRemote) Play(fighter, shot);
        }

        void Play(Fighter fighter, in PackedShot shot)
        {
            WeaponDefinition weapon = catalog.Find(shot.Weapon);
            if (weapon == null || !fighter.IsInPlay) return;
            fighter.Combat.Play(new Shot
            {
                Weapon = weapon, Muzzle = shot.Muzzle, Pitch = shot.Pitch, Yaw = shot.Yaw,
                Spread = shot.Spread, Seed = shot.Seed, Scoped = shot.Scoped != 0
            });
        }

        public void AskToStrike(Fighter victim, in DamageInfo damage)
        {
            if (!CanAsk) return;
            StrikeRpc(new StrikeClaim
            {
                Victim = victim.Id, Damage = damage.Amount, Point = damage.Point, Push = damage.Push, Cause = Pack(damage)
            });
        }

        [Rpc(SendTo.Server)]
        void StrikeRpc(StrikeClaim claim, RpcParams info = default)
        {
            if (!TryGetGuest(info, out Fighter attacker)) return;
            Fighter victim = match.Find(claim.Victim);
            if (victim == null || !victim.IsInPlay) return;

            float amount = claim.Damage;
            if (claim.Cause.Kind == AttackKind.Bullet)
            {
                WeaponDefinition weapon = catalog.Find(claim.Cause.Weapon);
                if (weapon == null) return;
                amount = Mathf.Min(amount, weapon.damage * BodyShape.HeadDamage);
            }
            else
            {
                // The dead cannot reach anyone, although their bullets can.
                bool close = Vector3.Distance(attacker.transform.position, victim.transform.position) < MaxCloseDistance;
                if (!attacker.IsInPlay || !close) return;
                if (claim.Cause.Kind == AttackKind.Execute) amount = victim.Health.Current;
            }
            var damage = new DamageInfo { Amount = amount, Point = claim.Point, Push = claim.Push, Attacker = attacker.gameObject };
            Unpack(claim.Cause, ref damage);
            victim.Health.TakeDamage(damage);
        }

        public void AskToFall(Fighter fighter)
        {
            if (CanAsk) FallRpc(fighter.Life);
        }

        [Rpc(SendTo.Server)]
        void FallRpc(byte life, RpcParams info = default)
        {
            if (TryGetGuest(info, out Fighter fighter) && fighter.IsInPlay && fighter.Life == life) fighter.Health.Kill();
        }

        public void SendThrow(Fighter fighter, GrenadeKind kind, byte number, Vector3 from, Vector3 velocity)
        {
            if (CanAsk) ThrowRpc(kind, number, from, velocity);
            else if (HasAudience) ShowThrowRpc(fighter.Id, kind, number, from, velocity, audience);
        }

        [Rpc(SendTo.Server)]
        void ThrowRpc(GrenadeKind kind, byte number, Vector3 from, Vector3 velocity, RpcParams info = default)
        {
            if (!TryGetGuest(info, out Fighter fighter) || !fighter.IsInPlay) return;
            fighter.Combat.Throw(kind, number, from, velocity);
            ShowThrowRpc(fighter.Id, kind, number, from, velocity, audience);
        }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        void ShowThrowRpc(byte id, GrenadeKind kind, byte number, Vector3 from, Vector3 velocity, RpcParams target)
        {
            if (TryFind(id, out Fighter fighter) && fighter.IsRemote) fighter.Combat.Throw(kind, number, from, velocity);
        }

        public void TellExploded(Fighter fighter, GrenadeKind kind, byte number, Vector3 center)
        {
            if (HasAudience) ExplodedRpc(fighter.Id, kind, number, center, audience);
        }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        void ExplodedRpc(byte id, GrenadeKind kind, byte number, Vector3 center, RpcParams target)
        {
            if (TryFind(id, out Fighter fighter)) fighter.Combat.Explode(kind, number, center);
        }

        public void TellStuck(Mine mine)
        {
            if (HasAudience) StuckRpc(Describe(mine), audience);
        }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        void StuckRpc(MineInfo info, RpcParams target)
        {
            if (TryFind(info.Owner, out Fighter fighter) && fighter.Combat.FindFlying(info.Number) is Mine mine) mine.StickAt(info.Position, info.Rotation);
        }

        public void AskToSetOff(Mine mine)
        {
            if (CanAsk) SetOffRpc(mine.Owner.Id, mine.Number);
        }

        [Rpc(SendTo.Server)]
        void SetOffRpc(byte owner, byte number, RpcParams info = default)
        {
            if (!TryGetGuest(info, out _)) return;
            Fighter fighter = match.Find(owner);
            if (fighter != null && fighter.Combat.FindFlying(number) is Mine mine) mine.Explode();
        }

        public void AskToBlockJet(Fighter victim)
        {
            if (CanAsk) BlockJetRpc(victim.Id);
        }

        [Rpc(SendTo.Server)]
        void BlockJetRpc(byte victimId, RpcParams info = default)
        {
            if (!TryGetGuest(info, out Fighter attacker)) return;
            Fighter victim = match.Find(victimId);
            if (victim != null) match.DecideJetBlock(attacker, victim);
        }

        public void TellJetBlocked(Fighter attacker, Fighter victim, float seconds)
        {
            if (HasAudience) JetBlockedRpc(attacker.Id, victim.Id, seconds, audience);
        }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        void JetBlockedRpc(byte attackerId, byte victimId, float seconds, RpcParams target)
        {
            if (TryFind(attackerId, out Fighter attacker) && TryFind(victimId, out Fighter victim)) match.ApplyJetBlock(attacker, victim, seconds);
        }

        public void TellPerks(Fighter fighter)
        {
            if (HasAudience) PerksRpc(fighter.Id, fighter.Perks, audience);
        }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        void PerksRpc(byte id, Perks perks, RpcParams target)
        {
            if (TryFind(id, out Fighter fighter)) fighter.Perks = perks;
        }

        public void TellHealed(Fighter fighter)
        {
            if (HasAudience) HealedRpc(fighter.Id, audience);
        }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        void HealedRpc(byte id, RpcParams target)
        {
            if (TryFind(id, out Fighter fighter) && fighter.IsInPlay) fighter.Health.ResetToFull();
        }

        // ---- Things to take ----

        public void AskToTake(Pickup item, PlayerCombat combat)
        {
            if (CanAsk) TakeRpc(item.Id, Pack(combat));
        }

        [Rpc(SendTo.Server)]
        void TakeRpc(ushort itemId, PackedLoadout loadout, RpcParams info = default)
        {
            if (!TryGetGuest(info, out Fighter fighter) || !fighter.IsInPlay) return;
            Pickup item = match.Pickups.Find(itemId);
            // The loadout is exact at this moment, so the old gun falls with the right bullets.
            if (item == null || !Mirror(fighter.Combat, loadout) || !item.CanReplace(fighter.Combat)) return;
            if (Vector3.Distance(item.transform.position, fighter.transform.position) < MaxTakeDistance) match.Take(fighter, item);
        }

        public void TellGift(Fighter fighter, in Gift gift)
        {
            if (!HasAudience) return;
            foreach (KeyValuePair<ulong, Fighter> guest in guests)
            {
                if (guest.Value != fighter) continue;
                var packed = new PackedGift { Kind = gift.Kind, Slot = (byte)gift.Slot, Amount = gift.Amount, Grenades = gift.Grenades };
                if (gift.HasGun) packed.Gun = catalog.Pack(gift.Gun);
                GiftRpc(packed, RpcTarget.Single(guest.Key, RpcTargetUse.Temp));
            }
        }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        void GiftRpc(PackedGift gift, RpcParams target)
        {
            if (!following) return;
            var received = new Gift { Kind = gift.Kind, Slot = gift.Slot, Amount = gift.Amount, Grenades = gift.Grenades };
            if (received.HasGun) received.Gun = catalog.Unpack(gift.Gun);
            match.LocalPlayer.Combat.Receive(received);
        }

        ItemInfo Describe(Pickup item)
        {
            var info = new ItemInfo
            {
                Id = item.Id, Grenades = item.Grenades, Circle = ItemInfo.NoCircle, Falling = (byte)(item.IsFalling ? 1 : 0),
                Position = item.transform.position, Rotation = item.transform.rotation, Velocity = item.Velocity, Gun = catalog.Pack(item.Gun)
            };
            for (int i = 0; i < match.Pickups.Circles.Count; i++)
                if (match.Pickups.Circles[i] == item.Circle) info.Circle = (byte)i;
            return info;
        }

        void Show(in ItemInfo info)
        {
            SpawnerCircle circle = info.Circle != ItemInfo.NoCircle ? match.Pickups.Circles[info.Circle] : null;
            Pickup item = match.Pickups.Place(info.Id, catalog.Unpack(info.Gun), info.Grenades, info.Position, info.Rotation, 0f, circle);
            if (info.Falling != 0) item.Throw(info.Velocity);
        }

        public void TellPlaced(Pickup item)
        {
            if (HasAudience) PlacedRpc(Describe(item), audience);
        }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        void PlacedRpc(ItemInfo info, RpcParams target)
        {
            if (following) Show(info);
        }

        public void TellChanged(Pickup item)
        {
            if (HasAudience) ChangedRpc(item.Id, catalog.Pack(item.Gun), item.Grenades, audience);
        }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        void ChangedRpc(ushort id, PackedGun gun, GrenadeSet grenades, RpcParams target)
        {
            Pickup item = following ? match.Pickups.Find(id) : null;
            if (item != null) item.SetContent(catalog.Unpack(gun), grenades);
        }

        public void TellSettled(Pickup item)
        {
            if (HasAudience) SettledRpc(item.Id, item.transform.position, item.transform.rotation, audience);
        }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        void SettledRpc(ushort id, Vector3 position, Quaternion rotation, RpcParams target)
        {
            Pickup item = following ? match.Pickups.Find(id) : null;
            if (item != null) item.Settle(position, rotation);
        }

        public void TellRemoved(Pickup item)
        {
            if (HasAudience) ItemRemovedRpc(item.Id, audience);
        }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        void ItemRemovedRpc(ushort id, RpcParams target)
        {
            Pickup item = following ? match.Pickups.Find(id) : null;
            if (item != null) match.Pickups.Remove(item);
        }

        public void TellPackTaken(int pack, Fighter fighter)
        {
            if (HasAudience) PackTakenRpc((byte)pack, fighter.Id, audience);
        }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        void PackTakenRpc(byte pack, byte id, RpcParams target)
        {
            if (TryFind(id, out Fighter fighter)) match.HealthPacks[pack].Heal(fighter);
        }
    }
}
