namespace Erth.UI {
    /// <summary>무엇이 책장을 넘기게 했나 — 쪽 단추 · 키 · 모서리는 쪽 넘김, 탭 바꿈은 짧은 넘김.</summary>
    public enum PageTurnKind { None, PageNext, PagePrev, TabNext, TabPrev }

    public enum TurnBegin {
        Instant,   // 애니메이션 없이 바로 (길이 0)
        Started,   // 새로 넘기기 시작 — 내용은 넘어가는 한가운데에서 바꾼다
        Joined,    // 이미 넘기는 중 — 내용은 지금 바로 마지막 목적지로 바꾼다 (연타)
    }

    /// <summary>
    /// 책장 넘김의 시간 흐름 (그림은 RecordBook 이 맡는다). 눌림마다 Begin 을 부르고 매 프레임 Tick 으로 시간을 흘려 보낸다.
    /// 6장 중 앞 절반(0~2)이 들리는 쪽, 뒤 절반(3~5)이 내려앉는 쪽이며 그 사이(쪽이 세워진 순간)에 내용이 바뀐다.
    /// 넘기는 중에도 입력은 막지 않는다 — 다시 Begin 하면 Joined 라 내용이 곧바로 마지막 목적지가 된다.
    /// </summary>
    public sealed class PageTurn {
        public const int FrameCount = 6;
        public const int SwapFrame = 3;               // 이 장이 보이기 직전에 내용을 바꾼다
        public const float PageSeconds = 0.22f;       // 쪽 한 번 넘김
        public const float TabSeconds = 0.09f;        // 탭 사이는 더 짧게

        private float seconds, elapsed;
        private bool hasSwapped;

        public bool IsTurning { get; private set; }
        public bool IsReverse { get; private set; }
        /// <summary>지금 보일 장(0~5), 안 넘기는 중이면 -1.</summary>
        public int Frame => IsTurning ? System.Math.Min(FrameCount - 1, (int)(elapsed / seconds * FrameCount)) : -1;
        /// <summary>그림 번호(0~5) — 거꾸로 넘길 때는 같은 장을 반대 순서로 쓴다.</summary>
        public int SpriteIndex => IsTurning ? (IsReverse ? FrameCount - 1 - Frame : Frame) : -1;

        public TurnBegin Begin(bool isReverse, float lengthSeconds) {
            if (lengthSeconds <= 0f) {
                Cancel();
                return TurnBegin.Instant;
            }
            if (IsTurning) {
                hasSwapped = true;   // 바꿀 내용은 호출한 쪽이 지금 바로 적용한다
                return TurnBegin.Joined;
            }
            IsTurning = true;
            IsReverse = isReverse;
            seconds = lengthSeconds;
            elapsed = 0f;
            hasSwapped = false;
            return TurnBegin.Started;
        }

        /// <summary>시간을 흘려 보낸다. 내용을 바꿀 때가 되었으면 (한 번만) true.</summary>
        public bool Tick(float deltaSeconds) {
            if (!IsTurning) {
                return false;
            }
            elapsed += deltaSeconds;
            bool mustSwap = false;
            if (elapsed >= seconds) {
                mustSwap = !hasSwapped;
                Cancel();
                return mustSwap;
            }
            if (!hasSwapped && Frame >= SwapFrame) {
                hasSwapped = true;
                return true;
            }
            return false;
        }

        public void Cancel() {
            IsTurning = false;
            hasSwapped = true;
            elapsed = 0f;
        }
    }
}
