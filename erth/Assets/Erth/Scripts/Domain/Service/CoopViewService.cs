using System;

namespace Erth.Domain.Service {
    /// <summary>
    /// 둘이서 플레이 화면 규칙 (명세 add-local-coop): 가까우면 한 화면(조금 줌아웃), 멀면 둘로 갈라진다.
    /// 길이는 칸(월드) 단위이고, 한 화면 크기(viewWidth · viewHeight)는 줌아웃 전 기본 화면 크기다.
    /// </summary>
    public static class CoopViewService {
        /// <summary>두 캐릭터 둘레로 남기는 여백 (화면 크기 비율).</summary>
        public const float MarginRatio = 0.3f;
        /// <summary>한 화면일 때 가장 멀리 줌아웃하는 배율. 이보다 더 멀면 갈라진다.</summary>
        public const float MaxZoom = 1.25f;
        /// <summary>합치는 기준은 갈라지는 기준보다 이만큼 더 가까워야 한다 (경계에서 깜빡이지 않게).</summary>
        public const float MergeRatio = 0.85f;

        /// <summary>한 화면에 두 사람을 담으려면 필요한 줌아웃 배율 (1 이상, 상한 없음).</summary>
        public static float NeededZoom(float dx, float dy, float viewWidth, float viewHeight) {
            float zx = (Math.Abs(dx) + MarginRatio * viewWidth) / viewWidth;
            float zy = (Math.Abs(dy) + MarginRatio * viewHeight) / viewHeight;
            return Math.Max(1f, Math.Max(zx, zy));
        }

        /// <summary>한 화면일 때 쓸 줌아웃 배율 (1 ~ MaxZoom).</summary>
        public static float Zoom(float dx, float dy, float viewWidth, float viewHeight) {
            return Math.Min(MaxZoom, NeededZoom(dx, dy, viewWidth, viewHeight));
        }

        /// <summary>갈라져야 하는지. 이미 갈라져 있으면 MergeRatio 만큼 더 가까워져야 합친다.</summary>
        public static bool ShouldSplit(bool wasSplit, float dx, float dy, float viewWidth, float viewHeight) {
            float needed = NeededZoom(dx, dy, viewWidth, viewHeight);
            return wasSplit ? needed > MaxZoom * MergeRatio : needed > MaxZoom;
        }
    }
}
