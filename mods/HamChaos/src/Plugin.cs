using System;
using System.Text;
using BepInEx;
using HamShared;
using HarmonyLib;

namespace HamChaos {
    [BepInPlugin(Id, "Ham Chaos", BuildInfo.ModVersion)]
    public sealed class Plugin : BaseUnityPlugin {
        const string Id = "ham.elin.chaos";
        const string Prefix = Id + ".";
        static Laws deck;
        static bool available;

        void Awake() {
            var harmony = new Harmony(Id);
            available = HamHooks.Patch(harmony, typeof(UIContextMenuManager), "Create", typeof(Plugin), postfix: nameof(SystemMenu))
                && HamHooks.Patch(harmony, typeof(GameDate), "AdvanceDay", typeof(Plugin), prefix: nameof(BeforeDay));
            HamMod.Ready();
        }

        static bool Ready() {
            return EClass.core && EClass.core.IsGameStarted && EClass.game != null && !EClass.game.isLoading
                && EClass.pc != null && EClass.player != null && EClass.player.dialogFlags != null
                && EClass.player.stats != null && EClass.world != null && EClass.world.date != null;
        }

        // The deck is immutable. Everything particular to a run lives in that save, including partial pulses.
        static int Read(string key) => EClass.player.dialogFlags.TryGetValue(Prefix + key, out int value) ? value : 0;
        static void Write(string key, int value) { EClass.player.dialogFlags[Prefix + key] = value; }
        static int Date() {
            var d = EClass.world.date;
            return Laws.CalendarDay(d.year, d.month, d.day);
        }

        static Laws Deck(int seed) {
            if (deck == null || deck.Seed != seed) deck = new Laws(seed);
            return deck;
        }

        static void SystemMenu(string menuName, UIContextMenu __result) {
            if (menuName != HamMenu.SystemMenu || !__result) return;
            HamLog.Guard("system menu", () => {
                if (!Ready()) return;
                var game = EClass.game;
                int seed = Read("seed");
                if (!available && seed == 0) return;
                var menu = HamMenu.Child(HamMenu.In(__result), "Ham Chaos");
                void Click(string label, Action action) {
                    menu.AddButton(label, () => HamLog.Guard("chaos menu", () => {
                        HamMenu.CloseAll(menu);
                        if (Current()) action();
                    }));
                }
                bool Current() => Ready() && ReferenceEquals(game, EClass.game) && seed == Read("seed");
                if (seed != 0) Click(HamText.T("생존 기록과 규칙"), () => Dialog.Ok(Report(seed)));
                if (seed > 0) {
                    Click(HamText.T("도전 종료"), () => Dialog.YesNo(HamText.T("도전을 종료할까?"), () =>
                        HamLog.Guard("retire", () => { if (Current()) Finish(seed); })));
                } else if (available) {
                    Click(HamText.T("시드 입력 후 시작"), () => AskSeed(Current));
                }
            });
        }

        static void AskSeed(Func<bool> current) {
            string suggested = new System.Random().Next(1, 1000000).ToString();
            Dialog.InputName("dialogChangeName", suggested, (cancel, text) => HamLog.Guard("seed", () => {
                if (cancel || !current()) return;
                if (!int.TryParse(text, out int next) || next < 1 || next > 999999) {
                    Dialog.Ok(HamText.T("시드는 1~999999 사이의 정수다."));
                    return;
                }
                var first = Label(Deck(next).Order[0]);
                Dialog.YesNo(HamText.T("시드 {0} · 매일 규칙이 누적된다. 이전 기록을 덮어쓰고 시작할까?", next) + "\n" + first,
                    () => HamLog.Guard("start", () => {
                        if (current() && !EClass.pc.isDead) StartRun(next);
                    }));
            }), Dialog.InputType.Item);
        }

        static void StartRun(int seed) {
            Write("date", Date());
            Write("day", 1);
            Write("start", EClass.player.stats.turns);
            Write("turn", EClass.player.stats.turns);
            Write("hunger", EClass.pc.hunger.value);
            Write("seed", seed);
            Msg.SayRaw(Report(seed));
        }

        static bool AdvanceCalendar() {
            int date = Date(), elapsed = date - Read("date");
            if (elapsed <= 0) return false;
            Write("date", date);
            Write("day", Read("day") + elapsed);
            return true;
        }

