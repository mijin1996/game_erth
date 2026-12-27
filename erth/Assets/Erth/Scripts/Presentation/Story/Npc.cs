using Erth.Art;
using Erth.World;
using UnityEngine;

namespace Erth.Story {
    /// <summary>말을 걸 수 있는 주민. 할 말이 있으면 머리 위 "!", 가까이 가면 "말 걸기".</summary>
    public sealed class Npc : MonoBehaviour {
        public const float TalkRadius = 22f * Map.Px;

        public string Id { get; private set; }
        public bool Wants { get; set; }

        public Color MarkerColor { set => marker.color = value; }

        /// <summary>몸 그림에 입히는 색 (전용 그림이 없는 주민을 구별).</summary>
        public Color Tint { set => body.color = value; }

        private Sprite[] frames;
        private SpriteRenderer body;
        private SpriteRenderer marker;
        private TextMesh prompt;
        private float fps = 1.6f;
        private bool hasNotice;
        private bool near;

        public static Npc Create(Transform parent, string id, Sprite[] frames, Vector2 pos, float markerHeight) {
            var go = new GameObject("Npc_" + id);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var n = go.AddComponent<Npc>();
            n.Id = id;
            n.frames = frames;
            var b = new GameObject("Body");
            b.transform.SetParent(go.transform, false);
            n.body = b.AddComponent<SpriteRenderer>();
            n.body.sprite = frames[0];
            var m = new GameObject("Marker");
            m.transform.SetParent(go.transform, false);
            m.transform.localPosition = new Vector3(0f, MarkerHeight(markerHeight), 0f);   // 움직이지 않는 고정 높이
            n.marker = m.AddComponent<SpriteRenderer>();
            n.marker.sprite = MarkerSprite();
            n.marker.sortingOrder = 30000;
            var t = new GameObject("Prompt");
            t.transform.SetParent(go.transform, false);
            t.transform.localPosition = new Vector3(0f, markerHeight + PromptLift, 0f);   // 머리 위로 띄운다 (몸에 겹치지 않게)
            n.prompt = t.AddComponent<TextMesh>();
            n.prompt.font = Game.I.Font;
            t.GetComponent<MeshRenderer>().sharedMaterial = Game.I.Font.material;
            t.GetComponent<MeshRenderer>().sortingOrder = 31000;
            n.prompt.text = PromptText;
            n.prompt.fontSize = 48;
            n.prompt.characterSize = 0.035f;
            n.prompt.anchor = TextAnchor.MiddleCenter;
            n.prompt.color = Pal.Hex("#ffd23f");
            go.AddComponent<YSort>();
            DepthLook.Shade(go, false);
            return n;
        }

        /// <summary>머리 위 표시: 말풍선 그림이 있으면 그것, 없으면 원래 느낌표.</summary>
        /// <summary>말풍선이 머리에서 떠 있는 높이(칸) — 붙어 있으면 말풍선인 줄 모른다.</summary>
        public const float BubbleLift = 0.5f;
        public const float PromptLift = 0.7f;   // 머리 기준 높이 위 (칸) — 말풍선 자리 위쪽
        public const string PromptText = "말 걸기";
        public const float PromptClearance = 0.4f;   // 말 걸기 글자 높이만큼 더 위 (칸)

        /// <summary>머리 위 표시(말풍선 · 말 걸기 글자)의 꼭대기 높이. 안내 화살표는 이보다 위에 놓는다.</summary>
        public static float BubbleTop(float markerHeight) => markerHeight + PromptLift + PromptClearance;

        /// <summary>말풍선의 머리 기준 높이 — 오르내리지 않고 늘 같다.</summary>
        public static float MarkerHeight(float markerHeight) => markerHeight + BubbleLift;

        public static Sprite MarkerSprite(bool isNotice = false) {
            var talk = FileArt.TalkBubble() ?? WorldArt.Marker();
            return isNotice ? FileArt.BubbleNotice() ?? talk : talk;
        }

        /// <summary>새 소식이 있는 주민은 '!' 말풍선, 아니면 일반 말풍선.</summary>
        public bool HasNotice {
            set {
                hasNotice = value;
                marker.sprite = MarkerSprite(MarkerIsNotice(hasNotice, false));
            }
        }

        /// <summary>말 걸 수 있는 주민은 가까이 가면 '!' 알림 말풍선으로 바뀐다.</summary>
        public static bool MarkerIsNotice(bool hasNotice, bool isNear) => hasNotice || isNear;

        /// <summary>'!' 는 가까이 가도 사라지지 않는다. 말 걸 게 없는 주민만 "말 걸기" 글자를 쓴다.</summary>
        public static bool ShowsMarker(bool wants) => wants;

        public static bool ShowsPromptText(bool wants, bool isNear) => isNear && !wants;

        public void SetFrames(Sprite[] newFrames) {
            frames = newFrames;
        }

        public void SetFps(float value) {
            fps = value;
        }

        public bool IsNear(Vector2 p) {
            return Vector2.Distance(p, transform.position) < TalkRadius;
        }

        private void Update() {
            var g = Game.I;
            body.sprite = frames[Mathf.FloorToInt(Time.time * fps) % frames.Length];
            near = false;
            if (g != null && g.Players[0] != null) {
                near = IsNear(g.Players[0].Position) || (!g.Players[1].Hidden && !g.Players[1].IsAi && IsNear(g.Players[1].Position));
            }
            prompt.gameObject.SetActive(ShowsPromptText(Wants, near));
            marker.enabled = ShowsMarker(Wants);   // 나타나고 사라질 뿐 움직이지 않는다
            marker.sprite = MarkerSprite(MarkerIsNotice(hasNotice, near && Wants));
        }
    }
}
