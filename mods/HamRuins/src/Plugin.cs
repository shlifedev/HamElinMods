using BepInEx;
using HamShared;
using HarmonyLib;

namespace HamRuins {
    [BepInPlugin(Id, "Ham Ruins", BuildInfo.ModVersion)]
    public sealed class Plugin : BaseUnityPlugin {
        const string Id = "ham.elin.ruins";

        void Awake() {
            HamHooks.Patch(new Harmony(Id), typeof(UIContextMenuManager), "Create", typeof(Plugin), postfix: nameof(SystemMenu));
            HamMod.Ready();
        }

        static void SystemMenu(string menuName, UIContextMenu __result) {
            if (menuName != HamMenu.SystemMenu || !__result) return;
            HamLog.Guard("system menu", () => {
                var ham = HamMenu.In(__result);
                ham.AddButton("Ham Ruins", () => HamLog.Guard("open ruins", () => {
                    HamMenu.CloseAll(ham);
                    EClass.core.actionsNextFrame.Add(() => HamLog.Guard("open layer", RuinsWindow.Show));
                }));
            });
        }
    }
}
