using System;
using System.Collections.Generic;
using System.Reflection;
using HamChaos;
using HamShared;
using static EClass;

public static class Timing {
    static readonly Plugin plugin = new Plugin();
    static void Call(string method, params object[] args) {
        typeof(Plugin).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance).Invoke(plugin, args);
    }

    static int Flag(string key) => player.dialogFlags["ham.elin.chaos." + key];
    static void Check(bool condition, string message) {
        if (!condition) throw new Exception(message);
    }

    static void Start() {
        world = new World();
        pc = new Character();
        player = new Player();
        Call("StartRun", 42);
        world.date.AdvanceDay();
        Call("Update");
    }

    static int Midnight(bool split) {
        Start();
        player.stats.turns = 10;
        if (split) Call("Update");
        world.date.AdvanceDay();
        player.stats.turns = 20;
        Call("Update");
        Call("Update");
        return pc.mana.value;
    }

    public static void Run() {
        Call("Awake");
        Check(Midnight(false) == 79 && Midnight(true) == 79, "seed 42 unlocks Magic on day 3");
        Start();
        player.stats.turns = 9;
        new GameDate().AdvanceDay();
        Check(Flag("turn") == 0, "ignore other clocks");
        world.date.AdvanceDay();
        player.stats.turns++;
        Call("Update");
        Check(pc.mana.value == 79, "carry the partial pulse across midnight");

        Start();
        for (int day = 2; day < 10; day++) {
            player.stats.turns += 10;
            world.date.AdvanceDay();
        }
        player.stats.turns += 10;
        Call("Update");
        Check(pc.mana.value == 71, "seven level-one pulses and one level-two pulse");

        Start();
        player.stats.turns = 10;
        pc.isDead = true;
        world.date.AdvanceDay();
        Call("Update");
        Check(Flag("day") == 3 && Flag("date") == Laws.CalendarDay(1, 1, 3), "fatal midnight");
        Check(Flag("turn") == 10 && Flag("seed") == -42 && pc.mana.value == 80, "no charge on death");
        world.date.AdvanceDay();
        player.stats.turns++;
        Call("Update");
        Check(Flag("day") == 3 && Flag("turn") == 10, "frozen score");

        foreach (var missing in new[] { typeof(GameDate), typeof(UIContextMenuManager) }) {
            GameDate.BeforeDay = null;
            HamHooks.Missing = missing;
            Call("Awake");
            Start();
            pc.pos.cell.IsFarmField = true;
            player.stats.turns = 10;
            world.date.AdvanceDay();
            Call("Update");
            Check(pc.stamina.value == 80 && Flag("turn") == 0, "suspend when missing " + missing.Name);
        }
    }
}

// Only the game surface reached by Plugin. No real save, Unity scene or game installation is touched.
class GameDate {
    internal int year = 1, month = 1, day = 1;
    internal static Action<GameDate> BeforeDay;
    internal void AdvanceDay() {
        BeforeDay?.Invoke(this);
        day++;
    }
}
class World { internal GameDate date = new GameDate(); }
class Player {
    internal Dictionary<string, int> dialogFlags = new Dictionary<string, int>();
    internal Stats stats = new Stats();
}
class Stats { internal int turns; }
class Meter {
    internal int value = 80, max = 100;
    internal void Set(int amount) { value = amount; }
}
class Character {
    internal bool isDead;
    internal Meter mana = new Meter(), hunger = new Meter(), sleepiness = new Meter(), stamina = new Meter();
    internal int ChildrenWeight = 0, WeightLimit = 100;
    internal int GetCurrency(string id) => 0;
    internal Point pos = new Point();
}
class Point { internal bool IsValid = true; internal Cell cell = new Cell(); }
class Cell { internal bool IsFarmField = false; }
class Map { internal object TryGetPlant(Cell cell) => null; }
class Core { internal bool IsGameStarted = true; public static implicit operator bool(Core c) => c != null; }
class Game { internal bool isLoading = false; }
static class EClass {
    internal static Game game = new Game();
    internal static Core core = new Core();
    internal static World world;
    internal static Character pc;
    internal static Player player;
    internal static Map _map = new Map();
}
class UIContextMenuManager { }
class UIContextMenu {
    public static implicit operator bool(UIContextMenu m) => m != null;
    internal void AddButton(string name, Action click) { }
}
static class Dialog {
    internal enum InputType { Item }
    internal static void InputName(string title, string value, Action<bool, string> click, InputType type) { }
    internal static void YesNo(string question, Action yes) { }
    internal static void Ok(string text) { }
}
static class Msg { internal static void SayRaw(string text) { } }
static class BuildInfo { internal const string ModVersion = "0.1"; }
namespace BepInEx {
    public class BaseUnityPlugin { }
    class BepInPlugin : Attribute { public BepInPlugin(string id, string name, string version) { } }
}
namespace HarmonyLib { class Harmony { internal Harmony(string id) { } } }
namespace HamShared {
    static class HamMenu {
        internal const string SystemMenu = "ContextSystem";
        internal static UIContextMenu In(UIContextMenu menu) => menu;
        internal static UIContextMenu Child(UIContextMenu menu, string label) => menu;
        internal static void CloseAll(UIContextMenu menu) { }
    }
    static class HamMod { internal static void Ready() { } }
    static class HamText { internal static string T(string text, params object[] args) => string.Format(text, args); }
    static class HamLog { internal static void Guard(string label, Action action) => action(); }
    static class HamHooks {
        internal static Type Missing;
        internal static bool Patch(HarmonyLib.Harmony mod, Type target, string member, Type owner,
            string prefix = null, string postfix = null) {
            if (target == Missing) return false;
            if (target == typeof(GameDate) && member == "AdvanceDay")
                GameDate.BeforeDay = (Action<GameDate>)Delegate.CreateDelegate(typeof(Action<GameDate>), owner, prefix);
            return true;
        }
    }
}
