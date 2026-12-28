using System.Collections.Generic;
using Erth.Domain.Model;
using Erth.Domain.Service;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Erth.World {
    /// <summary>
    /// 게임 시계로 낮밤 밝기를 정한다 (URP 2D Global Light 2D).
    /// 이야기 진행에 따른 회색 세상(채도)과 쓰러짐 연출도 여기서 Volume으로 처리.
    /// </summary>
    public sealed class DayNight : MonoBehaviour {
        public ClockState Clock { get; private set; } = ClockState.Start;
        public float Hour { get; private set; }
        public bool IsNight { get; private set; }
        public LightState State { get; private set; }
        /// <summary>지금 보이는 어둠 0(낮) ~ 1(한밤). 그림자 · 윗면 띠 · 비네트가 따른다 (동굴 어둠 포함).</summary>
        public float NightK { get; private set; }

        private const float NoonHour = 12f;
        private static readonly Color RAIN_TINT = new Color(0.78f, 0.86f, 1f);

        private Light2D globalLight;
        private ColorAdjustments color;
        private readonly List<(Light2D light, float baseIntensity, float flicker, float seed)> pointLights = new List<(Light2D, float, float, float)>();

        private void Awake() {
            var lightGo = new GameObject("Global Light 2D");
            lightGo.transform.SetParent(transform, false);
            globalLight = lightGo.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.intensity = 1f;

            var volGo = new GameObject("Global Volume");
            volGo.transform.SetParent(transform, false);
            var volume = volGo.AddComponent<Volume>();
            volume.isGlobal = true;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            color = profile.Add<ColorAdjustments>(true);
            volume.sharedProfile = profile;
            var cam = Camera.main;
            if (cam != null) {
                cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            }
        }

        /// <summary>새 이야기 · 이어 하기 때 저장된 시각으로 맞춘다.</summary>
        public void Restore(ClockState clock) {
            Clock = clock;
        }

        /// <summary>잠자기: 다음 날 아침으로.</summary>
        public void Sleep() {
            int ended = Clock.Day;
            // 1웨이브 전에 자면 침공은 없던 일이 된다 (성공 · 실패 뒤에도 같다)
            Game.I.Invasion.Abort();
            Clock = DayClockService.Sleep(Clock);
            Game.I.OnNewDay(ended);
        }

        /// <summary>flicker: 불꽃 광원(모닥불 · 등불)만 아주 약하게 흔들리는 폭 (0 이면 안 흔들림).</summary>
        public GameObject AddPointLight(Transform parent, Color c, float radius, float intensity, float flicker = 0f) {
            var go = new GameObject("Light");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            var l = go.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point;
            l.color = c;
            l.pointLightOuterRadius = radius;
            l.pointLightInnerRadius = radius * 0.15f;
            l.intensity = 0f;
            pointLights.Add((l, intensity, flicker, pointLights.Count));
            return go;
        }

        private void Update() {
            var g = Game.I;
            if (g == null) {
                return;
            }
            var spec = g.Data.DayNight.Clock;
            if (g.Running && !g.Paused && g.IsClockRunning) {
                int day = Clock.Day;
                Clock = DayClockService.Advance(Clock, Time.deltaTime, spec);
                if (Clock.Day != day) {
                    g.OnNewDay(day);
                }
            }
            Hour = DayClockService.Hour(Clock, spec);
            float nightDark = g.Data.Rules.NightDarkness;
            State = DayNightService.Evaluate(Hour, g.Data.DayNight, nightDark);
            IsNight = DayNightService.IsNight(State, nightDark);
            // 동굴 안에서는 낮에도 약한 어둠을 깐다 (값은 데이터 cave.darkness, 밤보다 약함). 밤 판정은 바깥 시각 그대로
            var shown = g.IsInCave ? DayNightService.InCave(State, g.Data.Cave.Darkness, nightDark) : State;
            globalLight.intensity = 1f - shown.Darkness;
            globalLight.color = Color.Lerp(Color.white, new Color(0.55f, 0.6f, 1f), shown.Darkness / Mathf.Max(0.01f, nightDark));
            float lightK = nightDark <= 0f ? 0f : shown.Darkness / nightDark;
            NightK = lightK;
            pointLights.RemoveAll(p => p.light == null);
            var look = DepthLook.I;
            float boost = look != null && look.Active ? DepthMath.LightScale(look.Extras, look.lightBoost) : 1f;
            bool flick = look != null && look.Active && look.Extras && !g.Paused;
            foreach (var p in pointLights) {
                float shake = flick ? DepthMath.Flicker(Time.time, p.flicker, p.seed) : 1f;
                p.light.intensity = p.baseIntensity * lightK * boost * shake;
            }
            ApplyColor(g);
        }

        private void ApplyColor(Game g) {
            var me = g.Players[0];
            bool dim = me != null && me.IsDown;
            float gray = g.Story == null ? 0f : g.Story.Gray;
            if (dim) {
                gray = Mathf.Max(gray, 0.75f);
            }
            color.saturation.Override(-100f * gray);
            color.postExposure.Override(dim ? -0.6f : 0f);
            var look = g.DepthLook;
            var tint = look != null && look.Active
                ? DepthMath.WarmTint(State.Warmth, Hour < NoonHour, look.morningTint, look.duskTint, look.tintStrength)
                : Color.Lerp(Color.white, new Color(1f, 0.75f, 0.55f), State.Warmth * 0.35f);
            color.colorFilter.Override(g.IsRaining ? tint * RAIN_TINT : tint);
        }
    }
}
