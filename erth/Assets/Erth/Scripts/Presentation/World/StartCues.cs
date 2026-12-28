using System.Collections.Generic;
using System.Linq;
using Erth.Art;
using UnityEngine;

namespace Erth.World {
    /// <summary>
    /// 시작 지점의 시각 단서 — 숲 쪽 길을 가리키는 표지판, 가까운 바위 위의 반짝임(캘 수 있다는 표시).
    /// 규칙 · 저장과 무관한 장식이고, 바위가 부서져 있는 동안은 반짝임이 꺼진다.
    /// </summary>
    public sealed class StartCues : MonoBehaviour {
        private const int GlintCount = 4;
        private const int SortingOrder = 28000;
        private const float GlintLift = 0.9f;   // 바위 위로 띄우는 높이 (칸)

        private readonly List<(ResourceNode node, SpriteRenderer glint)> glints = new List<(ResourceNode, SpriteRenderer)>();
        private float clock;

        /// <summary>표지판과 반짝임을 만든다. 바위는 이미 만들어진 뒤에 불러야 한다.</summary>
        public static void Spawn(Transform parent, Map map, Domain.Model.WorldSpec world) {
            var go = new GameObject("Start Cues");
            go.transform.SetParent(parent, false);
            go.AddComponent<StartCues>().Build(map, world);
        }

        private void Build(Map map, Domain.Model.WorldSpec world) {
            var tile = CritterMath.SignTile(world.Village);
            var sign = new GameObject("Signpost");
            sign.transform.SetParent(transform, false);
            sign.transform.position = map.Tile(tile.x, tile.y);
            var body = new GameObject("Body");
            body.transform.SetParent(sign.transform, false);
            body.AddComponent<SpriteRenderer>().sprite = Signpost();
            sign.AddComponent<YSort>().isStatic = true;
            DepthLook.Shade(sign, false);

            var fire = map.Fire;
            var rocks = ResourceNode.All.Where(n => !n.IsTree)
                .OrderBy(n => Vector2.Distance(n.transform.position, fire)).Take(GlintCount);
            foreach (var rock in rocks) {
                var g = new GameObject("Glint");
                g.transform.SetParent(transform, false);
                var sr = g.AddComponent<SpriteRenderer>();
                sr.sprite = Glint();
                sr.sortingOrder = SortingOrder;
                glints.Add((rock, sr));
            }
        }

        private void Update() {
            var game = Game.I;
            if (game != null && game.Paused) {
                return;
            }
            clock += Time.deltaTime;
            for (int i = 0; i < glints.Count; i++) {
                var (node, sr) = glints[i];
                bool shown = node != null && node.Active;
                sr.enabled = shown;
                if (shown) {
                    sr.transform.position = node.transform.position + Vector3.up * GlintLift;
                    sr.color = new Color(1f, 1f, 1f, CritterMath.Twinkle(clock, i));
                }
            }
        }

        // 오른쪽(숲)을 가리키는 나무 표지판 — 외곽선 없는 평면 색
        private static Sprite Signpost() {
            return SpriteStore.Get("cue_signpost", () => {
                var p = new PixelCanvas(14, 18);
                var wood = Pal.Hex("#6b4423");
                var board = Pal.Hex("#b07c45");
                var mark = Pal.Hex("#f6e7bd");
                p.Rect(6, 0, 2, 12, wood);
                p.Rect(1, 12, 10, 5, board);
                p.Rect(11, 13, 1, 3, board);
                p.Rect(12, 14, 1, 1, board);
                p.Rect(3, 14, 6, 1, mark);       // 화살표 몸통
                p.Rect(7, 13, 1, 3, mark);       // 화살촉
                p.Rect(8, 14, 1, 1, mark);
                return p.ToSprite(new Vector2(0.5f, 0f));
            });
        }

        private static Sprite Glint() {
            return SpriteStore.Get("cue_glint", () => {
                var p = new PixelCanvas(5, 5);
                p.Rect(2, 0, 1, 5, Pal.White);
                p.Rect(0, 2, 5, 1, Pal.White);
                p.Rect(2, 2, 1, 1, Pal.Gold);
                return p.ToSprite(new Vector2(0.5f, 0.5f));
            });
        }
    }
}
