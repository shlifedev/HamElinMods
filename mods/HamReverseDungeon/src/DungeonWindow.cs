using System;
using HamShared;
using UnityEngine;
using UnityEngine.UI;

namespace HamReverseDungeon {
    internal sealed class DungeonWindow : ELayer {
        readonly Text[] tiles = new Text[Dungeon.Exit + 1];
        readonly Image[] ground = new Image[Dungeon.Exit + 1];
        Dungeon board;
        Text stats, status, objective;
        Button share, start;
        RectTransform panel, palette;
        bool editing;
        char brush = 'X';
        int target;

        internal static void Open() {
            var ui = EClass.ui;
            if (!EClass.core || !EClass.core.IsGameStarted || EClass.game == null || EClass.game.isLoading || EClass.pc == null
                || !ui || ui.layers.Count > 0 || ui.contextMenu.isActive || ui.IsDragging || LayerDrama.Instance) return;
            HamOptionsUi.Load();
            var go = new GameObject("HamReverseDungeon", typeof(RectTransform));
            go.SetActive(false);
            go.layer = ui.gameObject.layer;
            var layer = go.AddComponent<DungeonWindow>();
            layer.option = new Option();
            layer.onKill = new UnityEngine.Events.UnityEvent();
            ui.AddLayer(layer);
        }

        public override void OnAfterAddLayer() {
            base.OnAfterAddLayer();
            HamLog.Guard("build dungeon", Build);
        }

        Text Line(int x, int y, int width, int height, string value, int size = 16) {
            var label = HamOptionsUi.Label(panel, value, size, HamOptionsUi.Ink, TextAnchor.MiddleLeft, true);
            label.rectTransform.At(x, y, width, height);
            return label;
        }

        Button Control(RectTransform parent, string text, int x, int y, int width, Action click) {
            var button = HamOptionsUi.PaperButton(parent, text, click, out var label);
            ((RectTransform)button.transform).At(x, y, width, 34);
            HamOptionsUi.Fit(label, width - 16, 12);
            return button;
        }

        void Build() {
            var root = (RectTransform)transform;
            var shade = HamOptionsUi.Box(root, "Shade", new Color(0, 0, 0, .4f));
            shade.raycastTarget = true;
            shade.rectTransform.Stretch();
            panel = HamOptionsUi.Node("Dungeon", root);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(.5f, .5f);
            panel.sizeDelta = new Vector2(736, 490);
            float scale = Mathf.Min(1f, Mathf.Min(root.rect.width / 756, root.rect.height / 510));
            if (scale > 0) panel.localScale = new Vector3(scale, scale, 1f);
            HamOptionsUi.Paper(panel);
            Line(26, 12, 360, 36, HamText.T("역던전"), 22).fontStyle = FontStyle.Bold;
            for (int i = 0; i < tiles.Length; i++) {
                int index = i;
                var image = ground[i] = HamOptionsUi.Box(panel, "Cell" + i, Color.white);
                image.rectTransform.At(26 + i % Dungeon.Size * 47, 54 + i / Dungeon.Size * 47, 44, 44);
                image.raycastTarget = true;
                var hit = image.gameObject.AddComponent<Button>();
                hit.targetGraphic = image;
                hit.navigation = new Navigation { mode = Navigation.Mode.None };
                hit.onClick.AddListener(() => HamLog.Guard("dungeon click", () => Click(index)));
                var tile = tiles[i] = HamOptionsUi.Label(image.transform, "", 20, Color.white, TextAnchor.MiddleCenter);
                tile.rectTransform.Stretch();
            }
            stats = Line(422, 10, 288, 44, "");
            objective = Line(422, 56, 288, 62, "", 15);
            palette = HamOptionsUi.Node("Tools", panel).At(422, 122, 288, 114);
            string[] tools = { HamText.T("지우기"), HamText.T("벽"), HamText.T("열쇠"),
                HamText.T("문"), HamText.T("함정"), HamText.T("보물") };
            for (int i = 0; i < tools.Length; i++) {
                char tool = Dungeon.Tools[i];
                Control(palette, tool + "  " + tools[i], i % 2 * 147, i / 2 * 38, 141, () => {
                    brush = tool;
                    Refresh("");
                });
            }
            start = Control(panel, HamText.T("도전 시작"), 422, 244, 288, () => {
                board.Restart();
                editing = false;
                Refresh("");
            });
            Control(panel, HamText.T("내 던전 편집"), 422, 282, 288, Edit);
            Control(panel, HamText.T("친구 코드 붙여넣기"), 422, 320, 288, Paste);
            share = Control(panel, HamText.T("완주한 던전 복사"), 422, 358, 288, () => {
                GUIUtility.systemCopyBuffer = board.Share();
                Refresh(HamText.T("코드를 복사했다."));
            });
            Control(panel, HamText.T("닫기"), 422, 396, 288, () => Close());
            status = Line(26, 433, 684, 42, "", 15);
            Edit();
        }

