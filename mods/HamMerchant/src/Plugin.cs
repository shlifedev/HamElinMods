using System;
using System.IO;
using BepInEx;
using HamShared;
using HarmonyLib;

namespace HamMerchant {
    [BepInPlugin(Id, "Ham Merchant", BuildInfo.ModVersion)]
    public sealed class Plugin : BaseUnityPlugin {
        const string Id = "ham.elin.merchant";
        static Game game;
        static string slot;
        static bool cloud;
        static Notebook book;
        bool failed;

        void Awake() {
            HamHooks.Patch(new Harmony(Id), typeof(UIContextMenuManager), "Create", typeof(Plugin), postfix: nameof(SystemMenu));
            HamMod.Ready();
        }

        static bool Ready => EClass.core && EClass.core.IsGameStarted && EClass.game != null && !EClass.game.isLoading
            && EClass.pc != null && EClass._zone != null && !string.IsNullOrWhiteSpace(Game.id);

        internal static bool Current(Notebook notes) {
            return Ready && ReferenceEquals(book, notes) && ReferenceEquals(game, EClass.game) && slot == Game.id && cloud == EClass.game.isCloud;
        }

        static Notebook Load() {
            if (book != null && Current(book)) return book;
            Trade.End();
            game = EClass.game;
            slot = Game.id;
            cloud = game.isCloud;
            book = null;
            book = new Notebook(Path.Combine(CorePath.RootData, "HamMerchant"), slot, cloud);
            return book;
        }

        void Update() {
            HamLog.Guard("trade inventory", Observe);
        }

        void Observe() {
            bool ready = Ready;
            if (!ready || !ReferenceEquals(game, EClass.game)) {
                game = null;
                book = null;
            }
            if (!ready || !InvOwner.HasTrader) {
                Trade.End();
                failed = false;
                return;
            }
            if (failed || !EClass.ui || EClass.ui.IsDragging) return;
            try {
                var chest = Trade.OpenStock(out var shop);
                if (chest == null) { Trade.End(); return; }
                var notes = Load();
                if (Trade.Changed(chest)) notes.Record(Trade.Capture(chest, shop));
            } catch (Exception e) {
                // One warning per failed visit. Leave an unreadable file untouched.
                failed = true;
                HamLog.Warn("Merchant visit failed: " + e);
                Msg.SayRaw(HamText.T("상인 수첩에 기록하지 못했다."));
            }
        }

        static void SystemMenu(string menuName, UIContextMenu __result) {
            if (menuName != HamMenu.SystemMenu || !__result) return;
            HamLog.Guard("merchant menu", () => {
                if (!Ready) return;
                var ham = HamMenu.In(__result);
                ham.AddButton(HamText.T("상인 수첩"), () => HamLog.Guard("merchant entry", () => {
                    HamMenu.CloseAll(ham);
                    EClass.core.actionsNextFrame.Add(() => HamLog.Guard("open notebook", Open));
                }));
            });
        }

        static void Open() {
            var ui = EClass.ui;
            if (!Ready || !ui || ui.layers.Count != 0 || ui.contextMenu.isActive || ui.IsDragging || LayerDrama.Instance) return;
            Notebook notes;
            try { notes = Load(); }
            catch (Exception e) {
                HamLog.Warn("Merchant notebook load failed: " + e);
                Msg.SayRaw(HamText.T("상인 수첩을 읽지 못했다."));
                return;
            }
            NotebookWindow.Show(notes);
        }
    }
}
