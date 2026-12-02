using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Erth.EditorTools {
    /// <summary>
    /// 빈 템플릿으로 만든 프로젝트도 바로 ▶ Play 되도록 구성한다.
    /// 에디터가 열릴 때 빠진 단계만 자동으로 채우고, 메뉴 erth → Setup Project 로 다시 돌릴 수 있다.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup {
        private static readonly ISetupStep[] Steps = {
            new RenderPipelineStep(),
            new MainSceneStep(),
            new CameraStep(),
            new FlowScenesStep(),
            new BuildSettingsStep(),
            new AssetBakeStep(),
        };

        static ProjectSetup() {
            EditorApplication.delayCall += AutoRun;
        }

        public static bool IsConfigured() {
            return Steps.All(s => s.IsDone());
        }

        [MenuItem("erth/Setup Project")]
        public static void Run() {
            foreach (var step in Steps) {
                if (step.IsDone()) {
                    continue;
                }
                step.Apply();
                Debug.Log("[erth] 셋업 완료: " + step.Name);
            }
            AssetDatabase.SaveAssets();
            UseStartSceneForPlay();
        }

        // ---------- 씬 열기 ----------
        [MenuItem("erth/씬 열기/1. 타이틀", false, 10)]
        public static void OpenTitle() {
            Open(SetupPaths.TitleScene);
        }

        [MenuItem("erth/씬 열기/2. 캐릭터 만들기", false, 11)]
        public static void OpenCharacter() {
            Open(SetupPaths.CharacterScene);
        }

        [MenuItem("erth/씬 열기/3. 플레이", false, 12)]
        public static void OpenMainScene() {
            Open(SetupPaths.MainScene);
        }

        private static void Open(string path) {
            if (SceneManager.GetActiveScene().path == path) {
                return;
            }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) {
                EditorSceneManager.OpenScene(path);
            }
        }

        // ---------- ▶ 시작 위치 ----------
        private const string PlayFromTitleKey = "Erth.PlayFromTitle";
        private const string FromTitleMenu = "erth/▶ 타이틀부터 시작";
        private const string FromHereMenu = "erth/▶ 지금 연 씬부터 시작 (개발용)";

        /// <summary>true = ▶ 하면 타이틀부터 (실제 게임 흐름), false = 지금 연 씬에서 바로 (고치던 화면만 빨리 확인).</summary>
        public static bool PlayFromTitle {
            get => EditorPrefs.GetBool(PlayFromTitleKey, true);
            set {
                EditorPrefs.SetBool(PlayFromTitleKey, value);
                UseStartSceneForPlay();
            }
        }

        [MenuItem(FromTitleMenu, false, 20)]
        private static void ChooseFromTitle() {
            PlayFromTitle = true;
        }

        [MenuItem(FromTitleMenu, true)]
        private static bool CheckFromTitle() {
            Menu.SetChecked(FromTitleMenu, PlayFromTitle);
            return true;
        }

        [MenuItem(FromHereMenu, false, 21)]
        private static void ChooseFromHere() {
            PlayFromTitle = false;
        }

        [MenuItem(FromHereMenu, true)]
        private static bool CheckFromHere() {
            Menu.SetChecked(FromHereMenu, !PlayFromTitle);
            return true;
        }

        private static void AutoRun() {
            UseStartSceneForPlay();
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode || IsConfigured()) {
                return;
            }
            Run();
            OpenMainSceneIfIdle();
        }

        /// <summary>
        /// ▶ 시작 씬을 정한다: 기본은 어떤 씬(Untitled 포함)을 열어 두어도 타이틀부터 (빈 씬에서 Play 해 "화면이 안 보여요"를 막음).
        /// 개발용으로 고르면 지금 연 씬에서 바로 시작 (플레이 씬을 바로 열면 새 이야기로 곧장 시작).
        /// </summary>
        public static void UseStartSceneForPlay() {
            if (!PlayFromTitle) {
                EditorSceneManager.playModeStartScene = null;
                return;
            }
            var start = AssetDatabase.LoadAssetAtPath<SceneAsset>(SetupPaths.TitleScene) ?? AssetDatabase.LoadAssetAtPath<SceneAsset>(SetupPaths.MainScene);
            if (start != null && EditorSceneManager.playModeStartScene != start) {
                EditorSceneManager.playModeStartScene = start;
            }
        }

        // 저장 안 된 작업이 없는 빈(Untitled) 씬일 때만 플레이 씬으로 바꿔 연다.
        private static void OpenMainSceneIfIdle() {
            var active = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(active.path) && !active.isDirty) {
                EditorSceneManager.OpenScene(SetupPaths.MainScene);
            }
        }
    }
}
