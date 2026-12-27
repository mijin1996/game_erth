using Erth.Art;
using Erth.Domain.Model;
using UnityEngine;

namespace Erth.World {
    /// <summary>
    /// 연못 · 찌 · 입질 표시 · 손님. 조각은 씬에 놓여 있어 위치 · 크기를 하이어라키에서 고친다
    /// (erth → 씬에 빠진 조각 채우기, 없으면 실행 때 만든다). 그림은 편집 화면에서도 보이게 켜질 때 넣는다.
    /// </summary>
    [ExecuteAlways]
    public sealed class LivingWorld : MonoBehaviour {
        private static readonly Vector2 PondTile = new Vector2(9f, 4.5f);   // 마을(y 8~) 위라 건물과 겹치지 않는다
        private static readonly int HeightTiles = 32;

        public SpriteRenderer pond, bobber, bite, customer;
        public TextMesh bubble;

        private void OnEnable() {
            Dress();
        }

        /// <summary>빠진 조각을 만든다. 이미 있는 것은 그대로. 새로 만든 것이 있으면 true.</summary>
        public bool EnsurePieces() {
            bool made = false;
            if (pond == null) {
                pond = Piece("Pond", -29000, ref made);
                pond.transform.position = new Vector3(PondTile.x, HeightTiles - PondTile.y, 0f);
            }
            if (bobber == null) {
                bobber = Piece("Bobber", 29000, ref made);
                bobber.gameObject.SetActive(false);
            }
            if (bite == null) {
                bite = Piece("Bite", 31000, ref made);
                bite.gameObject.SetActive(false);
            }
            if (customer == null) {
                customer = Piece("Customer", 900, ref made);
                customer.gameObject.SetActive(false);
            }
            if (bubble == null) {
                var go = new GameObject("Bubble");
                go.transform.SetParent(customer.transform, false);
                go.transform.localPosition = new Vector3(0f, 1.6f, 0f);
                bubble = go.AddComponent<TextMesh>();
                bubble.anchor = TextAnchor.MiddleCenter;
                bubble.fontSize = 48;
                bubble.characterSize = 0.04f;
                go.GetComponent<MeshRenderer>().sortingOrder = 31000;
                made = true;
            }
            Dress();
            return made;
        }

        private SpriteRenderer Piece(string name, int order, ref bool made) {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = order;
            made = true;
            return sr;
        }

        private void Dress() {
            if (pond != null && pond.sprite == null) {
                pond.sprite = WorldArt.Pond();
            }
            // 씬에 구워진 예전 작은 그림(찌 6×8 · 물림 3×9)만 새 그림으로 바꾼다 — 직접 고른 다른 그림은 그대로 둔다
            if (bobber != null && (bobber.sprite == null || IsLegacy(bobber.sprite, 6, 8))) {
                bobber.sprite = WorldArt.Bobber();
            }
            if (bite != null && (bite.sprite == null || IsLegacy(bite.sprite, 3, 9))) {
                bite.sprite = WorldArt.BiteMark();
            }
        }

        public static bool IsLegacy(Sprite sprite, int width, int height) {
            return Mathf.RoundToInt(sprite.rect.width) == width && Mathf.RoundToInt(sprite.rect.height) == height;
        }

        /// <summary>물림 표시의 두근두근 크기 (1 ~ 1.3배).</summary>
        public static float BiteScale(float time) {
            return 1f + 0.3f * (0.5f + 0.5f * Mathf.Sin(time * 14f));
        }

        public Vector2 PondCenter => pond.transform.position;
        public Vector2 PondHalf => pond.sprite.bounds.extents * (Vector2)pond.transform.lossyScale;

        /// <summary>연못 안이면 가장자리로 밀어낸다 (타원).</summary>
        public Vector2 PushOut(Vector2 p) {
            if (pond == null || pond.sprite == null) {
                return p;
            }
            var half = PondHalf;
            var d = (p - PondCenter) / half;
            return d.sqrMagnitude >= 1f ? p : PondCenter + (d == Vector2.zero ? Vector2.down : d.normalized) * half;
        }

        /// <summary>물가에 서 있는가.</summary>
        public bool NearShore(Vector2 p) {
            if (pond == null || pond.sprite == null) {
                return false;
            }
            var d = (p - PondCenter) / (PondHalf + Vector2.one * 0.8f);
            return d.sqrMagnitude <= 1f;
        }
    }
}
