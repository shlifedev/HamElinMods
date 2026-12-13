using System;
using System.Collections.Generic;
using System.Text;
using HamShared;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HamAutoExploreWork {
    // Dedicated popup opened from Settings or from a bag item's context menu to browse and manage
    // everything exploring never picks up or gathers: bag items, collapsible category tree, all items,
    // and harvestable plants/objects. Built on HamOptionsUi's LayerConfig parchment parts with
    // AbilityWindow's calm list/tab styling and virtualized scrolling.
    internal sealed class IgnoreWindow : ELayer {
        internal static IgnoreWindow Instance;

        enum TabKind { Bag, Category, Item, Gatherable }

        sealed class BrowseEntry {
            internal IgnoreKind Kind;
            internal string RawId;
            internal string Name;
            internal string Subtitle;
            internal string SearchPath;
            internal string SearchBlob;
            internal int Depth;
            internal bool HasChildren;
            internal Thing LiveThing;
            internal SourceCategory.Row Category;
        }

        sealed class ActiveEntry {
            internal string RawEntry;
            internal IgnoreKind Kind;
            internal string RawId;
            internal string Name;
        }

        sealed class VirtualLine {
            internal float Y;
            internal float Height;
            internal Action<RectTransform> Draw;
            internal RectTransform Built;
        }

        const float PrefWidth = 900, PrefHeight = 600, Margin = 26, Top = 52, Gap = 24;
        const float FocusHeight = 42, SearchHeight = 30, TabHeight = 32, FooterHeight = 24, RowHeight = 36, BarRoom = 12;

        static readonly Color Bright = Hex("FFF2C8");
        static readonly Color Gold = Hex("F1DFA9");
        static readonly Color ExcludedInk = Hex("8E2B1E");
        static readonly Color ExcludedBox = Hex("9C3325");
        static readonly Color ExcludedBg = new Color(.68f, .19f, .13f, .11f);
        static readonly Color FocusBg = new Color(.80f, .60f, .22f, .16f);
        static readonly Color IconWell = new Color(.25f, .19f, .13f, .18f);
        static readonly Color ItemTagBg = new Color(.35f, .23f, .08f, .12f);
        static readonly Color ItemTagInk = Hex("6A4C2A");
        static readonly Color CatTagBg = new Color(.68f, .19f, .13f, .14f);
        static readonly Color ObjTagBg = new Color(.18f, .44f, .22f, .15f);
        static readonly Color ObjTagInk = Hex("2C5A32");

        static Color Hex(string rgb) { ColorUtility.TryParseHtmlString("#" + rgb, out var c); return c; }
        static Color Brown(float alpha) { return new Color(HamOptionsUi.Tint.r, HamOptionsUi.Tint.g, HamOptionsUi.Tint.b, alpha); }

        static string T(string korean) { return AutoText.T(korean).Replace('·', '/'); }
        static string T(string korean, params object[] args) { return AutoText.T(korean, args).Replace('·', '/'); }

        float width, height, leftWidth, rightX, rightWidth, listTop, listHeight;
        RectTransform window, focusBar, tabBar, leftViewport, leftContent, rightViewport, rightContent;
        ScrollRect leftScroll, rightScroll;
        Image searchBg, searchAccent;
        ImeSafeInputField searchField;
        Button searchClearBtn, clearAllBtn, foldAllBtn;
        Text rightTitle, leftStatus, foldAllLabel;

        TabKind activeTab = TabKind.Bag;
        string focusThingId;
        string committedQuery = "", appliedQuery = "", lastConfigText;
        bool searchWasFocused, imeWasFocused, refreshImeOnFocus;
        int escConsumedFrame = -1;

        readonly List<BrowseEntry> bagEntries = new List<BrowseEntry>();
        readonly List<BrowseEntry> catEntries = new List<BrowseEntry>();
        readonly List<BrowseEntry> itemEntries = new List<BrowseEntry>();
        readonly List<BrowseEntry> objEntries = new List<BrowseEntry>();
        readonly List<BrowseEntry> filteredLeft = new List<BrowseEntry>();
        readonly List<ActiveEntry> activeEntries = new List<ActiveEntry>();
        readonly HashSet<string> expandedCats = new HashSet<string>(StringComparer.Ordinal);
        readonly Dictionary<string, List<BrowseEntry>> catChildren = new Dictionary<string, List<BrowseEntry>>(StringComparer.Ordinal);

        readonly List<VirtualLine> leftLines = new List<VirtualLine>();
        readonly List<VirtualLine> rightLines = new List<VirtualLine>();

        readonly HashSet<string> excludedItems = new HashSet<string>(StringComparer.Ordinal);
        readonly HashSet<string> excludedCategories = new HashSet<string>(StringComparer.Ordinal);
        readonly HashSet<string> excludedObjs = new HashSet<string>(StringComparer.Ordinal);

        // ---- open and close ----

        internal static void Show(string focusId = null) {
            if (Instance) {
                if (!string.IsNullOrEmpty(focusId)) Instance.FocusOn(focusId);
                return;
            }
            var core = EClass.core;
            if (!core || !core.IsGameStarted || EClass.game == null || EClass.game.isLoading || EClass.pc == null) return;
            if (!EClass.ui) return;
            HamOptionsUi.Load();
            var go = new GameObject("HamIgnoreWindow", typeof(RectTransform));
            go.SetActive(false);
            go.layer = EClass.ui.gameObject.layer;
            var layer = go.AddComponent<IgnoreWindow>();
            layer.focusThingId = string.IsNullOrEmpty(focusId) ? null : focusId;
            layer.option = new Option();
            var sounds = HamOptionsUi.OptionSource;
            if (sounds != null) {
                layer.option.soundActivate = sounds.soundActivate;
                layer.option.soundDeactivate = sounds.soundDeactivate;
            }
            layer.onKill = new UnityEngine.Events.UnityEvent();
            EClass.ui.AddLayer(layer);
        }

        internal static void Hide() {
            if (Instance) Instance.Close();
        }

        public override void OnAfterAddLayer() {
            base.OnAfterAddLayer();
            Instance = this;
            Plugin.Guard("build ignore window", () => {
                BuildFrame();
                BuildCatalogs();
                SyncExcluded(true);
                AutoExpandExcludedCategories();
                RedrawAll(true, true);
                if (!string.IsNullOrEmpty(focusThingId)) ScrollToFocused();
            });
        }

        public override void OnKill() {
            if (searchField && searchField.isFocused) {
                searchField.DeactivateInputField();
                ClearSelectedIf(searchField.gameObject);
            }
            if (imeWasFocused) {
                imeWasFocused = false;
                EInput.DisableIME();
            }
            if (Instance == this) Instance = null;
            base.OnKill();
        }

        void OnApplicationFocus(bool focus) {
            if (focus) refreshImeOnFocus = true;
        }

        public override bool OnBack() {
            if (!Layer.rightClicked) {
                if (Time.frameCount == escConsumedFrame) return true;
                if (searchField && searchField.isFocused) {
                    searchField.DeactivateInputField();
                    ClearSelectedIf(searchField.gameObject);
                    escConsumedFrame = Time.frameCount;
                    return true;
                }
            }
            return base.OnBack();
        }

        void Update() {
            var sys = EventSystem.current;
            var held = sys ? sys.currentSelectedGameObject : null;
            bool mouseDown = Input.GetMouseButton(0);
            if (held && held.transform.IsChildOf(transform) && (!searchField || held != searchField.gameObject) && !mouseDown)
                sys.SetSelectedGameObject(null);

            bool focused = searchField && searchField.isFocused;
            if (focused != searchWasFocused) {
                searchWasFocused = focused;
                if (searchBg) searchBg.color = focused ? Brown(.19f) : Brown(.13f);
                if (searchAccent) searchAccent.gameObject.SetActive(focused);
            }

            if (refreshImeOnFocus) {
                refreshImeOnFocus = false;
                if (focused) {
                    EInput.ToggleIME(false);
                    EInput.ToggleIME(true);
                }
            }
            if (focused) {
                if (Input.imeCompositionMode != IMECompositionMode.On) EInput.ToggleIME(true);
                imeWasFocused = true;
            } else if (imeWasFocused) {
                imeWasFocused = false;
                EInput.DisableIME();
            }

            string live = LiveFieldText(searchField, committedQuery);
            if (live != appliedQuery) {
                appliedQuery = live;
                UpdateSearchClear();
                Plugin.Guard("ignore search", () => RedrawLeft(true));
            }

            if (SyncExcluded(false)) {
                Plugin.Guard("ignore sync", () => RedrawAll(false, false));
            }
        }

        static void ClearSelectedIf(GameObject go) {
            var sys = EventSystem.current;
            if (go && sys && !sys.alreadySelecting && sys.currentSelectedGameObject == go)
                sys.SetSelectedGameObject(null);
        }

        static string LiveFieldText(ImeSafeInputField field, string committed) {
            if (!field || !field.isFocused) return committed ?? "";
            string comp = Input.compositionString;
            if (string.IsNullOrEmpty(comp)) return field.text ?? "";
            string baseText = field.text ?? "";
            int pos = field.RawCaretPosition;
            return baseText.Substring(0, pos) + comp + baseText.Substring(pos);
        }

        // ---- frame ----

        void BuildFrame() {
            var root = (RectTransform)transform;
            var area = root.rect;
            width = Mathf.Clamp(area.width - 56, 720, PrefWidth);
            height = Mathf.Clamp(area.height - 150, 460, PrefHeight);
            rightWidth = Mathf.Clamp(Mathf.Round(width * .39f), 275, 340);
            leftWidth = width - 2 * Margin - Gap - rightWidth;
            rightX = Margin + leftWidth + Gap;

            bool hasFocus = !string.IsNullOrEmpty(focusThingId);
            float bodyTop = Top + (hasFocus ? FocusHeight + 8f : 0f);
            listTop = bodyTop + SearchHeight + 8f + TabHeight + 4f;
            listHeight = height - listTop - (FooterHeight + 18f);

            var shade = HamOptionsUi.Box(root, "Shade", new Color(0, 0, 0, .44f));
            shade.raycastTarget = true;
            shade.rectTransform.Stretch();

            window = HamOptionsUi.Node("Window", root);
            window.anchorMin = window.anchorMax = window.pivot = new Vector2(.5f, .5f);
            window.anchoredPosition = new Vector2(0, 12);
            window.sizeDelta = new Vector2(width, height);
            HamOptionsUi.Paper(window);

            BuildCaption();
            if (hasFocus) focusBar = HamOptionsUi.Node("FocusBar", window).At(Margin, Top, leftWidth, FocusHeight);
            BuildLeftPane(bodyTop);
            BuildDivider();
            BuildRightPane();
            BuildFooter();
        }

        void BuildCaption() {
            var sprite = HamOptionsUi.CaptionSprite;
            var caption = HamOptionsUi.Box(window, "Caption", sprite ? Color.white : new Color(.63f, .53f, .38f, .42f), sprite);
            var title = HamOptionsUi.Label(caption.transform, T("줍지 않는 목록 관리"), 16, HamOptionsUi.Heading);
            float captionWidth = Mathf.Max(140, title.preferredWidth + 52);
            caption.rectTransform.At(Margin - 10, 13, captionWidth, 30);
            title.rectTransform.Stretch(30, 0, 12, 0);
            var icon = HamOptionsUi.CaptionIcon;
            if (icon) {
                var gem = HamOptionsUi.Box(caption.transform, "Icon", Color.white, icon);
                gem.type = Image.Type.Simple;
                gem.preserveAspect = true;
                gem.rectTransform.At(9, 6, 16, 18);
            }

            var source = HamOptionsUi.CloseSource;
            if (source) {
                var copy = UnityEngine.Object.Instantiate(source.gameObject, window, false).GetComponent<Button>();
                copy.name = "Close";
                copy.gameObject.SetActive(true);
                copy.onClick = new Button.ButtonClickedEvent();
                copy.onClick.AddListener(() => Plugin.Guard("close ignore", Close));
                var rect = (RectTransform)copy.transform;
                if (rect.anchorMin != new Vector2(1, 1)) rect.At(width - 44, 10, 30, 30);
            } else {
                var cross = HamOptionsUi.Label(window, "×", 28, HamOptionsUi.Heading, TextAnchor.MiddleCenter);
                cross.raycastTarget = true;
                cross.rectTransform.At(width - 46, 8, 32, 32);
                var hit = cross.gameObject.AddComponent<Button>();
                hit.targetGraphic = cross;
                hit.onClick.AddListener(() => Plugin.Guard("close ignore", Close));
            }
        }

        void BuildLeftPane(float bodyTop) {
            searchBg = HamOptionsUi.Box(window, "Search", Brown(.13f));
            searchBg.raycastTarget = true;
            searchBg.rectTransform.At(Margin, bodyTop, leftWidth, SearchHeight);

            searchAccent = HamOptionsUi.Box(searchBg.transform, "Accent", HamOptionsUi.Heading);
            searchAccent.rectTransform.anchorMin = new Vector2(0, 0);
            searchAccent.rectTransform.anchorMax = new Vector2(1, 0);
            searchAccent.rectTransform.pivot = new Vector2(.5f, 0);
            searchAccent.rectTransform.anchoredPosition = Vector2.zero;
            searchAccent.rectTransform.sizeDelta = new Vector2(0, 2);
            searchAccent.gameObject.SetActive(false);

            var text = HamOptionsUi.Label(searchBg.transform, "", 14, HamOptionsUi.Ink);
            text.rectTransform.Stretch(10, 2, 30, 2);
            var hint = HamOptionsUi.Label(searchBg.transform, T("이름, 카테고리 또는 ID 검색"), 13, HamOptionsUi.Dim);
            hint.rectTransform.Stretch(10, 2, 30, 2);

            searchField = searchBg.gameObject.AddComponent<ImeSafeInputField>();
            searchField.textComponent = text;
            searchField.placeholder = hint;
            searchField.targetGraphic = searchBg;
            searchField.lineType = InputField.LineType.SingleLine;
            searchField.caretColor = HamOptionsUi.Ink;
            searchField.customCaretColor = true;
            searchField.selectionColor = Brown(.28f);
            searchField.onValueChanged.AddListener(v => Plugin.Guard("search input", () => {
                if (!searchField.isFocused && searchField.wasCanceled) return;
                committedQuery = v ?? "";
                appliedQuery = LiveFieldText(searchField, committedQuery);
                UpdateSearchClear();
                RedrawLeft(true);
            }));

            var clearBg = HamOptionsUi.Box(searchBg.transform, "ClearSearch", Brown(0));
            clearBg.rectTransform.anchorMin = new Vector2(1, .5f);
            clearBg.rectTransform.anchorMax = new Vector2(1, .5f);
            clearBg.rectTransform.pivot = new Vector2(1, .5f);
            clearBg.rectTransform.anchoredPosition = new Vector2(-3, 0);
            clearBg.rectTransform.sizeDelta = new Vector2(24, 24);
            searchClearBtn = HamOptionsUi.Clickable(clearBg, ClearSearch);
            var clearMark = HamOptionsUi.Label(clearBg.transform, "×", 17, HamOptionsUi.Dim, TextAnchor.MiddleCenter);
            clearMark.rectTransform.Stretch();
            searchClearBtn.gameObject.SetActive(false);

            tabBar = HamOptionsUi.Node("Tabs", window).At(Margin, bodyTop + SearchHeight + 8f, leftWidth, TabHeight);
            var tabRule = HamOptionsUi.Box(window, "TabRule", Brown(.75f));
            tabRule.rectTransform.At(Margin, listTop - 4f, leftWidth, 2);

            leftViewport = HamOptionsUi.Node("LeftList", window).At(Margin, listTop, leftWidth, listHeight);
            leftScroll = VirtualScroll(leftViewport, out leftContent);
            leftScroll.onValueChanged.AddListener(_ => Plugin.Guard("left scroll", () => ShowLines(leftLines, leftViewport, leftContent)));
        }

        void BuildDivider() {
            var divider = HamOptionsUi.Box(window, "Divider", Brown(.25f));
            divider.rectTransform.At(rightX - Gap * .5f, Top, 1, height - Top - FooterHeight - 18f);
        }

        void BuildRightPane() {
            float clearWidth = 96f;
            clearAllBtn = HamOptionsUi.PaperButton(window, T("모두 비우기"), AskClearAll, out var clearLabel);
            if (clearLabel) {
                clearLabel.fontSize = 13;
                clearWidth = Mathf.Clamp(clearLabel.preferredWidth + 28, 86, 136);
            }
            ((RectTransform)clearAllBtn.transform).At(rightX + rightWidth - clearWidth, Top, clearWidth, 30);

            rightTitle = HamOptionsUi.Label(window, "", 16, HamOptionsUi.Heading);
            rightTitle.fontStyle = FontStyle.Bold;
            rightTitle.rectTransform.At(rightX, Top, rightWidth - clearWidth - 8, 30);

            var rule = HamOptionsUi.Box(window, "RightRule", Brown(.5f));
            rule.rectTransform.At(rightX, Top + 36, rightWidth, 2);

            float rightTop = Top + 42;
            rightViewport = HamOptionsUi.Node("RightList", window).At(rightX, rightTop, rightWidth, height - rightTop - (FooterHeight + 18f));
            rightScroll = VirtualScroll(rightViewport, out rightContent);
            rightScroll.onValueChanged.AddListener(_ => Plugin.Guard("right scroll", () => ShowLines(rightLines, rightViewport, rightContent)));
        }

        void BuildFooter() {
            float y = height - FooterHeight - 10;
            var rule = HamOptionsUi.Box(window, "FooterRule", Brown(.18f));
            rule.rectTransform.At(Margin, y - 5, width - 2 * Margin, 1);

            float foldW = 92f;
            var foldBg = HamOptionsUi.Box(window, "FoldAll", Brown(0));
            foldBg.rectTransform.At(Margin + leftWidth - foldW, y, foldW, FooterHeight);
            foldAllBtn = HamOptionsUi.Clickable(foldBg, ToggleExpandAll);
            foldAllLabel = HamOptionsUi.Label(foldBg.transform, "", 12, HamOptionsUi.Heading, TextAnchor.MiddleRight);
            foldAllLabel.rectTransform.Stretch(4, 0, 4, 0);
            foldAllBtn.gameObject.SetActive(false);

            leftStatus = Cell(window, "", 12, HamOptionsUi.Dim);
            leftStatus.rectTransform.At(Margin, y, leftWidth - foldW - 8f, FooterHeight);

            float split = Margin + leftWidth;
            var hint = Cell(window, T("게임 자동 줍기 필터에 추가로 적용된다   Esc 닫기"), 12, HamOptionsUi.Dim, TextAnchor.MiddleRight);
            hint.rectTransform.At(split, y, width - split - Margin, FooterHeight);
        }

        // ---- catalogs ----

        void BuildCatalogs() {
            bagEntries.Clear();
            catEntries.Clear();
            catChildren.Clear();
            itemEntries.Clear();
            objEntries.Clear();

            var sources = EClass.core && EClass.core.sources && EClass.sources.initialized ? EClass.sources : null;
            if (sources == null) return;

            // 1. Bag items (deduplicated by thing id, across nested containers)
            if (EClass.pc != null && EClass.pc.things != null) {
                var byId = new Dictionary<string, BrowseEntry>(StringComparer.Ordinal);
                var counts = new Dictionary<string, int>(StringComparer.Ordinal);
                foreach (var t in EClass.pc.things.List(x => x != null && !x.isDestroyed && !(x.trait is TraitAbility), false)) {
                    if (string.IsNullOrEmpty(t.id)) continue;
                    counts[t.id] = (counts.TryGetValue(t.id, out int prev) ? prev : 0) + Mathf.Max(1, t.Num);
                    if (byId.ContainsKey(t.id)) continue;
                    var row = t.source;
                    string name = row != null ? row.GetName() : t.Name;
                    if (string.IsNullOrEmpty(name)) name = t.id;
                    string catName = t.category != null ? t.category.GetName() : "";
                    byId[t.id] = new BrowseEntry {
                        Kind = IgnoreKind.Item,
                        RawId = t.id,
                        Name = name,
                        Subtitle = catName,
                        SearchBlob = BuildBlob(name, row?.name, row?.name_JP, t.id, catName, t.category?.id),
                        LiveThing = t,
                        Category = t.category
                    };
                }
                foreach (var kv in byId) {
                    int n = counts[kv.Key];
                    var e = kv.Value;
                    e.Subtitle = string.IsNullOrEmpty(e.Subtitle) ? "x" + n : e.Subtitle + "  x" + n;
                    bagEntries.Add(e);
                }
                bagEntries.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
            }

            // 2. All items + track which categories actually hold items
            var usedCats = new HashSet<string>(StringComparer.Ordinal);
            foreach (var row in sources.things.rows) {
                if (row == null || string.IsNullOrEmpty(row.id)) continue;
                string name = row.GetName();
                if (string.IsNullOrEmpty(name) || name == "*none*" || string.Equals(row.name, "For test", StringComparison.OrdinalIgnoreCase)) continue;
                var cat = row.Category;
                for (var c = cat; c != null; c = c.parent)
                    if (!string.IsNullOrEmpty(c.id)) usedCats.Add(c.id);
                string catName = cat != null ? cat.GetName() : "";
                itemEntries.Add(new BrowseEntry {
                    Kind = IgnoreKind.Item,
                    RawId = row.id,
                    Name = name,
                    Subtitle = catName,
                    SearchBlob = BuildBlob(name, row.name, row.name_JP, row.id, catName, cat?.id),
                    Category = cat
                });
            }
            itemEntries.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));

            // 3. Category tree (only categories containing at least one item)
            var roots = new List<SourceCategory.Row>();
            foreach (var row in sources.categories.rows) {
                if (row == null || string.IsNullOrEmpty(row.id) || row.parent != null) continue;
                if (row.id == "_none" || row.id == "none" || !usedCats.Contains(row.id)) continue;
                roots.Add(row);
            }
            roots.Sort(CompareCategories);
            var visitedCats = new HashSet<string>(StringComparer.Ordinal);
            foreach (var root in roots) AppendCategoryTree(root, null, 0, "", usedCats, visitedCats);

            // 4. Gatherable plants / objects (same reqHarvest rule as TaskHarvest.TryGetAct;
            // many rows like weeds have no alias and are keyed by their numeric id).
            var seenObjs = new HashSet<string>(StringComparer.Ordinal);
            foreach (var row in sources.objs.rows) {
                if (row == null || row.id <= 0) continue;
                if (row.reqHarvest == null || row.reqHarvest.Length == 0) continue;
                string key = Ignore.ObjKey(row);
                if (string.IsNullOrEmpty(key) || !seenObjs.Add(key)) continue;
                string name = row.GetName();
                if (string.IsNullOrEmpty(name) || name == "*none*" || string.Equals(row.name, "For test", StringComparison.OrdinalIgnoreCase)) continue;
                string sub = !string.IsNullOrEmpty(row.alias) ? row.alias : "#" + row.id;
                objEntries.Add(new BrowseEntry {
                    Kind = IgnoreKind.Gatherable,
                    RawId = key,
                    Name = name,
                    Subtitle = sub,
                    SearchBlob = BuildBlob(name, row.name, row.name_JP, key, row.alias)
                });
            }
            objEntries.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
        }

        BrowseEntry AppendCategoryTree(SourceCategory.Row cat, BrowseEntry parentEntry, int depth, string parentPath, HashSet<string> usedCats, HashSet<string> visited) {
            if (cat == null || string.IsNullOrEmpty(cat.id) || !usedCats.Contains(cat.id) || !visited.Add(cat.id)) return null;
            string name = cat.GetName();
            if (string.IsNullOrEmpty(name)) name = cat.id;
            string path = string.IsNullOrEmpty(parentPath) ? name : parentPath + " / " + name;
            var entry = new BrowseEntry {
                Kind = IgnoreKind.Category,
                RawId = cat.id,
                Name = name,
                Subtitle = cat.id,
                SearchPath = path,
                SearchBlob = BuildBlob(name, cat.name, cat.name_JP, cat.id, path),
                Depth = depth,
                Category = cat
            };
            catEntries.Add(entry);
            if (parentEntry != null) {
                if (!catChildren.TryGetValue(parentEntry.RawId, out var list))
                    catChildren[parentEntry.RawId] = list = new List<BrowseEntry>();
                list.Add(entry);
                parentEntry.HasChildren = true;
            }
            if (cat.children != null && cat.children.Count > 0) {
                var kids = new List<SourceCategory.Row>(cat.children);
                kids.Sort(CompareCategories);
                foreach (var child in kids) AppendCategoryTree(child, entry, depth + 1, path, usedCats, visited);
            }
            return entry;
        }

        // Start with top-level roots folded, except ancestors of already-excluded child categories.
        void AutoExpandExcludedCategories() {
            expandedCats.Clear();
            var sources = EClass.core && EClass.core.sources && EClass.sources.initialized ? EClass.sources : null;
            if (sources == null || excludedCategories.Count == 0) return;
            foreach (string id in excludedCategories) {
                if (!sources.categories.map.TryGetValue(id, out var row)) continue;
                for (var p = row.parent; p != null; p = p.parent)
                    if (!string.IsNullOrEmpty(p.id)) expandedCats.Add(p.id);
            }
        }

        bool IsCategoryVisible(BrowseEntry entry) {
            for (var p = entry.Category != null ? entry.Category.parent : null; p != null; p = p.parent)
                if (!string.IsNullOrEmpty(p.id) && !expandedCats.Contains(p.id)) return false;
            return true;
        }

        int CountExcludedDescendants(string catId) {
            if (!catChildren.TryGetValue(catId, out var kids) || kids.Count == 0) return 0;
            int total = 0;
            foreach (var child in kids) {
                if (excludedCategories.Contains(child.RawId)) total++;
                total += CountExcludedDescendants(child.RawId);
            }
            return total;
        }

        bool AnyExpandableCollapsed() {
            foreach (var e in catEntries)
                if (e.HasChildren && !expandedCats.Contains(e.RawId)) return true;
            return false;
        }

        void ToggleCategoryExpand(string catId) {
            if (!expandedCats.Remove(catId)) expandedCats.Add(catId);
            SE.Tab();
            RedrawLeft(false);
        }

        void ToggleExpandAll() {
            if (AnyExpandableCollapsed()) {
                foreach (var e in catEntries) if (e.HasChildren) expandedCats.Add(e.RawId);
            } else {
                expandedCats.Clear();
            }
            SE.Tab();
            RedrawLeft(false);
        }

        static int CompareCategories(SourceCategory.Row a, SourceCategory.Row b) {
            int bySort = a.sortVal.CompareTo(b.sortVal);
            if (bySort != 0) return bySort;
            return string.Compare(a.GetName(), b.GetName(), StringComparison.CurrentCultureIgnoreCase);
        }

        static string BuildBlob(params string[] parts) {
            var sb = new StringBuilder();
            foreach (string p in parts) {
                if (string.IsNullOrEmpty(p)) continue;
                if (sb.Length > 0) sb.Append('\n');
                sb.Append(p.ToLowerInvariant());
            }
            return sb.ToString();
        }

        // ---- focus from bag item menu ----

        void FocusOn(string thingId) {
            focusThingId = thingId;
            activeTab = TabKind.Bag;
            ClearSearch();
            RedrawAll(true, false);
            ScrollToFocused();
        }

        BrowseEntry FindFocusEntry() {
            if (string.IsNullOrEmpty(focusThingId)) return null;
            return bagEntries.Find(e => string.Equals(e.RawId, focusThingId, StringComparison.Ordinal))
                ?? itemEntries.Find(e => string.Equals(e.RawId, focusThingId, StringComparison.Ordinal));
        }

        void ScrollToFocused() {
            if (string.IsNullOrEmpty(focusThingId) || activeTab != TabKind.Bag || !leftContent || !leftViewport) return;
            int idx = filteredLeft.FindIndex(e => string.Equals(e.RawId, focusThingId, StringComparison.Ordinal));
            if (idx < 0) return;
            float viewH = leftViewport.rect.height > 0 ? leftViewport.rect.height : listHeight;
            float maxScroll = Mathf.Max(0, leftContent.sizeDelta.y - viewH);
            float targetY = Mathf.Clamp(idx * RowHeight - viewH * .35f, 0, maxScroll);
            leftContent.anchoredPosition = new Vector2(0, targetY);
            ShowLines(leftLines, leftViewport, leftContent);
        }

        void DrawFocusBar() {
            if (!focusBar) return;
            HamOptionsUi.Clear(focusBar);
            var entry = FindFocusEntry();
            if (entry == null) return;

            var bg = HamOptionsUi.Box(focusBar, "FocusBg", Brown(.12f));
            bg.rectTransform.Stretch();
            var accent = HamOptionsUi.Box(focusBar, "FocusAccent", HamOptionsUi.Heading);
            accent.rectTransform.At(0, 0, 3, FocusHeight);

            DrawIconWell(focusBar, 11f, (FocusHeight - 24f) * .5f, IgnoreKind.Item, entry.RawId, entry.LiveThing);

            bool itemIgnored = excludedItems.Contains(entry.RawId);
            var cat = entry.Category;
            bool catIgnored = cat != null && excludedCategories.Contains(cat.id);

            float rightCursor = leftWidth - 8f;
            if (cat != null && !string.IsNullOrEmpty(cat.id)) {
                string catName = cat.GetName();
                string catBtnText = catIgnored
                    ? T("카테고리 '{0}' 해제", catName)
                    : T("카테고리 '{0}' 제외", catName);
                var catBtn = HamOptionsUi.PaperButton(focusBar, catBtnText, () => {
                    Ignore.Set(IgnoreKind.Category, cat.id, !catIgnored);
                    SE.Click();
                    SyncExcluded(true);
                    RedrawAll(false, false);
                }, out var catLabel);
                float catW = 130f;
                if (catLabel) {
                    catLabel.fontSize = 12;
                    catLabel.color = catIgnored ? ExcludedInk : HamOptionsUi.Heading;
                    catW = Mathf.Clamp(catLabel.preferredWidth + 22f, 96f, 185f);
                    HamOptionsUi.Fit(catLabel, catW - 12f, 10);
                }
                rightCursor -= catW;
                ((RectTransform)catBtn.transform).At(rightCursor, (FocusHeight - 28f) * .5f, catW, 28f);
                rightCursor -= 6f;
            }

            string itemBtnText = itemIgnored ? T("아이템 해제") : T("아이템 제외");
            var itemBtn = HamOptionsUi.PaperButton(focusBar, itemBtnText, () => {
                Ignore.Set(IgnoreKind.Item, entry.RawId, !itemIgnored);
                SE.Click();
                SyncExcluded(true);
                RedrawAll(false, false);
            }, out var itemLabel);
            float itemW = 92f;
            if (itemLabel) {
                itemLabel.fontSize = 12;
                itemLabel.color = itemIgnored ? ExcludedInk : HamOptionsUi.Heading;
                itemW = Mathf.Clamp(itemLabel.preferredWidth + 22f, 82f, 128f);
                HamOptionsUi.Fit(itemLabel, itemW - 12f, 10);
            }
            rightCursor -= itemW;
            ((RectTransform)itemBtn.transform).At(rightCursor, (FocusHeight - 28f) * .5f, itemW, 28f);

            float nameX = 43f;
            float nameW = Mathf.Max(60f, rightCursor - nameX - 8f);
            var title = HamOptionsUi.Label(focusBar, entry.Name, 14, itemIgnored ? ExcludedInk : HamOptionsUi.Heading);
            title.fontStyle = FontStyle.Bold;
            title.rectTransform.At(nameX, 0, nameW, FocusHeight);
            HamOptionsUi.Fit(title, nameW, 11);
        }

        // ---- state sync & actions ----

        bool SyncExcluded(bool force) {
            string text = Plugin.Instance && Plugin.Instance.ExploreIgnore != null
                ? Plugin.Instance.ExploreIgnore.Value ?? ""
                : "";
            if (!force && text == lastConfigText) return false;
            lastConfigText = text;
            Ignore.FillSets(text, excludedItems, excludedCategories, excludedObjs);
            activeEntries.Clear();
            foreach (string raw in Ignore.Entries()) {
                Ignore.Parse(raw, out var kind, out string id);
                activeEntries.Add(new ActiveEntry {
                    RawEntry = raw,
                    Kind = kind,
                    RawId = id,
                    Name = Ignore.Name(kind, id)
                });
            }
            return true;
        }

        bool IsDirectlyIgnored(BrowseEntry entry) {
            if (entry.Kind == IgnoreKind.Category) return excludedCategories.Contains(entry.RawId);
            if (entry.Kind == IgnoreKind.Gatherable) return excludedObjs.Contains(entry.RawId);
            return excludedItems.Contains(entry.RawId);
        }

        SourceCategory.Row CoveringCategory(BrowseEntry entry) {
            if (entry.Category == null || excludedCategories.Count == 0) return null;
            bool includeSelf = entry.Kind == IgnoreKind.Item;
            return Ignore.CoveringCategory(entry.Category, excludedCategories, includeSelf);
        }

        void ToggleEntry(BrowseEntry entry) {
            bool nowIgnored = !IsDirectlyIgnored(entry);
            Ignore.Set(entry.Kind, entry.RawId, nowIgnored);
            SE.Click();
            SyncExcluded(true);
            RedrawAll(false, false);
        }

        void RemoveActive(string rawEntry) {
            Ignore.RemoveEntry(rawEntry);
            SE.Click();
            SyncExcluded(true);
            RedrawAll(false, false);
        }

        void AskClearAll() {
            if (activeEntries.Count == 0) return;
            Dialog.YesNo(T("줍지 않는 목록의 항목 {0}개를 모두 비울까요?", activeEntries.Count), () => Plugin.Guard("clear ignore", () => {
                Ignore.Clear();
                SyncExcluded(true);
                RedrawAll(false, true);
            }));
        }

        void SetTab(TabKind next) {
            if (activeTab == next) return;
            activeTab = next;
            SE.Tab();
            DrawTabs();
            RedrawLeft(true);
        }

        void ClearSearch() {
            committedQuery = "";
            appliedQuery = "";
            if (searchField) searchField.SetTextSafe("");
            UpdateSearchClear();
            RedrawLeft(true);
        }

        void UpdateSearchClear() {
            if (searchClearBtn) searchClearBtn.gameObject.SetActive(!string.IsNullOrEmpty(appliedQuery));
        }

        // ---- rendering ----

        void RedrawAll(bool resetLeftScroll, bool resetRightScroll) {
            DrawFocusBar();
            DrawTabs();
            RedrawLeft(resetLeftScroll);
            RedrawRight(resetRightScroll);
        }

        void DrawTabs() {
            HamOptionsUi.Clear(tabBar);
            TabKind[] tabs = { TabKind.Bag, TabKind.Category, TabKind.Item, TabKind.Gatherable };
            float gap = 4f;
            float tabW = Mathf.Floor((leftWidth - gap * (tabs.Length - 1)) / tabs.Length);
            float x = 0;
            for (int i = 0; i < tabs.Length; i++) {
                var kind = tabs[i];
                bool on = kind == activeTab;
                int count = SourceForTab(kind).Count;
                float w = i == tabs.Length - 1 ? leftWidth - x : tabW;
                var box = HamOptionsUi.Box(tabBar, "Tab_" + kind, on ? Brown(.90f) : Brown(.14f));
                box.raycastTarget = true;
                var hit = box.gameObject.AddComponent<Button>();
                hit.targetGraphic = box;
                hit.navigation = new Navigation { mode = Navigation.Mode.None };
                if (!on) {
                    var colors = hit.colors;
                    colors.highlightedColor = new Color(.75f, .75f, .75f, 1f);
                    colors.pressedColor = new Color(.58f, .58f, .58f, 1f);
                    colors.fadeDuration = .05f;
                    hit.colors = colors;
                }
                hit.onClick.AddListener(() => Plugin.Guard("tab " + kind, () => SetTab(kind)));

                var label = HamOptionsUi.Label(box.transform, TabTitle(kind) + "  " + count, on ? 14 : 13, on ? Bright : count > 0 ? HamOptionsUi.Ink : HamOptionsUi.Dim, TextAnchor.MiddleCenter);
                label.fontStyle = on ? FontStyle.Bold : FontStyle.Normal;
                box.rectTransform.At(x, on ? 0 : 5, w, on ? TabHeight : TabHeight - 5);
                label.rectTransform.Stretch(4, 0, 4, 0);
                HamOptionsUi.Fit(label, w - 10, 10);

                if (on) {
                    var accent = HamOptionsUi.Box(box.transform, "Accent", Gold);
                    accent.rectTransform.At(0, 0, w, 3);
                }
                x += w + gap;
            }
        }

        string TabTitle(TabKind kind) {
            switch (kind) {
                case TabKind.Bag: return T("가방");
                case TabKind.Category: return T("카테고리");
                case TabKind.Item: return T("전체 아이템");
                default: return T("채집물");
            }
        }

        List<BrowseEntry> SourceForTab(TabKind kind) {
            switch (kind) {
                case TabKind.Bag: return bagEntries;
                case TabKind.Category: return catEntries;
                case TabKind.Item: return itemEntries;
                default: return objEntries;
            }
        }

        void FilterLeft() {
            filteredLeft.Clear();
            var source = SourceForTab(activeTab);
            string q = (appliedQuery ?? "").Trim().ToLowerInvariant();
            if (q.Length == 0) {
                if (activeTab == TabKind.Category) {
                    foreach (var entry in source)
                        if (IsCategoryVisible(entry)) filteredLeft.Add(entry);
                } else {
                    filteredLeft.AddRange(source);
                }
                return;
            }
            string[] tokens = q.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var exact = new List<BrowseEntry>();
            var prefix = new List<BrowseEntry>();
            var rest = new List<BrowseEntry>();
            foreach (var entry in source) {
                bool ok = true;
                for (int i = 0; i < tokens.Length; i++) {
                    if (entry.SearchBlob.IndexOf(tokens[i], StringComparison.Ordinal) < 0) { ok = false; break; }
                }
                if (!ok) continue;
                string nameLow = entry.Name.ToLowerInvariant();
                if (nameLow == q) exact.Add(entry);
                else if (nameLow.StartsWith(q, StringComparison.Ordinal)) prefix.Add(entry);
                else rest.Add(entry);
            }
            filteredLeft.AddRange(exact);
            filteredLeft.AddRange(prefix);
            filteredLeft.AddRange(rest);
        }

        void RedrawLeft(bool resetScroll) {
            float scrollY = leftContent ? leftContent.anchoredPosition.y : 0f;
            FilterLeft();
            ClearLines(leftLines, leftContent);

            bool searching = !string.IsNullOrWhiteSpace(appliedQuery);
            float y = 0f;
            if (filteredLeft.Count == 0) {
                string msg = searching
                    ? T("검색 결과가 없다")
                    : activeTab == TabKind.Bag ? T("가방에 아이템이 없다") : T("표시할 항목이 없다");
                leftLines.Add(new VirtualLine {
                    Y = 0, Height = 84,
                    Draw = row => DrawEmpty(row, msg)
                });
                y = 84;
            } else {
                for (int i = 0; i < filteredLeft.Count; i++) {
                    int index = i;
                    var entry = filteredLeft[i];
                    leftLines.Add(new VirtualLine {
                        Y = y, Height = RowHeight,
                        Draw = row => DrawBrowseRow(row, entry, index, searching)
                    });
                    y += RowHeight;
                }
            }

            leftContent.sizeDelta = new Vector2(0, y);
            float viewH = leftViewport.rect.height > 0 ? leftViewport.rect.height : listHeight;
            float maxScroll = Mathf.Max(0, y - viewH);
            leftContent.anchoredPosition = new Vector2(0, resetScroll ? 0 : Mathf.Clamp(scrollY, 0, maxScroll));
            ShowLines(leftLines, leftViewport, leftContent);

            bool showFoldAll = activeTab == TabKind.Category && !searching && catEntries.Count > 0;
            if (foldAllBtn) foldAllBtn.gameObject.SetActive(showFoldAll);
            if (showFoldAll && foldAllLabel)
                foldAllLabel.text = AnyExpandableCollapsed() ? T("모두 펼치기") : T("모두 접기");

            if (leftStatus) {
                leftStatus.text = searching
                    ? T("검색 결과 {0}개", filteredLeft.Count)
                    : T("{0} {1}개", TabTitle(activeTab), filteredLeft.Count);
            }
        }

        void DrawBrowseRow(RectTransform row, BrowseEntry entry, int index, bool searching) {
            row.name = "BrowseRow_" + entry.RawId;
            bool direct = IsDirectlyIgnored(entry);
            var cover = direct ? null : CoveringCategory(entry);
            bool viaParent = cover != null;
            bool isFocused = !string.IsNullOrEmpty(focusThingId) && entry.Kind == IgnoreKind.Item && entry.RawId == focusThingId;
            float rowW = leftWidth - BarRoom;

            Color bgColor = direct ? ExcludedBg
                : isFocused ? FocusBg
                : viaParent ? Brown(.08f)
                : (index % 2 == 1 ? Brown(.045f) : Color.clear);
            if (bgColor.a > 0f) {
                var bg = HamOptionsUi.Box(row, "Bg", bgColor);
                bg.rectTransform.Stretch();
            }
            if (isFocused) {
                var mark = HamOptionsUi.Box(row, "FocusMark", HamOptionsUi.Heading);
                mark.rectTransform.At(0, 2, 3, RowHeight - 4);
            }

            var hitBg = HamOptionsUi.Box(row, "Hit", HamOptionsUi.Tint);
            hitBg.rectTransform.Stretch();
            HamOptionsUi.Clickable(hitBg, () => ToggleEntry(entry));

            bool treeMode = !searching && entry.Kind == IgnoreKind.Category;
            float indent = treeMode && entry.Depth > 0 ? Mathf.Min(entry.Depth, 3) * 18f : 0f;

            // Tree expand/collapse arrow placed AFTER hitBg so clicking the arrow folds without toggling ignore.
            float boxX = 8f + indent;
            if (treeMode) {
                float arrowX = 4f + indent;
                if (entry.HasChildren) {
                    bool open = expandedCats.Contains(entry.RawId);
                    var arrowBg = HamOptionsUi.Box(row, "TreeArrow_" + entry.RawId, Brown(0));
                    arrowBg.rectTransform.At(arrowX, 4f, 22f, RowHeight - 8f);
                    HamOptionsUi.Clickable(arrowBg, () => ToggleCategoryExpand(entry.RawId));
                    var arrow = HamOptionsUi.Label(arrowBg.transform, "▼", 10, HamOptionsUi.Heading, TextAnchor.MiddleCenter);
                    arrow.rectTransform.Stretch();
                    if (!open) arrow.rectTransform.localEulerAngles = new Vector3(0, 0, 90);
                } else if (entry.Depth > 0) {
                    var branch = HamOptionsUi.Label(row, "└", 11, HamOptionsUi.Dim, TextAnchor.MiddleCenter);
                    branch.rectTransform.At(arrowX + 4f, 8f, 14f, 20f);
                }
                boxX = arrowX + 24f;
            }

            // Exclusion indicator box: solid crimson-brown with × when directly excluded, neutral otherwise.
            var boxEdge = HamOptionsUi.Box(row, "CheckEdge", direct ? ExcludedBox : Brown(.38f));
            boxEdge.rectTransform.At(boxX, (RowHeight - 16) * .5f, 16, 16);
            if (direct) {
                var mark = HamOptionsUi.Label(boxEdge.transform, "×", 14, Bright, TextAnchor.MiddleCenter);
                mark.fontStyle = FontStyle.Bold;
                mark.rectTransform.Stretch();
            } else {
                var inner = HamOptionsUi.Box(boxEdge.transform, "Inner", viaParent ? new Color(.88f, .82f, .72f, 1f) : new Color(.95f, .90f, .80f, 1f));
                inner.rectTransform.Stretch(1.5f, 1.5f, 1.5f, 1.5f);
                if (viaParent) {
                    var dash = HamOptionsUi.Label(inner.transform, "-", 14, HamOptionsUi.Heading, TextAnchor.MiddleCenter);
                    dash.fontStyle = FontStyle.Bold;
                    dash.rectTransform.Stretch();
                }
            }

            // Icon well + sprite
            float iconX = boxX + 24f;
            DrawIconWell(row, iconX, (RowHeight - 24) * .5f, entry.Kind, entry.RawId, entry.LiveThing);

            // Right-aligned status / folded descendant summary / subtitle
            float rightPad = 8f;
            float rightColW = 0f;
            int foldedExcluded = treeMode && !direct && !viaParent && entry.HasChildren && !expandedCats.Contains(entry.RawId)
                ? CountExcludedDescendants(entry.RawId) : 0;

            if (direct) {
                var tag = HamOptionsUi.Label(row, T("제외됨"), 12, ExcludedInk, TextAnchor.MiddleRight);
                tag.fontStyle = FontStyle.Bold;
                rightColW = Mathf.Clamp(tag.preferredWidth + 8, 48, 110);
                tag.rectTransform.At(rowW - rightPad - rightColW, 0, rightColW, RowHeight);
                HamOptionsUi.Fit(tag, rightColW, 10);
            } else if (viaParent) {
                string coverName = cover.GetName();
                string note = entry.Kind == IgnoreKind.Category
                    ? T("상위 포함 ({0})", coverName)
                    : T("카테고리 제외 ({0})", coverName);
                var tag = HamOptionsUi.Label(row, note, 11, HamOptionsUi.Dim, TextAnchor.MiddleRight);
                rightColW = Mathf.Clamp(tag.preferredWidth + 8, 70, 155);
                tag.rectTransform.At(rowW - rightPad - rightColW, 0, rightColW, RowHeight);
                HamOptionsUi.Fit(tag, rightColW, 10);
            } else if (foldedExcluded > 0) {
                var tag = HamOptionsUi.Label(row, T("하위 {0}개 제외", foldedExcluded), 11, ExcludedInk, TextAnchor.MiddleRight);
                rightColW = Mathf.Clamp(tag.preferredWidth + 8, 72, 130);
                tag.rectTransform.At(rowW - rightPad - rightColW, 0, rightColW, RowHeight);
                HamOptionsUi.Fit(tag, rightColW, 10);
            } else {
                string sub = searching && !string.IsNullOrEmpty(entry.SearchPath) ? entry.SearchPath : entry.Subtitle;
                if (!string.IsNullOrEmpty(sub)) {
                    var subLabel = HamOptionsUi.Label(row, sub, 12, HamOptionsUi.Dim, TextAnchor.MiddleRight);
                    rightColW = Mathf.Clamp(subLabel.preferredWidth + 8, 40, 145);
                    subLabel.rectTransform.At(rowW - rightPad - rightColW, 0, rightColW, RowHeight);
                    HamOptionsUi.Fit(subLabel, rightColW, 10);
                }
            }

            float nameX = iconX + 32f;
            float nameW = Mathf.Max(60f, rowW - nameX - rightPad - rightColW - 8f);
            var nameLabel = HamOptionsUi.Label(row, entry.Name, 14, direct ? ExcludedInk : isFocused ? HamOptionsUi.Heading : HamOptionsUi.Ink);
            if (direct || isFocused) nameLabel.fontStyle = FontStyle.Bold;
            nameLabel.rectTransform.At(nameX, 0, nameW, RowHeight);
            HamOptionsUi.Fit(nameLabel, nameW, 11);
        }

        void RedrawRight(bool resetScroll) {
            float scrollY = rightContent ? rightContent.anchoredPosition.y : 0f;
            if (rightTitle) {
                rightTitle.text = T("줍지 않는 목록 ({0})", activeEntries.Count);
                HamOptionsUi.Fit(rightTitle, rightTitle.rectTransform.rect.width, 12);
            }
            if (clearAllBtn) clearAllBtn.interactable = activeEntries.Count > 0;

            ClearLines(rightLines, rightContent);
            float y = 0f;
            if (activeEntries.Count == 0) {
                rightLines.Add(new VirtualLine {
                    Y = 0, Height = 100,
                    Draw = row => DrawEmpty(row, T("등록된 항목이 없다\n왼쪽에서 골라 추가하거나\n가방 아이템 메뉴에서 넣는다"))
                });
                y = 100;
            } else {
                for (int i = 0; i < activeEntries.Count; i++) {
                    int index = i;
                    var entry = activeEntries[i];
                    rightLines.Add(new VirtualLine {
                        Y = y, Height = RowHeight,
                        Draw = row => DrawActiveRow(row, entry, index)
                    });
                    y += RowHeight;
                }
            }

            rightContent.sizeDelta = new Vector2(0, y);
            float maxScroll = Mathf.Max(0, y - rightViewport.rect.height);
            rightContent.anchoredPosition = new Vector2(0, resetScroll ? 0 : Mathf.Clamp(scrollY, 0, maxScroll));
            ShowLines(rightLines, rightViewport, rightContent);
        }

        void DrawActiveRow(RectTransform row, ActiveEntry entry, int index) {
            row.name = "ActiveRow_" + entry.RawEntry;
            float rowW = rightWidth - BarRoom;
            if (index % 2 == 1) {
                var bg = HamOptionsUi.Box(row, "Bg", Brown(.045f));
                bg.rectTransform.Stretch();
            }

            DrawIconWell(row, 4f, (RowHeight - 24) * .5f, entry.Kind, entry.RawId, null);

            float rmSize = 26f;
            float rmX = rowW - rmSize - 2f;
            var rmBg = HamOptionsUi.Box(row, "Remove", Brown(.08f));
            rmBg.rectTransform.At(rmX, (RowHeight - rmSize) * .5f, rmSize, rmSize);
            HamOptionsUi.Clickable(rmBg, () => RemoveActive(entry.RawEntry));
            var rmText = HamOptionsUi.Label(rmBg.transform, "×", 17, HamOptionsUi.Heading, TextAnchor.MiddleCenter);
            rmText.rectTransform.Stretch();

            Color pillBg, pillInk;
            if (entry.Kind == IgnoreKind.Category) { pillBg = CatTagBg; pillInk = ExcludedInk; }
            else if (entry.Kind == IgnoreKind.Gatherable) { pillBg = ObjTagBg; pillInk = ObjTagInk; }
            else if (entry.Kind == IgnoreKind.Item) { pillBg = ItemTagBg; pillInk = ItemTagInk; }
            else { pillBg = Brown(.10f); pillInk = HamOptionsUi.Dim; }

            var pillLabel = HamOptionsUi.Label(row, Ignore.KindLabel(entry.Kind), 11, pillInk, TextAnchor.MiddleCenter);
            float pillW = Mathf.Clamp(pillLabel.preferredWidth + 12, 42, 86);
            float pillX = rmX - pillW - 6f;
            var pillBox = HamOptionsUi.Box(row, "KindTag", pillBg);
            pillBox.rectTransform.At(pillX, (RowHeight - 20) * .5f, pillW, 20);
            pillLabel.transform.SetParent(pillBox.transform, false);
            pillLabel.rectTransform.Stretch(3, 0, 3, 0);
            HamOptionsUi.Fit(pillLabel, pillW - 6, 9);

            float nameX = 36f;
            float nameW = Mathf.Max(50f, pillX - nameX - 6f);
            var nameLabel = HamOptionsUi.Label(row, entry.Name, 14, HamOptionsUi.Ink);
            nameLabel.rectTransform.At(nameX, 0, nameW, RowHeight);
            HamOptionsUi.Fit(nameLabel, nameW, 11);
        }

        static void DrawIconWell(RectTransform parent, float x, float y, IgnoreKind kind, string rawId, Thing liveThing) {
            var well = HamOptionsUi.Box(parent, "IconWell", IconWell);
            well.rectTransform.At(x, y, 24, 24);
            Sprite sprite;
            Color tint;
            bool ok = liveThing != null
                ? Ignore.TryCardIcon(liveThing, out sprite, out tint)
                : Ignore.TryGetIcon(kind, rawId, out sprite, out tint);
            if (!ok || !sprite) return;
            var img = HamOptionsUi.Box(well.transform, "Icon", tint, sprite);
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.rectTransform.Stretch(2, 2, 2, 2);
        }

        static void DrawEmpty(RectTransform row, string message) {
            var label = HamOptionsUi.Label(row, message, 13, HamOptionsUi.Dim, TextAnchor.MiddleCenter, true);
            label.lineSpacing = 1.25f;
            label.rectTransform.Stretch(12, 8, 12, 8);
        }

        static Text Cell(Transform parent, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft) {
            var label = HamOptionsUi.Label(parent, text, size, color, anchor, true);
            label.verticalOverflow = VerticalWrapMode.Truncate;
            return label;
        }

        // ---- virtualized scrolling ----

        static ScrollRect VirtualScroll(RectTransform viewport, out RectTransform content) {
            viewport.gameObject.AddComponent<RectMask2D>();
            var catcher = viewport.gameObject.AddComponent<Image>();
            catcher.color = new Color(0, 0, 0, 0);
            content = HamOptionsUi.Node("Content", viewport);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(.5f, 1);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            var view = viewport.gameObject.AddComponent<ScrollRect>();
            view.content = content;
            view.viewport = viewport;
            view.horizontal = false;
            view.vertical = true;
            view.movementType = ScrollRect.MovementType.Clamped;
            view.scrollSensitivity = 36f;

            var track = HamOptionsUi.Box(viewport, "Bar", new Color(.5f, .45f, .38f, .18f));
            track.raycastTarget = true;
            var rect = track.rectTransform;
            rect.anchorMin = new Vector2(1, 0);
            rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(1, .5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(6, 0);
            var handle = HamOptionsUi.Box(track.transform, "Handle", new Color(HamOptionsUi.Dim.r, HamOptionsUi.Dim.g, HamOptionsUi.Dim.b, .9f));
            handle.raycastTarget = true;
            handle.rectTransform.Stretch();
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.handleRect = handle.rectTransform;
            bar.targetGraphic = handle;
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.navigation = new Navigation { mode = Navigation.Mode.None };
            view.verticalScrollbar = bar;
            view.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            return view;
        }

        static void ClearLines(List<VirtualLine> lines, Transform content) {
            lines.Clear();
            if (content) HamOptionsUi.Clear(content);
        }

        static void ShowLines(List<VirtualLine> lines, RectTransform viewport, RectTransform content) {
            if (!viewport || !content) return;
            float top = content.anchoredPosition.y - 72f;
            float bottom = top + viewport.rect.height + 144f;
            foreach (var line in lines) {
                bool want = line.Y + line.Height >= top && line.Y <= bottom;
                if (want == (bool)line.Built) continue;
                if (want) {
                    var row = HamOptionsUi.Node("Line", content);
                    row.anchorMin = new Vector2(0, 1);
                    row.anchorMax = new Vector2(1, 1);
                    row.pivot = new Vector2(0, 1);
                    row.anchoredPosition = new Vector2(0, -line.Y);
                    row.sizeDelta = new Vector2(-BarRoom, line.Height);
                    line.Built = row;
                    line.Draw(row);
                } else {
                    line.Built.gameObject.SetActive(false);
                    UnityEngine.Object.Destroy(line.Built.gameObject);
                    line.Built = null;
                }
            }
        }

        // ---- QA test entry ----

        internal static string Automate(string step) {
            var p = (step ?? "").Split('|');
            try {
                switch (p[0]) {
                    case "open": Show(p.Length > 1 ? p[1] : null); return State();
                    case "close": Hide(); return "closed";
                    case "state": return State();
                    case "expect": { string s = State(); return s.Contains(p[1]) ? "ok " + s : "ERROR expected " + p[1] + " in: " + s; }
                }
                if (!Instance) return "ERROR ignore window is not open";
                var w = Instance;
                switch (p[0]) {
                    case "tab": {
                        TabKind next;
                        switch (p[1].ToLowerInvariant()) {
                            case "bag": next = TabKind.Bag; break;
                            case "cat": case "category": next = TabKind.Category; break;
                            case "item": case "items": next = TabKind.Item; break;
                            case "obj": case "gather": case "gatherable": next = TabKind.Gatherable; break;
                            default: return "ERROR unknown tab " + p[1];
                        }
                        w.SetTab(next);
                        return State();
                    }
                    case "search": {
                        string q = p.Length > 1 ? p[1] : "";
                        w.committedQuery = q;
                        w.appliedQuery = q;
                        if (w.searchField) w.searchField.SetTextSafe(q);
                        w.UpdateSearchClear();
                        w.RedrawLeft(true);
                        return State();
                    }
                    case "expand": {
                        w.expandedCats.Add(p[1]);
                        w.RedrawLeft(false);
                        return State();
                    }
                    case "collapse": {
                        w.expandedCats.Remove(p[1]);
                        w.RedrawLeft(false);
                        return State();
                    }
                    case "expand-all": {
                        foreach (var e in w.catEntries) if (e.HasChildren) w.expandedCats.Add(e.RawId);
                        w.RedrawLeft(false);
                        return State();
                    }
                    case "collapse-all": {
                        w.expandedCats.Clear();
                        w.RedrawLeft(false);
                        return State();
                    }
                    case "toggle": {
                        string target = p[1];
                        var found = w.filteredLeft.Find(e => string.Equals(e.RawId, target, StringComparison.OrdinalIgnoreCase))
                            ?? w.filteredLeft.Find(e => string.Equals(e.Name, target, StringComparison.OrdinalIgnoreCase));
                        if (found == null) return "ERROR not found in current tab: " + target;
                        w.ToggleEntry(found);
                        return "toggled " + Ignore.Key(found.Kind, found.RawId) + " " + State();
                    }
                    case "toggle-cat-of": {
                        if (!EClass.sources.things.map.TryGetValue(p[1], out var thing) || thing.Category == null)
                            return "ERROR unknown thing/category: " + p[1];
                        var cat = p.Length > 2 && p[2] == "root" ? thing.Category.GetRoot() : thing.Category;
                        // Expand ancestors if folded so the category row is shown in the tree.
                        for (var anc = cat.parent; anc != null; anc = anc.parent)
                            if (!string.IsNullOrEmpty(anc.id)) w.expandedCats.Add(anc.id);
                        w.RedrawLeft(false);
                        var found = w.filteredLeft.Find(e => e.Kind == IgnoreKind.Category && string.Equals(e.RawId, cat.id, StringComparison.OrdinalIgnoreCase));
                        if (found == null) return "ERROR category not shown in tab: " + cat.id;
                        w.ToggleEntry(found);
                        return "toggled " + Ignore.Key(found.Kind, found.RawId) + " " + State();
                    }
                    case "toggle-weed": {
                        var weed = System.Linq.Enumerable.FirstOrDefault(EClass.sources.objs.rows, r => r.growth is GrowSystemWeed);
                        if (weed == null) return "ERROR no weed row";
                        string key = Ignore.ObjKey(weed);
                        var found = w.filteredLeft.Find(e => e.Kind == IgnoreKind.Gatherable && string.Equals(e.RawId, key, StringComparison.OrdinalIgnoreCase));
                        if (found == null) return "ERROR weed not shown in gatherable tab: " + key;
                        w.ToggleEntry(found);
                        return "toggled " + Ignore.Key(found.Kind, found.RawId) + " " + State();
                    }
                    case "remove": {
                        string target = p[1];
                        var found = w.activeEntries.Find(e => string.Equals(e.RawEntry, target, StringComparison.OrdinalIgnoreCase)
                            || string.Equals(e.RawId, target, StringComparison.OrdinalIgnoreCase));
                        if (found == null) return "ERROR not in active list: " + target;
                        w.RemoveActive(found.RawEntry);
                        return "removed " + found.RawEntry + " " + State();
                    }
                    case "clear": {
                        Ignore.Clear();
                        w.SyncExcluded(true);
                        w.RedrawAll(false, true);
                        return State();
                    }
                    case "clear-ask": {
                        if (!w.clearAllBtn || !w.clearAllBtn.interactable) return "ERROR clear button is disabled";
                        w.clearAllBtn.onClick.Invoke();
                        return "asked";
                    }
                    case "hit": return w.PointerReport();
                    case "ime-test": {
                        if (!w.searchField) return "ERROR no search field";
                        string result = w.searchField.TestSelectionAppendSafety();
                        w.committedQuery = w.searchField.text ?? "";
                        w.appliedQuery = w.committedQuery;
                        w.UpdateSearchClear();
                        w.RedrawLeft(true);
                        return result;
                    }
                }
                return "ERROR unknown ignore-ui step " + p[0];
            } catch (Exception e) {
                return "ERROR " + e.Message;
            }
        }

        static string State() {
            if (!Instance) return "open=False";
            var w = Instance;
            return "open=True tab=" + w.activeTab + " focus=" + (w.focusThingId ?? "")
                + " query=[" + w.appliedQuery + "] shown=" + w.filteredLeft.Count
                + " expanded=" + w.expandedCats.Count + " active=" + w.activeEntries.Count
                + " bag=" + w.bagEntries.Count + " cats=" + w.catEntries.Count
                + " items=" + w.itemEntries.Count + " objs=" + w.objEntries.Count;
        }

        string PointerReport() {
            var sys = EventSystem.current;
            if (!sys) return "ERROR no event system";
            var canvas = GetComponentInParent<Canvas>();
            if (canvas) canvas = canvas.rootCanvas;
            Camera cam = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            var corners = new Vector3[4];
            var hits = new List<RaycastResult>();
            int reached = 0, skipped = 0;
            var missed = new StringBuilder();
            foreach (var control in GetComponentsInChildren<Selectable>(false)) {
                if (!control.IsInteractable()) { skipped++; continue; }
                ((RectTransform)control.transform).GetWorldCorners(corners);
                Vector2 point = RectTransformUtility.WorldToScreenPoint(cam, (corners[0] + corners[2]) * .5f);
                var scroll = control.GetComponentInParent<ScrollRect>();
                if (scroll && scroll.viewport && !RectTransformUtility.RectangleContainsScreenPoint(scroll.viewport, point, cam)) { skipped++; continue; }
                hits.Clear();
                sys.RaycastAll(new PointerEventData(sys) { position = point }, hits);
                var top = hits.Count > 0 ? hits[0].gameObject : null;
                if (top && ExecuteEvents.GetEventHandler<IPointerDownHandler>(top) == control.gameObject) { reached++; continue; }
                missed.Append(control.name).Append(" under ").Append(top ? top.name : "nothing").Append("; ");
            }
            return missed.Length > 0 ? "ERROR a pointer does not reach: " + missed : "reached=" + reached + " skipped=" + skipped;
        }

        // Guarded InputField subclass that prevents Unity's stale-selection ArgumentOutOfRangeException
        // when Korean, Japanese or Chinese IME composes or commits over a text selection.
        sealed class ImeSafeInputField : InputField {
            internal int RawCaretPosition { get { return Mathf.Clamp(m_CaretPosition, 0, m_Text != null ? m_Text.Length : 0); } }

            internal void SetTextSafe(string value) {
                text = value ?? "";
                int len = m_Text != null ? m_Text.Length : 0;
                m_CaretPosition = Mathf.Clamp(m_CaretPosition, 0, len);
                m_CaretSelectPosition = Mathf.Clamp(m_CaretSelectPosition, 0, len);
            }

            void ClampCaretBounds() {
                int len = m_Text != null ? m_Text.Length : 0;
                if (m_CaretPosition < 0 || m_CaretPosition > len) m_CaretPosition = Mathf.Clamp(m_CaretPosition, 0, len);
                if (m_CaretSelectPosition < 0 || m_CaretSelectPosition > len) m_CaretSelectPosition = Mathf.Clamp(m_CaretSelectPosition, 0, len);
            }

            void CollapseSelectionSafely(bool notify) {
                if (m_Text == null) m_Text = "";
                int len = m_Text.Length;
                int a = Mathf.Clamp(m_CaretPosition, 0, len);
                int b = Mathf.Clamp(m_CaretSelectPosition, 0, len);
                if (a == b) { m_CaretPosition = a; m_CaretSelectPosition = a; return; }
                int start = Math.Min(a, b);
                int end = Math.Max(a, b);
                m_Text = m_Text.Substring(0, start) + m_Text.Substring(end);
                m_CaretPosition = start;
                m_CaretSelectPosition = start;
                UpdateLabel();
                if (notify && onValueChanged != null) onValueChanged.Invoke(m_Text);
            }

            void PrepareForIme() {
                ClampCaretBounds();
                if (isFocused && !readOnly && !string.IsNullOrEmpty(Input.compositionString) && m_CaretPosition != m_CaretSelectPosition)
                    CollapseSelectionSafely(true);
            }

            public override void OnUpdateSelected(BaseEventData eventData) {
                PrepareForIme();
                base.OnUpdateSelected(eventData);
            }

            protected override void LateUpdate() {
                PrepareForIme();
                base.LateUpdate();
            }

            protected override void Append(char input) {
                if (char.IsSurrogate(input) || readOnly) return;
                ClampCaretBounds();
                if (m_CaretPosition != m_CaretSelectPosition) CollapseSelectionSafely(false);
                int beforeLen = m_Text != null ? m_Text.Length : 0;
                int beforeCaret = m_CaretPosition;
                base.Append(input);
                int afterLen = m_Text != null ? m_Text.Length : 0;
                if (afterLen > beforeLen && !string.IsNullOrEmpty(Input.compositionString)) {
                    int expected = Mathf.Clamp(beforeCaret + (afterLen - beforeLen), 0, afterLen);
                    m_CaretPosition = expected;
                    m_CaretSelectPosition = expected;
                    UpdateLabel();
                }
            }

            internal string TestSelectionAppendSafety() {
                string prev = m_Text ?? "";
                SetTextWithoutNotify("abcd");
                m_CaretPosition = 0;
                m_CaretSelectPosition = 4;
                m_Text = "ab";
                Append('x');
                bool ok = m_Text == "x" && m_CaretPosition == 1 && m_CaretSelectPosition == 1;
                string report = ok ? "ok text=" + m_Text : "ERROR text=" + m_Text + " caret=" + m_CaretPosition + "," + m_CaretSelectPosition;
                SetTextWithoutNotify(prev);
                m_CaretPosition = prev.Length;
                m_CaretSelectPosition = prev.Length;
                UpdateLabel();
                return report;
            }
        }
    }
}
