using System;
using System.Collections.Generic;
using HamShared;

namespace HamMerchant {
    // Only an open trade inventory is evidence of a visit. Seeing a merchant or loading
    // a map that already has merchant chests must not reveal any stock.
    internal static class Trade {
        internal static Thing OpenStock(out Chara merchant) {
            merchant = null;
            if (!InvOwner.HasTrader || LayerInventory.listInv == null) return null;
            foreach (var layer in LayerInventory.listInv) {
                if (!layer || !layer.gameObject.activeInHierarchy || layer.invs == null) continue;
                foreach (var inv in layer.invs) {
                    if (!inv || !inv.gameObject.activeInHierarchy || inv.owner == null) continue;
                    var chest = inv.owner.Container as Thing;
                    if (chest == null || chest.id != "chest_merchant" || chest.isDestroyed) continue;
                    var shop = chest.GetRootCard() as Chara;
                    if (shop == null || shop == EClass.pc || !shop.IsAliveInCurrentZone || shop.trait.ShopType == ShopType.None) continue;
                    if (!ReferenceEquals(chest, shop.things.Find("chest_merchant"))) continue;
                    merchant = shop;
                    return chest;
                }
            }
            return null;
        }

        // Skip unchanged frames without recalculating prices or allocating item names.
        static readonly Dictionary<int, int> quantities = new Dictionary<int, int>();
        static Thing opened;

        internal static void End() {
            if (opened == null && quantities.Count == 0) return;
            opened = null;
            quantities.Clear();
        }

        internal static bool Changed(Thing chest) {
            if (!ReferenceEquals(chest, opened)) return true;
            int count = 0;
            foreach (var item in chest.things) {
                if (item == null || item.isDestroyed || item.Num <= 0) continue;
                if (!quantities.TryGetValue(item.uid, out int previous) || previous != item.Num) return true;
                count++;
            }
            return count != quantities.Count;
        }

        internal static Visit Capture(Thing chest, Chara merchant) {
            var zone = EClass._zone;
            var date = EClass.world.date;
            var trait = merchant.trait;
            var money = trait.CurrencyType;
            string id = Currency.ToID(money);
            var visit = new Visit {
                ZoneId = zone.uid, Zone = zone.Name,
                MerchantId = merchant.uid, Merchant = merchant.Name,
                Role = string.IsNullOrWhiteSpace(merchant.Aka) ? trait.ShopType.ToString() : merchant.Aka,
                Date = date.year + "/" + date.month + "/" + date.day + " " + date.hour.ToString("00") + ":" + date.min.ToString("00"),
                Currency = money == CurrencyType.Influence ? "influence".lang() :
                    EClass.sources.things.map.TryGetValue(id, out var row) ? row.GetName() : id
            };
            quantities.Clear();
            foreach (var item in chest.things) {
                if (item == null || item.isDestroyed || item.Num <= 0) continue;
                int price;
                try { price = item.GetPrice(money, false, trait.PriceType); }
                catch (Exception e) {
                    HamLog.Warn("Price unavailable for " + item.id + ": " + e.Message);
                    price = -1;
                }
                visit.Offers.Add(new Offer { Name = item.GetName(NameStyle.FullNoArticle, 1), Count = item.Num, Price = price });
                quantities[item.uid] = item.Num;
            }
            opened = chest;
            return visit;
        }
    }
}
