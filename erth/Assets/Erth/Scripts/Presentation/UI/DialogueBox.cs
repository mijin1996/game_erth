using System;
using System.Collections.Generic;
using Erth.Domain.Model;
using Erth.Input;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>화면 아래 대화창. 글자가 한 자씩 나오고, X·Enter·패드 A/X·클릭·터치로 넘긴다. 열려 있는 동안 게임 정지.</summary>
    public sealed class DialogueBox : MonoBehaviour {
        private const float CharsPerSecond = 40f;

        private GameObject root;
        private Text speaker;
        private GameObject speakerTag;
        private Text body;
        private Text hint;
        private readonly Queue<DialogueLine> queue = new Queue<DialogueLine>();
        private Action onDone;
        private string full = "";
        private float shown;
        private int openedFrame;

        public bool IsOpen => root.activeSelf;

        /// <summary>대화가 닫힌 프레임. 같은 키 입력이 바로 공격·말 걸기로 이어지지 않게 한다.</summary>
        public int ClosedFrame { get; private set; } = -10;

        private void Awake() {
            var canvas = UiKit.MakeCanvas(transform, "DialogueCanvas", 50);
            var panel = UiKit.Box(canvas.transform, "Panel", new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(560f, 86f), UiKit.Panel);
            var frame = panel.gameObject.AddComponent<Outline>();
            frame.effectColor = UiKit.Gold;
            frame.effectDistance = new Vector2(2f, -2f);
            panel.gameObject.AddComponent<Button>().onClick.AddListener(Advance);
            // 말하는 사람 이름표: 패널 위에 걸친 코인색 꼬리표 (내레이션이면 숨김)
            var tag = UiKit.Box(panel.transform, "SpeakerTag", new Vector2(0f, 1f), new Vector2(12f, 13f), new Vector2(120f, 22f), UiKit.Gold);
            speakerTag = tag.gameObject;
            speaker = UiKit.Label(tag.transform, "Speaker", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(116f, 20f), 13, TextAnchor.MiddleCenter, UiKit.Theme.buttonText);
            UiKit.SetOutline(speaker, false);
            body = UiKit.Label(panel.transform, "Body", new Vector2(0f, 1f), new Vector2(14f, -16f), new Vector2(532f, 60f), 15, TextAnchor.UpperLeft, UiKit.Paper);
            hint = UiKit.Label(panel.transform, "Hint", new Vector2(1f, 0f), new Vector2(-10f, 4f), new Vector2(200f, 14f), 10, TextAnchor.LowerRight, new Color(1f, 1f, 1f, 0.6f), "▼ X / Enter / 클릭");
            root = panel.gameObject;
            root.SetActive(false);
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
            root.SetActive(true);
            openedFrame = Time.frameCount;
            Game.I.RequestPause(this);
            Next();
        }

        private void Next() {
            var line = queue.Dequeue();
            string me = Game.I.PlayerName;
            speaker.text = (line.Speaker ?? "").Replace("{me}", me);
            speakerTag.SetActive(speaker.text.Length > 0);
            full = (line.Text ?? "").Replace("{me}", me);
            shown = 0f;
            body.text = "";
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
                Game.I.Sfx.Play("pick");
                Next();
                return;
            }
            Finish();
        }

        private void Finish() {
            root.SetActive(false);
            ClosedFrame = Time.frameCount;
            Game.I.ReleasePause(this);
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
                if ((int)shown / 3 != before / 3) {
                    Game.I.Sfx.Play("step");
                }
            }
            hint.enabled = shown >= full.Length && Mathf.FloorToInt(Time.unscaledTime * 2f) % 2 == 0;
            if (Time.frameCount != openedFrame && ConfirmInput.Pressed()) {
                Advance();
            }
        }
    }
}
