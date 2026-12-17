using System;
using System.Linq;
using BepInEx;
using HamShared;
using HarmonyLib;

namespace HamWanted {
    [BepInPlugin(Id, "Ham Wanted", BuildInfo.ModVersion)]
    public sealed class Plugin : BaseUnityPlugin {
        const string Id = "ham.elin.wanted";

        void Awake() {
            HamHooks.Patch(new Harmony(Id), typeof(UIContextMenuManager), "Create", typeof(Plugin), postfix: nameof(SystemMenu));
            HamMod.Ready();
        }

        static void SystemMenu(string menuName, UIContextMenu __result) {
            if (menuName != HamMenu.SystemMenu || !__result) return;
            HamLog.Guard("wanted menu", () => {
                var ham = HamMenu.In(__result);
                ham.AddButton(HamText.T("납품 의뢰 게시판"), () => {
                    HamMenu.CloseAll(ham);
                    Later(() => {
                        if (Board.Available()) Show(new Board());
                        else Dialog.Ok(HamText.T("지금은 납품할 수 없다."));
                    });
                });
            });
        }

        static void Later(Action action) {
            EClass.core.actionsNextFrame.Add(() => HamLog.Guard("wanted", action));
        }

        static string Label(Bounty order) {
            switch (order.Need) {
                case Need.Oak: return HamText.T("참나무 원목");
                case Need.Apple: return HamText.T("신선도 75% 초과 사과");
                case Need.Iron: return HamText.T("철 주괴");
                case Need.Potion: return HamText.T("축복받은 포션");
                default: return HamText.T("씨앗 한 종류");
            }
        }

        static void Show(Board board) {
            if (!board.Current) return;
            string title = HamText.T("오늘 {0}/{1}건 / 누적 {2}건", board.Completed, board.Orders.Length, board.Total)
                + "\n" + HamText.T("가장 큰 묶음 / 필요 수량 · 모두 완료하면 추가 {0} 오렌", Board.Bonus);
            Dialog.Choice(title, d => {
                foreach (var order in board.Orders) {
                    string label = Label(order) + " / ";
                    if (board.Done(order)) label += HamText.T("완료");
                    else {
                        int best = board.Stacks(order).Select(t => t.Num).DefaultIfEmpty(0).Max();
                        label += best + "/" + order.Quantity + " / " + HamText.T("{0} 오렌", board.Reward(order));
                    }
                    d.AddButton(label, () => Later(() => {
                        if (d) d.Close();
                        if (!board.Current) return;
                        if (board.Done(order)) Show(board);
                        else Pick(board, order, 0);
                    }), false);
                }
                d.AddButton(Lang.Get("cancel"));
            });
        }

        static void Pick(Board board, Bounty order, int page) {
            if (!board.Current || board.Done(order)) return;
            const int size = 5;
            var stacks = board.Stacks(order).Where(t => t.Num >= order.Quantity).ToList();
            int reward = board.Reward(order);
            string title = Label(order) + " ×" + order.Quantity + " / " + HamText.T("{0} 오렌", reward);
            if (stacks.Count == 0) title += "\n" + HamText.T("가방에 조건을 충족하는 묶음이 없다.");
            Dialog.Choice(title, d => {
                foreach (var item in stacks.Skip(page * size).Take(size)) {
                    string name = item.GetName(NameStyle.Full, 1);
                    d.AddButton(name + " ×" + item.Num, () => Later(() => {
                        if (d) d.Close();
                        if (!board.Current) return;
                        Dialog.YesNo(HamText.T("{0} {1}개를 납품하고 {2} 오렌을 받을까?", name, order.Quantity, reward),
                            () => Later(() => {
                                if (!board.Current) return;
                                if (board.Deliver(order, item, name, reward)) Show(board);
                                else Dialog.Ok(HamText.T("주문이나 소지품이 바뀌었다. 다시 확인하자."));
                            }));
                    }), false);
                }
                if (page > 0) d.AddButton(HamText.T("이전"), () => Later(() => { if (d) d.Close(); Pick(board, order, page - 1); }), false);
                if ((page + 1) * size < stacks.Count)
                    d.AddButton(HamText.T("다음"), () => Later(() => { if (d) d.Close(); Pick(board, order, page + 1); }), false);
                d.AddButton(Lang.Get("cancel"));
            });
        }
    }
}
