using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Erth.Domain.Model;
using Erth.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Erth.EditorTools {
    /// <summary>
    /// 플레이 씬을 실제로 실행해 창을 하나씩 열어 보며 칸 값을 읽는다. 씬에 저장된 값과 비교해 보고서를 만들거나(감사),
    /// 다른 값을 씬에 굽는다(맞추기). 실행이 끝나면 편집 화면으로 돌아와 씬에 적용한다.
    /// 상태는 SessionState 에 두어 플레이 시작 때 도메인이 다시 읽혀도 이어진다.
    /// </summary>
    [InitializeOnLoad]
    public static class PlayLayoutProbe {
        private const string ModeKey = "erth.probe.mode";   // "" | audit | bake
        private const string SceneKey = "erth.probe.scene";
        private const string PlayKey = "erth.probe.play";
        private const string ScenePathKey = "erth.probe.scenePath";
        private const string ReportKey = "erth.probe.report";
        private const string BatchKey = "erth.probe.batch";
        private const int BootTimeoutFrames = 900, SettleFrames = 4;

        public const string PlayScenePath = "Assets/Scenes/Play.unity";
        private const string AuditMenu = "erth/실제 플레이와 다른 UI 값 보고서 (플레이 씬)";
        private const string BakeMenu = "erth/UI 값을 실제 플레이 값으로 맞추기 (플레이 씬)";

        private static IEnumerator running;

        static PlayLayoutProbe() {
            if (string.IsNullOrEmpty(SessionState.GetString(ModeKey, ""))) {
                return;
            }
            EditorApplication.playModeStateChanged += OnPlayMode;
            if (EditorApplication.isPlayingOrWillChangePlaymode) {
                SkipIntro();   // 플레이를 시작하며 도메인이 다시 읽힌 직후 — 게임 Start 보다 먼저
            }
        }

        // ---------- 메뉴 · 배치 실행 ----------
        [MenuItem(AuditMenu, false, 38)]
        private static void AuditFromMenu() {
            Begin("audit");
        }

        [MenuItem(BakeMenu, false, 39)]
        private static void BakeFromMenu() {
            if (!EditorUtility.DisplayDialog("erth", "플레이 씬을 한 번 실행해 창 값을 읽고, 씬 값이 다른 곳을 실제 플레이 값으로 바꿔 저장합니다.\n(펼쳐 둔 창의 자리와 켜짐 · 꺼짐은 그대로, 되돌리려면 Ctrl+Z)\n\nGame 창 비율은 16:9 로 두세요.", "맞추기", "취소")) {
                return;
            }
            Begin("bake");
        }

        [MenuItem(AuditMenu, true)]
        [MenuItem(BakeMenu, true)]
        private static bool CanBegin() {
            return !Application.isPlaying;
        }

        /// <summary>배치 모드: Unity -batchmode -executeMethod Erth.EditorTools.PlayLayoutProbe.RunBatchAudit (끝나면 스스로 종료). 결과는 환경변수 ERTH_PROBE_OUT 폴더에 쓴다.</summary>
        public static void RunBatchAudit() {
            SessionState.SetBool(BatchKey, true);
            Begin("audit");
        }

        /// <summary>배치 모드: 위와 같이 읽은 뒤 다른 값을 씬에 구워 저장한다 (검증용 임시 복사본에서만).</summary>
        public static void RunBatchBake() {
            SessionState.SetBool(BatchKey, true);
            Begin("bake");
        }

        private static void Begin(string mode) {
            if (EditorApplication.isPlayingOrWillChangePlaymode) {
                return;
            }
            if (!SessionState.GetBool(BatchKey, false) && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) {
                return;
            }
            var scene = EditorSceneManager.OpenScene(PlayScenePath, OpenSceneMode.Single);
            var before = UiLayoutSnapshot.Capture(CanvasRoots(scene));
            SessionState.SetString(ModeKey, mode);
            SessionState.SetString(ScenePathKey, scene.path);
            SessionState.SetString(SceneKey, JsonUtility.ToJson(before));
            SessionState.SetString(PlayKey, "");
            EditorApplication.isPlaying = true;
        }

        private static IEnumerable<Transform> CanvasRoots(Scene scene) {
            foreach (var root in scene.GetRootGameObjects()) {
                foreach (var canvas in root.GetComponentsInChildren<Canvas>(true)) {
                    if (canvas.isRootCanvas) {
                        yield return canvas.transform;
                    }
                }
            }
        }

        // ---------- 플레이 중 ----------
        private static void SkipIntro() {
            GameSession.RequestNew("probe", Look.Default);   // 인트로 대화 없이 바로 시작
            GameSession.FinishPrologue();
        }

        private static void OnPlayMode(PlayModeStateChange change) {
            if (change == PlayModeStateChange.EnteredPlayMode) {
                SkipIntro();
                running = Run();
                EditorApplication.update += Tick;
            } else if (change == PlayModeStateChange.EnteredEditMode) {
                Finish();
            }
        }

        private static void Tick() {
            if (running == null) {
                return;
            }
            try {
                if (!running.MoveNext()) {
                    running = null;
                    EditorApplication.update -= Tick;
                    EditorApplication.isPlaying = false;
                }
            } catch (Exception e) {
                Debug.LogError("[erth] UI 값 읽기 실패: " + e);
                running = null;
                EditorApplication.update -= Tick;
                EditorApplication.isPlaying = false;
            }
        }

        private static IEnumerator Frames(int n) {
            for (int i = 0; i < n; i++) {
                yield return null;
            }
        }

        private sealed class Step {
            public string name;
            public Action open;
            public Func<IEnumerable<Transform>> roots;
        }

        private static IEnumerator Run() {
            GameViewSize.Set(1280, 720);   // 반응형 칸은 기준 해상도(640×360)와 같은 16:9 에서 읽는다
            yield return Frames(10);
            for (int i = 0; i < BootTimeoutFrames && (Game.I == null || !Game.I.Running); i++) {
                yield return null;
            }
            if (Game.I == null || !Game.I.Running) {
                Debug.LogError("[erth] 게임이 시작되지 않았습니다 (플레이 씬 확인).");
                yield break;
            }
            yield return Frames(30);
            var scene = SceneManager.GetActiveScene();
            var play = UiLayoutSnapshot.Capture(CanvasRoots(scene));
            var report = new StringBuilder();
            var g = Game.I;
            var o = g.Overlays;
            foreach (var step in Steps(g, o)) {
                try {
                    step.open();
                } catch (Exception e) {
                    report.AppendLine($"[열기 실패] {step.name}: {e.GetType().Name} {e.Message}");
                }
                yield return Frames(SettleFrames);
                var part = UiLayoutSnapshot.Capture(step.roots().Where(t => t != null));
                Overwrite(play, part);
                o.HideAll();
                if (g.Dialogue.IsOpen) {
                    Call(g.Dialogue, "Finish");
                }
                yield return Frames(2);
            }
            SessionState.SetString(PlayKey, JsonUtility.ToJson(play));
            SessionState.SetString(ReportKey, report.ToString());
        }

        // 열어 본 창 안쪽 값으로 부팅 때 값을 바꾼다
        private static void Overwrite(UiLayoutSnapshot all, UiLayoutSnapshot part) {
            foreach (var e in part.rects) {
                int at = all.rects.FindIndex(x => x.path == e.path);
                if (at >= 0) {
                    all.rects[at] = e;
                } else {
                    all.rects.Add(e);
                }
            }
        }

        private static object Call(object target, string method, params object[] args) {
            var m = target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (m == null) {
                throw new MissingMethodException(target.GetType().Name, method);
            }
            return m.Invoke(target, args);
        }

        private static object Field(object target, string name) {
            return target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetValue(target);
        }

        private static List<Step> Steps(Game g, Overlays o) {
            var steps = new List<Step> {
                new Step { name = "일시정지", open = () => Call(o, "OpenPause"), roots = () => new[] { o.pause.transform } },
                new Step { name = "설정", open = () => { Call(o, "OpenPause"); Call(o, "OpenSettings", o.pause); }, roots = () => new[] { o.settings.transform } },
                new Step { name = "조작·마법 도감", open = () => { Call(o, "OpenPause"); Call(o, "OpenCodex", o.pause); }, roots = () => new[] { o.codex.transform } },
                new Step { name = "이야기책", open = () => Call(o, "OpenBook"), roots = () => new[] { o.canvas.transform.Find(StoryBookScreen.PanelName) } },
                new Step { name = "기록 창", open = () => o.TryOpenRecord(), roots = () => RecordRoots(o) },
                new Step { name = "끝 창", open = () => o.ShowChapterClear(false), roots = () => new[] { o.clear.transform } },
                new Step { name = "잠자기", open = () => o.ShowSleep(true, () => { }), roots = () => new[] { o.sleep.transform } },
                new Step { name = "하루 정산", open = () => o.ShowDaySummary(1, new DayTally(0, 0, 0), 1, 1, "-", "-", "-", "-"), roots = () => new[] { o.summary.transform } },
                new Step { name = "큰 목표", open = () => o.ShowBigGoal(), roots = () => new[] { o.bigGoal.transform } },
                new Step { name = "상점", open = () => g.LifeScreen.OpenShop(), roots = () => new[] { g.LifeScreen.root.transform } },
                new Step { name = "요리", open = () => { g.LifeScreen.Close(); g.LifeScreen.OpenKitchen(); }, roots = () => new[] { g.LifeScreen.root.transform } },
                new Step { name = "수집 도감", open = () => { g.LifeScreen.Close(); g.LifeScreen.OpenBook(); }, roots = () => new[] { g.LifeScreen.root.transform } },
                new Step { name = "도리 상점", open = () => { g.LifeScreen.Close(); g.LifeScreen.OpenDori(); }, roots = () => new[] { g.LifeScreen.root.transform } },
                new Step { name = "재봉", open = () => { g.LifeScreen.Close(); g.Wardrobe.OpenTailor(); }, roots = () => new[] { g.Wardrobe.root.transform } },
                new Step { name = "대화창", open = () => { g.Wardrobe.Close(); g.Dialogue.Show(new List<DialogueLine> { new DialogueLine("probe", "안녕") }); }, roots = () => new[] { ((GameObject)Field(g.Dialogue, "root")).transform } },
                new Step { name = "건설 막대", open = () => { Call(g.Dialogue, "Finish"); g.Hud.ShowBuildBar(true); }, roots = () => BuildBarRoots() },
                new Step { name = "알림·경고", open = () => { g.Hud.ShowBuildBar(false); g.Hud.Toast("probe", ToastKind.Warn); }, roots = () => new[] { g.Hud.canvas.transform } },
                new Step { name = "HUD 날짜 창 열기", open = () => g.Hud.ArrangePanels(true), roots = () => new[] { g.Hud.canvas.transform } }
            };
            return steps;
        }

        private static IEnumerable<Transform> BuildBarRoots() {
            return UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(c => c.isRootCanvas && c.name == "BuildBar Canvas").Select(c => c.transform);
        }

        private static IEnumerable<Transform> RecordRoots(Overlays o) {
            return o.canvas.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Record") && t.parent == o.canvas.transform);
        }

        // ---------- 끝난 뒤 (편집 화면) ----------
        private static void Finish() {
            string mode = SessionState.GetString(ModeKey, "");
            if (string.IsNullOrEmpty(mode)) {
                return;
            }
            EditorApplication.playModeStateChanged -= OnPlayMode;
            string playJson = SessionState.GetString(PlayKey, "");
            string sceneJson = SessionState.GetString(SceneKey, "");
            string note = SessionState.GetString(ReportKey, "");
            bool isBatch = SessionState.GetBool(BatchKey, false);
            SessionState.SetString(ModeKey, "");
            SessionState.SetString(PlayKey, "");
            SessionState.SetString(SceneKey, "");
            SessionState.SetBool(BatchKey, false);
            if (playJson.Length == 0) {
                Debug.LogError("[erth] 플레이 값을 읽지 못했습니다. " + note);
                if (isBatch) {
                    EditorApplication.Exit(1);
                }
                return;
            }
            var sceneSnap = JsonUtility.FromJson<UiLayoutSnapshot>(sceneJson);
            var playSnap = JsonUtility.FromJson<UiLayoutSnapshot>(playJson);
            var scene = SceneManager.GetActiveScene();
            var spread = UiLayoutBake.SpreadRoots(scene);
            var changes = UiLayoutBake.Compare(sceneSnap, playSnap, spread);
            var canvasChanges = UiLayoutBake.CompareCanvases(sceneSnap, playSnap);
            var text = BuildReport(sceneSnap, playSnap, changes, canvasChanges, spread, note);
            if (isBatch) {
                string dir = Environment.GetEnvironmentVariable("ERTH_PROBE_OUT");
                File.WriteAllText(Path.Combine(string.IsNullOrEmpty(dir) ? "." : dir, mode + "-report.txt"), text, new UTF8Encoding(false));
            }
            if (mode == "bake") {
                var bakedCanvases = playSnap.canvases.Where(c => sceneSnap.canvases.Exists(s => s.path == c.path)).ToList();   // 씬에 있는 캔버스만 (실행 때 만든 것은 구울 수 없다)
                if (!bakedCanvases.All(c => UiLayoutBake.IsBakeSize(c.rectSize))) {
                    Debug.LogError("[erth] Game 창 비율이 16:9 가 아니라 반응형 칸 값을 구울 수 없어 멈췄습니다 (Game 창을 16:9 로 두고 다시).\n"
                        + string.Join("\n", bakedCanvases.Where(c => !UiLayoutBake.IsBakeSize(c.rectSize)).Select(c => c.path + " " + c.rectSize.x + "×" + c.rectSize.y)));
                    if (isBatch) {
                        EditorApplication.Exit(2);
                    }
                    return;
                }
                var applied = UiLayoutBake.Apply(scene, changes);
                var appliedCanvas = UiLayoutBake.ApplyCanvases(scene, canvasChanges);
                if (applied.Count + appliedCanvas.Count > 0) {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
                if (isBatch) {
                    EditorApplication.Exit(0);
                }
                Debug.Log($"[erth] 실제 플레이 값으로 칸 {applied.Count}곳 · 캔버스 {appliedCanvas.Count}곳을 맞춰 저장했습니다.\n"
                    + string.Join("\n", appliedCanvas.Select(c => c.ToString())) + "\n" + string.Join("\n", applied.Select(c => c.ToString())));
            } else if (isBatch) {
                EditorApplication.Exit(0);
            } else {
                Debug.Log(text);
            }
        }

        private static string BuildReport(UiLayoutSnapshot scene, UiLayoutSnapshot play, List<UiLayoutBake.Change> changes, List<UiLayoutBake.CanvasChange> canvasChanges, ISet<string> spread, string note) {
            var sb = new StringBuilder();
            sb.AppendLine("== 캔버스 ==");
            foreach (var c in scene.canvases) {
                var p = play.canvases.Find(x => x.path == c.path);
                sb.AppendLine($"{c.path}\n    씬  {c.Describe()}\n    플레이  {(p != null ? p.Describe() : "(없음)")}");
            }
            sb.AppendLine($"\n== 캔버스 설정이 다른 곳 {canvasChanges.Count}곳 ==");
            canvasChanges.ForEach(c => sb.AppendLine(c.ToString()));
            sb.AppendLine($"\n== 값이 다른 칸 {changes.Count}곳 (펼침 자리 {spread.Count}곳 제외) ==");
            foreach (var c in changes) {
                sb.AppendLine(c.ToString());
            }
            var onlyPlay = play.MissingRoots(scene);
            sb.AppendLine($"\n== 플레이에서만 생기는 덩어리 {onlyPlay.Count}개 (씬에 없음, 딸린 칸 수) ==");
            onlyPlay.ForEach(p => sb.AppendLine($"{p.path}  ({p.count})"));
            var onlyScene = scene.PathsMissingIn(play);
            sb.AppendLine($"\n== 씬에만 있고 플레이에서 사라진 칸 {onlyScene.Count}곳 ==");
            onlyScene.ForEach(p => sb.AppendLine(p));
            if (note.Length > 0) {
                sb.AppendLine("\n== 메모 ==\n" + note);
            }
            return sb.ToString();
        }
    }
}
