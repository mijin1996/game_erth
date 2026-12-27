using Erth.Art;
using Erth.Domain.Model;
using UnityEngine;

namespace Erth.World {
    /// <summary>
    /// 마을 광장의 게시판 · 비석 · 받침돌과 동상. 조각은 씬에 놓여 있어 위치 · 크기를 하이어라키에서 고친다
    /// (erth → 빠진 창 씬에 만들기, 없으면 실행 때 만든다). 코드는 그림과 내용만 채우고, 이미 있는 위치 · 크기는 덮어쓰지 않는다.
    /// 동상은 큰 마을부터 받침돌 위에 선다.
    /// </summary>
    [ExecuteAlways]
    public sealed class PlazaWorld : MonoBehaviour {
        public const int StatueStage = 2;   // 큰 마을
        private const float PopSeconds = 0.6f;
        // 처음 놓일 자리: 모닥불 기준 (칸). 마음에 안 들면 하이어라키에서 옮긴다
        private static readonly Vector2 BoardOffset = new Vector2(-3.5f, 3f);
        private static readonly Vector2 MonumentOffset = new Vector2(3.5f, 3f);
        private static readonly Vector2 PedestalOffset = new Vector2(0f, 4.5f);

        public Transform board, monument, pedestal, statue;
        private float popTime = PopSeconds;

        private void OnEnable() {
            Dress();
        }

        /// <summary>빠진 조각을 만든다 (fire = 모닥불의 월드 위치). 이미 있는 것은 그대로. 새로 만든 것이 있으면 true.</summary>
        public bool EnsurePieces(Vector2 fire) {
            bool made = false;
            board = board != null ? board : Piece("Board", fire + BoardOffset, ref made);
            monument = monument != null ? monument : Piece("Monument", fire + MonumentOffset, ref made);
            pedestal = pedestal != null ? pedestal : Piece("Pedestal", fire + PedestalOffset, ref made);
            if (statue == null) {
                var go = new GameObject("Statue");
                go.transform.SetParent(pedestal, false);
                go.transform.localPosition = new Vector3(0f, PedestalTop, 0f);
                go.AddComponent<SpriteRenderer>().sortingOrder = 1;
                statue = go.transform;
                made = true;
            }
            Dress();
            return made;
        }

        // 받침돌 그림의 윗면 높이 (월드 단위)
        private float PedestalTop => PlazaArt.Pedestal().rect.height / PixelCanvas.PixelsPerUnit - 0.1f;

        private Transform Piece(string name, Vector2 at, ref bool made) {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = at;
            go.AddComponent<SpriteRenderer>();
            go.AddComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder = -Mathf.RoundToInt(at.y * 100f);   // 편집 화면에서는 YSort 의 Awake 가 안 돌아서 직접 정한다
            go.AddComponent<YSort>().isStatic = true;
            made = true;
            return go.transform;
        }

        /// <summary>비어 있는 그림만 채운다 (직접 고른 그림은 그대로).</summary>
        private void Dress() {
            Fill(board, PlazaArt.Board);
            Fill(monument, PlazaArt.Monument);
            Fill(pedestal, PlazaArt.Pedestal);
        }

        private static void Fill(Transform piece, System.Func<Sprite> sprite) {
            var sr = piece != null ? piece.GetComponent<SpriteRenderer>() : null;
            if (sr != null && sr.sprite == null) {
                sr.sprite = sprite();
            }
        }

        /// <summary>마을 단계와 내 모습에 맞춘다: 큰 마을부터 동상이 서고, 방금 올랐으면 솟아오른다.</summary>
        public void Refresh(int stage, Look look, LookSpec spec, bool animate = false) {
            if (statue == null) {
                return;
            }
            bool stands = stage >= StatueStage;
            statue.gameObject.SetActive(stands);
            if (!stands) {
                return;
            }
            statue.GetComponent<SpriteRenderer>().sprite = PlazaArt.Statue(look, spec);
            popTime = animate ? 0f : PopSeconds;
            statue.localScale = animate ? Vector3.zero : Vector3.one;
        }

        private void Update() {
            if (!Application.isPlaying || statue == null || popTime >= PopSeconds) {
                return;
            }
            popTime += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(popTime / PopSeconds);
            float t = k - 1f;
            statue.localScale = Vector3.one * (1f + 2.7f * t * t * t + 1.7f * t * t);   // 살짝 넘쳤다가 제자리 (easeOutBack)
        }
    }
}
