using UnityEngine;

namespace Erth.UI {
    /// <summary>
    /// 대화창이 바깥(게임 · 프롤로그 씬)에서 필요한 것. 대화창은 이 약속만 알고 Game 은 모른다.
    /// </summary>
    public interface IDialogueHost {
        /// <summary>대사의 {me} 자리에 들어갈 이름.</summary>
        string PlayerName { get; }

        /// <summary>말하는 사람 그림. 설명(이름 없음)이면 null.</summary>
        Sprite FaceOf(string speaker);

        /// <summary>pitch 1 = 원래 높이.</summary>
        void PlaySfx(string name, float pitch = 1f);

        /// <summary>대화가 열림 — 게임은 멈추고 HUD 를 가린다.</summary>
        void Open(object owner);

        /// <summary>대화가 닫힘 — 원래대로 돌린다.</summary>
        void Close(object owner);
    }

    /// <summary>호스트를 못 받았을 때의 기본: 이름 "나", 그림 · 소리 · 멈춤 없음.</summary>
    public sealed class SilentDialogueHost : IDialogueHost {
        public string PlayerName => GameSession.DefaultName;
        public Sprite FaceOf(string speaker) => null;
        public void PlaySfx(string name, float pitch = 1f) { }
        public void Open(object owner) { }
        public void Close(object owner) { }
    }

    /// <summary>플레이 씬: 게임을 멈추고 HUD · 조작 버튼을 가린다.</summary>
    public sealed class GameDialogueHost : IDialogueHost {
        private readonly Game game;

        public GameDialogueHost(Game game) {
            this.game = game;
        }

        public string PlayerName => game.PlayerName;

        public Sprite FaceOf(string speaker) {
            return Portraits.For(speaker, game.PlayerLook, game.Data.Look);
        }

        public void PlaySfx(string name, float pitch = 1f) {
            game.Sfx.Play(name, pitch);
        }

        public void Open(object owner) {
            game.Hud.Concentrate(true);
            game.TouchControls.Concentrate(true);
            game.RequestPause(owner);
        }

        public void Close(object owner) {
            game.Hud.Concentrate(false);
            game.TouchControls.Concentrate(false);
            game.ReleasePause(owner);
        }
    }
}
