using System;
using System.Collections.Generic;
using System.Linq;
using HamShared;

namespace HamSmartStorage {
    internal sealed class ReturnData {
        public List<StockRule> Rules { get; } = new List<StockRule>();
        public Dictionary<int, StockCount> Departures { get; } = new Dictionary<int, StockCount>();
    }

    internal sealed class StockRule {
        public int ZoneUid;
        public string ZoneName;
        public string Key;
        public string Name;
        public int Minimum;
        public int Kinds;
    }

    internal sealed class StockTotal {
        public string Name;
        public long Count;
    }

    // Only observations made on departure and arrival use this stricter scope. The ordinary
    // read-only snapshot can include containers the character cannot currently reach.
    internal sealed class StockCount {
        public bool Complete, IsTent;
        public int Kinds;
        public Dictionary<int, int> Containers = new Dictionary<int, int>();
        public Dictionary<string, StockTotal> Items = new Dictionary<string, StockTotal>();

        internal static string Key(string id, int material, int variant) {
            return id + ":" + material + ":" + variant;
        }

        internal static int IncludedKinds() {
            int kinds = 0;
            foreach (ContainerKind kind in Enum.GetValues(typeof(ContainerKind))) {
                if (kind != ContainerKind.Shipping && kind != ContainerKind.Delivery && kind != ContainerKind.Deposit
                    && StorageData.KindEnabled(kind)) kinds |= 1 << (int)kind;
            }
            return kinds;
        }

        internal static StockCount Observe(List<StorageBox> boxes) {
            var count = new StockCount { Kinds = IncludedKinds(), IsTent = EClass._zone is Zone_Tent };
            foreach (var box in boxes) {
                if (box.GlobalBacking || !StorageData.KindEnabled(box.Kind)) continue;
                if (!box.Ready || count.Containers.ContainsKey(box.Owner.uid)) return count;
                count.Containers.Add(box.Owner.uid, (int)box.Kind);
                foreach (Thing t in box.Backing.things) {
                    if (t == null || t.isDestroyed || t.Num <= 0 || string.IsNullOrEmpty(t.id)) return count;
                    string key = Key(t.id, t.material != null ? t.material.id : 0, t.refVal);
                    if (!count.Items.TryGetValue(key, out var total)) {
                        total = new StockTotal { Name = t.GetName(NameStyle.Full, 1) ?? t.Name ?? t.id };
                        count.Items.Add(key, total);
                    }
                    total.Count += t.Num;
                }
            }
            count.Complete = true;
            return count;
        }

        internal bool SameScope(StockCount other) {
            return Complete && other.Complete && Kinds == other.Kinds
                && Containers.Count == other.Containers.Count
                && Containers.All(pair => other.Containers.TryGetValue(pair.Key, out int kind) && kind == pair.Value);
        }
    }

    internal static class ReturnReport {
        static Zone visited;
        static string visitedId;
        static bool visitedCloud;
        static readonly List<string> details = new List<string>();

        internal static bool Enabled => Plugin.Instance.SaveSnapshots.Value && Plugin.Instance.ReportReturns.Value
            && (!(EClass._zone is Zone_Tent) || Plugin.Instance.IncludeTentSnapshots.Value);

        internal static void Reset() {
            visited = null;
            visitedId = null;
            details.Clear();
        }

        internal static void Tick() {
            var zone = EClass._zone;
            if (zone == null || EClass.pc == null || EClass._map == null || EClass.game == null
                || EClass.player == null || EClass.player.simulatingZone || !ReferenceEquals(EClass.pc.currentZone, zone)) return;
            bool sameSave = visitedId == Game.id && visitedCloud == EClass.game.isCloud;
            if (sameSave && ReferenceEquals(zone, visited)) return;
            bool arriving = sameSave && visited != null;
            visited = zone;
            visitedId = Game.id;
            visitedCloud = EClass.game.isCloud;
            details.Clear();
            if (!StorageData.IsLiveZone()) return;
            var prior = Snapshots.TakeDeparture(zone.uid);
            if (prior == null) return;
            var store = Snapshots.Load();
            // Consume the departure even when the player loaded at home or disabled snapshots
            // while away. A later visit must not compare against this trip.
            if (!arriving || !Enabled || prior.IsTent != (zone is Zone_Tent)) {
                Snapshots.Save(store, true);
                return;
            }
            var boxes = StorageData.ScanBoxes(false);
            var current = StockCount.Observe(boxes);
            details.AddRange(Compare(prior, current, store.Current.Rules, zone.uid));
            Snapshots.CaptureCurrentZone(boxes);
            if (details.Count == 0) return;
            string summary = string.Join(", ", details.Take(3).ToArray());
            if (details.Count > 3) summary = StorageText.T("{0} 외 {1}건", summary, details.Count - 3);
            Msg.SayRaw(StorageText.T("집을 비운 동안 [{0}] {1}", zone.Name ?? zone.id, summary));
        }

