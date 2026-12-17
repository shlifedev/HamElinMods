using System;
using System.Reflection;
using HamDebt;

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
        var save = EClass.player;
        var date = EClass.world.date;
        Open();
        var stale = Dialog.actions[0];
        EClass.player = new Player();
        stale();
        Flush();
        Check(EClass.player.dialogFlags.Count == 0, "no stale dialog on a new player");
        EClass.player = save;
        Open();
        Check(save.dialogFlags.Count == 0, "opt in");
        Pick(0);
        Check(Dialog.title.Contains("31년 1월"), "December rollover");
        Pick(0);
        Pick(0);
        Check(pc.GetCurrency() == 0 && Dialog.title.Contains("부족"), "insufficient purse");
        pc.ModCurrency(10500);
        Open();
        Pick(0);
        var confirm = Dialog.actions[0];
        confirm();
        confirm();
        Flush();
        Check(pc.GetCurrency() == 9500 && Dialog.title.Contains("9000"), "exactly one instalment");
        Pick(1);
        date.year++;
        date.month = 2;
        Pick(0);
        Check(pc.GetCurrency() == 9500 && Dialog.title.Contains("기한이"), "late confirmation");
        EClass.player = new Player();
        Open();
        Pick(0);
        pc.ModCurrency(500);
        date.month = 3;
        Pick(1);
        Pick(0);
        date.month++;
        Open();
        Check(pc.GetCurrency() == 0 && Dialog.title.Contains("모두"), "full repayment on final month persists");
        EClass.player = save;
        Open();
        Check(Dialog.title.Contains("9000"), "other slot stays overdue");
    }
}
