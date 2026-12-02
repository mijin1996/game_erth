using Erth.Domain.Model;
using UnityEngine.SceneManagement;

namespace Erth {
    /// <summary>
    /// 씬 사이에 넘기는 선택 (타이틀 → 캐릭터 만들기 → 플레이). 씬이 바뀌어도 남도록 정적(static)으로 둔다.
    /// 플레이 씬의 GameBootstrap 이 한 번 읽고 비운다.
    /// </summary>
    public static class GameSession {
        public static GameMode Mode { get; private set; } = GameMode.Solo;
        public static string PlayerName { get; private set; } = DefaultName;
        public static Look PlayerLook { get; private set; } = Look.Default;
        public static bool WantsContinue { get; private set; }
        public static bool HasRequest { get; private set; }

        public const string DefaultName = "나";

        public static void ChooseMode(GameMode mode) {
            Mode = mode;
        }

        public static void RequestNew(string name, Look look) {
            PlayerName = string.IsNullOrWhiteSpace(name) ? DefaultName : name.Trim();
            PlayerLook = look ?? Look.Default;
            WantsContinue = false;
            HasRequest = true;
        }

        public static void RequestContinue() {
            Mode = GameMode.Solo;
            WantsContinue = true;
            HasRequest = true;
        }

        public static void Clear() {
            HasRequest = false;
            WantsContinue = false;
        }
    }

    /// <summary>씬 이동 한곳 (이름은 SceneNames, 순서는 빌드 설정: 타이틀 → 캐릭터 → 플레이).</summary>
    public static class SceneFlow {
        public static void ToTitle() {
            SceneManager.LoadScene(SceneNames.TitleScene);
        }

        public static void ToCharacter(GameMode mode) {
            GameSession.ChooseMode(mode);
            SceneManager.LoadScene(SceneNames.CharacterScene);
        }

        public static void ToPlay() {
            SceneManager.LoadScene(SceneNames.PlayScene);
        }
    }
}
