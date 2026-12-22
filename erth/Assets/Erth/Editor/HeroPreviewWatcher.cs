using UnityEditor;

namespace Erth.EditorTools {
    /// <summary>
    /// 주인공 부품 그림(Resources/Art/hero)이 바뀌면 기본 주인공 미리보기 그림을 다시 굽는다.
    /// 플레이를 누르지 않아도 편집 화면의 얼굴이 부품과 같게 한다.
    /// </summary>
    public sealed class HeroPreviewWatcher : AssetPostprocessor {
        private const string PartsFolder = "Assets/Erth/Resources/Art/hero/";

        // 에디터를 열거나 코드가 컴파일된 직후에도 한 번 맞춘다 (감시 전에 바뀐 부품 그림 포함)
        [InitializeOnLoadMethod]
        private static void BakeOnLoad() {
            EditorApplication.delayCall += FlowScenesFill.BakeDefaultHeroPreviews;
        }

        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom) {
            foreach (var path in imported) {
                if (path.StartsWith(PartsFolder) && path.EndsWith(".png")) {
                    // 가져오기 도중에는 다른 그림을 건드리지 않고, 끝난 뒤 한 번만 굽는다
                    EditorApplication.delayCall -= FlowScenesFill.BakeDefaultHeroPreviews;
                    EditorApplication.delayCall += FlowScenesFill.BakeDefaultHeroPreviews;
                    return;
                }
            }
        }
    }
}
