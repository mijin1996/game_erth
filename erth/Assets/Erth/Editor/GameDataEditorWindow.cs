using UnityEditor;

namespace Erth.EditorTools {
    /// <summary>
    /// 메뉴 erth → 데이터 편집기: erth-data.json 의 수치 · 대사 · 건물 · 마법을 Unity 안에서 고치고 바로 ▶ 로 확인.
    /// 같은 화면이 GameBootstrap 인스펙터에도 있다 (GameDataPanel).
    /// </summary>
    public sealed class GameDataEditorWindow : EditorWindow {
        private const string WindowTitle = "erth 데이터";

        private GameDataPanel panel;

        [MenuItem("erth/데이터 편집기", false, 0)]
        public static void Open() {
            GetWindow<GameDataEditorWindow>(WindowTitle);
        }

        private void OnEnable() {
            panel = new GameDataPanel(Repaint, true);
            panel.Reload();
        }

        private void OnDisable() {
            panel?.Dispose();
        }

        private void OnGUI() {
            panel.Draw();
        }
    }
}
