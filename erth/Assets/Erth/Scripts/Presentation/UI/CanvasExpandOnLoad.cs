using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>
    /// 씬에 미리 구워 둔 캔버스도 좁은 창 · 세로 창 · 4:3 에서 잘리지 않게 한다.
    /// 기준 해상도는 그대로 두고 맞춤 방식만 Expand 로 바꾼다 (코드로 만드는 캔버스는 UiKit.Configure 가 이미 같은 값).
    /// </summary>
    public static class CanvasExpandOnLoad {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Start() {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            ExpandAll();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) {
            ExpandAll();
        }

        public static void ExpandAll() {
            foreach (var scaler in Object.FindObjectsByType<CanvasScaler>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
                Expand(scaler);
            }
        }

        public static void Expand(CanvasScaler scaler) {
            if (scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize) {
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
                PortraitUiFitter.Attach(scaler);
            }
        }
    }
}
