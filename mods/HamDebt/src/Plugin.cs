using System;
using BepInEx;
using HamShared;
using HarmonyLib;
using static HamShared.HamText;

namespace HamDebt {
    [BepInPlugin(Id, "Ham Debt", BuildInfo.ModVersion)]
    public sealed class Plugin : BaseUnityPlugin {
        const string Id = "ham.elin.debt";

        void Awake() {
            HamHooks.Patch(new Harmony(Id), typeof(UIContextMenuManager), "Create", typeof(Plugin), postfix: nameof(SystemMenu));
            HamMod.Ready();
        }

        static bool Ready => EClass.core && EClass.core.IsGameStarted && EClass.game != null && !EClass.game.isLoading
            && EClass.pc != null && EClass.player != null && EClass.player.dialogFlags != null;

        static void SystemMenu(string menuName, UIContextMenu __result) {
            if (menuName != HamMenu.SystemMenu || !__result || !Ready) return;
            HamLog.Guard("system menu", () => {
                var ham = HamMenu.In(__result);
                ham.AddButton("Ham Debt", () => {
                    HamMenu.CloseAll(ham);
                    Later(Show)();
                });
            });
        }

        static Action Later(Action action, Dialog previous = null) {
            var player = EClass.player;
            return () => EClass.core.actionsNextFrame.Add(() => HamLog.Guard("dialog", () => {
                if (!Ready || !ReferenceEquals(player, EClass.player)) return;
                if (previous) previous.Close();
                action();
            }));
        }

        const int Debt = 10000;
        const string Due = Id + ".due";
        const string Paid = Id + ".paid";
        static int Read(string key) => EClass.player.dialogFlags.TryGetValue(key, out int value) ? value : 0;
        static int Month => EClass.world.date.year * 12 + EClass.world.date.month - 1;
        static bool Calendar => EClass.world != null && EClass.world.date != null;

        static void Show() {
            if (!Calendar) return;
            int deadline = Read(Due);
            int left = Debt - Read(Paid);
            if (deadline == 0) {
                Dialog.YesNo(T("다음 달 말까지 빚 10,000오렌을 갚는 도전을 시작할까? 납부한 돈은 돌려받지 못한다."),
                    Later(() => {
                        if (!Calendar || Read(Due) != 0) return;
                        EClass.player.dialogFlags[Due] = Month + 1;
                        Show();
                    }));
                return;
            }
            if (left == 0) {
                Dialog.Ok(T("빚을 모두 갚았다!"));
                return;
            }
            if (Month > deadline) {
                Dialog.Ok(T("기한이 지났다. 갚지 못한 빚은 {0}오렌이다.", left));
                return;
            }
            string text = T("기한 {0}년 {1}월 말 · 남은 빚 {2}오렌 · 소지금 {3}오렌",
                deadline / 12, deadline % 12 + 1, left, EClass.pc.GetCurrency("money"));
            Dialog.Choice(text, d => {
                if (left > 1000) d.AddButton(T("{0}오렌 갚기", 1000), Later(() => Ask(1000), d), false);
                d.AddButton(T("{0}오렌 갚기", left), Later(() => Ask(left), d), false);
                d.AddButton(Lang.Get("cancel"));
            });
        }

        static void Ask(int amount) {
            var player = EClass.player;
            int paid = Read(Paid);
            Dialog.YesNo(T("소지금에서 {0}오렌을 낼까?", amount), Later(() => {
                if (!ReferenceEquals(player, EClass.player) || !Calendar || Read(Paid) != paid
                    || amount <= 0 || amount > Debt - paid || Read(Due) == 0) return;
                if (Month <= Read(Due)) {
                    if (EClass.pc.GetCurrency("money") < amount || !EClass.pc.TryPay(amount, "money")) {
                        Dialog.Ok(T("소지금이 부족하다."));
                        return;
                    }
                    EClass.player.dialogFlags[Paid] = paid + amount;
                }
                Show();
            }));
        }
    }
}
