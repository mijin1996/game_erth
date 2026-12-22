using System.Linq;
using UnityEditor;

namespace Erth.EditorTools {
    /// <summary>타이틀 · 캐릭터 · 프롤로그 · 플레이 씬을 빌드 목록 맨 앞에 이 순서로 켜 둔다. 다른 씬은 뒤로 밀고 그대로 둔다.</summary>
    public sealed class BuildSettingsStep : ISetupStep {
        // 실행 파일은 맨 앞 씬부터: 타이틀 → 캐릭터 만들기 → 프롤로그 → 플레이
        public static readonly string[] Order = { SetupPaths.TitleScene, SetupPaths.CharacterScene, SetupPaths.PrologueScene, SetupPaths.MainScene };

        public string Name => "빌드 설정에 씬 등록 (타이틀 · 캐릭터 · 프롤로그 · 플레이)";

        public bool IsDone() {
            var scenes = EditorBuildSettings.scenes;
            if (scenes.Length < Order.Length) {
                return false;
            }
            for (int i = 0; i < Order.Length; i++) {
                if (scenes[i].path != Order[i] || !scenes[i].enabled) {
                    return false;
                }
            }
            return true;
        }

        public void Apply() {
            if (IsDone()) {
                return;
            }
            var others = EditorBuildSettings.scenes.Where(s => !Order.Contains(s.path) && s.path != OldMainScene);
            EditorBuildSettings.scenes = Order.Select(p => new EditorBuildSettingsScene(p, true))
                .Concat(others)
                .ToArray();
        }

        private const string OldMainScene = SetupPaths.ScenesFolder + "/Main.unity";
    }
}
