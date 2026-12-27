using Erth.Art;
using UnityEngine;

namespace Erth.World {
    /// <summary>
    /// 물체 발밑의 납작한 타원 그림자 (add-depth-look). 스프라이트는 모두가 한 장을 같이 쓰고,
    /// 너비는 물체 그림에 맞추며 빛(왼쪽 위)과 낮밤은 DepthLook 이 알려 준다. 물체의 SortingGroup 안에서 몸 뒤에 그려진다.
    /// </summary>
    public sealed class FloorShadow : MonoBehaviour {
        public const string PieceName = "Floor Shadow";
        private const int BehindBody = -1;
        private const float FootOverlap = 0.3f;
        private const byte RimAlpha = 110;       // 바깥 가장자리 투명도 (0~255) — 안쪽 핵은 255
        private const float CoreInset = 0.3f;     // 핵이 가장자리에서 들어가는 정도 (반너비의 비율)   // 그림자 높이의 이만큼은 발 위로 올려 발이 떠 보이지 않게

        private static Sprite shared;
        private SpriteRenderer target;
        private SpriteRenderer sr;
        private float fitWidthPx = -1f;
        private float fitPivotY = -1f;
        private Vector3 centerLocal;
        private float footLocalY;
        private float width;

        /// <summary>한 장짜리 그림자 그림 — 코드로 그린 평면 색 타원 (색은 흰색, 칠하는 색은 SpriteRenderer.color).</summary>
        public static Sprite Shared {
            get {
                if (shared == null) {
                    shared = Draw();   // 파일로 굽지 않는다 — 코드가 한 번만 그린다
                }
                return shared;
            }
        }

        public static FloorShadow Attach(GameObject root, SpriteRenderer body) {
            var existing = root.transform.Find(PieceName);
            if (existing != null) {
                return existing.GetComponent<FloorShadow>();
            }
            var go = new GameObject(PieceName);
            go.transform.SetParent(root.transform, false);
            var shadow = go.AddComponent<FloorShadow>();
            shadow.target = body;
            shadow.sr = go.AddComponent<SpriteRenderer>();
            shadow.sr.sprite = Shared;
            shadow.sr.sortingOrder = body.sortingOrder + BehindBody;
            shadow.sr.enabled = false;
            return shadow;
        }

        public void OnEnable() {
            DepthLook.Register(this);
        }

        public void OnDisable() {
            DepthLook.Unregister(this);
        }

        /// <summary>그림이 바뀌어 너비 · 발 높이가 달라졌을 때만 다시 맞춘다 (true). 켜져 있는지는 DepthLook 이 정한다.</summary>
        public bool Tick(DepthLook look) {
            if (target == null || target.sprite == null) {
                sr.enabled = false;
                return false;
            }
            var rect = target.sprite.rect;
            bool refit = !Mathf.Approximately(rect.width, fitWidthPx) || !Mathf.Approximately(target.sprite.pivot.y, fitPivotY);
            if (refit) {
                Fit(look);
            }
            sr.enabled = look.Active;
            return refit;
        }

        private void Fit(DepthLook look) {
            var sprite = target.sprite;
            fitWidthPx = sprite.rect.width;
            fitPivotY = sprite.pivot.y;
            var b = target.bounds;
            width = DepthMath.ShadowWidth(b.size.x, look.shadowWidthRatio);
            var root = transform.parent;
            centerLocal = root.InverseTransformPoint(new Vector3(b.center.x, b.min.y, 0f));
            footLocalY = centerLocal.y;
            sr.sortingOrder = target.sortingOrder + BehindBody;
        }

        public void Light(DepthLook look, float night) {
            if (fitWidthPx < 0f) {
                return;
            }
            var sprite = sr.sprite;
            var size = sprite.bounds.size;
            var lossy = transform.parent.lossyScale;
            float sx = Mathf.Max(0.0001f, Mathf.Abs(lossy.x));
            float sy = Mathf.Max(0.0001f, Mathf.Abs(lossy.y));
            float w = width * DepthMath.ShadowStretch(night, look.dayStretch);
            float h = width * look.aspect;
            transform.localScale = new Vector3(w / size.x / sx, h / size.y / sy, 1f);
            float shift = DepthMath.ShadowShift(width, night, look.dayShift);
            transform.localPosition = new Vector3(centerLocal.x + shift / sx, footLocalY + h * FootOverlap / sy, 0f);
            var c = look.shadowColor;
            c.a = DepthMath.ShadowAlpha(night, look.dayAlpha, look.nightAlpha);
            sr.color = c;
        }

        // 24x8 칸 안에 꽉 찬 납작한 타원 — 안쪽 진한 핵(발 닿는 곳)과 바깥 옅은 가장자리 두 톤 (색은 흰색, 투명도로만 구분)
        private static Sprite Draw() {
            const int w = 24;
            const int h = 8;
            var p = new PixelCanvas(w, h);
            var rim = new Color32(255, 255, 255, RimAlpha);
            var core = new Color32(255, 255, 255, 255);
            for (int y = 0; y < h; y++) {
                float dy = (y + 0.5f - h / 2f) / (h / 2f);
                float half = Mathf.Sqrt(Mathf.Max(0f, 1f - dy * dy)) * (w / 2f);
                int left = Mathf.RoundToInt(w / 2f - half);
                p.Rect(left, y, w - left * 2, 1, rim);
                int inset = Mathf.RoundToInt(half * CoreInset);
                p.Rect(left + inset, y, Mathf.Max(0, w - (left + inset) * 2), 1, core);
            }
            return p.ToSprite(new Vector2(0.5f, 0.5f));
        }
    }
}
