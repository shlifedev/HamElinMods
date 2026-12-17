using System;
using HamShared;
using UnityEngine;
using UnityEngine.UI;

namespace HamRescue {
    internal sealed class RescueWindow : ELayer {
        readonly Text[] tiles = new Text[Rescue.Cells];
        readonly Image[] ground = new Image[Rescue.Cells];
        Rescue board;
        Text stats, status, progress;
        Button restart, share;
        RectTransform panel;

        internal static void Open() {
            var ui = EClass.ui;
            if (!EClass.core || !EClass.core.IsGameStarted || EClass.game == null || EClass.game.isLoading || EClass.pc == null
                || !ui || ui.layers.Count > 0 || ui.contextMenu.isActive || ui.IsDragging || LayerDrama.Instance) return;
            HamOptionsUi.Load();
            var go = new GameObject("HamRescue", typeof(RectTransform));
            go.SetActive(false);
            go.layer = ui.gameObject.layer;
            var layer = go.AddComponent<RescueWindow>();
            layer.option = new Option();
            layer.onKill = new UnityEngine.Events.UnityEvent();
            ui.AddLayer(layer);
        }

        public override void OnAfterAddLayer() {
            base.OnAfterAddLayer();
            HamLog.Guard("build rescue", Build);
        }

        Text Line(int x, int y, int width, int height, string value, int size = 16) {
            var label = HamOptionsUi.Label(panel, value, size, HamOptionsUi.Ink, TextAnchor.MiddleLeft, true);
            label.rectTransform.At(x, y, width, height);
            return label;
        }

        Button Control(string text, int y, Action click) {
            var button = HamOptionsUi.PaperButton(panel, text, click, out var label);
            ((RectTransform)button.transform).At(376, y, 286, 34);
            HamOptionsUi.Fit(label, 264, 12);
            return button;
        }

        void Build() {
            var root = (RectTransform)transform;
            var shade = HamOptionsUi.Box(root, "Shade", new Color(0, 0, 0, .4f));
            shade.raycastTarget = true;
            shade.rectTransform.Stretch();
            panel = HamOptionsUi.Node("Rescue", root);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(.5f, .5f);
            panel.sizeDelta = new Vector2(690, 464);
            float scale = Mathf.Min(1f, Mathf.Min(root.rect.width / 710, root.rect.height / 484));
            if (scale > 0) panel.localScale = new Vector3(scale, scale, 1f);
            HamOptionsUi.Paper(panel);
            Line(26, 12, 320, 36, HamText.T("구조 요청"), 22).fontStyle = FontStyle.Bold;
            for (int i = 0; i < tiles.Length; i++) {
                int index = i;
                var image = ground[i] = HamOptionsUi.Box(panel, "Cell" + i, Color.white);
                image.rectTransform.At(26 + i % Rescue.Size * 47, 56 + i / Rescue.Size * 47, 44, 44);
                image.raycastTarget = true;
                var hit = image.gameObject.AddComponent<Button>();
                hit.targetGraphic = image;
                hit.navigation = new Navigation { mode = Navigation.Mode.None };
                hit.onClick.AddListener(() => HamLog.Guard("move", () => {
                    if (board != null && board.Move(index)) Refresh("");
                }));
                var tile = tiles[i] = HamOptionsUi.Label(image.transform, "", 20, Color.white, TextAnchor.MiddleCenter);
                tile.rectTransform.Stretch();
            }
            stats = Line(376, 14, 286, 52, "");
            progress = Line(376, 68, 286, 48, "");
            Line(376, 116, 286, 56, HamText.T("옆 칸을 눌러 R을 V로 보낸 뒤 G로 탈출한다."), 15);
            Line(376, 171, 286, 34, HamText.T("길 1   불(F) 3   적(!) 4   X 통행 불가"), 14);
            Control(HamText.T("현재 상황 복사"), 211, Capture);
            Control(HamText.T("요청 또는 결과 붙여넣기"), 250, Paste);
            restart = Control(HamText.T("다시 시작"), 289, () => { board.Restart(); Refresh(""); });
            share = Control(HamText.T("구조 결과 복사"), 328, () => Copy(board.Result));
            Control(HamText.T("닫기"), 367, () => Close());
            status = Line(26, 406, 636, 40, "", 15);
            board = Rescue.Read(Plugin.Request.Value) ?? Plugin.Capture();
            Refresh(HamText.T("요청을 복사해 친구에게 보내거나 받은 코드를 붙여넣는다."));
        }

        void Capture() {
            var current = Plugin.Capture();
            if (current == null) { Refresh(HamText.T("일반 지도에서 연결된 빈칸 두 곳을 확보한다.")); return; }
            if (Plugin.Request.Value != current.Code) {
                Plugin.Request.Value = current.Code;
                Plugin.Best.Value = "";
            }
            board = current;
            Copy(current.Code);
        }

        void Copy(string code) {
            GUIUtility.systemCopyBuffer = code;
            Refresh(HamText.T("코드를 복사했다."));
        }

        void Paste() {
            string code = GUIUtility.systemCopyBuffer;
            var request = Rescue.Read(code);
            if (request != null) {
                board = request;
                Refresh("");
                return;
            }
            var own = Rescue.Read(Plugin.Request.Value);
            int score = own == null ? -1 : own.Verify(code);
            if (score < 0) { Refresh(HamText.T("코드가 잘못됐거나 마지막 요청의 결과가 아니다.")); return; }
            int previous = own.Verify(Plugin.Best.Value);
            if (previous < 0 || score < previous) Plugin.Best.Value = code;
            board = own;
            Refresh(HamText.T("구조 성공! {0}턴", score));
        }

        void Refresh(string note) {
            status.text = note;
            restart.interactable = board != null;
            share.interactable = board != null && board.Won;
            int best = board != null && board.Code == Plugin.Request.Value ? board.Verify(Plugin.Best.Value) : -1;
            stats.text = board == null ? "" : HamText.T("HP {0}%   {1}/{2}턴", board.Health, board.Turns, board.Limit)
                + (best < 0 ? "" : "\n" + HamText.T("최단 기록 {0}턴", best));
            progress.text = board == null ? "" : board.Won ? HamText.T("구조 성공! {0}턴", board.Turns)
                : board.Lost ? HamText.T("시간 초과") : board.Escort ? "R + V  >  G" : "R  >  V  >  G";
            for (int i = 0; i < tiles.Length; i++) {
                char c = board == null ? ' ' : i == board.Position ? 'R' : i == board.Exit ? 'G'
                    : i == Rescue.Victim && !board.Escort ? 'V' : board.Field[i];
                tiles[i].text = c == '.' ? "" : c.ToString();
                ground[i].color = c == 'R' ? new Color(.15f,.38f,.64f) : c == 'G' ? new Color(.13f,.45f,.28f)
                    : c == 'V' ? new Color(.60f,.22f,.44f) : c == 'X' ? new Color(.22f,.20f,.19f)
                    : c == '!' || c == 'F' ? new Color(.66f,.27f,.10f) : new Color(.72f,.65f,.54f);
            }
        }
    }
}