        static void Finish(int seed) {
            AdvanceCalendar();
            Write("turn", EClass.player.stats.turns);
            Write("seed", -seed);
            Msg.SayRaw(Report(-seed));
        }

        void Update() {
            if (available) HamLog.Guard("challenge", () => Tick(null));
        }

        // GameDate.AdvanceDay increments the date on entry. Settle completed turns before it does.
        static void BeforeDay(GameDate __instance) {
            HamLog.Guard("midnight", () => Tick(__instance));
        }

        static void Tick(GameDate boundary) {
            if (!Ready()) return;
            int seed = Read("seed");
            if (seed <= 0) return;
            var pc = EClass.pc;
            int turn = EClass.player.stats.turns, last = Read("turn");
            // Freeze death in Update, after the fatal turn has finished advancing the date.
            if (boundary != null && (!ReferenceEquals(boundary, EClass.world.date) || pc.isDead || turn <= last)) return;
            if (pc.isDead) { Finish(seed); return; }
            if (AdvanceCalendar() && boundary == null) Msg.SayRaw(Report(seed));
            if (turn <= last) return;

            var laws = Deck(seed);
            int day = Read("day");
            int pulses = Laws.Pulses(last, turn, Read("start"));
            long Cost(Law law) => (long)pulses * laws.Rank(law, day);
            long hunger = Cost(Law.Hunger), stamina = 0;
            if (Cost(Law.Wealth) > 0 && pc.GetCurrency("money") >= 1000) hunger += Cost(Law.Wealth);
            if (Cost(Law.Burden) > 0 && pc.WeightLimit > 0 && (long)pc.ChildrenWeight * 100 >= (long)pc.WeightLimit * 80) stamina += Cost(Law.Burden);
            if (laws.Rank(Law.Pollen, day) > 0 && EClass._map != null && pc.pos != null && pc.pos.IsValid
                && (pc.pos.cell.IsFarmField || EClass._map.TryGetPlant(pc.pos.cell) != null))
                stamina += (long)(turn - last) * laws.Rank(Law.Pollen, day);

            // Do not charge the same turn again if a stat callback fails.
            Write("turn", turn);
            int meal = Laws.Diet(Read("hunger"), pc.hunger.value, laws.Rank(Law.Diet, day));
            if (hunger > 0 || meal != pc.hunger.value) pc.hunger.value = Laws.Increase(meal, pc.hunger.max, hunger);
            if (Cost(Law.Sleep) > 0) pc.sleepiness.value = Laws.Increase(pc.sleepiness.value, pc.sleepiness.max, Cost(Law.Sleep));
            if (stamina > 0 && pc.stamina.value > 1) pc.stamina.Set(Laws.Drain(pc.stamina.value, stamina));
            if (Cost(Law.Magic) > 0 && pc.mana.value > 1) pc.mana.Set(Laws.Drain(pc.mana.value, Cost(Law.Magic)));
            Write("hunger", pc.hunger.value);
        }

        static string Label(Law law, int rank = 1) {
            switch (law) {
                case Law.Hunger: return HamText.T("10턴마다 배고픔 +{0}", rank);
                case Law.Pollen: return HamText.T("식물이나 밭 위에서 매 턴 SP -{0}", rank);
                case Law.Burden: return HamText.T("무게 80% 이상이면 10턴마다 SP -{0}", rank);
                case Law.Magic: return HamText.T("10턴마다 MP -{0}", rank);
                case Law.Sleep: return HamText.T("10턴마다 졸림 +{0}", rank);
                case Law.Wealth: return HamText.T("1000 오렌 이상이면 10턴마다 배고픔 +{0}", rank);
                default: return HamText.T("포만감 회복량 × 3/(3+단계)");
            }
        }

        static string Report(int seed) {
            var laws = Deck(Math.Abs(seed));
            int day = Read("day"), turn = seed < 0 ? Read("turn") : EClass.player.stats.turns;
            var text = new StringBuilder(HamText.T("시드 {0} · {1}일차 · {2}턴", laws.Seed, day, turn - Read("start")));
            if (seed < 0) text.Append(" · ").Append(HamText.T("도전 종료"));
            foreach (var law in laws.Order) {
                int rank = laws.Rank(law, day);
                if (rank > 0) text.Append("\n[Lv.").Append(rank).Append("] ").Append(Label(law, rank));
            }
            return text.ToString();
        }
    }
}
