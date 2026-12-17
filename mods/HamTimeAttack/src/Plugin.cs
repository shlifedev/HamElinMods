using System;
using BepInEx;
using HamShared;
using HarmonyLib;
using static HamShared.HamText;

namespace HamTimeAttack {
    [BepInPlugin(Id, "Ham Time Attack", BuildInfo.ModVersion)]
    public sealed class Plugin : BaseUnityPlugin {
        const string Id = "ham.elin.timeattack";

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
                ham.AddButton("Ham Time Attack", () => {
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

        const string Active = Id + ".active";
        const string Started = Id + ".turn";
        const string Balance = Id + ".balance";
        static int Read(string key) => EClass.player.dialogFlags.TryGetValue(key, out int value) ? value : 0;
        static string Best(int goal) => Id + ".best." + goal;
        static int Wallet(int goal) => EClass.pc.GetCurrency(goal == 1 ? "money" : "plat");
        static int Target(int goal) => goal == 1 ? 1000 : 5;
        static string Label(int goal) => goal == 1 ? T("오렌 1,000개 모으기") : T("플래티넘 코인 5개 모으기");
        static int Turns => EClass.player.stats.turns;

        static void StartRun(int goal) {
            if (Read(Active) != 0) return;
            var flags = EClass.player.dialogFlags;
            flags[Started] = Turns;
            flags[Balance] = Wallet(goal);
            flags[Active] = goal;
            Msg.SayRaw(Label(goal) + " · " + T("도전 시작"));
        }

        void Update() {
            if (!Ready || EClass.player.stats == null) return;
            int goal = Read(Active);
            if (goal == 1 || goal == 2) HamLog.Guard("finish", CheckFinish);
        }

        static void CheckFinish() {
            int goal = Read(Active);
            if (goal == 0) return;
            int elapsed = Turns - Read(Started);
            if (elapsed < 0) {
                EClass.player.dialogFlags.Remove(Active);
                Msg.SayRaw(T("턴 수가 되돌아가 도전을 중단했다."));
                return;
            }
            if (Wallet(goal) - Read(Balance) < Target(goal)) return;
            string key = Best(goal);
            // A trade can finish on the starting turn. Reserve zero for an unset record.
            if (Read(key) == 0 || elapsed < Read(key) - 1) EClass.player.dialogFlags[key] = elapsed + 1;
            EClass.player.dialogFlags.Remove(Active);
            Msg.SayRaw(Label(goal) + " · " + T("{0}턴 만에 성공! 최고 기록 {1}턴", elapsed, Read(key) - 1));
        }

        static string Option(int goal) {
            int best = Read(Best(goal));
            return best == 0 ? Label(goal) : Label(goal) + " · " + T("최고 기록 {0}턴", best - 1);
        }

        static void Show() {
            CheckFinish();
            int goal = Read(Active);
            string text = goal == 0 ? T("시작할 때보다 소지금을 늘린다. 사용한 턴이 적을수록 좋다.")
                : Label(goal) + "\n" + T("증가량 {0}/{1} · {2}턴", Wallet(goal) - Read(Balance), Target(goal), Turns - Read(Started));
            Dialog.Choice(text, d => {
                if (goal == 0) {
                    d.AddButton(Option(1), Later(() => StartRun(1), d), false);
                    d.AddButton(Option(2), Later(() => StartRun(2), d), false);
                } else {
                    d.AddButton(T("도전 포기"), Later(() => {
                        CheckFinish();
                        if (Read(Active) == goal) EClass.player.dialogFlags.Remove(Active);
                    }, d), false);
                }
                d.AddButton(Lang.Get("cancel"));
            });
        }
    }
}
