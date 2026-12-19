using System;
using System.Collections.Generic;

namespace BepInEx {
    public class BaseUnityPlugin { }
    public class BepInPlugin : Attribute {
        public BepInPlugin(string id, string name, string version) { }
    }
}
namespace HarmonyLib {
    public class Harmony { public Harmony(string id) { } }
}
namespace HamShared {
    static class HamText {
        internal static string T(string text, params object[] args) => string.Format(text, args);
    }
    static class HamHooks {
        internal static void Patch(object harmony, Type target, string member, Type type, string postfix) { }
    }
    static class HamLog { internal static void Warn(string text) { } internal static void Guard(string key, Action a) => a(); }
    static class HamMod { internal static void Ready() { } }
    static class HamMenu {
        internal const string SystemMenu = "ContextSystem";
        internal static UIContextMenu In(UIContextMenu menu) => menu;
        internal static void CloseAll(UIContextMenu menu) { }
    }
}
class UIContextMenuManager { }
class UIContextMenu {
    public static implicit operator bool(UIContextMenu m) => m != null;
    public void AddButton(string name, Action open) => open();
}
static class BuildInfo { internal const string ModVersion = "0.1.0"; }
static class Msg { internal static string Last; internal static void SayRaw(string s) => Last = s; }
static class Lang { internal static string Get(string s) => s; }
class Dialog {
    public static implicit operator bool(Dialog d) => d != null;
    public void Close() { }
    public static List<Action> actions = new List<Action>();
    public static List<string> labels = new List<string>();
    public static string title;
    public void AddButton(string text, Action act = null, bool close = true) { labels.Add(text); actions.Add(act); }
    public static Dialog Choice(string s, Action<Dialog> compose) {
        title = s;
        actions.Clear();
        labels.Clear();
        var d = new Dialog();
        compose(d);
        return d;
    }
    public static void Ok(string s) => title = s;
    public static void YesNo(string s, Action yes) => Choice(s, d => d.AddButton("yes", yes));
}
class Player {
    internal Dictionary<string, int> dialogFlags = new Dictionary<string,int>();
    internal Stats stats = new Stats();
}
class Stats { internal int turns = 0; }
class Core {
    public static implicit operator bool(Core c) => c != null;
    internal bool IsGameStarted = true;
    internal List<Action> actionsNextFrame = new List<Action>();
}
class Game { internal bool isLoading = false; }
class Chara {
    public Dictionary<string,int> cash = new Dictionary<string,int>();
    public int GetCurrency(string id="money") => cash.TryGetValue(id, out int value) ? value : 0;
    public bool TryPay(int amount, string id) {
        if (amount > GetCurrency(id)) return false;
        ModCurrency(-amount, id);
        return true;
    }
    internal string failure;
    public void ModCurrency(int delta, string id="money") {
        string mode = failure;
        if (mode == "debit" && delta < 0) { failure = null; return; }
        if (mode != null && delta > 0) {
            failure = null;
            if (mode == "before") throw new InvalidOperationException();
            if (mode == "silent") return;
            if (mode.StartsWith("partial")) delta--;
        }
        cash[id] = GetCurrency(id) + delta;
        if (delta > 0 && (mode == "after" || mode == "partial-throw")) throw new InvalidOperationException();
    }
}
static class EClass {
    internal static World world = new World();
    internal static Catalog sources = new Catalog();
    internal static Core core = new Core();
    internal static Player player = new Player();
    internal static Game game = new Game();
    internal static Chara pc = new Chara();
}
class World { internal Calendar date = new Calendar(); }
class Calendar { internal int year = 30, month = 12, day = 1; }
class Catalog {
    internal Catalog things => this;
    internal Catalog map => this;
    internal string this[string id] => id;
}
static class Names { internal static string GetName(this string id) => id; }
