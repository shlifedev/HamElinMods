using System;
using BepInEx;
using HamShared;
using HarmonyLib;
using UnityEngine;

namespace HamBlueprint {
    [BepInPlugin(Id, "Ham Blueprint", BuildInfo.ModVersion)]
    public sealed class Plugin : BaseUnityPlugin {
        const string Id = "ham.elin.blueprint";
        static Courtyard run;
        static Game world;
        static Zone zone;
        static int x, z;
        static float start;
        static readonly int[] tiles = new int[25];

        void Awake() {
            HamHooks.Patch(new Harmony(Id), typeof(UIContextMenuManager), "Create", typeof(Plugin), postfix: nameof(SystemMenu));
            HamMod.Ready();
        }

        static bool Ready() => EClass.core && EClass.core.IsGameStarted && EClass.game != null && !EClass.game.isLoading
            && EClass.pc != null && EClass._map != null && EClass._zone != null;

        static void SystemMenu(string menuName, UIContextMenu __result) {
            if (menuName != HamMenu.SystemMenu || !__result) return;
            HamLog.Guard("blueprint menu", () => {
                var ham = HamMenu.In(__result);
                ham.AddButton(HamText.T("건축 도전"), () => HamLog.Guard("blueprint", () => {
                    HamMenu.CloseAll(ham);
                    if (!Ready()) return;
                    var current = run;
                    var game = EClass.game;
                    Dialog.YesNo(current == null ? HamText.T("현재 위치 중심 5×5에 한 재질로 벽 15개를 세운다. 180초, 최대 17회. 시작할까?\n# 벽 자리 / O 완성 / X 철거 / . 빈칸")
                        : HamText.T("도전을 그만둘까? 지은 벽은 남는다."), () => HamLog.Guard("blueprint choice", () => {
                            if (!Ready() || !ReferenceEquals(game, EClass.game) || current != run) return;
                            if (current != null) Stop();
                            else Begin();
                        }));
                }));
            });
        }

        static void Begin() {
            x = EClass.pc.pos.x;
            z = EClass.pc.pos.z;
            var b = EClass._map.bounds;
            if (!EClass._zone.IsPCFaction || EClass._zone.IsRegion || x - 2 < b.x || z - 2 < b.z || x + 2 > b.maxX || z + 2 > b.maxZ
                || !EmptyPlot()) {
                Dialog.Ok(HamText.T("내 거점에서 블록이 없는 5×5 구역의 중앙에 선다."));
                return;
            }
            world = EClass.game;
            zone = EClass._zone;
            run = new Courtyard();
            start = Time.realtimeSinceStartup;
        }

        static bool EmptyPlot() {
            for (int i = 0; i < 25; i++) if (CellAt(i).HasBlock) return false;
            return true;
        }

        static Cell CellAt(int i) => EClass._map.cells[x + i % 5 - 2, z + i / 5 - 2];

        static void Stop() {
            run = null;
            world = null;
            zone = null;
        }

        void Update() {
            if (run == null) return;
            if (!Ready() || !ReferenceEquals(EClass.game, world)) { Stop(); return; }
            if (!ReferenceEquals(EClass._zone, zone)) { Stop(); Msg.SayRaw(HamText.T("구역을 떠나 도전이 끝났다.")); return; }
            for (int i = 0; i < 25; i++) {
                var cell = CellAt(i);
                tiles[i] = !cell.HasBlock ? 0 : cell.sourceBlock.tileType.IsWall ? cell._blockMat + 1 : -1;
            }
            float elapsed = Time.realtimeSinceStartup - start;
            var result = run.Check(tiles, elapsed);
            if (result == Courtyard.Result.Building) return;
            int used = run.Used;
            Stop();
            Msg.SayRaw(result == Courtyard.Result.Complete ? HamText.T("완성! {0}초 / {1}회", (int)elapsed, used)
                : result == Courtyard.Result.Timeout ? HamText.T("시간 초과")
                : result == Courtyard.Result.Mixed ? HamText.T("벽 재질이 다르다.")
                : HamText.T("남은 재료로 완성할 수 없다."));
        }

        void OnGUI() {
            if (run == null || !Ready() || !ReferenceEquals(EClass.game, world)) return;
            float left = Screen.width - 158;
            int seconds = Math.Max(0, (int)Math.Ceiling(Courtyard.Seconds + start - Time.realtimeSinceStartup));
            UnityEngine.GUI.Box(new Rect(left, 88, 146, 158), "");
            UnityEngine.GUI.Label(new Rect(left + 8, 94, 138, 22), $"{seconds}s   {run.Used}/{Courtyard.Limit}   {run.Correct}/15");
            for (int i = 0; i < 25; i++) {
                int col = i % 5, row = i / 5;
                bool here = x + col - 2 == EClass.pc.pos.x && z + row - 2 == EClass.pc.pos.z;
                string mark = run.Mark(i).ToString();
                UnityEngine.GUI.Label(new Rect(left + 12 + col * 25, 118 + row * 24, 25, 22), here ? "[" + mark + "]" : mark);
            }
        }
    }
}
