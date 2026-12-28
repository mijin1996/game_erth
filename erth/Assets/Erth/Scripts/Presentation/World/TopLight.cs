using System.Collections.Generic;
using UnityEngine;

namespace Erth.World {
    /// <summary>
    /// 윗면 밝은 띠 (add-depth-look). 몸 그림의 윗부분만 잘라 같은 텍스처로 한 번 더 그리고 흰색을 살짝 입힌다.
    /// 같은 방식으로 아랫부분을 어둡게 눌러 주는 "아랫면 그늘"(BottomShade)도 이 클래스가 맡는다 — 위는 밝고 아래는 어두워야 덩어리로 보인다.
    /// 새 그림 · 새 텍스처가 없고, 그림이 투명한 곳에는 나타나지 않는다. 몸의 자식이라 흔들림 · 자라는 움직임을 그대로 따른다.
    /// </summary>
    public sealed class TopLight : MonoBehaviour {
        public const string PieceName = "Top Light";
        public const string BottomPieceName = "Bottom Shade";
        public const string ContactPieceName = "Contact Line";
        private static readonly Dictionary<(Sprite, int, bool), Sprite> Cuts = new Dictionary<(Sprite, int, bool), Sprite>();

        private SpriteRenderer target;
        private SpriteRenderer sr;
        private Sprite shownSource;
        private bool isBottom;
        private bool isContact;

        public static TopLight Attach(SpriteRenderer body, bool bottom = false, bool contact = false) {
            string pieceName = contact ? ContactPieceName : bottom ? BottomPieceName : PieceName;
            var existing = body.transform.Find(pieceName);
            if (existing != null) {
                return existing.GetComponent<TopLight>();
            }
            var go = new GameObject(pieceName);
            go.transform.SetParent(body.transform, false);
            var top = go.AddComponent<TopLight>();
            top.target = body;
            top.isBottom = bottom || contact;
            top.isContact = contact;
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
            bool on = look.Active && (!isBottom || look.Extras);
            if (src == null || !on) {
                sr.enabled = false;
                return;
            }
            if (src != shownSource) {
                shownSource = src;
                sr.sprite = isContact ? CutPixels(src, look.contactPixels, true) : Cut(src, isBottom ? look.bottomRatio : look.bandRatio, isBottom);
                force = true;
            }
            if (!force) {
                return;
            }
            sr.sortingOrder = target.sortingOrder + 1;
            var c = isBottom ? look.bottomShadeColor : look.topLightColor;
            c.a = isBottom ? DepthMath.BottomAlpha(night, isContact ? look.contactStrength : look.bottomShadeStrength) : DepthMath.BandAlpha(night, look.topLightStrength);
            sr.color = c;
            sr.enabled = sr.sprite != null && c.a > 0.001f;
        }

        /// <summary>원본 그림의 윗부분(fromBottom 이면 아랫부분)만 보이는 스프라이트 (텍스처는 원본 그대로). 같은 그림 · 같은 높이는 한 번만 만든다.</summary>
        public static Sprite Cut(Sprite src, float ratio, bool fromBottom = false) {
            return CutPixels(src, DepthMath.BandPixels(Mathf.RoundToInt(src.rect.height), ratio), fromBottom);
        }

        /// <summary>같은 자르기를 픽셀 수로 (접지선처럼 비율과 상관없이 1~2픽셀만 필요할 때).</summary>
        public static Sprite CutPixels(Sprite src, int px, bool fromBottom) {
            px = Mathf.Min(px, Mathf.RoundToInt(src.rect.height));
            if (px <= 0) {
                return null;
            }
            var key = (src, px, fromBottom);
            if (Cuts.TryGetValue(key, out var cached) && cached != null) {
                return cached;
            }
            var r = src.textureRect;
            float cutY = fromBottom ? r.y : r.yMax - px;
            var top = new Rect(r.x, cutY, r.width, px);
            float pivotY = fromBottom ? src.pivot.y : src.pivot.y - (r.height - px);
            var pivot = new Vector2(src.pivot.x / r.width, pivotY / px);
            var cut = Sprite.Create(src.texture, top, pivot, src.pixelsPerUnit);
            cut.name = src.name + (fromBottom ? "_bottom" : "_top");
            Cuts[key] = cut;
            return cut;
        }
    }
}
