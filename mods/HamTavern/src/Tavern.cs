using System;
using System.Collections.Generic;
using System.Linq;

namespace HamTavern {
    internal enum Taste { Fresh, Traits, Luxury, Blessed }

    internal sealed class Tavern {
        const string Prefix = "ham_tavern_";
        internal const int Critic = 4;
        internal const int CriticReputation = 4;
        readonly object player = EClass.player;
        readonly Chara Host = EClass.pc;
        internal readonly int Day = Today();

        static int Today() {
            var date = EClass.world.date;
            return date.year * 10000 + date.month * 100 + date.day;
        }

        internal static bool Available() {
            return EClass.core && EClass.core.IsGameStarted && EClass.game != null && !EClass.game.isLoading
                && EClass.player != null && !EClass.player.simulatingZone && EClass.player.dialogFlags != null && EClass.world?.date != null
                && EClass.pc != null && !EClass.pc.isDead
                && EClass._map != null && EClass._zone != null && !EClass._zone.IsRegion && EClass._zone.IsPCFactionOrTent;
        }

        internal bool Current => Available() && ReferenceEquals(player, EClass.player)
            && ReferenceEquals(Host, EClass.pc) && Day == Today();

        int Read(string name) {
            return EClass.player.dialogFlags.TryGetValue(Prefix + name, out int value) ? value : 0;
        }

        internal int Reputation => Read("reputation");
        internal int Visits(int guest) => Read("visits_" + guest);
        internal bool Served(int guest) => Read("served_" + guest) == Day;
        internal Taste Special => (Taste)((Day + 2) % 4);
        internal bool Market => Day % 3 == 1;
        internal bool Festival => Day % 3 == 2;
        internal Taste Favorite(int guest) => guest == Critic ? Special : (Taste)guest;

        internal IEnumerable<int> Guests() {
            yield return Day % 4;
            yield return (Day + 1) % 4;
            if (Reputation >= CriticReputation) yield return Critic;
        }

        internal IEnumerable<Thing> Meals() {
            foreach (Thing meal in Host.things) {
                if (meal == null || meal.isDestroyed || meal.Num <= 0 || !(meal.trait is TraitFoodPrepared)) continue;
                if (meal.c_isImportant || meal.IsHotItem || meal.isEquipped || meal == Host.held || meal.IsInstalled
                    || meal.isNPCProperty || meal.isLostProperty || !meal.c_idRefCard.IsEmpty() || meal.IsContainer
                    || (meal.things != null && meal.things.Count > 0) || meal.trait.CanOnlyCarry || !meal.trait.CanBeDropped) continue;
                if (meal.trait.Decay != 0 && meal.MaxDecay > 0 && (meal.IsRotting || meal.IsDecayed)) continue;
                if (!meal.IsIdentified || meal.blessedState == BlessedState.Cursed
                    || meal.blessedState == BlessedState.Doomed || !Host.CanEat(meal, true)) continue;
                yield return meal;
            }
        }

        internal static int Traits(Thing meal) {
            int count = 0;
            if (meal.elements?.dict != null) {
                foreach (Element e in meal.elements.dict.Values)
                    if (e != null && e.Value > 0 && e.source != null
                        && (e.source.category == "food" || e.source.group == "FOOD" || e.source.alias == "nutrition")) count++;
            }
            return count;
        }

        internal static bool Matches(Thing meal, Taste taste) {
            switch (taste) {
                case Taste.Fresh: return meal.trait.Decay == 0 || meal.MaxDecay <= 0 || meal.decay < meal.MaxDecay / 4f;
                case Taste.Traits: return Traits(meal) >= 2;
                case Taste.Luxury: return meal.GetPrice() >= 100;
                default: return meal.blessedState == BlessedState.Blessed;
            }
        }

        internal int Price(int guest, Thing meal) {
            return Math.Min(500, Math.Max(1, meal.GetPrice())) + 20 + 5 * Math.Min(Visits(guest), 5)
                + (Matches(meal, Favorite(guest)) ? 25 : 0) + (Matches(meal, Special) ? 25 : 0)
                + (Market ? 40 : 0) + (guest == Critic ? 60 : 0);
        }

        internal int Fame(int guest, Thing meal) {
            return 1 + (Matches(meal, Favorite(guest)) ? 1 : 0) + (Festival ? 1 : 0);
        }

        internal bool Serve(int guest, Thing meal, string name, int price, int fame) {
            if (!Current || !Guests().Contains(guest) || Served(guest)) return false;
            if (!Meals().Any(item => ReferenceEquals(item, meal)) || meal.GetName(NameStyle.Full, 1) != name
                || (guest == Critic && !Matches(meal, Special))
                || Price(guest, meal) != price || Fame(guest, meal) != fame) return false;

            int before = Host.GetCurrency();
            if (before > int.MaxValue - price) return false;
            int count = meal.Num;
            var flags = EClass.player.dialogFlags;
            int visits = Visits(guest), reputation = Reputation;
            bool consumed;
            try {
                Host.ModCurrency(price);
                if (Host.GetCurrency() - before != price) return false;
                if (count == 1) meal.Destroy();
                else meal.SetNum(count - 1);
            } finally {
                // A hook can throw after the game consumes the dish. Settle from the actual result.
                consumed = meal.isDestroyed || meal.Num == count - 1;
                if (consumed) {
                    flags[Prefix + "served_" + guest] = Day;
                    flags[Prefix + "visits_" + guest] = visits + 1;
                    flags[Prefix + "reputation"] = reputation + fame;
                } else {
                    int credited = Host.GetCurrency() - before;
                    if (credited > 0) Host.ModCurrency(-credited);
                }
            }
            return consumed;
        }
    }
}
