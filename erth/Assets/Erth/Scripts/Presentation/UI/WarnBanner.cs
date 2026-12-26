using UnityEngine;

namespace Erth.UI {
    /// <summary>알림 종류 — Info 는 아래쪽 알림(주운 것 · 보상), Warn 은 화면 가운데의 붉은 글자(못 하는 일).</summary>
    public enum ToastKind { Info, Warn }

    /// <summary>
    /// 가운데 경고 한 줄의 상태. 같은 경고가 이어서 오면 쌓지 않고 시간만 다시 시작하고, 다른 경고는 바로 바꾼다.
    /// 그리기는 Hud 가 한다.
    /// </summary>
    public sealed class WarnBanner {
        public const float Seconds = 1.5f;
        private const float FadeSeconds = 0.4f;

        /// <summary>기준 화면(640×360, 가운데 기준) 안 자리 — 가운데에서 조금 위.</summary>
        public static readonly Vector2 Pos = new Vector2(0f, 36f);
        public static readonly Vector2 Size = new Vector2(440f, 34f);

        public string Text { get; private set; } = "";
        public float Remaining { get; private set; }
        public bool IsVisible => Remaining > 0f;
        public float Alpha => Mathf.Clamp01(Remaining / FadeSeconds);

        public void Show(string text) {
            Text = text;
            Remaining = Seconds;
        }

        public void Tick(float seconds) {
            Remaining = Mathf.Max(0f, Remaining - seconds);
        }
    }
}