        internal static List<string> Compare(StockCount before, StockCount now, List<StockRule> rules, int zoneUid) {
            var lines = new List<string>();
            if (!before.SameScope(now)) {
                lines.Add(StorageText.T("확인할 수 있는 상자가 달라졌거나 일부 상자를 열 수 없어 비교를 건너뛰었다."));
                return lines;
            }
            if (now.Containers.Count == 0) return lines;
            var changes = new List<string>();
            var alerts = rules.Where(r => r.ZoneUid == zoneUid && r.Kinds == now.Kinds).ToDictionary(r => r.Key);
            var keys = before.Items.Keys.Union(now.Items.Keys).Union(alerts.Keys);
            foreach (var key in keys) {
                before.Items.TryGetValue(key, out var oldItem);
                now.Items.TryGetValue(key, out var item);
                long from = oldItem?.Count ?? 0;
                long to = item?.Count ?? 0;
                alerts.TryGetValue(key, out var rule);
                string name = item?.Name ?? oldItem?.Name ?? rule?.Name ?? key;
                string line = name + " " + from + " -> " + to;
                if (from != to) line += " (" + (to > from ? "+" : "") + (to - from) + ")";
                if (rule != null && to < rule.Minimum) lines.Add(StorageText.T("{0} (최소 {1}개 미달)", line, rule.Minimum));
                else if (from != to) changes.Add(line);
            }
            lines.AddRange(changes);
            return lines;
        }

        internal static List<Dictionary<string, object>> Details() {
            var rows = details.Select(HamOptionsPage.Line).ToList();
            if (rows.Count == 0) rows.Add(HamOptionsPage.Line(StorageText.T("비어 있다.")));
            return rows;
        }

        internal static List<Dictionary<string, object>> Rules() {
            var rows = new List<Dictionary<string, object>>();
            if (EClass.game == null || EClass.game.isLoading || EClass.pc == null) return rows;
            var store = Snapshots.Load();
            var data = store.Current;
            foreach (var rule in data.Rules) {
                rows.Add(HamOptionsPage.Row(rule.ZoneName + " / " + rule.Name + " (" + rule.Minimum + ")", StorageText.T("알림 해제"), () => {
                    if (EClass.game == null || !ReferenceEquals(data, Snapshots.Load().Current)) return;
                    data.Rules.Remove(rule);
                    Snapshots.Save(store, true);
                }));
            }
            return rows;
        }

        internal static void AddMenu(UIContextMenu menu, StorageEntry entry) {
            if (!Enabled || entry.Box == null || !entry.Box.Ready || entry.Box.GlobalBacking) return;
            var zone = EClass._zone;
            var store = Snapshots.Load();
            var data = store.Current;
            var key = StockCount.Key(entry.CardId, entry.MatId, entry.RefVal);
            var active = data.Rules.Find(r => r.ZoneUid == zone.uid && r.Key == key);
            int kinds = StockCount.IncludedKinds();
            var child = HamMenu.Child(menu, StorageText.T("재고 부족 알림"));
            foreach (int amount in new[] { 1, 5, 10, 20, 50, 100, 0 }) {
                if (amount == 0 && active == null) continue;
                string label = amount == 0 ? StorageText.T("알림 해제") : StorageText.T("{0}개", amount);
                child.AddButton((active?.Minimum == amount && active.Kinds == kinds ? "★ " : "") + label, () => {
                    if (!ReferenceEquals(zone, EClass._zone) || EClass.game == null || !ReferenceEquals(data, Snapshots.Load().Current)) return;
                    data.Rules.RemoveAll(r => r.ZoneUid == zone.uid && r.Key == key);
                    if (amount > 0) data.Rules.Add(new StockRule {
                        ZoneUid = zone.uid, ZoneName = zone.Name ?? zone.id, Key = key,
                        Name = entry.NameSingle, Minimum = amount, Kinds = kinds
                    });
                    Snapshots.Save(store, true);
                }, true);
            }
        }
    }
}
