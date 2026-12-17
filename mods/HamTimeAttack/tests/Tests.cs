using System;
using System.Reflection;
using HamTimeAttack;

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
        var plugin = new Plugin();
        var tick = (Action)typeof(Plugin).GetMethod("Update", BindingFlags.NonPublic | BindingFlags.Instance)
            .CreateDelegate(typeof(Action), plugin);
        var pc = EClass.pc;
        var save = EClass.player;
        pc.ModCurrency(10000);
        save.stats.turns = 30;
        Open();
        var stale = Dialog.actions[0];
        EClass.player = new Player();
        stale();
        Flush();
        Check(EClass.player.dialogFlags.Count == 0, "no stale dialog on a new player");
        EClass.player = save;
        Open();
        Pick(0);
        pc.ModCurrency(999);
        save.stats.turns = 38;
        tick();
        Open();
        Check(Dialog.title.Contains("999/1000") && Dialog.title.Contains("8턴"), "net gain and elapsed turns");
        EClass.player = new Player();
        Open();
        Check(Dialog.actions.Count == 3, "no cross-save state");
        EClass.player = save;
        pc.ModCurrency(1);
        tick();
        Open();
        Check(Dialog.labels[0].Contains("8턴"), "finish on exact target");
        Pick(0);
        pc.ModCurrency(1001);
        tick();
        Open();
        Check(Dialog.labels[0].Contains("0턴"), "same-turn finish");
        Pick(0);
        pc.ModCurrency(1000);
        save.stats.turns += 3;
        tick();
        Open();
        Check(Dialog.labels[0].Contains("0턴"), "slower attempt does not erase record");
        Pick(1);
        pc.ModCurrency(10000);
        tick();
        Open();
        Check(Dialog.title.Contains("0/5"), "separate currencies");
        Pick(0);
        Open();
        Check(Dialog.actions.Count == 3, "abandon");
        Pick(1);
        save.stats.turns += 2;
        pc.ModCurrency(5, "plat");
        tick();
        Open();
        Check(Dialog.labels[1].Contains("2턴"), "independent records");
        Pick(1);
        save.stats.turns = 1;
        tick();
        Open();
        Check(Dialog.actions.Count == 3 && Dialog.labels[1].Contains("2턴"), "clock rollback");
        Dialog.actions[0]();
        EClass.player = new Player();
        Flush();
        Check(EClass.player.dialogFlags.Count == 0, "queued action cannot cross saves");
    }
}
