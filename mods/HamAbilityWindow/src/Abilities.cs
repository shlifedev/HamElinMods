using System;
using System.Collections.Generic;

namespace HamAbilityWindow {
    // One ability the player knows, with what the window shows about it.
    internal sealed class Entry {
        internal Element Element;
        internal Act Act;
        internal Origin Origin;
        internal Act.CostType CostType;
        internal int Cost;
        internal bool CostKnown;
        internal string Name;
        internal int Order;

        internal SourceElement.Row Row => Element.source;
        internal string Alias => Element.source.alias;
        internal bool IsSpell => Element is Spell;
        internal int Stock => Element.vPotential;

        internal bool InStock => (!Element.PotentialAsStock || Stock > 0 || EClass.pc.ability.Has(Element.id))
            && (Stock >= 0 || Element.HasTag("dontForget"));
        internal int Mana => CostType == Act.CostType.MP ? Cost : 0;
        internal bool CanReserve => CostKnown && Mana > 0 && InStock;

        // The single-target reduction from Chara.UseAbility, also used by Elin Kit's ct.ability.cast.
        // A target-dependent change is not known while the player is still choosing an ability.
        internal static int ManaDivisor() {
            if (EClass.debug.godMode) return 0;
            int saving = EClass.pc.Evalue(483);
            return saving > 0 ? 100 + (int)UnityEngine.Mathf.Sqrt(saving * 10) * 3 : 100;
        }

        internal void ReadCost(int divisor) {
            CostKnown = false;
            Cost = 0;
            CostType = Act.CostType.None;
            try {
                var price = Element.GetCost(EClass.pc);
                if (price.type == Act.CostType.MP) {
                    Cost = divisor == 0 ? 0 : (int)(Math.Max(0, price.cost) * 100L / divisor);
                } else if (price.type == Act.CostType.SP) Cost = Math.Max(0, price.cost);
                else if (price.type != Act.CostType.None) return;
                CostType = price.type;
                CostKnown = true;
            } catch (Exception) {
                // A mod may not be able to quote its cost. Never promise a free cast in that case.
            }
        }

        // Mana can be overdrawn at the cost of HP, so a short ability stays usable; the window only warns.
        internal bool Short {
            get {
                var pc = EClass.pc;
                if (Cost <= 0) return false;
                if (CostType == Act.CostType.MP) return pc.mana.value < Cost;
                if (CostType == Act.CostType.SP) return pc.stamina.value < Cost;
                return false;
            }
        }
    }

    internal struct ManaForecast {
        internal readonly long? Left;
        internal readonly int Needed;
        internal readonly bool Warn;

        internal ManaForecast(Entry choice, Entry reserve, int mana) {
            Left = choice != null && choice.CostKnown ? (long)mana - choice.Mana : (long?)null;
            Needed = reserve != null && reserve.CanReserve ? reserve.Mana : 0;
            Warn = choice != null && Needed > 0 && Left < Needed && choice.Mana > 0 && choice.Alias != reserve.Alias && choice.InStock;
        }
    }

    internal static class Abilities {
        // The categories of the game's ability widget, in its tab order (LayerAbility.idGroup).
        internal static readonly string[] Groups = { "attack", "defense", "util", "ability" };
        internal static readonly string[] Tabs = { "all", "attack", "defense", "util", "ability", "favAbility" };
        internal const string ModTab = "mod";

        // The same abilities as the game's widget lists, in the order the player chose for it.
        internal static List<Entry> Collect() {
            var list = new List<Entry>();
            var pc = EClass.pc;
            var player = EClass.player;
            int divisor = Entry.ManaDivisor();
            bool hideDepleted = player.layerAbilityConfig != null && player.layerAbilityConfig.hideDepletedSpell;
            foreach (Element element in pc.elements.dict.Values) {
                if (element?.source == null || element.Value == 0 || !(element is Act)) continue;
                // A mod's ability is listed even when its category is not one of the widget's tabs.
                if (Array.IndexOf(Groups, element.source.categorySub) < 0 && !player.favAbility.Contains(element.id) && Origins.Of(element.source).Vanilla) continue;
                var entry = new Entry { Element = element };
                if (hideDepleted && !entry.InStock) continue;
                if (element.id == 6020 && !pc.HasElement(1216)) continue;
                Act act;
                try { act = ACT.Create(element.source); } catch (Exception) { act = null; }
                if (act == null) continue;
                entry.Act = act;
                entry.Name = element.Name;
                entry.Origin = Origins.Of(element.source);
                entry.ReadCost(divisor);
                list.Add(entry);
            }
            var mode = player.pref.sortAbility;
            list.Sort((a, b) => {
                int byGame = Sort(a.Element, mode).CompareTo(Sort(b.Element, mode));
                return byGame != 0 ? byGame : a.Element.id.CompareTo(b.Element.id);
            });
            for (int i = 0; i < list.Count; i++) list[i].Order = i;
            return list;
        }

        static int Sort(Element element, UIList.SortMode mode) {
            try { return element.GetSortVal(mode); } catch (Exception) { return element.id; }
        }

        internal static bool InTab(Entry entry, string tab) {
            switch (tab) {
                case "all": return Array.IndexOf(Groups, entry.Row.categorySub) >= 0 || !entry.Origin.Vanilla;
                case "favAbility": return EClass.player.favAbility.Contains(entry.Element.id);
                case ModTab: return !entry.Origin.Vanilla;
                default: return entry.Row.categorySub == tab;
            }
        }

        internal static string TabName(string tab) {
            if (tab == ModTab) return Tr.T("모드");
            string key = "cat_" + tab;
            return Lang.Has(key) ? key.lang() : tab;
        }
    }
}
