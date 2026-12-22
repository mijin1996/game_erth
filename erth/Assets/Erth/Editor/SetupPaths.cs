using UnityEditor;

namespace Erth.EditorTools {
    /// <summary>셋업이 만드는 에셋 경로를 한곳에 모아 둔다 (테스트도 같은 경로를 본다).</summary>
    public static class SetupPaths {
        public const string Root = "Assets/Erth";
        public const string ScenesFolder = "Assets/Scenes";
        public const string SettingsFolder = Root + "/Settings";
        public const string TitleScene = ScenesFolder + "/Title.unity";
        public const string CharacterScene = ScenesFolder + "/Character.unity";
        public const string PrologueScene = ScenesFolder + "/Prologue.unity";
        /// <summary>플레이 씬 (예전 이름 Main). 맵 · 게임 · 플레이어가 있는 곳.</summary>
        public const string MainScene = ScenesFolder + "/Play.unity";
        public const string Pipeline = SettingsFolder + "/Erth-URP2D.asset";
        public const string Renderer2D = SettingsFolder + "/Erth-Renderer2D.asset";

        public static void EnsureFolder(string path) {
            if (AssetDatabase.IsValidFolder(path)) {
                return;
            }
            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }
    }
}
