using System.Linq;
using HamShared;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Ui = HamShared.HamOptionsUi;

namespace HamMerchant {
    // A paused, read-only game layer. Both columns use only the local visit record.
    internal sealed class NotebookWindow : ELayer {
        Notebook book;
        Visit selected;
        RectTransform shops, offers;
        ScrollRect shopView, offerView;
        float left, right;
        string query = "";

        internal static void Show(Notebook notes) {
            Ui.Load();
            var go = new GameObject("HamMerchantWindow", typeof(RectTransform));
            go.SetActive(false);
            go.layer = EClass.ui.gameObject.layer;
            var layer = go.AddComponent<NotebookWindow>();
            layer.book = notes;
            layer.option = new Option();
            layer.onKill = new UnityEngine.Events.UnityEvent();
            EClass.ui.AddLayer(layer);
        }

        public override void OnAfterAddLayer() {
            base.OnAfterAddLayer();
            HamLog.Guard("build notebook", Build);
        }

        void Update() {
            if (!Plugin.Current(book)) Close();
        }

        static Text Label(Transform parent, string text, float x, float y, float width, int size, Color color,
            TextAnchor align = TextAnchor.MiddleLeft) {
            var label = Ui.Label(parent, text, size, color, align);
            label.rectTransform.At(x, y, width, size + 8);
            Ui.Fit(label, width, 11);
            return label;
        }

        void Build() {
            var root = (RectTransform)transform;
            float width = Mathf.Clamp(root.rect.width - 40, 640, 940);
            float height = Mathf.Clamp(root.rect.height - 90, 340, 640);
            var shade = Ui.Box(root, "Shade", new Color(0, 0, 0, .3f));
            shade.raycastTarget = true;
            shade.rectTransform.Stretch();
            var panel = Ui.Node("Notebook", root);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(.5f, .5f);
            panel.sizeDelta = new Vector2(width, height);
            Ui.Paper(panel);
            Label(panel, HamText.T("상인 수첩"), 24, 17, 202, 20, Ui.Heading);
            var close = Ui.PaperButton(panel, "×", Close, out _);
            ((RectTransform)close.transform).At(width - 58, 16, 36, 30);
            SearchBox(panel, width);
            Label(panel, HamText.T("마지막 방문 당시의 기록이다. 현재 재고와 가격은 다를 수 있다."), 24, 51, width - 48, 14, Ui.Dim);

            float side = Mathf.Floor(width * .33f);
            Ui.Frame(panel, "Shops").rectTransform.At(20, 82, side, height - 102);
            Ui.Frame(panel, "Offers").rectTransform.At(side + 30, 82, width - side - 50, height - 102);
            shopView = Ui.Scroll(Ui.Node("Merchants", panel).At(28, 90, side - 16, height - 118), out shops, 3);
            offerView = Ui.Scroll(Ui.Node("Stock", panel).At(side + 38, 90, width - side - 66, height - 118), out offers, 2);
            left = side - 16 - Ui.BarRoom;
            right = width - side - 66 - Ui.BarRoom;
            DrawVisits();
        }

        void SearchBox(RectTransform panel, float width) {
            var box = Ui.Box(panel, "Search", new Color(.38f, .22f, .10f, .12f));
            box.raycastTarget = true;
            box.rectTransform.At(236, 16, width - 308, 30);
            var text = Ui.Label(box.transform, "", 15, Ui.Ink);
            text.rectTransform.Stretch(8, 2, 8, 2);
            var hint = Ui.Label(box.transform, HamText.T("마을, 상인, 상품 검색"), 14, Ui.Dim);
            hint.rectTransform.Stretch(8, 2, 8, 2);
            var field = box.gameObject.AddComponent<NotebookSearch>();
            field.textComponent = text;
            field.placeholder = hint;
            field.targetGraphic = box;
            field.lineType = InputField.LineType.SingleLine;
            field.onValueChanged.AddListener(value => HamLog.Guard("merchant search", () => {
                query = value.Trim();
                DrawVisits();
                shopView.StopMovement();
                shops.anchoredPosition = Vector2.zero;
            }));
            field.onEndEdit.AddListener(_ => {
                var system = EventSystem.current;
                if (system && !system.alreadySelecting && system.currentSelectedGameObject == field.gameObject)
                    system.SetSelectedGameObject(null);
            });
        }

        void DrawVisits() {
            Ui.Clear(shops);
            Ui.Clear(offers);
            offerView.StopMovement();
            offers.anchoredPosition = Vector2.zero;
            var matches = book.Search(query).ToList();
            if (!matches.Contains(selected)) selected = matches.FirstOrDefault();
            if (selected == null) {
                var message = book.Visits.Count == 0 ? HamText.T("상인과 거래 창을 열면 이곳에 기록된다.") : HamText.T("검색 결과가 없다.");
                var note = Ui.Label(Ui.Fixed(offers, "Empty", 70), message, 16, Ui.Ink, TextAnchor.MiddleCenter, wrap: true);
                note.rectTransform.Stretch(8, 0, 8, 0);
                return;
            }
            foreach (var visit in matches) {
                var row = Ui.Fixed(shops, "Merchant", 53);
                var hit = Ui.Box(row, "Select", Ui.Tint);
                hit.rectTransform.Stretch();
                Ui.Clickable(hit, () => { selected = visit; DrawVisits(); }, visit == selected);
                Label(row, visit.Zone + " · " + visit.Merchant, 7, 3, left - 14, 16, Ui.Heading);
                Label(row, visit.Role, 7, 26, left - 14, 13, Ui.Ink);
            }
            Label(Ui.Fixed(offers, "Visited", 30), HamText.T("마지막 방문 {0}", selected.Date), 6, 1, right - 12, 16, Ui.Heading);
            if (selected.Offers.Count == 0) {
                Label(Ui.Fixed(offers, "SoldOut", 30), HamText.T("판매 상품이 없었다."), 6, 1, right - 12, 15, Ui.Ink);
                return;
            }
            var header = Ui.Fixed(offers, "Header", 27);
            Label(header, HamText.T("상품"), 6, 1, right - 194, 14, Ui.Dim);
            Label(header, HamText.T("수량"), right - 187, 1, 64, 14, Ui.Dim, TextAnchor.MiddleRight);
            Label(header, HamText.T("단가 ({0})", selected.Currency), right - 118, 1, 112, 14, Ui.Dim, TextAnchor.MiddleRight);
            int i = 0;
            foreach (var item in selected.Find(query)) {
                var row = Ui.Fixed(offers, "Offer", 28);
                if (i++ % 2 == 0) Ui.Box(row, "Stripe", new Color(.38f, .22f, .10f, .06f)).rectTransform.Stretch();
                Label(row, item.Name, 6, 2, right - 194, 15, Ui.Ink);
                Label(row, item.Count.ToString("N0"), right - 187, 2, 64, 15, Ui.Ink, TextAnchor.MiddleRight);
                Label(row, item.Price > 0 ? item.Price.ToString("N0") : "—", right - 118, 2, 112, 15, Ui.Heading, TextAnchor.MiddleRight);
            }
        }
    }
}
