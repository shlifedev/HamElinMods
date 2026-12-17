// Minimal game data for the local checks. IngredientPlan and Stamina are the shipped classes.
using System;
using System.Collections.Generic;
using System.Linq;
using HamSmartCrafting;
class Plugin {
    public static readonly Plugin Instance = new Plugin();
    public Config IngredientLimits = new Config();
    public class Config { public string Value { get; set; } = ""; }
}
class Card { }
class Person : Card {
    public class Stat { public int value = 7; }
    public Stat stamina = new Stat();
    public int hp = 11;
    public bool feat = false;
    public bool HasElement(int id) => feat && id == 1330;
}
class DebugInfo { public bool godMode = false; }
class EClass {
    public static readonly Person pc = new Person();
    public static readonly object _zone = new object();
    public static readonly DebugInfo debug = new DebugInfo();
}
class Material { public int id = 1; }
class Thing : Card {
    public string id = "a:a,=1";
    public int Num = 11, refVal = 0, c_lockLv = 0;
    public bool ExistsOnMap = true, isDestroyed = false;
    public Material material = new Material();
    public Card root = EClass.pc;
    public object parent = EClass._zone;
    public int steps = 2;
    public Card GetRootCard() => root;
}
class Stations { public static int Steps(Thing thing) => thing.steps; }
class Recipe {
    public string id = "one:foo=bar,a";
    public class Ingredient { public bool optional = false; public Thing thing; public int req = 2; }
    public readonly List<Ingredient> ingredients = new List<Ingredient>();
    public int maxCount = 28;
    public int GetMaxCount() => maxCount;
}
class InputNum { public int max = 15; }
class LayerCraft {
    public Recipe recipe = new Recipe();
    public InputNum inputNum = new InputNum();
}

public static class IngredientPlanChecks {
    static int count;
    static void Test(bool ok, string name) {
        count++;
        if (!ok) throw new Exception(name);
    }
    public static int Run() {
        var layer = new LayerCraft();
        var r = layer.recipe;
        var x = new Thing();
        var y = new Thing { Num = 100 };
        r.ingredients.Add(new Recipe.Ingredient { thing = x });
        r.ingredients.Add(new Recipe.Ingredient { thing = x, req = 1 });
        r.ingredients.Add(new Recipe.Ingredient { thing = y, req = 3, optional = true });
        r.ingredients.Add(new Recipe.Ingredient { thing = null, optional = true });
        IngredientPlan Check(int n) => new IngredientPlan(r, n);
        var p = Check(2);
        Test(!p.Missing && p.Maximum == 3 && p.Stacks.Count == 2 && p.Tightest.Left == 5, "shared stack, selected optional, unselected optional");
        string key = IngredientLimits.Key(r, x);
        IngredientLimits.Set(key, 5);
        p = Check(2);
        Test(p.Maximum == 2 && !p.Tightest.Protected && p.Tightest.Left == 5, "exact reserve");
        Test(Check(3).Tightest.Protected && Check(3).Tightest.Left == 2, "reserve violation");
        Test(p.SafeCount(layer, Stamina.Simulate(2, 4).Safe) == 2, "reserve beats stamina");
        Test(p.SafeCount(layer, Stamina.Simulate(4, 4).Safe) == 1, "stamina beats reserve");
        EClass.pc.feat = true;
        Test(p.SafeCount(layer, Stamina.Simulate(3, 4).Safe) == 1, "random stamina");
        EClass.pc.feat = false;
        Test(p.SafeCount(layer, 0) == 0, "zero stamina");
        layer.inputNum.max = 1;
        Test(p.SafeCount(layer, 99) == 1, "ui maximum");
        layer.inputNum.max = 15;
        r.maxCount = 1;
        Test(p.SafeCount(layer, 99) == 1, "native maximum");
        r.maxCount = 28;
        string text = Plugin.Instance.IngredientLimits.Value;
        Plugin.Instance.IngredientLimits.Value = "";
        Test(!IngredientLimits.Any(r), "config cleared");
        Plugin.Instance.IngredientLimits.Value = text;
        Test(Check(1).Maximum == 2 && IngredientLimits.Any(r), "config reloaded, escaped ids");
        var other = new Recipe { id = r.id + "(:1)" };
        IngredientLimits.Set(IngredientLimits.Key(other, x), 1);
        Test(IngredientLimits.Get(key) == 5, "another recipe");
        y.material.id = 2;
        Test(IngredientLimits.Get(IngredientLimits.Key(r, y)) == 0, "different material");
        y.material.id = 1;
        y.refVal = 42;
        Test(IngredientLimits.Get(IngredientLimits.Key(r, y)) == 0, "different refVal");
        y.refVal = 0;
        IngredientLimits.Set(key, IngredientLimits.Excluded);
        Test(Check(1).Stacks.All(s => s.Protected && s.Maximum == 0), "exclusion on split stacks");
        IngredientLimits.Clear(r);
        Test(!IngredientLimits.Any(r) && IngredientLimits.Any(other), "clear affects one recipe");
        x.Num = 4;
        Test(Check(2).Maximum == 1 && Check(2).Tightest.Left == -2, "no substitution by larger stack");
        x.isDestroyed = true;
        Test(Check(1).Missing && Check(1).Maximum == 0, "destroyed");
        x.isDestroyed = false;
        var box = new Thing();
        x.root = box;
        Test(!Check(1).Missing, "local stock");
        box.parent = new object();
        Test(Check(1).Missing, "remote stock");
        box.parent = EClass._zone; box.c_lockLv = 1;
        Test(Check(1).Missing, "locked stock");
        box.c_lockLv = 0; box.steps = -1;
        Test(Check(1).Missing, "no path");
        box.steps = 1;
        r.ingredients[0].thing = null;
        Test(Check(1).Missing && Check(1).Maximum == 0, "missing required");
        r.ingredients[0].thing = x; r.ingredients[0].req = int.MaxValue;
        Test(Check(9).Maximum == 0 && Check(9).Tightest.Left < 0, "large requirements");
        return count;
    }
}
