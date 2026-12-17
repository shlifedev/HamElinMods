using System;
using System.Collections.Generic;
using System.Linq;

namespace HamWanted {
    internal enum Need { Oak, Apple, Iron, Potion, Seeds }

    internal sealed class Bounty {
        internal readonly Need Need;
        internal readonly int Quantity;
        internal readonly int Pay;

        internal Bounty(Need need, int quantity, int pay) {
            Need = need;
            Quantity = quantity;
            Pay = pay;
        }

        internal bool Matches(Thing item) {
            if (item == null || item.isDestroyed || item.Num <= 0 || !item.IsIdentified || item.c_isImportant
                || item.rarity >= Rarity.Legendary || item.IsHotItem || item == EClass.pc.held || item.isEquipped
                || item.IsInstalled || item.isNPCProperty || item.isLostProperty || !item.c_idRefCard.IsEmpty()
                || item.IsContainer || (item.things != null && item.things.Count > 0) || item.trait == null
                || item.trait.CanOnlyCarry || !item.trait.CanBeDropped || item.blessedState == BlessedState.Cursed
                || item.blessedState == BlessedState.Doomed) return false;
            if (item.trait.Decay != 0 && item.MaxDecay > 0 && (item.IsRotting || item.IsDecayed)) return false;
            switch (Need) {
                case Need.Oak: return item.id == "log" && item.material?.alias == "oak";
                case Need.Apple: return item.id == "apple" && item.MaxDecay > 0 && item.decay < item.MaxDecay / 4f;
                case Need.Iron: return item.id == "ingot" && item.material?.alias == "iron";
                case Need.Potion: return item.id == "potion" && item.blessedState == BlessedState.Blessed;
                case Need.Seeds: return item.trait is TraitSeed;
                default: return false;
            }
        }
    }

    internal sealed class Board {
        const string Prefix = "ham_wanted_";
        internal const int Bonus = 80;
        static readonly Bounty[] Supply = {
            new Bounty(Need.Oak, 3, 90), new Bounty(Need.Apple, 2, 75), new Bounty(Need.Iron, 2, 140)
        };
        static readonly Bounty[] Special = {
            new Bounty(Need.Potion, 1, 220), new Bounty(Need.Seeds, 4, 110)
        };

        readonly object player = EClass.player;
        readonly Chara carrier = EClass.pc;
        readonly int day = Today();
        internal readonly Bounty[] Orders;

        internal Board() {
            Orders = new[] { Supply[day % Supply.Length], Supply[(day + 1) % Supply.Length], Special[day % Special.Length] };
        }

        static int Today() {
            var date = EClass.world.date;
            return date.year * 10000 + date.month * 100 + date.day;
        }

        internal static bool Available() {
            return EClass.core && EClass.core.IsGameStarted && EClass.game != null && !EClass.game.isLoading
                && EClass.player != null && !EClass.player.simulatingZone && EClass.player.dialogFlags != null
                && EClass.world?.date != null && EClass.pc != null && !EClass.pc.isDead && EClass._map != null
                && EClass._zone != null && !EClass._zone.IsRegion && !EClass._zone.IsUserZone;
        }

        internal bool Current => Available() && ReferenceEquals(player, EClass.player)
            && ReferenceEquals(carrier, EClass.pc) && day == Today();

        static int Read(string key) {
            return EClass.player.dialogFlags.TryGetValue(Prefix + key, out int value) ? value : 0;
        }

        internal int Total => Read("total");
        internal bool Done(Bounty order) => Read("done_" + order.Need) == day;
        internal int Completed => Orders.Count(Done);
        internal int Reward(Bounty order) => order.Pay + (Completed == Orders.Length - 1 ? Bonus : 0);

        internal IEnumerable<Thing> Stacks(Bounty order) {
            foreach (Thing item in carrier.things)
                if (order.Matches(item)) yield return item;
        }

        internal bool Deliver(Bounty order, Thing item, string name, int reward) {
            if (!Current || !Orders.Contains(order) || Done(order) || Reward(order) != reward) return false;
            if (!Stacks(order).Any(t => ReferenceEquals(t, item)) || item.Num < order.Quantity
                || item.GetName(NameStyle.Full, 1) != name) return false;

            int before = carrier.GetCurrency();
            if (before > int.MaxValue - reward) return false;
            int count = item.Num;
            var flags = EClass.player.dialogFlags;
            int total = Total;
            bool consumed;
            try {
                carrier.ModCurrency(reward);
                if (carrier.GetCurrency() - before != reward) return false;
                if (count == order.Quantity) item.Destroy();
                else item.SetNum(count - order.Quantity);
            } finally {
                // A hook can throw after the game consumes the stack. Settle from the actual result.
                consumed = item.isDestroyed || item.Num == count - order.Quantity;
                if (consumed) {
                    flags[Prefix + "done_" + order.Need] = day;
                    flags[Prefix + "total"] = total + 1;
                } else {
                    int credited = carrier.GetCurrency() - before;
                    if (credited > 0) carrier.ModCurrency(-credited);
                }
            }
            return consumed;
        }
    }
}
