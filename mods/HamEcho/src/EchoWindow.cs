using System;
using HamShared;
using UnityEngine;
using UnityEngine.UI;
using static HamShared.HamText;
using Ui = HamShared.HamOptionsUi;

namespace HamEcho {
    internal sealed class EchoWindow : ELayer {
        // A puzzle can be resumed after closing the window, even across save changes.
        static Puzzle puzzle = new Puzzle(0);
        readonly Image[] tiles = new Image[81];
        readonly Text[] markers = new Text[81], actors = new Text[81];
        RectTransform panel;
        Text progress, route, feedback;
        Button record, copy;

        internal static void Show() {
            var core = EClass.core;
            var ui = EClass.ui;
            if (!core || !core.IsGameStarted || EClass.game == null || EClass.game.isLoading || EClass.pc == null
                || !ui || ui.layers.Count != 0 || ui.contextMenu.isActive || ui.IsDragging || LayerDrama.Instance) return;
            Ui.Load();
            var go = new GameObject("HamEchoWindow", typeof(RectTransform));
            go.SetActive(false);
            go.layer = ui.gameObject.layer;
            var layer = go.AddComponent<EchoWindow>();
            layer.option = new Option { canClose = true };
            layer.onKill = new UnityEngine.Events.UnityEvent();
            ui.AddLayer(layer);
        }

        public override void OnAfterAddLayer() {
            base.OnAfterAddLayer();
            HamLog.Guard("build puzzle", BuildBoard);
        }

        Text Label(string words, int x, int y, int w, int h, int size, bool wrap = false) {
            var text = Ui.Label(panel, words, size, Ui.Heading, TextAnchor.MiddleLeft, wrap);
            text.rectTransform.At(x, y, w, h);
            return text;
        }

        Button Key(string words, int x, int y, int width, Action action) {
            var button = Ui.PaperButton(panel, words, action, out var label);
            ((RectTransform)button.transform).At(x, y, width, 38);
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
            panel.sizeDelta = new Vector2(880, 570);
            panel.localScale = Vector3.one * Mathf.Min(1, root.rect.width / 900, root.rect.height / 590);
            Ui.Paper(panel);

            Label("Ham Echo", 24, 16, 190, 38, 24).fontStyle = FontStyle.Bold;
            for (int i = 0; i < Puzzle.Count; i++) {
                int room = i;
                Key((i + 1).ToString(), 256 + 54 * i, 16, 50, () => {
                    if (puzzle.Room != room) puzzle = new Puzzle(room);
                    Draw();
                });
            }
            Key("X", 806, 16, 50, () => Close());
            for (int i = 0; i < tiles.Length; i++) {
                int index = i;
                var tile = tiles[i] = Ui.Box(panel, "Tile", Color.white);
                tile.rectTransform.At(24 + i % 9 * 49, 64 + i / 9 * 49, 47, 47);
                var actor = actors[i] = Ui.Label(tile.transform, "", 18, Color.white, TextAnchor.MiddleCenter);
                actor.rectTransform.Stretch(0, 12, 0, 0);
                actor.fontStyle = FontStyle.Bold;
                var mark = markers[i] = Ui.Label(tile.transform, "", 15, Color.white, TextAnchor.MiddleCenter);
                mark.rectTransform.At(0, 26, 47, 20);
                var hit = Ui.Box(tile.transform, "Hit", Color.clear);
                hit.rectTransform.Stretch();
                Ui.Clickable(hit, () => SelectTile(index));
            }
            progress = Label("", 484, 64, 372, 70, 17, true);
            Label(T("P가 있는 칸을 누르면 대기, 옆 칸을 누르면 이동한다. 발판(a)에 가서 잔상을 남기면 다음 시도에 잔상이 이동을 반복해 문(A)을 연다. 모든 발판을 누른 채 X에 도착하자."),
                484, 148, 372, 132, 16, true);
            route = Label("", 24, 510, 442, 42, 17);
            Key(T("한 턴 취소"), 484, 298, 182, () => { puzzle.Undo(); Draw(); });
            Key(T("현재 경로 지우기"), 674, 298, 182, () => { puzzle.Rewind(); Draw(); });
            record = Key(T("잔상 남기기"), 484, 346, 182, () => { puzzle.Record(); Draw(); });
            Key(T("방 초기화"), 674, 346, 182, () => { puzzle = new Puzzle(puzzle.Room); Draw(); });
            copy = Key(T("잔상 복사"), 484, 412, 182, () => {
                GUIUtility.systemCopyBuffer = puzzle.Code();
                Draw(T("잔상 코드를 복사했다."));
            });
            Key(T("잔상 붙여넣기"), 674, 412, 182, () => {
                var candidate = puzzle.Import(GUIUtility.systemCopyBuffer);
                if (candidate != null) puzzle = candidate;
                Draw(candidate == null ? T("이 방에서 쓸 수 없는 코드다.") : T("잔상을 불러왔다."));
            });
            feedback = Label("", 484, 460, 372, 84, 17, true);
            Draw();
        }

        void SelectTile(int index) {
            int delta = index - puzzle.Player;
            char move = delta == 0 ? '.' : delta == -1 ? 'L' : delta == 1 ? 'R' : delta == -9 ? 'U' : delta == 9 ? 'D' : '?';
            if (!puzzle.Step(move)) return;
            if (puzzle.Won) {
                var best = Plugin.Best[puzzle.Room];
                best.Value = puzzle.ImprovedBest(best.Value);
            }
            Draw();
        }

        void Draw(string note = "") {
            for (int i = 0; i < tiles.Length; i++) {
                char tile = puzzle.Tiles[i];
                bool open = tile >= 'A' && tile <= 'C' && puzzle.Open(tile);
                bool plate = tile >= 'a' && tile <= 'c';
                string ids = i == puzzle.Player ? "P" : "";
                for (int n = 0; n < puzzle.Echoes; n++)
                    if (puzzle.Ghost(n) == i) ids += (n + 1).ToString();
                actors[i].text = ids;
                actors[i].fontSize = ids.Length > 3 ? 15 : 18;
                markers[i].text = tile == '.' || tile == '#' ? "" : tile + (open ? "+" : "");
                tiles[i].color = tile == '#' ? new Color(.13f, .12f, .12f)
                    : i == puzzle.Player ? new Color(.15f, .32f, .62f)
                    : ids.Length > 0 || open ? new Color(.07f, .42f, .38f)
                    : tile == 'X' || plate ? new Color(.55f, .36f, .08f)
                    : tile >= 'A' && tile <= 'C' ? new Color(.58f, .20f, .15f)
                    : new Color(.35f, .33f, .31f);
            }
            int best = Plugin.Best[puzzle.Room].Value;
            progress.text = T("방 {0}   턴 {1}/{2}   잔상 {3}/{4}", puzzle.Room + 1, puzzle.Path.Length, Puzzle.Limit, puzzle.Echoes, Puzzle.Slots)
                + "\n" + T("총 턴 {0}   최고 기록 {1}", puzzle.Score, best > 0 ? best.ToString() : "-");
            route.fontSize = 17;
            route.text = puzzle.Path;
            Ui.Fit(route, 442, 12);
            record.interactable = puzzle.CanRecord;
            copy.interactable = puzzle.Echoes > 0;
            feedback.text = note.Length > 0 ? note : puzzle.Won ? T("성공! 다른 방 번호를 눌러 도전하자.")
                : puzzle.Path.Length == Puzzle.Limit ? T("턴을 모두 썼다. 경로를 지우거나 취소하자.") : "";
        }
    }
}
