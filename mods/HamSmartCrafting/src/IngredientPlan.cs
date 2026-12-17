using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace HamSmartCrafting {
    // Like sidebar favorites, rules live in the mod config. Keys survive a split or a new
    // stack. Escape ids so a modded recipe or item cannot run into the next rule.
    internal static class IngredientLimits {
        internal const int Excluded = -1;
        static readonly Dictionary<string, int> limits = new Dictionary<string, int>(StringComparer.Ordinal);
        static string loaded;

        static string Prefix(Recipe recipe) => Uri.EscapeDataString(recipe.id) + ":";
        internal static string Key(Recipe recipe, Thing thing) =>
            Prefix(recipe) + Uri.EscapeDataString(thing.id) + ":" + (thing.material != null ? thing.material.id : 0) + ":" + thing.refVal;

        static void Read() {
            string text = Plugin.Instance.IngredientLimits.Value ?? "";
            if (text == loaded) return;
            limits.Clear();
            foreach (string pair in text.Split(',')) {
                int split = pair.IndexOf('=');
                if (split > 0 && int.TryParse(pair.Substring(split + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int n)
                    && (n > 0 || n == Excluded)) limits[pair.Substring(0, split)] = n;
            }
            loaded = text;
        }

        internal static int Get(string key) {
            Read();
            return limits.TryGetValue(key, out int n) ? n : 0;
        }

        internal static bool Any(Recipe recipe) {
            Read();
            string prefix = Prefix(recipe);
            return limits.Keys.Any(key => key.StartsWith(prefix, StringComparison.Ordinal));
        }

        internal static void Set(string key, int n) {
            Read();
            if (n == 0) limits.Remove(key);
            else limits[key] = n;
            Write();
        }

        internal static void Clear(Recipe recipe) {
            Read();
            string prefix = Prefix(recipe);
            foreach (string key in limits.Keys.Where(k => k.StartsWith(prefix, StringComparison.Ordinal)).ToList()) limits.Remove(key);
            Write();
        }

        static void Write() {
            Plugin.Instance.IngredientLimits.Value = string.Join(",", limits.Select(pair =>
                pair.Key + "=" + pair.Value.ToString(CultureInfo.InvariantCulture)));
            loaded = Plugin.Instance.IngredientLimits.Value;
        }
    }

    // Count only what LayerCraft has actually selected. Two slots can draw from the same
    // stack, but two stacks of the same material cannot cover each other's shortfall.
    internal sealed class IngredientPlan {
        internal sealed class Stack {
            internal Thing Thing;
            internal string Key;
            internal int Limit;
            internal long Left;
            internal int Maximum;
            internal bool Protected => Limit == IngredientLimits.Excluded || (Limit > 0 && Left < Limit);
        }

        internal readonly List<Stack> Stacks = new List<Stack>();
        internal bool Missing;
        internal int Maximum;
        internal Stack Tightest;

        internal IngredientPlan(Recipe recipe, int count) {
            Maximum = int.MaxValue;
            foreach (var group in recipe.ingredients.Where(i => i.req > 0 && (!i.optional || i.thing != null)).GroupBy(i => i.thing)) {
                var thing = group.Key;
                if (!Available(thing)) {
                    Missing = true;
                    Maximum = 0;
                    continue;
                }
                string key = IngredientLimits.Key(recipe, thing);
                int limit = IngredientLimits.Get(key);
                long each = group.Sum(i => (long)i.req);
                var stack = new Stack {
                    Thing = thing, Key = key, Limit = limit,
                    Left = thing.Num - each * count,
                    Maximum = limit == IngredientLimits.Excluded ? 0 : (int)(Math.Max(0, thing.Num - limit) / each)
                };
                Stacks.Add(stack);
                if (Tightest == null || stack.Maximum < Tightest.Maximum ||
                    (stack.Maximum == Tightest.Maximum && stack.Protected && !Tightest.Protected)) Tightest = stack;
                Maximum = Math.Min(Maximum, stack.Maximum);
            }
        }

        // The game supplies the ingredient list, including its "Use Stocked Ingredients"
        // choice. A stale or remote selection is never a source for a safe batch.
        static bool Available(Thing thing) {
            if (thing == null || thing.isDestroyed || thing.Num <= 0) return false;
            var root = thing.GetRootCard();
            if (root == EClass.pc) return true;
            return root is Thing box && !box.isDestroyed && box.ExistsOnMap && box.parent == EClass._zone
                && box.c_lockLv <= 0 && Stations.Steps(box) >= 0;
        }

        internal int SafeCount(LayerCraft layer, int staminaCount) {
            if (Maximum <= 0 || staminaCount <= 0) return 0;
            return Math.Max(0, Math.Min(Math.Min(Maximum, staminaCount), Math.Min(layer.inputNum.max, layer.recipe.GetMaxCount())));
        }
    }
}
