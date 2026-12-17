using System.Collections.Generic;

namespace HamOneChest {
    internal sealed class Survey {
        HashSet<int> previous = new HashSet<int>();
        HashSet<int> current = new HashSet<int>();

        static bool Eligible(Thing t) {
            if (t == null || t.isDestroyed || t.isNPCProperty || !t.IsInstalled || t.c_lockLv > 0 ||
                t.isSale || t.IsSharedContainer) return false;
            var trait = t.trait;
            return trait is TraitContainer && trait.IsContainer && !trait.IsFridge &&
                t.things != null && t.things.MaxCapacity > 0 &&
                !(trait is TraitBaseContainer crate && crate.HasChara) &&
                !(trait is TraitContainerShared || trait is TraitMagicChest || trait is TraitContainerShop ||
                  trait is TraitChestMerchant || trait is TraitChestPractice || trait is TraitCoffin ||
                  trait is TraitShippingChest || trait is TraitDeliveryChest || trait is TraitDeposit ||
                  trait is TraitSalaryChest || trait is TraitMannequin || trait is TraitBrewery ||
                  trait is TraitBeekeep || trait is TraitCoolerBox || trait is TraitToolBelt || trait is TraitMixedFood);
        }

        internal static Thing NearbyChest() {
            if (!EClass._zone.IsPCFaction || EClass._zone.IsInstance || EClass._zone is Zone_Tent ||
                EClass._zone.IsRegion || EClass._zone.branch == null || EClass.pc.isDead) return null;
            Thing chosen = null;
            foreach (Thing t in EClass._map.things) {
                if (!Eligible(t) || EClass.pc.pos.Distance(t.pos) > 1) continue;
                if (chosen != null) return null;
                chosen = t;
            }
            return chosen;
        }

        static bool Occupied(Thing t) {
            if (t.trait == null || t.trait is TraitMixedFood || !(t.IsContainer || t.trait.IsContainer)) return false;
            if (t.trait is TraitBaseContainer crate && crate.HasChara) return false;
            return t.things != null && t.things.Count > 0;
        }

        internal Inventory Scan(Challenge run) {
            var items = new Inventory { AtHome = EClass._zone.uid == run.Home };
            current.Clear();
            void Count(Thing t, bool carried) {
                if (t == null || t.isDestroyed || t.trait is TraitAbility) return;
                current.Add(t.uid);
                if (carried && !t.isEquipped) items.Carried++;
                if (items.Other == null && Occupied(t)) items.Other = t.Name ?? t.id;
            }

            foreach (var t in EClass.pc.things) Count(t, true);
            foreach (var c in EClass.pc.party.members) {
                if (c == null || c.IsPC || c.isDead) continue;
                foreach (var t in c.things) Count(t, true);
            }
            var deposit = EClass.game.cards.container_deposit;
            var shipping = EClass.game.cards.container_shipping;
            // ShipPackages takes outgoing cargo from this chest. Incoming parcels wait in listPackage.
            var delivery = EClass.game.cards.container_deliver;
            if (deposit != null && deposit.things.Count != 0) items.Other = deposit.Name ?? deposit.id;
            else if (shipping != null && shipping.things.Count != 0) items.Other = shipping.Name ?? shipping.id;
            else if (delivery != null && delivery.things.Count != 0) items.Other = delivery.Name ?? delivery.id;
            if (EClass._zone.IsPCFactionOrTent) {
                foreach (Thing t in EClass._map.things) {
                    if (t == null || t.isDestroyed || t.isNPCProperty) continue;
                    if (items.AtHome && t.uid == run.Chest && Eligible(t)) {
                        items.Found = true;
                        items.Used = t.things.Count;
                        items.Capacity = t.things.MaxCapacity;
                        foreach (var child in t.things) Count(child, false);
                    } else if (items.Other == null && Occupied(t)) {
                        items.Other = t.Name + " (" + t.pos.x + ", " + t.pos.z + ")";
                    } else if (items.Dropped == null && !t.IsInstalled && previous.Contains(t.uid)) {
                        // Do not mistake naturally occurring ground items for player stockpiles.
                        items.Dropped = t.Name ?? t.id;
                    }
                }
            }
            var swap = previous;
            previous = current;
            current = swap;
            return items;
        }
    }
}
