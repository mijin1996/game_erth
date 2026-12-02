using System;
using System.Collections.Generic;
using Erth.Domain.Service;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Erth.World {
    /// <summary>
    /// 현실 시계로 낮밤 밝기를 정한다 (URP 2D Global Light 2D).
    /// 이야기 진행에 따른 회색 세상(채도)과 쓰러짐 연출도 여기서 Volume으로 처리.
    /// </summary>
    public sealed class DayNight : MonoBehaviour {
        public bool FastMode { get; private set; }
        public float Hour { get; private set; } = 12f;
        public bool IsNight { get; private set; }
        public LightState State { get; private set; }

        private Light2D globalLight;
        private ColorAdjustments color;
        private float fastHour;
        private readonly List<(Light2D light, float baseIntensity)> pointLights = new List<(Light2D, float)>();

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

        public GameObject AddPointLight(Transform parent, Color c, float radius, float intensity) {
            var go = new GameObject("Light");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            var l = go.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point;
            l.color = c;
            l.pointLightOuterRadius = radius;
            l.pointLightInnerRadius = radius * 0.15f;
            l.intensity = 0f;
            pointLights.Add((l, intensity));
            return go;
        }

        public void ToggleFast() {
            FastMode = !FastMode;
            fastHour = Hour;
        }

        private void Update() {
            var g = Game.I;
            if (g == null) {
                return;
            }
            if (FastMode) {
                fastHour = (fastHour + Time.deltaTime * 24f / 120f) % 24f;
                Hour = fastHour;
            } else {
                var now = DateTime.Now;
                Hour = now.Hour + now.Minute / 60f + now.Second / 3600f;
            }
            float nightDark = g.Data.Rules.NightDarkness;
            State = DayNightService.Evaluate(Hour, g.Data.DayNight, nightDark);
            IsNight = DayNightService.IsNight(State, nightDark);
            globalLight.intensity = 1f - State.Darkness;
            globalLight.color = Color.Lerp(Color.white, new Color(0.55f, 0.6f, 1f), State.Darkness / Mathf.Max(0.01f, nightDark));
            float lightK = nightDark <= 0f ? 0f : State.Darkness / nightDark;
            pointLights.RemoveAll(p => p.light == null);
            foreach (var p in pointLights) {
                p.light.intensity = p.baseIntensity * lightK;
            }
            ApplyColor(g);
        }

        private void ApplyColor(Game g) {
            var me = g.Players[0];
            bool dim = g.Over || (me != null && me.IsDown);
            float gray = g.Story == null ? 0f : g.Story.Gray;
            if (dim) {
                gray = Mathf.Max(gray, 0.75f);
            }
            color.saturation.Override(-100f * gray);
            color.postExposure.Override(dim ? -0.6f : 0f);
            color.colorFilter.Override(Color.Lerp(Color.white, new Color(1f, 0.75f, 0.55f), State.Warmth * 0.35f));
        }
    }
}
