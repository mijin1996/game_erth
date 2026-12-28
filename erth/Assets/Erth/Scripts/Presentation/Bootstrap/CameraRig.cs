using System.Collections;
using Erth.Domain.Service;
using Erth.Player;
using Erth.UI;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Erth {
    /// <summary>
    /// 플레이어 따라가기(2인이면 가운데), 화면 흔들림, 타격 순간 멈춤(히트스톱).
    /// Main 씬의 Main Camera 에 붙어 있어 인스펙터에서 값을 고칠 수 있다. 확대 · 축소는 Camera 의 Size.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraRig : MonoBehaviour {
        [Header("따라가기")]
        [Tooltip("클수록 플레이어를 빨리 따라가요 (1 = 느긋, 30 = 딱 붙음)")]
        [Range(1f, 30f)]
        public float followSharpness = 10f;

        [Tooltip("플레이어 기준으로 화면을 얼마나 옮겨 보여 줄지 (칸 단위, 예: y 1 = 위쪽을 더 보여 줌)")]
        public Vector2 offset;

        [Tooltip("맵 밖(바다 바깥)이 보이지 않게 화면을 맵 안에 묶기")]
        public bool clampToMap = true;

        [Header("타격감 (플레이 중에도 바로 반영)")]
        [Tooltip("화면 흔들림 세기 배율 · 1 = 기본, 0 = 끔")]
        [Range(0f, 3f)]
        public float shakeStrength = 1f;

        [Tooltip("흔들림 폭 (칸 단위)")]
        [Range(0f, 2f)]
        public float shakeAmplitude = 0.6f;

        [Tooltip("맞는 순간 멈춤(히트스톱) 길이 배율 · 1 = 기본, 0 = 끔")]
        [Range(0f, 3f)]
        public float hitStopStrength = 1f;

        [Header("건설 모드")]
        [Tooltip("건물을 놓는 동안 화면을 얼마나 가깝게 보여 줄지 (1 = 그대로, 작을수록 확대)")]
        [Range(0.3f, 1f)]
        public float buildZoom = 0.6f;

        private float baseSize;
        private float shake;
        private Coroutine stop;
        private Camera cam;
        private Camera cam2;        // 둘이서 플레이에서 갈라졌을 때 2P 화면
        private CoopDivider divider;
        private bool isSplit;

        private static readonly Rect LeftHalf = new Rect(0f, 0f, 0.5f, 1f);
        private static readonly Rect RightHalf = new Rect(0.5f, 0f, 0.5f, 1f);

        private void Awake() {
            cam = GetComponent<Camera>();
            baseSize = cam.orthographicSize;
        }

        public void SnapTo(Vector2 p) {
            var g = Game.I;
            Vector2 focus = p + offset;
            if (g != null && cam != null) {
                focus = Clamp(focus, g);
            }
            transform.position = new Vector3(focus.x, focus.y, transform.position.z);
            if (cam2 != null) {
                cam2.transform.position = new Vector3(focus.x, focus.y, cam2.transform.position.z);
            }
        }

        public void Shake(float amount) {
            if (Game.I != null && !Game.I.Settings.ScreenShake) {
                return;
            }
            shake = Mathf.Max(shake, amount * shakeStrength);
        }

        public void HitStop(float seconds) {
            var g = Game.I;
            seconds *= hitStopStrength;
            if (g == null || g.Paused || seconds <= 0f) {
                return;
            }
            float now = Time.realtimeSinceStartup;
            if (stop != null) {
                if (!ShouldRestartStop(now, stopUntil, seconds)) {
                    return;
                }
                StopCoroutine(stop);
            }
            stopUntil = now + seconds;
            stop = StartCoroutine(StopRoutine(seconds));
        }

        /// <summary>남은 멈춤보다 늦게 끝날 때만 새로 시작 — 긴 조합 멈춤이 짧은 타격에 끊기지 않게.</summary>
        public static bool ShouldRestartStop(float now, float until, float seconds) {
            return now + seconds > until;
        }

        private float stopUntil;

        private IEnumerator StopRoutine(float seconds) {
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(seconds);
            if (Game.I == null || !Game.I.Paused) {
                Time.timeScale = 1f;
            }
            stop = null;
        }

        private Vector2 Clamp(Vector2 focus, Game g) {
            return Clamp(focus, g, cam);
        }

        private Vector2 Clamp(Vector2 focus, Game g, Camera view) {
            if (!clampToMap) {
                return focus;
            }
            float halfH = view.orthographicSize;
            float halfW = halfH * view.aspect;
            float originX = g.RegionOrigin(g.CurrentRegion).x;
            focus.x = Mathf.Clamp(focus.x, originX + halfW, Mathf.Max(originX + halfW, originX + g.Map.Width - halfW));
            focus.y = Mathf.Clamp(focus.y, halfH, Mathf.Max(halfH, g.Map.Height - halfH));
            return focus;
        }

        private void LateUpdate() {
            var g = Game.I;
            if (g == null || g.Players[0] == null || !g.Running) {
                return;
            }
            bool building = g.Build != null && g.Build.IsOpen;
            var b = g.Players[1];
            bool coop = g.Mode == GameMode.LocalCoop && !building && b != null && !b.Hidden;
            if (coop && UpdateCoop(g, b)) {
                return;
            }
            SetSplit(false);
            float size = baseSize * (building ? buildZoom : 1f);
            if (coop) {
                var d = g.Players[0].Position - b.Position;
                size = baseSize * CoopViewService.Zoom(d.x, d.y, 2f * baseSize * FullAspect, 2f * baseSize);
            }
            cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, size, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
            Vector2 focus = building ? g.Build.CursorWorld : g.Players[0].Position;
            if (!building && b != null && !b.Hidden) {
                focus = (focus + b.Position) / 2f;
            }
            focus = Clamp(focus + offset, g);
            if (building) {
                // 지을 자리가 건설 막대(+설명 창) 뒤로 가지 않게 막대 위 가운데로 — 지도 끝에서도 밀어 준다
                focus.y += Erth.Village.BuildMode.FocusShift(new Rect(0f, 0f, Screen.width, Screen.height), g.Hud.BuildCoverScreenRect(), cam.orthographicSize);
            }
            Vector2 cur = transform.position;
            Vector2 next = Vector2.Lerp(cur, focus, 1f - Mathf.Exp(-followSharpness * Time.unscaledDeltaTime));
            if (shake > 0f) {
                shake -= Time.unscaledDeltaTime;
                next += Random.insideUnitCircle * shake * shakeAmplitude;
            }
            transform.position = new Vector3(next.x, next.y, transform.position.z);
        }

        private static float FullAspect => (float)Screen.width / Mathf.Max(1, Screen.height);

        // 둘이서: 멀어지면 화면을 둘로 가르고 각자 자기 캐릭터를 따라간다. 갈라졌으면 true (한 화면 따라가기는 건너뜀)
        private bool UpdateCoop(Game g, PlayerController b) {
            var d = g.Players[0].Position - b.Position;
            bool split = CoopViewService.ShouldSplit(isSplit, d.x, d.y, 2f * baseSize * FullAspect, 2f * baseSize);
            if (!split) {
                return false;
            }
            SetSplit(true);
            cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, baseSize, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
            cam2.orthographicSize = cam.orthographicSize;
            Follow(cam, g.Players[0].Position, g);
            Follow(cam2, b.Position, g);
            if (shake > 0f) {
                shake -= Time.unscaledDeltaTime;
            }
            return true;
        }

        private void Follow(Camera view, Vector2 target, Game g) {
            Vector2 focus = Clamp(target + offset, g, view);
            Vector2 cur = view.transform.position;
            Vector2 next = Vector2.Lerp(cur, focus, 1f - Mathf.Exp(-followSharpness * Time.unscaledDeltaTime));
            if (shake > 0f) {
                next += Random.insideUnitCircle * shake * shakeAmplitude;
            }
            view.transform.position = new Vector3(next.x, next.y, view.transform.position.z);
        }

        private void SetSplit(bool on) {
            if (on == isSplit) {
                return;
            }
            isSplit = on;
            if (on) {
                EnsureSecondCamera();
                cam.rect = LeftHalf;
                cam2.rect = RightHalf;
                cam2.transform.position = new Vector3(Game.I.Players[1].Position.x, Game.I.Players[1].Position.y, transform.position.z);
            } else {
                cam.rect = new Rect(0f, 0f, 1f, 1f);
            }
            if (cam2 != null) {
                cam2.gameObject.SetActive(on);
            }
            if (divider == null) {
                divider = gameObject.AddComponent<CoopDivider>();
            }
            divider.Show(on);
            Game.I.Hud.PlacePlayerPanels(on);
        }

        private void EnsureSecondCamera() {
            if (cam2 != null) {
                return;
            }
            var go = new GameObject("Camera P2");
            go.transform.SetParent(transform.parent, false);
            cam2 = go.AddComponent<Camera>();
            cam2.CopyFrom(cam);
            cam2.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        }
    }
}
