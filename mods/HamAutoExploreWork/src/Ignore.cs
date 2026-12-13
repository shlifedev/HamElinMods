using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HamAutoExploreWork {
    internal enum IgnoreKind { Item, Category, Gatherable, Unknown }

    // The list of what exploring never picks up or gathers (Explore / Ignore): item ids,
    // prefixed category ids ("cat:<id>"), prefixed gatherable aliases ("obj:<alias>"), and
    // legacy bare category/plant ids written by hand. The player edits the list from the bag
    // item menu or the filter popup opened from Settings.
    internal static class Ignore {
        internal const string CatPrefix = "cat:";
        internal const string ObjPrefix = "obj:";

        static Dictionary<string, string> categoryIcons;

        internal static List<string> Entries() {
            string text = Plugin.Instance && Plugin.Instance.ExploreIgnore != null
                ? Plugin.Instance.ExploreIgnore.Value ?? ""
                : "";
            return text.Split(',').Select(s => s.Trim()).Where(s => s.Length > 0).Distinct().ToList();
        }

        internal static int Count() { return Entries().Count; }

        internal static string Key(IgnoreKind kind, string rawId) {
            if (string.IsNullOrEmpty(rawId)) return "";
            if (kind == IgnoreKind.Category) return CatPrefix + rawId;
            if (kind == IgnoreKind.Gatherable) return ObjPrefix + rawId;
            return rawId;
        }

        internal static string ObjKey(SourceObj.Row row) {
            if (row == null) return "";
            return !string.IsNullOrEmpty(row.alias) ? row.alias : row.id.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        internal static SourceObj.Row FindObj(string rawId) {
            var sources = Sources();
            if (sources == null || string.IsNullOrEmpty(rawId)) return null;
            if (sources.objs.alias.TryGetValue(rawId, out var byAlias)) return byAlias;
            if (int.TryParse(rawId, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int num)
                && sources.objs.map.TryGetValue(num, out var byId)) return byId;
            return null;
        }

        internal static bool MatchesObj(SourceObj.Row row, HashSet<string> excludedObjs) {
            if (row == null || excludedObjs == null || excludedObjs.Count == 0) return false;
            if (!string.IsNullOrEmpty(row.alias) && excludedObjs.Contains(row.alias)) return true;
            return excludedObjs.Contains(row.id.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        internal static bool Parse(string entry, out IgnoreKind kind, out string rawId) {
            if (string.IsNullOrEmpty(entry)) { kind = IgnoreKind.Unknown; rawId = ""; return false; }
            if (entry.StartsWith(CatPrefix, StringComparison.Ordinal)) {
                kind = IgnoreKind.Category;
                rawId = entry.Substring(CatPrefix.Length);
                return rawId.Length > 0;
            }
            if (entry.StartsWith(ObjPrefix, StringComparison.Ordinal)) {
                kind = IgnoreKind.Gatherable;
                rawId = entry.Substring(ObjPrefix.Length);
                return rawId.Length > 0;
            }
            rawId = entry;
            var sources = Sources();
            if (sources != null) {
                if (sources.things.map.ContainsKey(entry)) { kind = IgnoreKind.Item; return true; }
                if (sources.categories.map.ContainsKey(entry)) { kind = IgnoreKind.Category; return true; }
                if (FindObj(entry) != null) { kind = IgnoreKind.Gatherable; return true; }
            }
            kind = IgnoreKind.Unknown;
            return true;
        }

        internal static bool Has(string id) {
            if (string.IsNullOrEmpty(id)) return false;
            if (id.StartsWith(CatPrefix, StringComparison.Ordinal) || id.StartsWith(ObjPrefix, StringComparison.Ordinal)) {
                Parse(id, out var kind, out string raw);
                return Has(kind, raw);
            }
            return Entries().Contains(id);
        }

        internal static bool Has(IgnoreKind kind, string rawId) {
            if (string.IsNullOrEmpty(rawId)) return false;
            string key = Key(kind, rawId);
            foreach (string entry in Entries()) {
                if (entry == key) return true;
                if (kind != IgnoreKind.Item && entry == rawId && Parse(entry, out var parsedKind, out _) && parsedKind == kind)
                    return true;
            }
            return false;
        }

        internal static void Set(string id, bool ignored) {
            if (string.IsNullOrEmpty(id)) return;
            if (id.StartsWith(CatPrefix, StringComparison.Ordinal) || id.StartsWith(ObjPrefix, StringComparison.Ordinal)) {
                Parse(id, out var kind, out string raw);
                Set(kind, raw, ignored);
                return;
            }
            var entries = Entries();
            entries.Remove(id);
            if (ignored) entries.Add(id);
            Save(entries);
        }

        internal static void Set(IgnoreKind kind, string rawId, bool ignored) {
            if (string.IsNullOrEmpty(rawId)) return;
            var entries = Entries();
            string key = Key(kind, rawId);
            entries.Remove(key);
            if (kind != IgnoreKind.Item) {
                entries.RemoveAll(e => e == rawId && Parse(e, out var parsedKind, out _) && parsedKind == kind);
            }
            if (ignored) entries.Add(key);
            Save(entries);
        }

        internal static void RemoveEntry(string rawEntry) {
            if (string.IsNullOrEmpty(rawEntry)) return;
            var entries = Entries();
            if (entries.Remove(rawEntry)) Save(entries);
        }

        internal static void Clear() {
            if (Plugin.Instance && Plugin.Instance.ExploreIgnore != null)
                Plugin.Instance.ExploreIgnore.Value = "";
        }

        static void Save(List<string> entries) {
            if (Plugin.Instance && Plugin.Instance.ExploreIgnore != null)
                Plugin.Instance.ExploreIgnore.Value = string.Join(",", entries.ToArray());
        }

        // Splits the config list into item, category and gatherable lookup sets.
        // Shared by ExploreJob and IgnoreWindow so the UI always mirrors runtime matching.
        internal static void FillSets(string text, HashSet<string> items, HashSet<string> categories, HashSet<string> objs) {
            items.Clear();
            categories.Clear();
            objs.Clear();
            if (string.IsNullOrEmpty(text)) return;
            foreach (string raw in text.Split(',')) {
                string entry = raw.Trim();
                if (entry.Length == 0) continue;
                Parse(entry, out var kind, out string id);
                if (id.Length == 0) continue;
                if (kind == IgnoreKind.Category) categories.Add(id);
                else if (kind == IgnoreKind.Gatherable) objs.Add(id);
                else items.Add(id);
            }
        }

        // First category in the parent chain that is currently ignored, or null.
        internal static SourceCategory.Row CoveringCategory(SourceCategory.Row category, HashSet<string> excludedCategories, bool includeSelf) {
            if (category == null || excludedCategories == null || excludedCategories.Count == 0) return null;
            for (var c = includeSelf ? category : category.parent; c != null; c = c.parent)
                if (!string.IsNullOrEmpty(c.id) && excludedCategories.Contains(c.id)) return c;
            return null;
        }

        internal static string Name(string entry) {
            Parse(entry, out var kind, out string rawId);
            return Name(kind, rawId);
        }

        internal static string Name(IgnoreKind kind, string rawId) {
            var sources = Sources();
            if (sources != null && !string.IsNullOrEmpty(rawId)) {
                if (kind == IgnoreKind.Item && sources.things.map.TryGetValue(rawId, out var thing)) return SafeName(thing.GetName(), rawId);
                if (kind == IgnoreKind.Category && sources.categories.map.TryGetValue(rawId, out var category)) return SafeName(category.GetName(), rawId);
                if (kind == IgnoreKind.Gatherable) {
                    var plant = FindObj(rawId);
                    if (plant != null) return SafeName(plant.GetName(), rawId);
                }
            }
            return rawId ?? "";
        }

        internal static string KindLabel(IgnoreKind kind) {
            switch (kind) {
                case IgnoreKind.Item: return AutoText.T("개별 아이템");
                case IgnoreKind.Category: return AutoText.T("카테고리");
                case IgnoreKind.Gatherable: return AutoText.T("채집물");
                default: return AutoText.T("알 수 없음");
            }
        }

        // Game sprite and material tint for a row, matching Elin's 6-bit packed color format.
        internal static bool TryGetIcon(IgnoreKind kind, string rawId, out Sprite sprite, out Color tint) {
            sprite = null;
            tint = Color.white;
            var sources = Sources();
            if (sources == null || string.IsNullOrEmpty(rawId)) return false;
            try {
                if (kind == IgnoreKind.Item && sources.things.map.TryGetValue(rawId, out var thing))
                    return TryRowIcon(thing, out sprite, out tint);
                if (kind == IgnoreKind.Gatherable) {
                    var obj = FindObj(rawId);
                    if (obj != null) return TryRowIcon(obj, out sprite, out tint);
                }
                if (kind == IgnoreKind.Category && sources.categories.map.TryGetValue(rawId, out var cat)) {
                    string repId = cat.GetIdThing();
                    if (!string.IsNullOrEmpty(repId) && sources.things.map.TryGetValue(repId, out var rep) && TryRowIcon(rep, out sprite, out tint))
                        return true;
                    string fallbackId = CategoryFallbackThing(cat);
                    if (!string.IsNullOrEmpty(fallbackId) && sources.things.map.TryGetValue(fallbackId, out var fb))
                        return TryRowIcon(fb, out sprite, out tint);
                }
            } catch (Exception) { }
            return false;
        }

        internal static bool TryCardIcon(Thing thing, out Sprite sprite, out Color tint) {
            sprite = null;
            tint = Color.white;
            if (thing == null || thing.isDestroyed) return false;
            try {
                sprite = thing.GetSprite();
                if (sprite && sprite.texture) {
                    tint = TintOf(thing.colorInt);
                    return true;
                }
            } catch (Exception) { }
            return thing.source != null && TryRowIcon(thing.source, out sprite, out tint);
        }

        static bool TryRowIcon(RenderRow row, out Sprite sprite, out Color tint) {
            sprite = null;
            tint = Color.white;
            if (row == null) return false;
            try {
                sprite = row.GetSprite();
                if (!sprite || !sprite.texture) { sprite = null; return false; }
                tint = TintOf(row.GetColorInt(row.DefaultMaterial));
                return true;
            } catch (Exception) { sprite = null; return false; }
        }

        // The game packs material tint as 6 bits per channel around a 0.5 neutral.
        static Color TintOf(int packed) {
            if (packed == 0 || packed == 104025) return Color.white;
            return new Color(
                Mathf.Min(1f, packed % 262144 / 4096 * 0.04f),
                Mathf.Min(1f, packed % 4096 / 64 * 0.04f),
                Mathf.Min(1f, packed % 64 * 0.04f),
                1f);
        }

        static string CategoryFallbackThing(SourceCategory.Row cat) {
            if (cat == null) return null;
            if (categoryIcons == null) {
                categoryIcons = new Dictionary<string, string>(StringComparer.Ordinal);
                var sources = Sources();
                if (sources != null) {
                    foreach (var row in sources.things.rows) {
                        if (row == null || string.IsNullOrEmpty(row.id) || row.Category == null) continue;
                        for (var c = row.Category; c != null; c = c.parent)
                            if (!string.IsNullOrEmpty(c.id) && !categoryIcons.ContainsKey(c.id))
                                categoryIcons[c.id] = row.id;
                    }
                }
            }
            return categoryIcons.TryGetValue(cat.id, out string id) ? id : null;
        }

        static SourceManager Sources() {
            return EClass.core && EClass.core.sources && EClass.sources.initialized ? EClass.sources : null;
        }

        static string SafeName(string name, string fallback) {
            return string.IsNullOrEmpty(name) ? (fallback ?? "") : name;
        }

        // Harmony postfix on InvOwner.ListInteractions(ButtonGrid, bool): the menu of an item in
        // the character's bag gets an entry that opens the ignore manager focused on that item.
        static void ItemMenu(InvOwner __instance, bool context, InvOwner.ListInteraction __result) {
            try {
                var plugin = Plugin.Instance;
                if (!context || __result == null || !plugin || plugin.Off || !plugin.IgnoreMenu.Value) return;
                var thing = __result.thing;
                if (thing == null || __result.Count == 0 || InvOwner.HasTrader || thing.GetRootCard() != EClass.pc) return;
                if (thing.trait is TraitAbility) return;
                string id = thing.id;
                __result.Add(AutoText.T("탐험 중 줍지 않기 (관리)"), 1000, () => {
                    EClass.core.actionsNextFrame.Add(() => IgnoreWindow.Show(id));
                });
            } catch (Exception e) {
                Plugin.Warn("Item menu entry failed: " + e.Message);
            }
        }
    }
}