        void Edit() {
            editing = true;
            target = 0;
            var saved = Dungeon.Create(Plugin.Design.Value);
            board = saved ?? Dungeon.Create(Dungeon.FirstMap);
            Refresh(saved != null ? "" : HamText.T("저장된 배치를 읽지 못해 기본 던전을 열었다."));
        }

        void Paste() {
            var challenge = Dungeon.Read(GUIUtility.systemCopyBuffer);
            if (challenge == null) { Refresh(HamText.T("유효한 던전 코드가 아니다.")); return; }
            target = challenge.Moves;
            challenge.Restart();
            board = challenge;
            editing = false;
            Refresh("");
        }

        void Click(int i) {
            if (editing) {
                if (board.Paint(i, brush)) Plugin.Design.Value = board.Layout;
            } else if (!board.Move(i)) return;
            Refresh("");
        }

        void Refresh(string note) {
            palette.gameObject.SetActive(editing);
            start.interactable = board.CanStart;
            share.interactable = board.Won;
            stats.text = editing ? HamText.T("배치 도구 {0}", brush) : "HP " + board.Hearts + "    T " + board.Remaining
                + "    K " + (board.Key ? "+" : "-") + "    " + board.Moves + "/" + Dungeon.Limit;
            objective.text = editing ? HamText.T("도구와 칸을 눌러 배치한다. 보물을 하나 이상 놓고 직접 완주하면 공유할 수 있다.")
                : HamText.T("옆 칸으로 이동해 T를 모두 모은 뒤 G에 도착한다.");
            // The tool grid and the play instructions occupy the same space.
            if (!editing) {
                objective.rectTransform.At(422, 56, 288, 174);
                objective.text += "\n\n" + HamText.T("K로 문(D)을 연다. 함정(!)에 들어갈 때마다 HP가 1 줄어든다.")
                    + (target > 0 ? "\n\n" + HamText.T("친구 기록 {0}턴", target) : "");
            } else objective.rectTransform.At(422, 56, 288, 62);
            status.text = note.Length > 0 ? note : board.Won ? HamText.T("{0}턴에 완주했다!", board.Moves)
                : board.Lost ? HamText.T("도전 실패. 다시 시작할 수 있다.") : "";
            for (int i = 0; i < tiles.Length; i++) {
                char c = i == board.Position ? 'R' : i == Dungeon.Exit ? 'G' : board.Tile(i);
                tiles[i].text = c == '.' ? "" : c.ToString();
                ground[i].color = c == 'R' ? new Color(.15f,.38f,.64f) : c == 'G' ? new Color(.13f,.45f,.28f)
                    : c == 'X' ? new Color(.22f,.20f,.19f) : c == '!' ? new Color(.68f,.20f,.12f)
                    : c == 'T' ? new Color(.61f,.39f,.06f) : c == 'K' || c == 'D' ? new Color(.47f,.25f,.56f)
                    : new Color(.72f,.65f,.54f);
            }
        }
    }
}
