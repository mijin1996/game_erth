using System.Collections.Generic;
using UnityEngine;

namespace Erth.World {
    /// <summary>
    /// 윗면 밝은 띠 (add-depth-look). 몸 그림의 윗부분만 잘라 같은 텍스처로 한 번 더 그리고 흰색을 살짝 입힌다.
    /// 새 그림 · 새 텍스처가 없고, 그림이 투명한 곳에는 나타나지 않는다. 몸의 자식이라 흔들림 · 자라는 움직임을 그대로 따른다.
    /// </summary>
    public sealed class TopLight : MonoBehaviour {
        public const string PieceName = "Top Light";
        private static readonly Dictionary<(Sprite, int), Sprite> Cuts = new Dictionary<(Sprite, int), Sprite>();

        private SpriteRenderer target;
        private SpriteRenderer sr;
        private Sprite shownSource;

        public static TopLight Attach(SpriteRenderer body) {
            var existing = body.transform.Find(PieceName);
            if (existing != null) {
                return existing.GetComponent<TopLight>();
            }
            var go = new GameObject(PieceName);
            go.transform.SetParent(body.transform, false);
            var top = go.AddComponent<TopLight>();
            top.target = body;
            top.sr = go.AddComponent<SpriteRenderer>();
            top.sr.enabled = false;
            return top;
        }

        public void OnEnable() {
            DepthLook.Register(this);
        }

        public void OnDisable() {
            DepthLook.Unregister(this);
        }

        public void Tick(DepthLook look, float night, bool force) {
            var src = target.sprite;
            if (src == null || !look.Active) {
                sr.enabled = false;
                return;
            }
            if (src != shownSource) {
                shownSource = src;
                sr.sprite = Cut(src, look.bandRatio);
                force = true;
            }
            if (!force) {
                return;
            }
            sr.sortingOrder = target.sortingOrder + 1;
            var c = look.topLightColor;
            c.a = DepthMath.BandAlpha(night, look.topLightStrength);
            sr.color = c;
            sr.enabled = sr.sprite != null && c.a > 0.001f;
        }

        /// <summary>원본 그림의 윗부분만 보이는 스프라이트 (텍스처는 원본 그대로). 같은 그림 · 같은 높이는 한 번만 만든다.</summary>
        public static Sprite Cut(Sprite src, float ratio) {
            int px = DepthMath.BandPixels(Mathf.RoundToInt(src.rect.height), ratio);
            if (px <= 0) {
                return null;
            }
            var key = (src, px);
            if (Cuts.TryGetValue(key, out var cached) && cached != null) {
                return cached;
            }
            var r = src.textureRect;
            var top = new Rect(r.x, r.yMax - px, r.width, px);
            var pivot = new Vector2(src.pivot.x / r.width, (src.pivot.y - (r.height - px)) / px);
            var cut = Sprite.Create(src.texture, top, pivot, src.pixelsPerUnit);
            cut.name = src.name + "_top";
            Cuts[key] = cut;
            return cut;
        }
    }
}
