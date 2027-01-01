using System.Collections.Generic;
using UnityEngine;

namespace Erth.UI {
    /// <summary>
    /// 배치 모드의 ✓ 짓기 · ✗ 취소 단추를 이어 준다. 누르면 BuildMode 가 짓거나(못 지으면 이유만 안내) 배치 모드를 끝낸다.
    /// 자리는 BuildMode 가 매 프레임 건물의 화면 사각형을 넘겨 주면 BuildConfirmPlacer 가 정한다.
    /// </summary>
    public sealed partial class Overlays {
        private BuildConfirmView buildConfirm;
        private bool buildConfirmWired;

        /// <summary>단추가 씬에 없으면 만든다 (있으면 그대로). 편집기 메뉴에서도 부른다.</summary>
        public void EnsureBuildConfirm(Transform canvasT) {
            if (buildConfirm == null || buildConfirm.Root == null) {
                buildConfirm = BuildConfirmView.Build(canvasT);
                buildConfirmWired = false;
            }
            if (!buildConfirmWired) {
                buildConfirmWired = true;
                buildConfirm.Confirm.onClick.AddListener(() => Game.I?.Build.ConfirmOwner());
                buildConfirm.Cancel.onClick.AddListener(() => Game.I?.Build.Close());
            }
        }

        /// <summary>단추 누름 소리 — 씬에서 불러온 버튼에도 붙도록 Bind 가 한 번 부른다.</summary>
        private void AddBuildConfirmClickSounds() {
            buildConfirm.Confirm.onClick.AddListener(() => playClick());
            buildConfirm.Cancel.onClick.AddListener(() => playClick());
        }

        public void ShowBuildConfirm(Rect buildingScreen, bool canBuild) {
            if (buildConfirm == null || buildConfirm.Root == null) {
                return;
            }
            var safe = Screen.safeArea;
            var avoid = new List<Rect>();
            var hud = Game.I != null ? Game.I.Hud : null;
            if (hud != null) {
                avoid.Add(hud.ToastScreenRect());
                foreach (var b in new[] { hud.settingsButton, hud.recordButton, hud.buildButton, hud.questButton }) {
                    if (b != null && b.gameObject.activeInHierarchy) {
                        avoid.Add(ScreenRect((RectTransform)b.transform));
                    }
                }
            }
            buildConfirm.Show(buildingScreen, canBuild, canvas, new Vector2(Screen.width, Screen.height), safe, avoid);
        }

        public void HideBuildConfirm() {
            if (buildConfirm != null) {
                buildConfirm.Hide();
            }
        }

        private Rect ScreenRect(RectTransform r) {
            var corners = new Vector3[4];
            r.GetWorldCorners(corners);
            var cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            var min = RectTransformUtility.WorldToScreenPoint(cam, corners[0]);
            var max = RectTransformUtility.WorldToScreenPoint(cam, corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}
