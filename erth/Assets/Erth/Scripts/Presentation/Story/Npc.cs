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
        private float markerBaseY;
        private float fps = 1.6f;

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
            m.transform.localPosition = new Vector3(0f, markerHeight + BubbleLift, 0f);
            n.markerBaseY = markerHeight + BubbleLift;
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
        public const int BobSteps = 3;
        private const float BobSpeed = 5f;

        /// <summary>시간 t 에 말풍선이 기준에서 올라간 도트 칸 수 (0~BobSteps, 위아래로 왕복).</summary>
        public static int BobStep(float t) {
            return Mathf.FloorToInt(Mathf.PingPong(t * BobSpeed, BobSteps + 1f - 0.001f));
        }

        public static Sprite MarkerSprite(bool isNotice = false) {
            var talk = FileArt.TalkBubble() ?? WorldArt.Marker();
            return isNotice ? FileArt.BubbleNotice() ?? talk : talk;
        }

        /// <summary>새 소식이 있는 주민은 '!' 말풍선, 아니면 일반 말풍선.</summary>
        public bool HasNotice {
            set => marker.sprite = MarkerSprite(value);
        }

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
            bool near = false;
            if (g != null && g.Players[0] != null) {
                near = IsNear(g.Players[0].Position) || (!g.Players[1].Hidden && !g.Players[1].IsAi && IsNear(g.Players[1].Position));
            }
            prompt.gameObject.SetActive(near);
            marker.enabled = Wants && !near;
            // 기준 높이에서 도트 칸 단위로 오르내린다 (현재 높이에 더하면 프레임마다 쌓여 계속 올라간다)
            marker.transform.localPosition = new Vector3(0f, markerBaseY + BobStep(Time.time) * Map.Px, 0f);
        }
    }
}
