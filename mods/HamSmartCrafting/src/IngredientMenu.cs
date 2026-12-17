using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace HamSmartCrafting {
    internal static partial class SmartCraft {
        const float IngredientHeight = 34f;

        static bool HasLimits(LayerCraft layer) => layer == Layer && !Plugin.HookFailures.Contains(Hooks.CraftCheck);

        // The summary shows the stack that runs out first. The menu lists all selected
        // stacks, including optional ingredients. The game remains in charge of selection.
        static void DrawLimits(RectTransform block, LayerCraft layer, IngredientPlan plan, float top) {
            var row = (RectTransform)block.Find("Ingredients");
            if (!row) {
                row = Ui.Node("Ingredients", block);
                var button = Ui.PaperButton(row, SmartText.T("아껴 둘 소재") + " ▾", 12, () => OpenLimits(layer), out var title);
                ((RectTransform)button.transform).Place(Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(138, 30));
                title.horizontalOverflow = HorizontalWrapMode.Wrap;
                title.resizeTextForBestFit = true;
                title.resizeTextMinSize = 9;
                title.resizeTextMaxSize = 12;
                var name = Ui.Label(row, "", 12, Ui.Ink, TextAnchor.MiddleCenter, wrap: true);
                name.name = "Name";
                name.rectTransform.Stretch(140, 15, 115, 0);
                name.verticalOverflow = VerticalWrapMode.Truncate;
                var numbers = Ui.Label(row, "", 12, Ui.Ink, TextAnchor.MiddleCenter);
                numbers.name = "Count";
                numbers.rectTransform.Stretch(140, 0, 115, 15);
                numbers.resizeTextForBestFit = true;
                numbers.resizeTextMinSize = 9;
                numbers.resizeTextMaxSize = 12;
            }
            row.Place(new Vector2(0, 1), Vector2.one, new Vector2(0, 1), new Vector2(0, -top), new Vector2(0, 30));
            var stack = plan.Tightest;
            row.GetComponentInChildren<Button>(true).interactable = stack != null || IngredientLimits.Any(layer.recipe);
            var label = row.Find("Name").GetComponent<Text>();
            var count = row.Find("Count").GetComponent<Text>();
            label.color = count.color = plan.Missing || stack != null && (stack.Protected || stack.Left < 0) ? Ui.Bad : Ui.Ink;
            label.text = plan.Missing ? SmartText.T("소재 선택 필요") : stack == null ? "" : StackName(stack);
            count.text = plan.Missing || stack == null ? "" : Projection(stack);
        }

        static string StackName(IngredientPlan.Stack stack) => stack.Thing.GetName(NameStyle.FullNoArticle, 1);

        static string Projection(IngredientPlan.Stack stack) {
            string text = stack.Thing.Num + " → " + stack.Left;
            if (stack.Limit == IngredientLimits.Excluded) return text + " · " + SmartText.T("제외");
            return stack.Limit == 0 ? text : text + " · ≥ " + stack.Limit;
        }

        static void OpenLimits(LayerCraft layer) {
            if (!layer || !HasLimits(layer) || layer.recipe == null) return;
            var recipe = layer.recipe;
            var plan = new IngredientPlan(recipe, Math.Max(1, layer.inputNum.Num));
            bool clear = IngredientLimits.Any(recipe);
            if (plan.Stacks.Count == 0 && !clear) { SE.Beep(); layer.RefreshProduct(); return; }
            var menu = EClass.ui.CreateContextMenu();
            menu.alwaysPopLeft = Input.mousePosition.x > Screen.width * .55f;
            int index = 0;
            foreach (var stack in plan.Stacks) {
                string label = (++index) + ". " + StackName(stack) + "   " + Projection(stack);
                var choices = HamShared.HamMenu.Child(menu, label);
                choices.AddButton(SmartText.T("이 제조법에서 제외"), () => Plugin.Guard("exclude ingredient",
                    () => ChangeLimit(layer, recipe, stack.Key, IngredientLimits.Excluded)), true);
                choices.AddButton(SmartText.T("남겨 둘 최소 수량"), () => Plugin.Guard("reserve ingredient", () => {
                    string initial = Math.Max(0, stack.Limit).ToString(CultureInfo.InvariantCulture);
                    Dialog.InputName(SmartText.T("남겨 둘 최소 수량"), initial, (cancel, text) => {
                        if (cancel) return;
                        Plugin.Guard("set reserve", () => {
                            if (int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int n)) ChangeLimit(layer, recipe, stack.Key, n);
                            else { SE.Beep(); Say(SmartText.T("0 이상의 정수를 입력한다.")); }
                        });
                    }, Dialog.InputType.Item);
                }), true);
                if (stack.Limit != 0) choices.AddButton(SmartText.T("이 소재 제한 해제"), () => Plugin.Guard("allow ingredient",
                    () => ChangeLimit(layer, recipe, stack.Key, 0)), true);
            }
            if (clear) {
                if (index > 0) menu.AddSeparator();
                menu.AddButton(SmartText.T("이 제조법의 제한 모두 해제"), () => Plugin.Guard("clear recipe",
                    () => Dialog.YesNo(SmartText.T("이 제조법의 소재 제한을 모두 해제할 거야?"),
                        () => Plugin.Guard("clear limits", () => ClearLimits(layer, recipe)))), true);
            }
            menu.Show();
        }

        static void ChangeLimit(LayerCraft layer, Recipe recipe, string key, int n) {
            if (!layer || layer != Layer || layer.recipe != recipe) return;
            IngredientLimits.Set(key, n);
            layer.RefreshProduct();
        }

        static void ClearLimits(LayerCraft layer, Recipe recipe) {
            if (!layer || layer != Layer || layer.recipe != recipe) return;
            IngredientLimits.Clear(recipe);
            layer.RefreshProduct();
        }

        static int SafeWithLimits(LayerCraft layer, IngredientPlan plan, int staminaCount) {
            if (picked == null || !picked.Ready || !Holds(layer, picked)) return 0;
            return plan.SafeCount(layer, staminaCount);
        }

        static bool AllowIngredients(LayerCraft layer) {
            int count = Math.Max(1, layer.inputNum.Num);
            var plan = new IngredientPlan(layer.recipe, count);
            if (count <= plan.Maximum) return true;
            // A failed message or panel refresh must not undo a refusal.
            Plugin.Guard("ingredient warning", () => {
                SE.Beep();
                var stack = plan.Tightest;
                if (stack != null && stack.Protected) Say(SmartText.T("아껴 둘 소재") + " · " + StackName(stack) + " " + Projection(stack));
                else Say(SmartText.T("선택한 소재로는 이 수량을 만들 수 없다."));
                layer.RefreshProduct();
            });
            return false;
        }
    }
}
