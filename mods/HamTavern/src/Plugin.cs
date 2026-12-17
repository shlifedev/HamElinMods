using System;
using System.Linq;
using BepInEx;
using HamShared;
using HarmonyLib;

namespace HamTavern {
    [BepInPlugin(Id, "Ham Tavern", BuildInfo.ModVersion)]
    public sealed class Plugin : BaseUnityPlugin {
        const string Id = "ham.elin.tavern";
        static readonly string[] Names = { "Mina", "Rin", "Leo", "Yuri", "Iona" };

        void Awake() {
            HamHooks.Patch(new Harmony(Id), typeof(UIContextMenuManager), "Create", typeof(Plugin), postfix: nameof(SystemMenu));
            HamMod.Ready();
        }

        static void SystemMenu(string menuName, UIContextMenu __result) {
            if (menuName != HamMenu.SystemMenu || !__result) return;
            HamLog.Guard("tavern menu", () => {
                var ham = HamMenu.In(__result);
                ham.AddButton(HamText.T("우리 식당"), () => {
                    HamMenu.CloseAll(ham);
                    Later(() => {
                        if (!Tavern.Available()) Dialog.Ok(HamText.T("거점이나 텐트에서 식당을 열 수 있다."));
                        else Board(new Tavern());
                    });
                });
            });
        }

        static void Later(Action action) {
            EClass.core.actionsNextFrame.Add(() => HamLog.Guard("tavern", action));
        }

        static string TasteName(Taste taste) {
            switch (taste) {
                case Taste.Fresh: return HamText.T("신선도 75% 초과");
                case Taste.Traits: return HamText.T("수치가 양수인 음식 특성 2개 이상");
                case Taste.Luxury: return HamText.T("가치 100 이상");
                default: return HamText.T("축복받은 요리");
            }
        }

        static void Board(Tavern tavern) {
            if (!tavern.Current) return;
            string title = HamText.T("평판 {0} / 오늘의 메뉴 (+25) {1}", tavern.Reputation, TasteName(tavern.Special));
            if (tavern.Market) title += "\n" + HamText.T("장날 / 추가 보수 40 오렌");
            if (tavern.Festival) title += "\n" + HamText.T("축제 / 추가 평판 1");
            title += "\n" + HamText.T("평판 {0}부터 미식가가 오늘의 메뉴를 주문한다.", Tavern.CriticReputation);
            Dialog.Choice(title, d => {
                foreach (int guest in tavern.Guests()) {
                    string label = Names[guest] + " (" + tavern.Visits(guest) + ") / " + TasteName(tavern.Favorite(guest));
                    if (guest == Tavern.Critic) label = HamText.T("미식가") + " " + label;
                    if (tavern.Served(guest)) label += " / " + HamText.T("완료");
                    d.AddButton(label, () => Later(() => {
                        if (d) d.Close();
                        if (!tavern.Current) return;
                        if (tavern.Served(guest)) Board(tavern);
                        else Menu(tavern, guest, 0);
                    }), false);
                }
                d.AddButton(Lang.Get("cancel"));
            });
        }

        static void Menu(Tavern tavern, int guest, int page) {
            if (!tavern.Current || tavern.Served(guest)) return;
            const int size = 5;
            var meals = tavern.Meals().Where(m => guest != Tavern.Critic || Tavern.Matches(m, tavern.Special)).ToList();
            string title = Names[guest] + " / " + TasteName(tavern.Favorite(guest));
            if (meals.Count == 0) title += "\n" + HamText.T("가방에 내놓을 요리가 없다.");
            Dialog.Choice(title, d => {
                foreach (var meal in meals.Skip(page * size).Take(size)) {
                    int price = tavern.Price(guest, meal), fame = tavern.Fame(guest, meal);
                    string item = meal.GetName(NameStyle.Full, 1);
                    string reward = HamText.T("{0} 오렌 / 평판 +{1}", price, fame);
                    d.AddButton(item + " / " + reward, () => Later(() => {
                        if (d) d.Close();
                        if (!tavern.Current) return;
                        Dialog.YesNo(HamText.T("{0}에게 {1} 1개를 내놓을까?", Names[guest], item) + "\n" + reward,
                            () => Later(() => {
                                if (!tavern.Current) return;
                                if (tavern.Serve(guest, meal, item, price, fame)) Board(tavern);
                                else Dialog.Ok(HamText.T("주문이나 소지품이 바뀌었다. 다시 확인하자."));
                            }));
                    }), false);
                }
                if (page > 0) d.AddButton(HamText.T("이전"), () => Later(() => { if (d) d.Close(); Menu(tavern, guest, page - 1); }), false);
                if ((page + 1) * size < meals.Count)
                    d.AddButton(HamText.T("다음"), () => Later(() => { if (d) d.Close(); Menu(tavern, guest, page + 1); }), false);
                d.AddButton(Lang.Get("cancel"));
            });
        }
    }
}
