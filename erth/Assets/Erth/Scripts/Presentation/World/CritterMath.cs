using UnityEngine;

namespace Erth.World {
    /// <summary>시작 지점 나비의 움직임 계산 (화면 없이 테스트할 수 있게 따로 둠).</summary>
    public static class CritterMath {
        private const float WanderSpeedX = 0.55f;   // 가로 · 세로 속도를 다르게 해 8자 모양으로 난다
        private const float WanderSpeedY = 0.83f;
        private const float SeedSpread = 1.9f;      // 씨앗마다 출발 위상을 크게 벌림
        private const float FlapPerSecond = 6f;

        /// <summary>기준점 둘레 반경 안을 부드럽게 도는 자리.</summary>
        public static Vector2 Wander(Vector2 home, float radius, float time, int seed) {
            float phase = seed * SeedSpread;
            var offset = new Vector2(Mathf.Sin(time * WanderSpeedX + phase), Mathf.Cos(time * WanderSpeedY + phase * 1.7f));
            offset *= radius * 0.7071f;   // 두 값이 모두 ±1이어도 반경을 넘지 않게
            return home + offset;
        }

        /// <summary>날개 그림 번호 (0 · 1).</summary>
        public static int FlapFrame(float time, int seed) {
            return Mathf.FloorToInt(time * FlapPerSecond + seed) % 2;
        }

        private const float TwinkleSpeed = 2.2f;
        private const float TwinkleSharpness = 6f;   // 클수록 잠깐만 반짝
        private const float SignGapTiles = 1.5f;     // 마을 오른쪽 끝에서 표지판까지
        private const float SignRowTile = 14.4f;     // 가로 길(15~16줄) 바로 위

        /// <summary>반짝임 밝기 0~1 (대부분 꺼져 있다가 잠깐 켜짐).</summary>
        public static float Twinkle(float time, int seed) {
            float wave = Mathf.Max(0f, Mathf.Sin(time * TwinkleSpeed + seed * SeedSpread));
            return Mathf.Pow(wave, TwinkleSharpness);
        }

        /// <summary>숲 쪽 길을 가리키는 표지판 자리 (타일 좌표, y는 위에서 아래로).</summary>
        public static Vector2 SignTile(Erth.Domain.Model.GridArea village) {
            return new Vector2(village.X1 + SignGapTiles, SignRowTile);
        }
    }
}
