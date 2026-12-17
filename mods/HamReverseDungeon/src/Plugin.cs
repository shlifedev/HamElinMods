using BepInEx;
using BepInEx.Configuration;
using HamShared;
using HarmonyLib;

namespace HamReverseDungeon {
    [BepInPlugin(Id, "Ham Reverse Dungeon", BuildInfo.ModVersion)]
    public sealed class Plugin : BaseUnityPlugin {
        const string Id = "ham.elin.reversedungeon";
        internal static ConfigEntry<string> Design;

        void Awake() {
            Design = Config.Bind("Editor", "Design", Dungeon.FirstMap, "Your editable dungeon. Imported challenges never overwrite it.");
            HamHooks.Patch(new Harmony(Id), typeof(UIContextMenuManager), "Create", typeof(Plugin), postfix: nameof(SystemMenu));
            HamMod.Ready();
        }

        static void SystemMenu(string menuName, UIContextMenu __result) {
            if (menuName != HamMenu.SystemMenu || !__result) return;
            HamLog.Guard("dungeon menu", () => {
                var ham = HamMenu.In(__result);
                ham.AddButton(HamText.T("역던전"), () => {
                    HamMenu.CloseAll(ham);
                    EClass.core.actionsNextFrame.Add(() => HamLog.Guard("open dungeon", DungeonWindow.Open));
                });
            });
        }
    }
}
