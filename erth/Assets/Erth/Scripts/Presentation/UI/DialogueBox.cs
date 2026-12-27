using System;
using System.Collections.Generic;
using Erth.Domain.Model;
using Erth.Fx;
using Erth.Input;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>
    /// 화면 아래 대화창. 글자가 한 자씩 나오고, Next · Skip 버튼이나 확인 키(Enter · Space · F · 패드 A)로 넘어간다. 열려 있는 동안 게임 정지.
    /// 화면 조각(상자 · 그림 · 이름표 · 글 · 버튼)은 씬 오브젝트이며 하이어라키에서 옮기고 크기를 고친다.
    /// 씬에 조각이 없을 때만 <see cref="CreateLayout"/> 이 코드로 만든다.
    /// </summary>
    public sealed class DialogueBox : MonoBehaviour {
        private const float CharsPerSecond = 40f;
        private static readonly Vector2 ButtonSize = new Vector2(64f, 24f);
        // 처음 놓을 때의 크기 · 자리. 놓은 뒤에는 하이어라키의 Transform 값이 기준이다 (코드가 덮어쓰지 않음)
        private const float PanelWidth = 628f;
        private const float PanelShift = -0.5f;
        private const float PanelHeight = 120f;
        private const float PanelBottom = 10f;
        private const float Margin = 14f;
        private const float FaceSize = 66f;
        // 프롤로그 씬에서 맞춘 배치 (이 값이 기본이 된다)
        private const float FaceInset = 11.9f;   // 그림이 상자 안쪽 왼쪽에서 떨어진 거리
        private const float FaceBottom = 18.2f;
        private const float BodyLeft = 92.8f;
        private const float BodyBottom = 17.15f;
        private const float BodyTop = 23.95f;
        private const float TagWidth = 66f;
        private const float TagHeight = 18f;
        private const float TagInset = 12f;   // 이름표가 상자 왼쪽에서 떨어진 거리
        private const float TagRise = -10.6f;   // 이름표 윗선이 상자 윗선에서 떨어진 높이 (음수 = 상자 안쪽)

        [Header("대화창 조각 (하이어라키에서 고치기)")]
        public RectTransform panel;
        public GameObject speakerTag;
        public Text speaker;
        public Text body;
        public Image portrait;
        public Button nextButton;
        public Button skipButton;

        /// <summary>게임 · 프롤로그 씬이 넣어 주는 연결. 없으면 조용한 기본값.</summary>
        public IDialogueHost Host { get; set; } = new SilentDialogueHost();

        private readonly Queue<DialogueLine> queue = new Queue<DialogueLine>();
        private GameObject root;
        private Action onDone;
        private string full = "";
        private string voice = SoundBank.TalkNarration;
        private float shown;
        private int openedFrame;
        private bool bound;

        public bool IsOpen => root.activeSelf;

        /// <summary>대화가 닫힌 프레임. 같은 키 입력이 바로 공격·말 걸기로 이어지지 않게 한다.</summary>
        public int ClosedFrame { get; private set; } = -10;

        private void Awake() {
            Build();
        }

        /// <summary>씬에 놓인 조각을 잇는다 (없으면 만든다). 여러 번 불러도 한 번만 잇는다.</summary>
        public void Build() {
            if (panel == null) {
                var canvas = UiKit.MakeCanvas(transform, "DialogueCanvas", 50);
                CreateLayout(canvas.transform);
            }
            if (bound) {
                return;
            }
            bound = true;
            UiKit.FitDevice(panel.GetComponentInParent<Canvas>(true));
            nextButton.onClick.AddListener(() => {
                Host.PlaySfx("pick");
                Press(Advance);
            });
            skipButton.onClick.AddListener(() => {
                Host.PlaySfx("pick");
                Press(Skip);
            });
            root = panel.gameObject;
            root.SetActive(false);
        }

        /// <summary>대화창 조각을 canvas 아래에 놓는다. 편집기(씬에 빠진 조각 채우기)와 씬에 조각이 없을 때 쓴다.</summary>
        public void CreateLayout(Transform canvas) {
            var box = UiKit.Box(canvas, "Panel", new Vector2(0.5f, 0f), new Vector2(PanelShift, PanelBottom), new Vector2(PanelWidth, PanelHeight), UiKit.Panel);
            panel = box.rectTransform;
            // 글상자 오른쪽 위에 걸친 두 버튼 (PC · 모바일 같은 모양)
            nextButton = UiKit.MakeButton(panel, "Next", new Vector2(1f, 1f), new Vector2(-10f, 14f), ButtonSize, "Next", null);
            skipButton = UiKit.MakeButton(panel, "Skip", new Vector2(1f, 1f), new Vector2(-16f - ButtonSize.x, 14f), ButtonSize, "Skip", null);
            UiKit.Ghost(skipButton);
            nextButton.onClick.RemoveAllListeners();
            skipButton.onClick.RemoveAllListeners();
            // 대사일 때만: 상자 안쪽 왼쪽에 그림, 상자 윗선에 걸친 이름표 (설명이면 둘 다 숨김)
            var tag = UiKit.Box(panel, "SpeakerTag", new Vector2(0f, 1f), new Vector2(TagInset, TagRise), new Vector2(TagWidth, TagHeight), UiKit.Gold);
            speakerTag = tag.gameObject;
            speaker = UiKit.Label(tag.transform, "Speaker", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(TagWidth - 4f, 20f), 13, TextAnchor.MiddleCenter, UiKit.Theme.buttonText);
            UiKit.SetOutline(speaker, false);
            portrait = UiKit.Picture(panel, "Portrait", new Vector2(0f, 0f), new Vector2(FaceInset, FaceBottom), new Vector2(FaceSize, FaceSize), null);
            // 글은 상자 가장자리를 따라 늘어난다 — 상자 폭이 바뀌어도 여백이 같다
            body = UiKit.Label(panel, "Body", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, 15, TextAnchor.UpperLeft, UiKit.Paper);
            var b = body.rectTransform;
            b.anchorMin = Vector2.zero;
            b.anchorMax = Vector2.one;
            b.pivot = new Vector2(0.5f, 0.5f);
            ApplyDefaultLayout();
        }

        /// <summary>
        /// 상자 · 이름표 · 그림 · 글 · 버튼을 기본 배치로 맞춘다 (그림과 이름표는 상자 안쪽 왼쪽).
        /// 새로 놓을 때와 메뉴 erth → 대화창 배치 맞추기 에서만 쓰고, 실행 중에는 부르지 않는다.
        /// </summary>
        public void ApplyDefaultLayout() {
            Place(panel, new Vector2(0.5f, 0f), new Vector2(PanelShift, PanelBottom), new Vector2(PanelWidth, PanelHeight));
            Place(nextButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(-10f, 14f), ButtonSize);
            Place(skipButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(-16f - ButtonSize.x, 14f), ButtonSize);
            Place(speakerTag.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(TagInset, TagRise), new Vector2(TagWidth, TagHeight));
            Place(portrait.rectTransform, new Vector2(0f, 0f), new Vector2(FaceInset, FaceBottom), new Vector2(FaceSize, FaceSize));
            var b = body.rectTransform;
            b.anchorMin = Vector2.zero;
            b.anchorMax = Vector2.one;
            b.pivot = new Vector2(0.5f, 0.5f);
            b.offsetMin = new Vector2(BodyLeft, BodyBottom);
            b.offsetMax = new Vector2(-Margin, -BodyTop);
        }

        // 앵커 = 기준점(pivot) 으로 놓는다
        private static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size) {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        // 편집하려고 화면 밖으로 옮겨 둔 채 저장된 대화창은 열 때 제자리로 (화면 안에 둔 자리는 그대로)
        private const float DesignWidth = 640f, DesignHeight = 360f;

        /// <summary>아래 가운데 기준 대화창이 기준 화면(640×360) 안에 하나도 안 걸치면 true.</summary>
        public static bool IsParked(Vector2 anchoredPosition, Vector2 size) {
            float centerX = DesignWidth / 2f + anchoredPosition.x;
            bool outsideX = centerX + size.x / 2f < 0f || centerX - size.x / 2f > DesignWidth;
            bool outsideY = anchoredPosition.y + size.y < 0f || anchoredPosition.y > DesignHeight;
            return outsideX || outsideY;
        }

        private void KeepOnScreen() {
            if (panel.anchorMin == new Vector2(0.5f, 0f) && panel.anchorMax == panel.anchorMin
                && IsParked(panel.anchoredPosition, panel.sizeDelta)) {
                panel.anchoredPosition = new Vector2(PanelShift, PanelBottom);
            }
        }

        public void Show(IReadOnlyList<DialogueLine> lines, Action done = null) {
            queue.Clear();
            foreach (var l in lines) {
                queue.Enqueue(l);
            }
            onDone = done;
            if (queue.Count == 0) {
                Finish();
                return;
            }
            KeepOnScreen();
            root.SetActive(true);
            openedFrame = Time.frameCount;
            Host.Open(this);
            Next();
        }

        public void SetSpeaker(string name, Sprite face) {
            speaker.text = name;
            speakerTag.SetActive(name.Length > 0);
            portrait.sprite = face;
            portrait.gameObject.SetActive(face != null);
            // 상자의 크기 · 자리는 건드리지 않는다 — 하이어라키(Transform)에서 고친 값이 그대로 나온다
        }

        private void Next() {
            var line = queue.Dequeue();
            string me = Host.PlayerName;
            string who = line.Speaker ?? "";
            SetSpeaker(who.Replace("{me}", me), Host.FaceOf(who));
            voice = VoiceOf(who);
            full = FillNames((line.Text ?? "").Replace("{me}", me), me);
            shown = 0f;
            body.text = "";
        }

        // {이름} · {마을} 을 바꾼다 (게임이 있으면 마을 이름까지, 프롤로그에서는 이름만)
        private static string FillNames(string text, string me) {
            return Game.I != null ? Game.I.FillNames(text) : Erth.Domain.Service.VillageGrowthService.Fill(text, me == GameSession.DefaultName ? "" : me, "");
        }

        // 말하는 사람 → 글자 소리 (이름이 없는 설명글은 낮고 부드러운 소리)
        public static string VoiceOf(string speaker) {
            switch (speaker) {
                case "{me}":
                case "하루":
                case "낯선 아이": return SoundBank.TalkHaru;   // 하루를 소개하기 전 이름
                case "할머니": return SoundBank.TalkGrandma;
                case "보리": return SoundBank.TalkBori;
                case "모모": return SoundBank.TalkFire;
                case "수호자": return SoundBank.TalkBoss;
                case "수": return SoundBank.TalkSu;
                case "도리": return SoundBank.TalkDori;
                case "저울 도깨비": return SoundBank.TalkScale;
                case "파도 거북": return SoundBank.TalkTurtle;
                case "삐삐": return SoundBank.TalkPipi;
                case "눈먼 광대": return SoundBank.TalkClown;
                case "잿빛 왕": return SoundBank.TalkKing;
                default: return SoundBank.TalkNarration;
            }
        }

        private static bool IsSpoken(char c) {
            return !char.IsWhiteSpace(c) && !char.IsPunctuation(c);
        }

        private void Advance() {
            if (!IsOpen) {
                return;
            }
            if (shown < full.Length) {
                shown = full.Length;
                body.text = full;
                return;
            }
            if (queue.Count > 0) {
                Host.PlaySfx("pick");
                Next();
                return;
            }
            Finish();
        }

        private void Skip() {
            if (!IsOpen) {
                return;
            }
            queue.Clear();
            Finish();
        }

        // 누른 버튼이 선택된 채 남으면 Enter · 패드 A 가 버튼과 대화에 두 번 들어간다
        private static void Press(Action action) {
            EventSystem.current?.SetSelectedGameObject(null);
            action();
        }

        private void Finish() {
            root.SetActive(false);
            ClosedFrame = Time.frameCount;
            Host.Close(this);
            var done = onDone;
            onDone = null;
            done?.Invoke();
        }

        private void Update() {
            if (!IsOpen) {
                return;
            }
            if (shown < full.Length) {
                int before = (int)shown;
                shown = Mathf.Min(full.Length, shown + CharsPerSecond * Time.unscaledDeltaTime);
                body.text = full.Substring(0, (int)shown);
                // 두 글자마다 말하는 사람의 소리 (공백 · 문장부호는 쉼). 높이를 조금씩 달리해 기계 소리처럼 들리지 않게
                if ((int)shown / 2 != before / 2 && IsSpoken(full[Mathf.Clamp((int)shown - 1, 0, full.Length - 1)])) {
                    Host.PlaySfx(voice, UnityEngine.Random.Range(0.96f, 1.04f));
                }
            }
            AdvanceOnConfirm(ConfirmInput.Pressed(), Time.frameCount);
        }

        /// <summary>확인 키(Enter · Space · F · 패드 A)로 다음으로. 열린 프레임의 입력은 무시한다 (열게 한 키로 바로 넘어가지 않게). 넘겼으면 true.</summary>
        public bool AdvanceOnConfirm(bool pressed, int frame) {
            if (!pressed || !IsOpen || frame == openedFrame) {
                return false;
            }
            Advance();
            return true;
        }
    }
}
