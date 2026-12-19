using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HamAutoExploreWork {
    // Depth limit for pouring water with the Bottomless Pot (TraitToolWaterPot).
    // Vanilla TaskPourWater keeps looping until floor_water_deep (4 pours). This lets the player
    // cap pouring at 1..4 stages (very shallow, shallow, water, deep) from a single toggle button
    // beside WidgetCurrentTool whenever the pot is held, matching UIPlaceHelper's height button
    // (left-click next, right-click previous, wheel up/down, 0.66s hover tooltip).
    internal static class WaterPot {
        internal const int MinDepth = 1, MaxDepth = 4;
        internal const float HoverDelay = 0.66f;

        static readonly string[] FloorAliases = {
            "floor_water_shallow2",
            "floor_water_shallow",
            "floor_water",
            "floor_water_deep"
        };

        static GameObject bar;
        static WidgetCurrentTool ownerWidget;
        static RectTransform barRect, placerRect;
        static ButtonGrid button;
        static Image fallbackIcon;
        static Text fallbackNum;
        static Image frame;
        static Sprite[] icons;
        static Sprite frameSprite;

        static int lastDepth = -1;
        static bool hovering;
        static bool forcedTip;
        static float hoverSince;
        static bool tipVisible;
        static string lastTipLang;
        static string lastTipSummary;
        static TooltipData activeTipData;

        // Effective pouring limit (1..4). Returns 4 (vanilla) when the feature or mod is off.
        internal static int Limit {
            get {
                var plugin = Plugin.Instance;
                if (plugin == null || plugin.Off || !plugin.WaterPotDepthBar.Value) return MaxDepth;
                return Mathf.Clamp(plugin.WaterPotDepth.Value, MinDepth, MaxDepth);
            }
        }

        internal static bool BarVisible { get { return bar != null && bar.activeInHierarchy; } }
        internal static bool TipVisible { get { return tipVisible && CurrentTip() != null; } }
        internal static string TipText { get { return lastTipSummary ?? ""; } }

        // Water depth stage on a cell: 0 for non-water, 1..4 for very shallow .. deep water.
        internal static int DepthOf(Cell cell) {
            if (cell == null) return 0;
            var surface = cell.sourceSurface;
            if (surface == null) return 0;
            string alias = surface.alias;
            for (int i = 0; i < FloorAliases.Length; i++) {
                if (alias == FloorAliases[i]) return i + 1;
            }
            return 0;
        }

        // True when the tile has already reached or exceeded the chosen pour depth limit.
        internal static bool AtLimit(Point pos) {
            int limit = Limit;
            if (limit >= MaxDepth) return false;
            if (pos == null || !pos.IsValid) return false;
            return DepthOf(pos.cell) >= limit;
        }

        internal static string FloorName(int level) {
            int idx = Mathf.Clamp(level, MinDepth, MaxDepth) - 1;
            string alias = FloorAliases[idx];
            if (EClass.sources != null && EClass.sources.floors != null && EClass.sources.floors.alias != null) {
                SourceFloor.Row row;
                if (EClass.sources.floors.alias.TryGetValue(alias, out row) && row != null) return row.GetName();
            }
            return level.ToString();
        }

        internal static void SetDepth(int level) {
            var plugin = Plugin.Instance;
            if (plugin == null) return;
            int clamped = Mathf.Clamp(level, MinDepth, MaxDepth);
            if (plugin.WaterPotDepth.Value != clamped) plugin.WaterPotDepth.Value = clamped;
            RefreshButton();
            if (tipVisible) ShowTip();
            Area.RefreshIfSelecting();
        }

        // Cycles the chosen depth stage by delta (+1 or -1), wrapping between 1 and 4.
        // Starting from default 4, a single left-click lands directly on 1 (very shallow water).
        internal static void StepDepth(int delta) {
            int current = Limit;
            int next = ((current - MinDepth + delta) % MaxDepth + MaxDepth) % MaxDepth + MinDepth;
            SetDepth(next);
        }

        // Harmony postfix on TaskPourWater.CanProgress: stops the pour loop once the tile reaches Limit.
        static void LimitCanProgress(TaskPourWater __instance, ref bool __result) {
            try {
                if (!__result || __instance == null) return;
                if (AtLimit(__instance.pos)) __result = false;
            } catch (Exception e) {
                Plugin.Warn("WaterPot CanProgress failed: " + e.Message);
            }
        }

        // Harmony postfix on TaskPourWater.GetHitResult(): marks tiles at or deeper than Limit invalid
        // for hovering, wide-area pouring (TaskPoint.GetHitResult(Point)), and area selection.
        static void LimitHitResult(TaskPourWater __instance, ref HitResult __result) {
            try {
                if (__result != HitResult.Valid || __instance == null) return;
                if (AtLimit(__instance.pos)) __result = HitResult.Invalid;
            } catch (Exception e) {
                Plugin.Warn("WaterPot GetHitResult failed: " + e.Message);
            }
        }

        static bool broken;

        // Runs the button every frame. A fault hides it for the rest of the session instead of counting
        // toward the mod's own switch-off and stopping running work; the depth limit keeps working.
        internal static void SafeTick() {
            if (broken) return;
            try {
                Tick();
            } catch (Exception e) {
                broken = true;
                Plugin.Warn("WaterPot depth button switched off until the game restarts: " + e);
                try { DestroyBar(); } catch { }
            }
        }

        // The mod switched itself off: take the button away so no dead control stays on screen.
        internal static void Shutdown() {
            broken = true;
            try { DestroyBar(); } catch { }
        }

        internal static void Tick() {
            if (!ShouldShow()) {
                HideBar();
                return;
            }
            var wct = WidgetCurrentTool.Instance;
            if (bar == null || ownerWidget != wct) BuildBar(wct);
            if (bar == null) return;
            if (!bar.activeSelf) {
                bar.SetActive(true);
                SyncPosition();
                RefreshButton();
            } else {
                SyncPosition();
                if (lastDepth != Limit) RefreshButton();
            }
            TickHover();
        }

        static bool ShouldShow() {
            var plugin = Plugin.Instance;
            if (!Auto.Ready() || plugin == null || plugin.Off || !plugin.WaterPotDepthBar.Value) return false;
            if (EClass.scene.actionMode != ActionMode.Adv || EClass.ui.layers.Count > 0) return false;
            var tool = EClass.pc.Tool;
            if (tool == null || !(tool.trait is TraitToolWaterPot)) return false;
            var wct = WidgetCurrentTool.Instance;
            if (wct == null || !wct.gameObject.activeInHierarchy) return false;
            if (wct.placer != null && wct.placer.gameObject.activeSelf) return false;
            return true;
        }

        static void HideBar() {
            ClearHover();
            if (bar != null && bar.activeSelf) bar.SetActive(false);
        }

        static void SyncPosition() {
            if (barRect == null || placerRect == null) return;
            barRect.anchorMin = placerRect.anchorMin;
            barRect.anchorMax = placerRect.anchorMax;
            barRect.pivot = placerRect.pivot;
            barRect.anchoredPosition = placerRect.anchoredPosition;
        }

        static void BuildBar(WidgetCurrentTool wct) {
            DestroyBar();
            ownerWidget = wct;
            EnsureSprites();
            var placer = wct.placer;
            if (placer != null && placer.buttonHeight != null) {
                BuildFromPlacer(placer);
            } else {
                BuildFallback(wct);
            }
            lastDepth = -1;
            RefreshButton();
        }

        // Clones Elin's native UIPlaceHelper container with a single ButtonGrid slot beside the hotbar.
        static void BuildFromPlacer(UIPlaceHelper placer) {
            placerRect = placer.transform as RectTransform;
            var clone = UnityEngine.Object.Instantiate(placer.gameObject, placer.transform.parent);
            clone.name = "HamWaterPotDepthBar";
            clone.SetActive(false);

            var helper = clone.GetComponent<UIPlaceHelper>();
            var bgGrid = helper != null ? helper.bgGrid : null;
            var btn = helper != null ? helper.buttonHeight : null;
            var extra1 = helper != null ? helper.buttonFreePlace : null;
            var extra2 = helper != null ? helper.buttonAutoWall : null;
            if (helper != null) UnityEngine.Object.DestroyImmediate(helper);

            if (extra1 != null) UnityEngine.Object.DestroyImmediate(extra1.gameObject);
            if (extra2 != null) UnityEngine.Object.DestroyImmediate(extra2.gameObject);

            if (btn == null) {
                UnityEngine.Object.DestroyImmediate(clone);
                BuildFallback(ownerWidget);
                return;
            }

            btn.gameObject.name = "DepthToggle";
            btn.gameObject.SetActive(true);
            ConfigureButton(btn);
            button = btn;
            frame = AddSelectionFrame(btn.transform as RectTransform);

            if (bgGrid != null) {
                bgGrid.uvRect = new Rect(1f, 1f, 1f, 1f);
            }

            bar = clone;
            barRect = clone.transform as RectTransform;
            SyncPosition();
            if (barRect != null) barRect.RebuildLayout(false);
        }

        // Plain fallback if UIPlaceHelper changes in a future game update.
        static void BuildFallback(WidgetCurrentTool wct) {
            placerRect = null;
            var go = new GameObject("HamWaterPotDepthBar", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(wct.transform, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 8f);
            rt.sizeDelta = new Vector2(44f, 44f);
            go.GetComponent<Image>().color = new Color(0.20f, 0.20f, 0.24f, 0.92f);

            var iconObj = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconObj.transform.SetParent(go.transform, false);
            var irt = iconObj.GetComponent<RectTransform>();
            irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.one;
            irt.offsetMin = new Vector2(5f, 5f); irt.offsetMax = new Vector2(-5f, -5f);
            fallbackIcon = iconObj.GetComponent<Image>();
            fallbackIcon.preserveAspect = true;
            fallbackIcon.raycastTarget = false;

            Font font = wct.buttonHotItem != null && wct.buttonHotItem.mainText != null
                ? wct.buttonHotItem.mainText.font : Resources.GetBuiltinResource<Font>("Arial.ttf");
            var numObj = new GameObject("Num", typeof(RectTransform), typeof(Text), typeof(Outline));
            numObj.transform.SetParent(go.transform, false);
            var nrt = numObj.GetComponent<RectTransform>();
            nrt.anchorMin = Vector2.zero; nrt.anchorMax = Vector2.one;
            nrt.offsetMin = new Vector2(2f, 2f); nrt.offsetMax = new Vector2(-4f, -2f);
            fallbackNum = numObj.GetComponent<Text>();
            fallbackNum.font = font;
            fallbackNum.fontSize = 14;
            fallbackNum.alignment = TextAnchor.LowerRight;
            fallbackNum.color = Color.white;
            fallbackNum.raycastTarget = false;

            go.GetComponent<Button>().onClick.AddListener(() => StepDepth(1));
            go.AddComponent<DepthInteract>();
            frame = AddSelectionFrame(rt);

            go.SetActive(false);
            bar = go;
            barRect = rt;
        }

        static void ConfigureButton(ButtonGrid btn) {
            btn.onDoubleClick = null;
            if (btn.tooltip != null) {
                btn.tooltip.enable = false;
                btn.tooltip.text = null;
                btn.tooltip.lang = null;
                btn.tooltip.onShowTooltip = null;
            }
            if (btn.icon != null) btn.icon.preserveAspect = true;
            if (btn.subText != null) btn.subText.text = "";
            if (btn.subText2 != null) btn.subText2.text = "";
            if (btn.keyText != null) btn.keyText.text = "";

            btn.SetOnClick(() => StepDepth(1));
            btn.onRightClick = () => StepDepth(-1);
            btn.onInputWheel = dir => { if (dir != 0) StepDepth(dir > 0 ? 1 : -1); };
            if (btn.gameObject.GetComponent<DepthInteract>() == null) btn.gameObject.AddComponent<DepthInteract>();
        }

        static Image AddSelectionFrame(RectTransform parent) {
            var go = new GameObject("LimitFrame", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(1f, 1f);
            rt.offsetMax = new Vector2(-1f, -1f);
            var img = go.GetComponent<Image>();
            img.sprite = frameSprite;
            img.type = Image.Type.Sliced;
            img.color = new Color(0.55f, 0.92f, 1f, 0.95f);
            img.raycastTarget = false;
            go.SetActive(false);
            return img;
        }

        static void RefreshButton() {
            int active = Limit;
            lastDepth = active;
            if (bar == null) return;
            bool limited = active < MaxDepth;
            Sprite sprite = icons[active - 1];
            Color numCol = limited ? new Color(1f, 0.94f, 0.55f, 1f) : new Color(0.92f, 0.94f, 0.98f, 0.92f);
            Color iconCol = limited ? Color.white : new Color(0.90f, 0.93f, 0.98f, 0.88f);

            if (button != null) {
                if (button.icon != null) {
                    button.icon.sprite = sprite;
                    button.icon.color = iconCol;
                }
                if (button.mainText != null) {
                    button.mainText.text = active.ToString();
                    button.mainText.color = numCol;
                }
            }
            if (fallbackIcon != null) {
                fallbackIcon.sprite = sprite;
                fallbackIcon.color = iconCol;
            }
            if (fallbackNum != null) {
                fallbackNum.text = active.ToString();
                fallbackNum.color = numCol;
            }
            if (frame != null) frame.gameObject.SetActive(limited);
        }

        static void DestroyBar() {
            ClearHover();
            if (bar != null) UnityEngine.Object.Destroy(bar);
            bar = null; barRect = null; placerRect = null;
            button = null; fallbackIcon = null; fallbackNum = null; frame = null;
            ownerWidget = null;
            lastDepth = -1;
        }

        // --- 0.66s native Elin UINote hover tooltip ---

        internal static void OnHoverEnter() {
            if (hovering && !forcedTip) return;
            forcedTip = false;
            hovering = true;
            hoverSince = Time.unscaledTime;
        }

        internal static void OnHoverExit() {
            ClearHover();
        }

        // Forces the native tooltip immediately (used by QA harness). Optional level sets depth first.
        internal static bool ShowTipNow(int level = 0) {
            if (!BarVisible) return false;
            if (level >= MinDepth && level <= MaxDepth) SetDepth(level);
            forcedTip = true;
            hovering = true;
            hoverSince = Time.unscaledTime - HoverDelay - 0.1f;
            ShowTip();
            return tipVisible;
        }

        static void TickHover() {
            if (!hovering) return;
            if (!tipVisible && Time.unscaledTime - hoverSince >= HoverDelay) {
                ShowTip();
            } else if (tipVisible && lastTipLang != Lang.langCode) {
                ShowTip();
            } else if (tipVisible && forcedTip) {
                var tt = CurrentTip();
                if (tt != null) tt.hideTimer = 0f;
            }
        }

        static void ClearHover() {
            hovering = false;
            forcedTip = false;
            if (tipVisible) HideNativeTip();
            tipVisible = false;
            activeTipData = null;
        }

        static UITooltip CurrentTip() {
            var tm = TooltipManager.Instance;
            if (tm == null || tm.tooltips == null || activeTipData == null) return null;
            for (int i = 0; i < tm.tooltips.Length; i++) {
                var t = tm.tooltips[i];
                if (t != null && t.gameObject.activeInHierarchy && ReferenceEquals(t.data, activeTipData)) return t;
            }
            return null;
        }

        static void HideNativeTip() {
            if (CurrentTip() == null) return;
            var tm = TooltipManager.Instance;
            if (tm != null) tm.HideTooltips(true);
        }

        static string CleanTip(string text) {
            return (text ?? "").Replace('·', '/').Replace('~', '-');
        }

        static void ShowTip() {
            var tm = TooltipManager.Instance;
            Transform anchor = button != null ? button.transform : bar != null ? bar.transform : null;
            if (tm == null || anchor == null) return;
            lastTipLang = Lang.langCode;

            int level = Limit;
            string title = CleanTip(AutoText.T("갈증의 항아리 최대 수심"));
            string stage = CleanTip(AutoText.T("{0}단계 - {1}", level, FloorName(level)));
            string note = CleanTip(level < MaxDepth
                ? AutoText.T("이 수심에 닿으면 물 붓기를 멈춘다")
                : AutoText.T("기본 동작 (깊은 물까지 붓는다)"));
            string hint = CleanTip(AutoText.T("클릭·휠로 단계 변경 (1~4)"));
            lastTipSummary = title + " / " + stage + " / " + note + " / " + hint;

            Sprite icon = icons != null ? icons[level - 1] : null;
            var data = new TooltipData {
                enable = true,
                id = "note",
                onShowTooltip = tt => {
                    var n = tt != null ? tt.note : null;
                    if (n == null) return;
                    n.Clear();
                    n.AddHeader(title, icon);
                    n.AddText(stage, FontColor.Topic);
                    n.AddText(note, FontColor.Default);
                    n.Space(4);
                    n.AddText(hint, FontColor.Passive);
                    n.Build();
                }
            };

            activeTipData = data;
            tm.disableTimer = 0f;
            tm.ShowTooltip(data, anchor);

            var shown = CurrentTip();
            tipVisible = shown != null;
            if (shown != null && forcedTip) {
                shown.hideFunc = () => false;
                var rt = shown.Rect();
                var art = anchor as RectTransform;
                if (rt != null && art != null) {
                    var corners = new Vector3[4];
                    art.GetWorldCorners(corners);
                    Vector3 topCenter = (corners[1] + corners[2]) * 0.5f;
                    rt.pivot = new Vector2(0.5f, 0f);
                    float scale = rt.lossyScale.y > 0.001f ? rt.lossyScale.y : 1f;
                    rt.position = topCenter + new Vector3(0f, 8f * scale, 0f);
                    Util.ClampToScreen(rt, 8);
                }
            }
        }

        // --- Procedural 32x32 4-stage water depth icons and selection frame ---

        static void EnsureSprites() {
            if (icons != null) return;
            icons = new Sprite[MaxDepth];
            for (int i = 0; i < MaxDepth; i++) icons[i] = BuildWaterIcon(i + 1);
            frameSprite = BuildBorderSprite(new Color32(255, 255, 255, 255), new Color32(0, 0, 0, 0), 2);
        }

        static Sprite BuildWaterIcon(int level) {
            const int S = 32;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[S * S];

            Color32 border = new Color32(34, 46, 62, 240);
            Color32 emptyBg = new Color32(22, 32, 46, 120);
            Color32 tickCol = new Color32(205, 230, 248, 125);

            Color32 topCol, botCol, crestCol;
            switch (level) {
                case 1:
                    topCol = new Color32(142, 234, 255, 255);
                    botCol = new Color32(96, 206, 242, 255);
                    crestCol = new Color32(228, 250, 255, 255);
                    break;
                case 2:
                    topCol = new Color32(88, 198, 248, 255);
                    botCol = new Color32(52, 154, 224, 255);
                    crestCol = new Color32(196, 242, 255, 255);
                    break;
                case 3:
                    topCol = new Color32(48, 142, 224, 255);
                    botCol = new Color32(28, 92, 176, 255);
                    crestCol = new Color32(150, 218, 255, 255);
                    break;
                default:
                    topCol = new Color32(34, 102, 194, 255);
                    botCol = new Color32(16, 48, 114, 255);
                    crestCol = new Color32(110, 186, 245, 255);
                    break;
            }

            int fillTop = 4 + level * 6 - 1; // 9 (25%), 15 (50%), 21 (75%), 27 (100%)

            for (int y = 0; y < S; y++) {
                for (int x = 0; x < S; x++) {
                    if (x < 3 || x > 28 || y < 3 || y > 28) continue;
                    bool corner = (x == 3 || x == 28) && (y == 3 || y == 28);
                    if (corner) continue;

                    bool isBorder = x == 3 || x == 28 || y == 3 || y == 28
                        || ((x == 4 || x == 27) && (y == 4 || y == 27));
                    if (isBorder) {
                        px[y * S + x] = border;
                        continue;
                    }

                    int wave = level < MaxDepth ? (((x - 4) / 4) % 2 == 0 ? 0 : -1) : 0;
                    int surfaceY = fillTop + wave;

                    if (y <= surfaceY) {
                        if (y == surfaceY || (y == surfaceY - 1 && ((x + y) % 3 == 0))) {
                            px[y * S + x] = crestCol;
                        } else {
                            float t = Mathf.Clamp01((float)(y - 4) / Mathf.Max(1, fillTop - 4));
                            px[y * S + x] = Color32.Lerp(botCol, topCol, t);
                        }
                    } else {
                        px[y * S + x] = emptyBg;
                    }

                    if ((y == 9 || y == 15 || y == 21) && (x == 4 || x == 5 || x == 26 || x == 27)) {
                        px[y * S + x] = Color32.Lerp(px[y * S + x], tickCol, 0.55f);
                    }
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
        }

        static Sprite BuildBorderSprite(Color32 border, Color32 fill, int thickness) {
            const int S = 16;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++) {
                for (int x = 0; x < S; x++) {
                    bool edge = x < thickness || x >= S - thickness || y < thickness || y >= S - thickness;
                    px[y * S + x] = edge ? border : fill;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            int b = thickness + 1;
            return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        sealed class DepthInteract : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IScrollHandler, IPointerClickHandler {
            public void OnPointerEnter(PointerEventData eventData) { OnHoverEnter(); }
            public void OnPointerExit(PointerEventData eventData) { OnHoverExit(); }
            public void OnScroll(PointerEventData eventData) {
                // Fallback scroll support when not using UIButton.onInputWheel.
                if (button == null && eventData != null && Mathf.Abs(eventData.scrollDelta.y) > 0.01f) {
                    StepDepth(eventData.scrollDelta.y > 0f ? 1 : -1);
                }
            }
            public void OnPointerClick(PointerEventData eventData) {
                // Fallback right-click support when not using UIButton.onRightClick.
                if (button == null && eventData != null && eventData.button == PointerEventData.InputButton.Right) {
                    StepDepth(-1);
                }
            }
            void OnDisable() { OnHoverExit(); }
        }
    }
}
