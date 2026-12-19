using System;
using System.Reflection;
using HamBlackMarket;

public static class Tests {
    static void Check(bool ok, string name) {
        if (!ok) throw new Exception(name);
    }
    static void Flush() {
        var queue = EClass.core.actionsNextFrame;
        while (queue.Count != 0) {
            var invoke = queue[0];
            queue.RemoveAt(0);
            invoke();
        }
    }
    static void Open() {
        typeof(Plugin).GetMethod("SystemMenu", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { "ContextSystem", new UIContextMenu() });
        Flush();
    }
    static void Pick(int which) {
        Dialog.actions[which]();
        Flush();
    }
    public static void Run() {
        var pc = EClass.pc;
        var date = EClass.world.date;
        var products = new System.Collections.Generic.HashSet<string>();
        for (int day = 1; day <= 24; day++) {
            date.day = day;
            Open();
            Check(Dialog.actions.Count == 3, "two offers");
            string label = Dialog.labels[day % 2];
            string[] lot = label.Split(new[] { " ×", " → " }, StringSplitOptions.None);
            products.Add(lot[2]);
            Check(lot[0] != lot[2], "different currencies");
            pc.cash.Clear();
            Pick(day % 2);
            Pick(0);
            Check(pc.cash.Count == 0, "empty wallet");
            pc.ModCurrency(int.Parse(lot[1]), lot[0]);
            Open();
            Pick(day % 2);
            Action buy = Dialog.actions[0];
            buy();
            buy();
            Flush();
            Check(pc.GetCurrency(lot[0]) == 0 && pc.GetCurrency(lot[2]) == int.Parse(lot[3]), "debit and credit once");
            Open();
            Check(Dialog.title.Contains("내일"), "daily limit");
        }
        Check(products.Count == 3, "all rewards rotate");
        date.day++;
        Open();
        pc.ModCurrency(3000);
        Pick(0);
        date.day++;
        Pick(0);
        Check(pc.GetCurrency() == 3000, "old offer expired");
        Open();
        Pick(0);
        var previous = EClass.player;
        EClass.player = new Player();
        Pick(0);
        Check(pc.GetCurrency() == 3000, "different save");
        EClass.player = previous;
        date.day = 27;
        pc.cash.Clear();
        pc.ModCurrency(3000);
        pc.ModCurrency(20, "plat");
        int last = EClass.player.dialogFlags["ham.elin.blackmarket.sold"];
        foreach (var mode in new[] { "debit", "before", "silent", "partial", "partial-throw" }) {
            Open();
            Check(Dialog.labels[0].EndsWith("plat ×3"), "retry after refund");
            Pick(0);
            pc.failure = mode;
            Pick(0);
            Check(pc.GetCurrency() == 3000 && pc.GetCurrency("plat") == 20, mode);
            Check(EClass.player.dialogFlags["ham.elin.blackmarket.sold"] == last, "previous day preserved");
        }
        Open();
        Pick(0);
        pc.failure = "after";
        Pick(0);
        Check(pc.GetCurrency("plat") == 23 && pc.GetCurrency() < 3000, "credit before exception");
        Open();
        Check(Dialog.title.Contains("내일"), "no double payment");
    }
}
