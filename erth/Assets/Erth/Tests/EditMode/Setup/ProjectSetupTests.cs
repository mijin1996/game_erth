using System.Linq;
using NUnit.Framework;
using Erth.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Erth.Tests.Setup {
    /// <summary>
    /// 프로젝트 셋업(URP 2D · Main 씬 · 빌드 설정)이 "실행 가능한 상태"를 만드는지 확인한다.
    /// 셋업은 멱등이어야 하므로 이미 구성된 프로젝트에서 돌려도 안전하다.
    /// </summary>
    public class ProjectSetupTests {
        [Test]
        public void RenderPipelineStep_AssignsUrpAssetWith2DRenderer() {
            // Arrange
            var step = new RenderPipelineStep();
            // Act
            step.Apply();
            // Assert
            Assert.IsInstanceOf<UniversalRenderPipelineAsset>(GraphicsSettings.defaultRenderPipeline);
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Renderer2DData>(SetupPaths.Renderer2D));
            Assert.IsTrue(step.IsDone());
        }

        [Test]
        public void MainSceneStep_CreatesSceneWithGameBootstrap() {
            // Arrange
            var step = new MainSceneStep();
            // Act
            step.Apply();
            // Assert
            Assert.IsTrue(step.IsDone());
            Assert.IsTrue(SceneHasBootstrap(SetupPaths.MainScene));
        }

        [Test]
        public void CameraStep_AddsOneCameraToMainScene() {
            // Arrange
            new MainSceneStep().Apply();
            var step = new CameraStep();
            // Act
            step.Apply();
            step.Apply();
            // Assert
            Assert.IsTrue(step.IsDone());
            Assert.AreEqual(1, CountInScene<UnityEngine.Camera>(SetupPaths.MainScene));
        }

        [Test]
        public void BuildSettingsStep_타이틀_캐릭터_프롤로그_플레이_순서로_켠다() {
            // Given
            new MainSceneStep().Apply();
            var step = new BuildSettingsStep();
            // When
            step.Apply();
            // Then
            var scenes = EditorBuildSettings.scenes;
            Assert.AreEqual(SetupPaths.TitleScene, scenes[0].path);
            Assert.AreEqual(SetupPaths.CharacterScene, scenes[1].path);
            Assert.AreEqual(SetupPaths.PrologueScene, scenes[2].path);
            Assert.AreEqual(SetupPaths.MainScene, scenes[3].path);
            Assert.IsTrue(scenes.Take(4).All(s => s.enabled));
            Assert.IsTrue(step.IsDone());
        }

        [Test]
        public void Run_Twice_DoesNotDuplicateAssetsOrScenes() {
            // Act
            ProjectSetup.Run();
            ProjectSetup.Run();
            // Assert
            Assert.AreEqual(1, EditorBuildSettings.scenes.Count(s => s.path == SetupPaths.MainScene));
            Assert.AreEqual(1, AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset", new[] { SetupPaths.SettingsFolder }).Length);
            Assert.IsTrue(ProjectSetup.IsConfigured());
        }

        [Test]
        public void UseStartSceneForPlay_기본은_타이틀부터_개발용은_지금_씬부터() {
            bool before = ProjectSetup.PlayFromTitle;
            try {
                // Given
                new MainSceneStep().Apply();
                string expected = System.IO.File.Exists(SetupPaths.TitleScene) ? SetupPaths.TitleScene : SetupPaths.MainScene;
                // When
                ProjectSetup.PlayFromTitle = true;
                // Then
                Assert.AreEqual(expected, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
                // When
                ProjectSetup.PlayFromTitle = false;
                // Then
                Assert.IsNull(EditorSceneManager.playModeStartScene);
            } finally {
                ProjectSetup.PlayFromTitle = before;
            }
        }

        private static bool SceneHasBootstrap(string path) {
            return CountInScene<GameBootstrap>(path) > 0;
        }

        private static int CountInScene<T>(string path) where T : UnityEngine.Component {
            var scene = SceneManager.GetSceneByPath(path);
            bool openedHere = !scene.isLoaded;
            if (openedHere) {
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            }
            try {
                return scene.GetRootGameObjects().Sum(go => go.GetComponentsInChildren<T>(true).Length);
            } finally {
                if (openedHere) {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }
    }
}
