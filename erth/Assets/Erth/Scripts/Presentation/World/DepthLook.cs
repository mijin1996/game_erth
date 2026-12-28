using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Erth.World {
    /// <summary>
    /// 입체감 있는 픽셀 (add-depth-look): 바닥 그림자 · 윗면 밝은 띠 · 화면 가장자리 비네트를 한 곳에서 낮밤에 맞춰 갱신한다.
    /// 값은 모두 씬의 "DepthLook" 오브젝트 인스펙터에서 고친다 (코드는 씬에 없을 때만 만든다). 설정의 '입체 효과'로 끄면 모두 사라진다.
    /// 어둠 값이 0.02 이상 달라질 때만 다시 칠해서 모바일에서도 가볍다.
    /// </summary>
    public sealed class DepthLook : MonoBehaviour {
        public static DepthLook I { get; private set; }

        [Header("바닥 그림자 (빛은 왼쪽 위)")]
        public Color shadowColor = new Color(0.08f, 0.05f, 0.16f, 1f);
        [Tooltip("낮 그림자 투명도")]
        [Range(0f, 1f)] public float dayAlpha = 0.5f;
        [Tooltip("밤 그림자 투명도 (낮보다 약하게)")]
        [Range(0f, 1f)] public float nightAlpha = 0.22f;
        [Tooltip("물체 그림 너비에 대한 그림자 너비 비율")]
        [Range(0.3f, 1.5f)] public float shadowWidthRatio = 0.85f;
        [Tooltip("그림자 높이 / 너비")]
        [Range(0.1f, 0.8f)] public float aspect = 0.38f;
        [Tooltip("낮에 오른쪽으로 밀리는 정도 (그림자 너비의 비율)")]
        [Range(0f, 0.5f)] public float dayShift = 0.18f;
        [Tooltip("낮에 가로로 늘어나는 배율 (밤은 1)")]
        [Range(1f, 2f)] public float dayStretch = 1.4f;

        [Header("윗면 밝은 띠 (건물 · 나무 · 바위 · 동굴)")]
        public Color topLightColor = new Color(1f, 0.98f, 0.88f, 1f);
        [Tooltip("낮 띠 세기 (밤에는 0)")]
        [Range(0f, 0.6f)] public float topLightStrength = 0.5f;
        [Tooltip("그림 높이에 대한 띠 높이 비율 (최소 2픽셀)")]
        [Range(0.05f, 0.5f)] public float bandRatio = 0.2f;

        [Header("아랫면 그늘 (윗면 띠와 한 쌍 — 위는 밝고 아래는 어두워 덩어리로 보인다)")]
        public Color bottomShadeColor = new Color(0.12f, 0.07f, 0.26f, 1f);
        [Tooltip("낮 그늘 세기 (밤에는 절반)")]
        [Range(0f, 0.6f)] public float bottomShadeStrength = 0.3f;
        [Tooltip("그림 높이에 대한 그늘 높이 비율 (최소 2픽셀)")]
        [Range(0.05f, 0.5f)] public float bottomRatio = 0.25f;

        [Header("접지선 (물체가 바닥에 닿는 맨 아래 한두 줄을 짙게)")]
        [Tooltip("낮 접지선 세기 (밤에는 절반)")]
        [Range(0f, 0.8f)] public float contactStrength = 0.5f;
        [Tooltip("접지선 두께(픽셀)")]
        [Range(1, 3)] public int contactPixels = 1;

        [Header("시간대 색 (아침은 따뜻하게, 저녁은 주황으로)")]
        public Color morningTint = new Color(1f, 0.88f, 0.68f, 1f);
        public Color duskTint = new Color(1f, 0.62f, 0.38f, 1f);
        [Tooltip("따뜻함이 색에 반영되는 세기 (이전 0.35)")]
        [Range(0f, 1f)] public float tintStrength = 0.6f;

        [Header("불빛 (모닥불 · 등불 · 창문 · 마법)")]
        [Tooltip("밤 점 불빛의 밝기 배율 (1 = 이전 밝기)")]
        [Range(0.5f, 2.5f)] public float lightBoost = 1.5f;

        [Header("저사양 (메모리가 모자란 기기는 아랫면 그늘 · 불빛 보강 · 깜빡임을 끈다)")]
        [Tooltip("이 메모리(MB) 미만이면 부가 효과를 끈다 — 그림자 · 윗면 띠 · 비네트는 그대로")]
        public int extrasMinMemoryMb = 3000;

        [Header("화면 가장자리 비네트")]
        [Tooltip("낮 세기 (0.5가 상한)")]
        [Range(0f, 0.5f)] public float vignetteStrength = 0.38f;
        [Tooltip("밤에 이 배율로 줄인다 (낮밤 색조와 겹쳐도 과하지 않게)")]
        [Range(0f, 1f)] public float vignetteNightScale = 0.5f;
        [Range(0.05f, 1f)] public float vignetteSmoothness = 0.5f;

        /// <summary>설정의 '입체 효과' (Game 이 넣어 준다).</summary>
        public bool Enabled { get; private set; } = true;
        public bool Active => Enabled && isActiveAndEnabled;
        /// <summary>부가 효과(아랫면 그늘 · 불빛 보강 · 깜빡임)를 쓰는 기기인가 — 저사양이면 false.</summary>
        public bool Extras => extras;

        private static readonly List<FloorShadow> Shadows = new List<FloorShadow>();
        private static readonly List<TopLight> Tops = new List<TopLight>();

        private bool extras = true;
        private Vignette vignette;
        private Volume volume;
        private float lastNight = -1f;
        private bool lastActive;
        private bool dirty = true;

        public static void Register(FloorShadow s) {
            Shadows.Add(s);
        }

        public static void Unregister(FloorShadow s) {
            Shadows.Remove(s);
        }

        public static void Register(TopLight t) {
            Tops.Add(t);
        }

        public static void Unregister(TopLight t) {
            Tops.Remove(t);
        }

        private void Awake() {
            I = this;
            extras = DepthMath.UseExtras(SystemInfo.systemMemorySize, extrasMinMemoryMb);
            var volGo = new GameObject("Vignette Volume");
            volGo.transform.SetParent(transform, false);
            volume = volGo.AddComponent<Volume>();
            volume.isGlobal = true;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            vignette = profile.Add<Vignette>(true);
            vignette.color.Override(new Color(0.02f, 0.01f, 0.06f));
            vignette.rounded.Override(false);
            volume.sharedProfile = profile;
            var cam = Camera.main;
            if (cam != null) {
                cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            }
        }

        private void OnDestroy() {
            if (I == this) {
                I = null;
            }
            Shadows.Clear();
            Tops.Clear();
        }

        public void SetEnabled(bool on) {
            Enabled = on;
            dirty = true;
        }

        /// <summary>인스펙터에서 값을 고치면 바로 다시 칠한다.</summary>
        private void OnValidate() {
            dirty = true;
        }

        /// <summary>월드 물체에 그림자(와 윗면 띠)를 붙인다. 몸 그림은 root 아래 첫 SpriteRenderer. 입체 효과 기능이 없는 곳(테스트)에서는 아무것도 안 한다.</summary>
        public static void Shade(GameObject root, bool top) {
            if (I == null || root == null) {
                return;
            }
            var body = FindBody(root);
            if (body == null) {
                return;
            }
            FloorShadow.Attach(root, body);
            if (top) {
                TopLight.Attach(body);
                if (I.extras) {
                    TopLight.Attach(body, true);
                    TopLight.Attach(body, true, true);
                }
            }
            I.dirty = true;
        }

        private static SpriteRenderer FindBody(GameObject root) {
            foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(true)) {
                if (sr.name != FloorShadow.PieceName && sr.name != TopLight.PieceName && sr.name != TopLight.BottomPieceName && sr.name != TopLight.ContactPieceName) {
                    return sr;
                }
            }
            return null;
        }

        private void Update() {
            var g = Game.I;
            float night = g != null && g.DayNight != null ? g.DayNight.NightK : 0f;
            float step = DepthMath.Step(night);
            bool active = Active;
            bool changed = dirty || active != lastActive || !Mathf.Approximately(step, lastNight);
            dirty = false;
            lastActive = active;
            lastNight = step;
            foreach (var s in Shadows) {
                if (s.Tick(this) || changed) {
                    s.Light(this, step);
                }
            }
            foreach (var t in Tops) {
                t.Tick(this, step, changed);
            }
            if (changed) {
                float v = active ? DepthMath.VignetteIntensity(vignetteStrength, step, vignetteNightScale) : 0f;
                vignette.intensity.Override(v);
                vignette.smoothness.Override(vignetteSmoothness);
            }
        }
    }
}
