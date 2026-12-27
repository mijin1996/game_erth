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
        public Color shadowColor = new Color(0.10f, 0.07f, 0.18f, 1f);
        [Tooltip("낮 그림자 투명도")]
        [Range(0f, 1f)] public float dayAlpha = 0.34f;
        [Tooltip("밤 그림자 투명도 (낮보다 약하게)")]
        [Range(0f, 1f)] public float nightAlpha = 0.14f;
        [Tooltip("물체 그림 너비에 대한 그림자 너비 비율")]
        [Range(0.3f, 1.5f)] public float shadowWidthRatio = 0.85f;
        [Tooltip("그림자 높이 / 너비")]
        [Range(0.1f, 0.8f)] public float aspect = 0.32f;
        [Tooltip("낮에 오른쪽으로 밀리는 정도 (그림자 너비의 비율)")]
        [Range(0f, 0.5f)] public float dayShift = 0.12f;
        [Tooltip("낮에 가로로 늘어나는 배율 (밤은 1)")]
        [Range(1f, 2f)] public float dayStretch = 1.25f;

        [Header("윗면 밝은 띠 (건물 · 나무 · 바위 · 폐허 · 동굴)")]
        public Color topLightColor = new Color(1f, 0.98f, 0.88f, 1f);
        [Tooltip("낮 띠 세기 (밤에는 0)")]
        [Range(0f, 0.6f)] public float topLightStrength = 0.24f;
        [Tooltip("그림 높이에 대한 띠 높이 비율 (최소 2픽셀)")]
        [Range(0.05f, 0.5f)] public float bandRatio = 0.2f;

        [Header("화면 가장자리 비네트")]
        [Tooltip("낮 세기 (0.5가 상한)")]
        [Range(0f, 0.5f)] public float vignetteStrength = 0.26f;
        [Tooltip("밤에 이 배율로 줄인다 (낮밤 색조와 겹쳐도 과하지 않게)")]
        [Range(0f, 1f)] public float vignetteNightScale = 0.5f;
        [Range(0.05f, 1f)] public float vignetteSmoothness = 0.5f;

        /// <summary>설정의 '입체 효과' (Game 이 넣어 준다).</summary>
        public bool Enabled { get; private set; } = true;
        public bool Active => Enabled && isActiveAndEnabled;

        private static readonly List<FloorShadow> Shadows = new List<FloorShadow>();
        private static readonly List<TopLight> Tops = new List<TopLight>();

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
            }
            I.dirty = true;
        }

        private static SpriteRenderer FindBody(GameObject root) {
            foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(true)) {
                if (sr.name != FloorShadow.PieceName && sr.name != TopLight.PieceName) {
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
