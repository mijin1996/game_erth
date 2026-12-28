using System.Collections.Generic;
using Erth.Domain.Service;
using Erth.Input;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>
    /// 첫 5분 안내 화면: 움직이기 그림 · 갈 곳 위 노란 화살표 · 단계를 마칠 때 큰 두 단어 · 잠자기 키 그림.
    /// 무엇을 보일지는 GuideService 가 정하고, 여기는 그리기만 한다. 대화 · 메뉴가 열리면 숨는다 (겹침 방지).
    /// </summary>
    public sealed class FirstMinutesHud : MonoBehaviour {
        private const int CanvasOrder = 40;              // 대화(50) · 메뉴 아래, HUD 위
        private const float MoveDistance = 0.4f;         // 이만큼 움직이면 움직이기 그림이 사라짐 (칸)
        private const float BlinkSpeed = 5f;
        private const float RewardSeconds = 1.5f;
        private const float RewardPop = 0.25f;
        private const float RewardFade = 0.4f;
        private const int RewardFontSize = 34;
        private const float ArrowGap = 0.15f;            // 가리킬 자리(말풍선 · 머리 위)에서 더 띄우는 높이 (칸)
        private const float EdgeInset = 0.07f;           // 화면 밖일 때 가장자리에서 들이는 정도 (화면 비율)
        private const float WorldArrowTiles = 0.7f;      // 화면 안 화살표의 가로 폭 (칸)
        private const float WorldBobTiles = 0.12f;       // 화면 안 화살표가 까딱이는 높이 (칸)
        private const float ArrowScale = 2f;             // 도트 한 칸 = 기준 화면 2px (11×9 도트 → 22×18)
        private const int ArrowDotsWide = 11, ArrowDotsHigh = 9;
        private const int KeySize = 44;

        /// <summary>화살표 기본 크기 (기준 화면 px). 씬의 `Guide Arrow` 크기가 있으면 그 값이 우선.</summary>
        public const float EdgeInsetRatio = EdgeInset;

        /// <summary>화살표가 설 자리: 화면 안이면 inside, 밖이면 가장자리 선 위의 자리(화면 비율)와 돌릴 각.</summary>
        public readonly struct ArrowSpot {
            public readonly bool inside;
            public readonly Vector2 anchor;
            public readonly float rotation;   // 아래를 향한 그림을 이만큼 돌리면 대상 쪽을 가리킨다

            public ArrowSpot(bool inside, Vector2 anchor, float rotation) {
                this.inside = inside;
                this.anchor = anchor;
                this.rotation = rotation;
            }
        }

        /// <summary>대상의 화면 위치(viewport)로 화살표 자리를 정한다. 방향은 화면 가운데에서 대상 쪽이라 정확히 대상을 가리킨다.</summary>
        public static ArrowSpot Place(Vector3 view) {
            // 화면에 보이면(가장자리 띠 안쪽 포함) 머리 위 화살표 — 7% 선에 세우면 대상과 겹친다
            bool inside = view.z > 0f && view.x >= 0f && view.x <= 1f && view.y >= 0f && view.y <= 1f;
            if (inside) {
                return new ArrowSpot(true, new Vector2(view.x, view.y), 0f);
            }
            var dir = new Vector2(view.x - 0.5f, view.y - 0.5f);
            if (view.z < 0f) {
                dir = -dir;
            }
            if (dir.sqrMagnitude < 0.0001f) {
                dir = Vector2.down;
            }
            float k = (0.5f - EdgeInset) / Mathf.Max(Mathf.Abs(dir.x), Mathf.Abs(dir.y));
            var anchor = new Vector2(0.5f, 0.5f) + dir * k;
            return new ArrowSpot(false, anchor, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + 90f);
        }

        /// <summary>월드 화살표의 그리기 순서 — YSort 와 같은 규칙(아래가 앞)이라 더 아래 서 있는 캐릭터 뒤로 간다.</summary>
        public static int WorldOrder(float y) {
            return -Mathf.RoundToInt(y * 100f);
        }

        public static readonly Vector2 DefaultArrowSize = new Vector2(ArrowDotsWide, ArrowDotsHigh) * ArrowScale;

        public Canvas canvas;
        private RectTransform moveRoot, keyRoot;
        private CanvasGroup moveGroup;
        private Image arrow;
        private SpriteRenderer worldArrow;
        private Text reward;
        private bool moveWanted, moveShown;
        private Vector2 moveStart;
        private int moveKind = -1;
        private string keyShown;
        private readonly Queue<string> pendingRewards = new Queue<string>();
        private float rewardAt = -99f;
        private static Sprite arrowSprite;

        // ---------- 밖에서 부르는 곳 ----------
        /// <summary>새 게임 첫 플레이: 안내를 아직 안 본 사람에게만 움직이기 그림을 켠다.</summary>
        public void BeginMoveHint() {
            var g = Game.I;
            if (g != null && GuideService.ShouldHintMove(true, g.Settings.HelpSeen)) {
                moveWanted = true;
                moveShown = false;
            }
        }

        /// <summary>안내 한 단계를 마친 보상 말 (여럿이면 차례로).</summary>
        public void ShowReward(string word) {
            if (!string.IsNullOrEmpty(word)) {
                pendingRewards.Enqueue(word);
            }
        }

        // ---------- 만들기 ----------
        private void Build() {
            if (canvas == null) {
                var placed = transform.Find("FirstMinutesCanvas");
                canvas = placed != null ? placed.GetComponent<Canvas>() : UiKit.MakeCanvas(transform, "FirstMinutesCanvas", CanvasOrder);
            }
            canvas.GetComponent<GraphicRaycaster>().enabled = false;   // 눌림은 뒤 화면으로
            UiKit.FitDevice(canvas);
            CreateLayout(canvas.transform);
            // 그림은 실행 때 그리므로 비어 있을 때만 채운다 (크기 · 색은 씬 값 그대로)
            if (arrow.sprite == null) {
                arrow.sprite = ArrowSprite();
            }
            if (worldArrow == null) {
                var go = new GameObject("Guide Arrow World");
                worldArrow = go.AddComponent<SpriteRenderer>();
                worldArrow.sprite = ArrowSprite();
                worldArrow.color = arrow.color;
                go.SetActive(false);
            }
            moveRoot.gameObject.SetActive(false);
            keyRoot.gameObject.SetActive(false);
            arrow.gameObject.SetActive(false);
            reward.gameObject.SetActive(false);
        }

        /// <summary>안내 조각을 canvasT 아래에 놓는다 — 이미 있는 조각은 그대로 둔다 (씬에서 고친 크기 · 색이 우선). 편집기(씬에 빠진 조각 채우기)와 실행 때 같이 쓴다.</summary>
        public void CreateLayout(Transform canvasT) {
            canvas = canvasT.GetComponent<Canvas>();
            var c = new Vector2(0.5f, 0.5f);
            moveRoot = Piece("Move Hint") ?? UiKit.Area(canvasT, "Move Hint", c, Vector2.zero, new Vector2(1f, 1f));
            moveGroup = moveRoot.GetComponent<CanvasGroup>() ?? moveRoot.gameObject.AddComponent<CanvasGroup>();
            keyRoot = Piece("Key Hint") ?? UiKit.Area(canvasT, "Key Hint", c, Vector2.zero, new Vector2(1f, 1f));
            var arrowRect = Piece("Guide Arrow");
            if (arrowRect == null) {
                arrowRect = UiKit.Area(canvasT, "Guide Arrow", c, Vector2.zero, DefaultArrowSize);
                arrowRect.gameObject.AddComponent<Image>().color = UiKit.Gold;
            }
            arrow = arrowRect.GetComponent<Image>() ?? arrowRect.gameObject.AddComponent<Image>();
            arrow.raycastTarget = false;
            var placedReward = Piece("Reward");
            reward = placedReward != null ? placedReward.GetComponent<Text>() : UiKit.Label(canvasT, "Reward", c, Vector2.zero, new Vector2(520f, 60f), RewardFontSize, TextAnchor.MiddleCenter, UiKit.Gold);
            UiKit.SetOutline(reward, false);
            reward.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        private RectTransform Piece(string name) {
            return canvas.transform.Find(name) as RectTransform;
        }

        // 아래를 가리키는 평면 색 화살표 (외곽선 없음)
        private static Sprite ArrowSprite() {
            if (arrowSprite != null) {
                return arrowSprite;
            }
            const int width = ArrowDotsWide, headRows = 6, shaftRows = ArrowDotsHigh - 6;
            int height = headRows + shaftRows;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < height; y++) {
                for (int x = 0; x < width; x++) {
                    bool head = y < headRows && Mathf.Abs(x - width / 2) <= y;
                    bool shaft = y >= headRows && Mathf.Abs(x - width / 2) <= 1;
                    tex.SetPixel(x, y, head || shaft ? Color.white : Color.clear);
                }
            }
            tex.Apply();
            arrowSprite = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0f), width / WorldArrowTiles);
            return arrowSprite;
        }

        // ---------- 매 프레임 ----------
        private void Update() {
            var g = Game.I;
            if (g == null || !g.Running) {
                if (worldArrow != null) {
                    worldArrow.gameObject.SetActive(false);
                }
                return;
            }
            if (arrow == null) {
                Build();
            }
            // 대화 · 메뉴가 열려 있으면 모두 숨김 (보상 말은 닫힌 뒤에 보인다)
            bool hidden = g.Paused || g.Dialogue.IsOpen;
            canvas.enabled = !hidden;
            if (hidden) {
                worldArrow.gameObject.SetActive(false);
                return;
            }
            UpdateMoveHint(g);
            UpdateArrow(g);
            UpdateKeyHint(g);
            UpdateReward();
        }

        private void OnDestroy() {
            if (worldArrow != null) {
                Destroy(worldArrow.gameObject);
            }
        }

        private static bool IsTouch(Game g) => g.TouchControls != null && g.TouchControls.Enabled;

        // 장치: 0 키보드, 1 패드, 2 터치
        private static int DeviceKind(Game g) {
            return IsTouch(g) ? 2 : ActiveDevice.Kind == InputKind.Gamepad ? 1 : 0;
        }

        private void UpdateMoveHint(Game g) {
            if (!moveWanted) {
                return;
            }
            var player = g.Players[0];
            if (!moveShown) {
                moveShown = true;
                moveStart = player.Position;
                moveKind = -1;
                moveRoot.gameObject.SetActive(true);
            }
            if (Vector2.Distance(player.Position, moveStart) > MoveDistance) {
                moveWanted = false;
                moveRoot.gameObject.SetActive(false);
                g.ApplySettings(g.Settings.With(helpSeen: true));
                if (!IsTouch(g)) {
                    g.Hud.Toast($"조작은 {g.Guide.reopenKey} 키로 다시 볼 수 있어요");
                }
                return;
            }
            int kind = DeviceKind(g);
            if (kind != moveKind) {
                moveKind = kind;
                DrawMoveHint(kind);
            }
            moveGroup.alpha = 0.35f + 0.65f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * BlinkSpeed));
        }

        // 키보드는 W / A S D 십자, 패드는 왼쪽 스틱 글자 칸, 터치는 스틱 그림 (동그라미 + 점)
        private void DrawMoveHint(int kind) {
            for (int i = moveRoot.childCount - 1; i >= 0; i--) {
                Destroy(moveRoot.GetChild(i).gameObject);
            }
            moveRoot.anchorMin = moveRoot.anchorMax = kind == 2 ? new Vector2(0.2f, 0.3f) : new Vector2(0.5f, 0.3f);
            var c = new Vector2(0.5f, 0.5f);
            if (kind == 2) {
                var ring = UiKit.Circle(moveRoot, "Stick", c, Vector2.zero, KeySize * 2f, new Color(UiKit.Paper.r, UiKit.Paper.g, UiKit.Paper.b, 0.35f));
                ring.raycastTarget = false;
                UiKit.Circle(moveRoot, "Knob", c, Vector2.zero, KeySize * 0.9f, UiKit.Gold).raycastTarget = false;
                return;
            }
            if (kind == 1) {
                Cap(moveRoot, "Stick", "왼쪽 스틱", Vector2.zero, KeySize * 3f);
                return;
            }
            Cap(moveRoot, "W", "W", new Vector2(0f, KeySize + 4f), KeySize);
            Cap(moveRoot, "A", "A", new Vector2(-KeySize - 4f, 0f), KeySize);
            Cap(moveRoot, "S", "S", Vector2.zero, KeySize);
            Cap(moveRoot, "D", "D", new Vector2(KeySize + 4f, 0f), KeySize);
        }

        private static void Cap(Transform parent, string name, string text, Vector2 pos, float width) {
            var c = new Vector2(0.5f, 0.5f);
            var box = UiKit.Box(parent, "Key " + name, c, pos, new Vector2(width, KeySize), UiKit.Paper);
            box.raycastTarget = false;
            var label = UiKit.Label(box.transform, "Text", c, Vector2.zero, new Vector2(width, KeySize), 22, TextAnchor.MiddleCenter, UiKit.Theme.ink, text);
            UiKit.SetOutline(label, false);
        }

        // ---------- 화살표 ----------
        // 화면 안: 대상 머리 위에서 까딱이는 월드 화살표 (캐릭터 뒤). 화면 밖: 가장자리에서 대상 쪽을 가리키는 화면 화살표
        private void UpdateArrow(Game g) {
            var step = g.GuideProgress.Step;
            var target = GuideService.IsActive(g.GuideProgress) ? g.GuideTargetPosition(GuideService.TargetOf(step)) : null;
            bool hasTarget = target.HasValue && Camera.main != null;
            arrow.gameObject.SetActive(false);
            worldArrow.gameObject.SetActive(false);
            if (!hasTarget) {
                return;
            }
            var spot = Place(Camera.main.WorldToViewportPoint(target.Value));
            if (spot.inside) {
                float bob = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)) * WorldBobTiles;
                var at = target.Value + Vector2.up * (ArrowGap + bob);
                worldArrow.transform.position = new Vector3(at.x, at.y, 0f);
                worldArrow.sortingOrder = WorldOrder(at.y);
                worldArrow.gameObject.SetActive(true);
                return;
            }
            var rect = arrow.rectTransform;
            rect.anchorMin = rect.anchorMax = spot.anchor;
            rect.localEulerAngles = new Vector3(0f, 0f, spot.rotation);
            rect.anchoredPosition = Vector2.zero;
            arrow.gameObject.SetActive(true);
        }

        // ---------- 잠자기 키 그림 ----------
        private void UpdateKeyHint(Game g) {
            var step = g.GuideProgress.Step;
            bool sleepStep = GuideService.IsActive(g.GuideProgress) && GuideService.TargetOf(step) == GuideTarget.Home;
            bool show = sleepStep && g.IsAtSleepSpot(g.Players[0].Position);
            keyRoot.gameObject.SetActive(show);
            if (!show) {
                keyShown = null;
                return;
            }
            int kind = DeviceKind(g);
            string key = ControlHints.Name(GuideAction.Attack, kind == 2, "F", "공격");
            if (keyShown != kind + key) {
                keyShown = kind + key;
                for (int i = keyRoot.childCount - 1; i >= 0; i--) {
                    Destroy(keyRoot.GetChild(i).gameObject);
                }
                keyRoot.anchorMin = keyRoot.anchorMax = new Vector2(0.5f, 0.38f);
                Cap(keyRoot, key, key, Vector2.zero, Mathf.Max(KeySize, key.Length * 22f + 16f));
            }
        }

        // ---------- 보상 말 ----------
        private void UpdateReward() {
            float age = Time.unscaledTime - rewardAt;
            if (age >= RewardSeconds) {
                reward.gameObject.SetActive(false);
                if (pendingRewards.Count > 0) {
                    reward.text = pendingRewards.Dequeue();
                    rewardAt = Time.unscaledTime;
                    age = 0f;
                    reward.gameObject.SetActive(true);
                } else {
                    return;
                }
            }
            float pop = Mathf.Clamp01(age / RewardPop);
            float scale = pop < 1f ? Mathf.Lerp(0.6f, 1.15f, pop) : Mathf.Lerp(1.15f, 1f, Mathf.Clamp01((age - RewardPop) / 0.15f));
            reward.rectTransform.localScale = Vector3.one * scale;
            reward.rectTransform.anchorMin = reward.rectTransform.anchorMax = new Vector2(0.5f, 0.66f);
            float fade = 1f - Mathf.Clamp01((age - (RewardSeconds - RewardFade)) / RewardFade);
            var color = reward.color;
            color.a = fade;
            reward.color = color;
        }
    }
}
