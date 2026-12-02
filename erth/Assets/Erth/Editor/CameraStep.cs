using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Erth.EditorTools {
    /// <summary>Main 씬에 카메라를 넣는다 (GameBootstrap과 같은 설정). 실행 중에는 GameBootstrap이 이 카메라를 그대로 쓴다.</summary>
    public sealed class CameraStep : ISetupStep {
        private const string CameraYamlTag = "--- !u!20 &";

        public string Name => "Main 씬에 카메라 추가";

        public bool IsDone() {
            return File.Exists(SetupPaths.MainScene) && File.ReadAllText(SetupPaths.MainScene).Contains(CameraYamlTag);
        }

        public void Apply() {
            var scene = SceneManager.GetSceneByPath(SetupPaths.MainScene);
            bool openedHere = !scene.isLoaded;
            if (openedHere) {
                scene = EditorSceneManager.OpenScene(SetupPaths.MainScene, OpenSceneMode.Additive);
            }
            if (!scene.GetRootGameObjects().Any(go => go.GetComponentInChildren<Camera>(true) != null)) {
                var cam = GameBootstrap.CreateCamera();
                SceneManager.MoveGameObjectToScene(cam.gameObject, scene);
            }
            EditorSceneManager.SaveScene(scene);
            if (openedHere) {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
