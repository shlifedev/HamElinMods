using BepInEx;
using BepInEx.Configuration;
using HamShared;
using HarmonyLib;

namespace HamEcho {
    [BepInPlugin(Id, "Ham Echo", BuildInfo.ModVersion)]
    public sealed class Plugin : BaseUnityPlugin {
        const string Id = "ham.elin.echo";
        internal static readonly ConfigEntry<int>[] Best = new ConfigEntry<int>[Puzzle.Count];

        void Awake() {
            for (int i = 0; i < Best.Length; i++)
                Best[i] = Config.Bind("Records", "Room" + (i + 1), 0, "Fewest total turns, including echoes. Zero means unsolved.");
            HamHooks.Patch(new Harmony(Id), typeof(UIContextMenuManager), "Create", typeof(Plugin), postfix: nameof(SystemMenu));
            HamMod.Ready();
        }

        static void SystemMenu(string menuName, UIContextMenu __result) {
            if (menuName != HamMenu.SystemMenu || !__result) return;
            HamLog.Guard("system menu", () => {
                var ham = HamMenu.In(__result);
                ham.AddButton("Ham Echo", () => HamLog.Guard("open puzzle", () => {
                    HamMenu.CloseAll(ham);
                    EClass.core.actionsNextFrame.Add(() => HamLog.Guard("open layer", EchoWindow.Show));
                }));
            });
        }
    }
}
