using System;
using HamShared;
using UnityEngine;
using UnityEngine.UI;
using static HamShared.HamText;
using Ui = HamShared.HamOptionsUi;

namespace HamRuins {
    internal sealed class RuinsWindow : ELayer {
        static Ruin plan = new Ruin();
        readonly Image[] tiles = new Image[Ruin.Size];
        readonly Text[] symbols = new Text[Ruin.Size];
        readonly Text[] rows = new Text[Ruin.Side], columns = new Text[Ruin.Side];
        readonly Text[] tools = new Text[4];
        readonly Button[] materials = new Button[4];
        Button scan, solo, copy, paste, finish, swap, extend;
        RectTransform panel;
        Text heading, instructions, feedback;
        Piece selected = Piece.Wall;
        bool showOriginal;

        internal static void Show() {
            var core = EClass.core;
            var ui = EClass.ui;
            if (!core || !core.IsGameStarted || EClass.game == null || EClass.game.isLoading || EClass.pc == null
                || !ui || ui.layers.Count != 0 || ui.contextMenu.isActive || ui.IsDragging || LayerDrama.Instance) return;
            Ui.Load();
            var go = new GameObject("HamRuinsWindow", typeof(RectTransform));
            go.SetActive(false);
            go.layer = ui.gameObject.layer;
            var layer = go.AddComponent<RuinsWindow>();
            layer.option = new Option { canClose = true };
            layer.onKill = new UnityEngine.Events.UnityEvent();
            ui.AddLayer(layer);
        }

        public override void OnAfterAddLayer() {
            base.OnAfterAddLayer();
            HamLog.Guard("build ruins", BuildBoard);
        }

        Text Label(string words, int x, int y, int w, int h, int size, bool wrap = false) {
            var text = Ui.Label(panel, words, size, Ui.Heading, TextAnchor.MiddleLeft, wrap);
            text.rectTransform.At(x, y, w, h);
            return text;
        }

        Button Key(string words, int x, int y, int width, Action action) {
            var button = Ui.PaperButton(panel, words, action, out var label);
            ((RectTransform)button.transform).At(x, y, width, 40);
            Ui.Fit(label, width - 14, 12);
            return button;
        }

        void BuildBoard() {
            var root = (RectTransform)transform;
            var shade = Ui.Box(root, "Shade", new Color(0, 0, 0, .52f));
            shade.raycastTarget = true;
            shade.rectTransform.Stretch();
            panel = Ui.Node("Board", root);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(.5f, .5f);
            panel.sizeDelta = new Vector2(900, 570);
            panel.localScale = Vector3.one * Mathf.Min(1, root.rect.width / 920, root.rect.height / 590);
            Ui.Paper(panel);
            Label("Ham Ruins", 24, 16, 190, 40, 24).fontStyle = FontStyle.Bold;
            Key("X", 826, 16, 50, () => Close());
            heading = Label("", 492, 16, 324, 40, 20);
            instructions = Label("", 492, 64, 384, 132, 16, true);
            feedback = Label("", 492, 456, 384, 90, 16, true);

            for (int i = 0; i < Ruin.Side; i++) {
                rows[i] = Label("", 18, 100 + i * 46, 32, 44, 18);
                columns[i] = Label("", 54 + i * 46, 64, 44, 32, 18);
                rows[i].alignment = columns[i].alignment = TextAnchor.MiddleCenter;
            }
            for (int i = 0; i < Ruin.Size; i++) {
                int index = i;
                var tile = tiles[i] = Ui.Box(panel, "Tile", Color.white);
                tile.rectTransform.At(54 + i % 9 * 46, 100 + i / 9 * 46, 44, 44);
                var symbol = symbols[i] = Ui.Label(tile.transform, "", 18, Color.white, TextAnchor.MiddleCenter);
                symbol.rectTransform.Stretch();
                symbol.fontStyle = FontStyle.Bold;
                var hit = Ui.Box(tile.transform, "Hit", Color.clear);
                hit.rectTransform.Stretch();
                Ui.Clickable(hit, () => {
                    if (plan.Place(index, selected)) Draw();
                });
            }
            var names = new[] { "", T("벽"), T("바닥"), T("설치물") };
            for (int i = 1; i <= 3; i++) {
                Piece piece = (Piece)i;
                int x = 492 + (i - 1) * 130;
                materials[i] = Key(Symbol(piece) + "  " + names[i], x, 206, 124, () => { selected = piece; Draw(); });
                tools[i] = Label("", x, 248, 124, 32, 18);
                tools[i].alignment = TextAnchor.MiddleCenter;
            }
            scan = Key(T("내 거점 읽기"), 492, 300, 188, Capture);
            solo = Key(T("혼자 복원하기"), 688, 300, 188, () => {
                if (plan.Begin()) Draw();
            });
            copy = Key(T("설계 복사"), 492, 352, 188, () => {
                GUIUtility.systemCopyBuffer = plan.Code();
                Draw(T("설계 코드를 복사했다."));
            });
            paste = Key(T("친구 코드 붙여넣기"), 688, 352, 188, () => {
                var candidate = Ruin.Import(GUIUtility.systemCopyBuffer);
                if (candidate == null) Draw(T("설계 코드가 올바르지 않다."));
                else { plan = candidate; Draw(); }
            });
            finish = Key(T("복원 완료"), 492, 300, 384, () => {
                if (plan.Finish()) { showOriginal = false; Draw(); }
                else Draw(T("남은 재료를 모두 사용하자."));
            });
            swap = Key(T("원본과 번갈아 보기"), 492, 300, 384, () => { showOriginal = !showOriginal; Draw(); });
            extend = Key(T("복원한 설계 확장"), 492, 352, 384, () => { plan.Extend(); Draw(); });
            Key(T("새 설계"), 492, 404, 384, () => { plan = new Ruin(); Draw(); });
            Draw();
        }

