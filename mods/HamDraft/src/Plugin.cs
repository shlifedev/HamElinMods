using System;
using BepInEx;
using HamShared;
using HarmonyLib;

namespace HamDraft {
    [BepInPlugin(Id, "Ham Draft", BuildInfo.ModVersion)]
    public sealed class Plugin : BaseUnityPlugin {
        const string Id = "ham.elin.draft";
        Game prompt;

        void Awake() {
            if (HamHooks.Patch(new Harmony(Id), typeof(UIContextMenuManager), "Create", typeof(Plugin), postfix: nameof(SystemMenu))) {
                HamLog.Guard("subscribe to new games", () => {
                    Action start = () => prompt = EClass.game;
                    BaseModManager.SubscribeEvent("elin.game.start_new", start);
                });
            }
            HamMod.Ready();
        }

        static bool Ready() {
            return EClass.core && EClass.core.IsGameStarted && EClass.game != null && !EClass.game.isLoading
                && EClass.pc != null && !EClass.pc.isDead && EClass.player != null && EClass.player.dialogFlags != null
                && EClass.sources && EClass.sources.elements != null && EClass.sources.elements.rows != null
                && EClass.sources.elements.map != null;
        }

        void Update() {
            if (prompt != null) HamLog.Guard("starting feats", StartDraft);
        }

        void StartDraft() {
            if (!ReferenceEquals(prompt, EClass.game)) { prompt = null; return; }
            if (!Ready()) return;
            // An exception in an external feat must not repeat every frame.
            prompt = null;
            if (!Offer.Pending && !Offer.Deal()) {
                if (Offer.Chosen == 0) Msg.SayRaw(HamText.T("선택 가능한 특성이 세 개 미만이다."));
                return;
            }
            // Leave the opening story and any other dialogs alone.
            var ui = EClass.ui;
            var mode = EClass.scene ? EClass.scene.actionMode : null;
            if (!ui || ui.layers.Count > 0 || ui.contextMenu.isActive || ui.IsDragging || LayerDrama.Instance
                || mode == null || mode.IsBuildMode || !mode.AllowGeneralInput) {
                prompt = EClass.game;
                return;
            }
            Msg.SayRaw(HamText.T("특성 하나를 선택한다. Esc → Ham → Ham Draft에서 다시 열 수 있다."));
            var menu = ui.CreateContextMenu();
            Choices(menu);
            menu.Show();
        }

        static void SystemMenu(string menuName, UIContextMenu __result) {
            if (menuName != HamMenu.SystemMenu || !__result) return;
            HamLog.Guard("draft menu", () => {
                if (Ready() && Offer.Pending) Choices(HamMenu.Child(HamMenu.In(__result), "Ham Draft"));
            });
        }

        static void Choices(UIContextMenu menu) {
            var game = EClass.game;
            bool Current() => Ready() && ReferenceEquals(EClass.game, game) && Offer.Pending;
            for (int i = 0; i < Offer.Size; i++) {
                int index = i;
                var row = Offer.Find(Offer.Slot(index));
                string name = row == null ? HamText.T("선택 불가") : row.GetName();
                menu.AddButton((index + 1) + ". " + name, () => HamLog.Guard("preview feat", () => {
                    HamMenu.CloseAll(menu);
                    if (!Current()) return;
                    if (row == null) { Msg.SayRaw(HamText.T("선택 불가")); return; }
                    string question = HamText.T("{0} 특성을 1레벨로 얻을까? 한 번만 선택할 수 있다.", name);
                    Dialog.YesNo(question + "\n" + row.GetDetail(), () => HamLog.Guard("choose feat", () => {
                        if (!Current()) return;
                        Msg.SayRaw(Offer.Claim(index, row) ? HamText.T("특성 획득 · {0}", name)
                            : HamText.T("이 특성을 얻을 수 없다. 다른 특성을 선택하자."));
                    }));
                }));
            }
        }
    }
}
