using System;
using BepInEx;
using BepInEx.Configuration;
using HamShared;
using HarmonyLib;

namespace HamRescue {
    [BepInPlugin(Id, "Ham Rescue", BuildInfo.ModVersion)]
    public sealed class Plugin : BaseUnityPlugin {
        const string Id = "ham.elin.rescue";
        internal static ConfigEntry<string> Request, Best;

        void Awake() {
            Request = Config.Bind("Records", "Request", "", "The last rescue request you copied.");
            Best = Config.Bind("Records", "Best", "", "The fastest verified route for your last request.");
            HamHooks.Patch(new Harmony(Id), typeof(UIContextMenuManager), "Create", typeof(Plugin), postfix: nameof(SystemMenu));
            HamMod.Ready();
        }

        static void SystemMenu(string menuName, UIContextMenu __result) {
            if (menuName != HamMenu.SystemMenu || !__result) return;
            HamLog.Guard("rescue menu", () => {
                var ham = HamMenu.In(__result);
                ham.AddButton(HamText.T("구조 요청"), () => {
                    HamMenu.CloseAll(ham);
                    EClass.core.actionsNextFrame.Add(() => HamLog.Guard("open rescue", RescueWindow.Open));
                });
            });
        }

        internal static Rescue Capture() {
            var pc = EClass.pc;
            var map = EClass._map;
            if (pc == null || map == null || EClass._zone == null || EClass._zone.IsRegion || pc.MaxHP <= 0) return null;
            int left = pc.pos.x - Rescue.Size / 2, top = pc.pos.z - Rescue.Size / 2;
            var cells = new char[Rescue.Cells];
            for (int i = 0; i < cells.Length; i++) {
                int x = left + i % Rescue.Size, z = top + i / Rescue.Size;
                cells[i] = 'X';
                if (x < 0 || z < 0 || x >= map.Size || z >= map.Size || !map.bounds.Contains(x, z)) continue;
                var cell = map.cells[x, z];
                if (cell.isSeen && !cell.HasBlock) cells[i] = cell.HasFire ? 'F' : '.';
            }
            foreach (var c in map.charas) {
                if (c == null || c.isDead || c.IsPCFactionOrMinion) continue;
                int x = c.pos.x - left, z = c.pos.z - top;
                if (x < 0 || z < 0 || x >= Rescue.Size || z >= Rescue.Size) continue;
                int i = x + Rescue.Size * z;
                if (cells[i] != 'X' && c.IsHostile() && pc.CanSeeLos(c)) cells[i] = '!';
            }
            cells[Rescue.Victim] = '.';
            return Rescue.Create(new string(cells), (int)Math.Min(100L, Math.Max(0L, 100L * pc.hp / pc.MaxHP)));
        }
    }
}