        void Capture() {
            var captured = Footprint.Read();
            if (captured == null) { Draw(T("거점이나 텐트에서만 읽을 수 있다.")); return; }
            plan = captured;
            Draw();
        }

        static string Symbol(Piece piece) {
            return piece == Piece.Wall ? "W" : piece == Piece.Floor ? "F" : piece == Piece.Fixture ? "O" : ".";
        }

        void Draw(string note = "") {
            bool design = plan.Mode == Phase.Design, repair = plan.Mode == Phase.Repair;
            bool compare = plan.Mode == Phase.Compare;
            heading.text = design ? T("설계") : repair ? T("복원")
                : (showOriginal ? T("원본") : T("복원 결과")) + "   " + plan.Correct + " / " + plan.Lost;
            instructions.text = design ? T("재료를 고르고 칸을 눌러 놓거나 회수한다. 거점에서는 내 주변 9×9칸을 읽을 수 있다. {0}칸 이상 채워서 친구에게 보내자.", Ruin.Minimum)
                : repair ? T("?에 재료를 놓거나 다시 눌러 회수한다. 위와 왼쪽 숫자는 선택한 재료가 각 열과 행에 더 필요한 수다. 음수면 너무 많다. 빈칸도 섞여 있다.")
                : T("빨간 !는 원본과 다른 칸이다. 복원한 모습을 확장해 친구에게 다시 보내자.");
            feedback.text = note;
            scan.gameObject.SetActive(design);
            solo.gameObject.SetActive(design);
            copy.gameObject.SetActive(design);
            paste.gameObject.SetActive(design);
            finish.gameObject.SetActive(repair);
            swap.gameObject.SetActive(compare);
            extend.gameObject.SetActive(compare);
            solo.interactable = copy.interactable = plan.CanShare;
            for (int n = 1; n <= 3; n++) {
                materials[n].interactable = !compare;
                var piece = (Piece)n;
                string stock = repair ? plan.Remaining(piece).ToString() : Symbol(piece);
                tools[n].text = compare ? "" : selected == piece ? "[ " + stock + " ]" : stock;
            }
            for (int i = 0; i < Ruin.Side; i++) {
                rows[i].text = repair ? plan.Clue(selected, i, false).ToString() : "";
                columns[i].text = repair ? plan.Clue(selected, i, true).ToString() : "";
            }
            for (int i = 0; i < Ruin.Size; i++) {
                bool wrong = compare && plan.Tile(i) != plan.Original(i);
                var piece = compare && showOriginal ? plan.Original(i) : plan.Tile(i);
                bool broken = repair && plan.Damaged(i);
                symbols[i].text = broken && piece == Piece.Empty ? "?" : Symbol(piece) + (wrong ? "!" : broken ? "*" : "");
                tiles[i].color = wrong ? new Color(.66f, .16f, .12f)
                    : piece == Piece.Wall ? new Color(.28f, .34f, .42f)
                    : piece == Piece.Floor ? new Color(.53f, .34f, .17f)
                    : piece == Piece.Fixture ? new Color(.10f, .42f, .35f)
                    : broken ? new Color(.56f, .28f, .35f) : new Color(.18f, .16f, .15f);
            }
        }
    }
}
