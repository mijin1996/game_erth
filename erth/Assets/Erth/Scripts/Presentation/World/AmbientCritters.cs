using Erth.Art;
using UnityEngine;

namespace Erth.World {
    /// <summary>
    /// 시작 지점(모닥불) 둘레를 나는 나비 — 첫 화면에 움직이는 것이 보이게 한다. 규칙 · 저장과 무관한 장식.
    /// 월드 그림은 외곽선 없는 평면 색. 대화 · 메뉴로 멈춘 동안은 제자리.
    /// </summary>
    public sealed class AmbientCritters : MonoBehaviour {
        private const int SortingOrder = 28000;       // 나무 위, 말풍선 · 글자 아래
        private const float FlyRadius = 2.6f;         // 칸
        private const float SpreadFromFire = 1.8f;    // 나비마다 기준점을 모닥불에서 이만큼씩 벌림
        private static readonly string[] Colors = { "#ffd23f", "#ff9ec7", "#ffffff", "#9ad7ff", "#ffb35c" };

        private SpriteRenderer[] wings;
        private Vector2[] homes;
        private float clock;

        /// <summary>모닥불 둘레에 나비를 만든다 (밖에서 부모만 정해 준다).</summary>
        public static void Spawn(Transform parent, Vector2 fire) {
            var go = new GameObject("Critters");
            go.transform.SetParent(parent, false);
            go.AddComponent<AmbientCritters>().Build(fire);
        }

        private void Build(Vector2 fire) {
            wings = new SpriteRenderer[Colors.Length];
            homes = new Vector2[Colors.Length];
            for (int i = 0; i < Colors.Length; i++) {
                var go = new GameObject("Butterfly " + i);
                go.transform.SetParent(transform, false);
                wings[i] = go.AddComponent<SpriteRenderer>();
                wings[i].sortingOrder = SortingOrder;
                float angle = i * Mathf.PI * 2f / Colors.Length;
                homes[i] = fire + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.6f) * SpreadFromFire * (1f + i % 2);
            }
            Tick();
        }

        private void Update() {
            var g = Game.I;
            if (g != null && g.Paused) {
                return;
            }
            clock += Time.deltaTime;
            Tick();
        }

        private void Tick() {
            for (int i = 0; i < wings.Length; i++) {
                wings[i].transform.position = CritterMath.Wander(homes[i], FlyRadius, clock, i);
                wings[i].sprite = Butterfly(i, CritterMath.FlapFrame(clock, i));
            }
        }

        // 날개 펼침(0) · 접음(1) 두 장 — 색마다 한 번만 그린다
        private static Sprite Butterfly(int colorIndex, int frame) {
            return SpriteStore.Get("critter_butterfly_" + colorIndex + "_" + frame, () => {
                var c = Pal.Hex(Colors[colorIndex]);
                var body = Pal.Hex("#5a3b2a");
                var p = new PixelCanvas(7, 5);
                if (frame == 0) {
                    p.Rect(0, 2, 3, 3, c);
                    p.Rect(4, 2, 3, 3, c);
                    p.Rect(1, 0, 2, 2, c);
                    p.Rect(4, 0, 2, 2, c);
                } else {
                    p.Rect(1, 1, 2, 3, c);
                    p.Rect(4, 1, 2, 3, c);
                }
                p.Rect(3, 0, 1, 5, body);
                return p.ToSprite(new Vector2(0.5f, 0.5f));
            });
        }
    }
}
