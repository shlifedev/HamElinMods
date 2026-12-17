using System;
using BepInEx;
using HamShared;
using HarmonyLib;

namespace HamIronman {
    [BepInPlugin(Id, "Ham Ironman", BuildInfo.ModVersion)]
    public sealed class Plugin : BaseUnityPlugin {
        const string Id = "ham.elin.ironman";
        static Game world;
        static Trial trial;
        static bool watchingCrafts;

        void Awake() {
            var harmony = new Harmony(Id);
            watchingCrafts = HamHooks.Patch(harmony, typeof(Chara), "SetAI", typeof(Plugin), prefix: nameof(BeforeSetAI));
            HamHooks.Patch(harmony, typeof(UIContextMenuManager), "Create", typeof(Plugin), postfix: nameof(SystemMenu));
            HamMod.Ready();
        }

        static bool Ready() => EClass.core && EClass.core.IsGameStarted && EClass.game != null && !EClass.game.isLoading
            && EClass.pc != null && EClass._zone != null && EClass.player != null;

        static bool Active => trial != null && trial.Result == Outcome.Active && ReferenceEquals(world, EClass.game);
        static bool Home => EClass._zone.IsPCFactionOrTent && !EClass._zone.IsRegion;
        static bool Crafting => EClass.pc.ai is AI_UseCrafter && EClass.pc.ai.IsRunning;

        static int CountSlots() {
            int used = 0;
            EClass.pc.things.Foreach(t => {
                if (Trial.CountsAsStack(t)) used++;
            }, true);
            return used;
        }

        static void SystemMenu(string menuName, UIContextMenu __result) {
            if (menuName != HamMenu.SystemMenu || !__result) return;
            HamLog.Guard("ironman menu", () => {
                var ham = HamMenu.In(__result);
                ham.AddButton(HamText.T("철인 도전"), () => HamLog.Guard("ironman", () => {
                    HamMenu.CloseAll(ham);
                    if (Ready()) Open();
                }));
            });
        }

        static void Open() {
            if (!watchingCrafts) { Dialog.Ok(HamText.T("제작 감지를 사용할 수 없다.")); return; }
            var game = EClass.game;
            var active = Active ? trial : null;
            string last = trial != null && ReferenceEquals(game, world) ? Describe(trial) + "\n" : "";
            string rules = HamText.T("300턴 생존, 지역 3곳 방문. 사망, 거점·텐트 진입, 제작, 미장착 짐 12묶음 초과 시 실패. 가방 속도 센다.");
            string prompt = active != null ? HamText.T("포기할까?") : HamText.T("현재 {0}묶음. 시작할까?", CountSlots());
            Dialog.YesNo(last + rules + "\n" + prompt, () => HamLog.Guard("ironman choice", () => {
                if (!Ready() || !ReferenceEquals(game, EClass.game)) return;
                if (active != null) {
                    if (active == trial && Active) { trial.Abandon(); Msg.SayRaw(Describe(trial)); }
                    return;
                }
                if (Active) return;
                if (Home || Crafting || EClass.pc.isDead || CountSlots() > Trial.Limit) {
                    Dialog.Ok(HamText.T("규칙에 맞는 상태에서 시작한다."));
                    return;
                }
                world = game;
                trial = new Trial(EClass.player.stats.turns);
                Observe(false);
                Msg.SayRaw(Describe(trial));
            }));
        }

        static void Observe(bool craft) {
            int? area = EClass._zone.IsRegion ? (int?)null : EClass._zone.uid;
            trial.Observe(EClass.player.stats.turns, area, CountSlots(), Home, craft, EClass.pc.isDead);
            if (!Active) Msg.SayRaw(Describe(trial));
        }

        static void BeforeSetAI(Chara __instance, AIAct g) {
            if (!Active || !(g is AI_UseCrafter)) return;
            HamLog.Guard("ironman craft", () => {
                if (Ready() && ReferenceEquals(__instance, EClass.pc)) Observe(true);
            });
        }

        void Update() {
            if (trial == null) return;
            if (!ReferenceEquals(world, EClass.game) || !EClass.core || !EClass.core.IsGameStarted) {
                trial = null;
                world = null;
                return;
            }
            if (Active && Ready() && !EClass.player.simulatingZone) Observe(Crafting);
        }

        static string Describe(Trial run) {
            string label;
            switch (run.Result) {
                case Outcome.Active: label = HamText.T("철인 도전"); break;
                case Outcome.Completed: label = HamText.T("철인 도전 성공"); break;
                case Outcome.Dead: label = HamText.T("실패 / 사망"); break;
                case Outcome.TooMany: label = HamText.T("실패 / 짐 초과"); break;
                case Outcome.Home: label = HamText.T("실패 / 거점 또는 텐트"); break;
                case Outcome.Crafted: label = HamText.T("실패 / 제작"); break;
                default: label = HamText.T("도전 포기"); break;
            }
            return label + " — " + HamText.T("{0}턴 / 지역 {1}곳 / 짐 {2}묶음", run.Turns, run.Areas, run.Slots);
        }

        void OnGUI() {
            if (Active && Ready()) UnityEngine.GUI.Box(new UnityEngine.Rect(12, 100, 252, 30),
                $"Ironman   {trial.Turns}/{Trial.Goal}   {trial.Areas}/{Trial.Places}   {trial.Slots}/{Trial.Limit}");
        }
    }
}
