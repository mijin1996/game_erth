using System.Collections.Generic;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.Enemies;

namespace Erth {
    /// <summary>Game 의 연습 침공: 첫날 하루를 만난 뒤 한 번. 파손 · 골드 손실이 없다 (명세 update-early-combo-and-practice-raid).</summary>
    public sealed partial class Game {
        private readonly List<Enemy> practiceFoes = new List<Enemy>();
        private Invasion practice;
        private bool practiceDone;

        /// <summary>연습 중에는 쓰러져도 골드를 잃지 않는다.</summary>
        public bool IsPracticing => practice != null && practice.IsActive;

        private void ResetPractice() {
            foreach (var e in practiceFoes) {
                if (e != null) {
                    Destroy(e.gameObject);
                }
            }
            practiceFoes.Clear();
            practice = null;
            practiceDone = false;
        }

        private void UpdatePractice(float dt) {
            if (GuideProgress.Step != GuideStep.Raid || practiceDone || Invasion.IsActive || Dialogue.IsOpen) {
                return;
            }
            if (practice == null) {
                practice = Data.Invasion.StartPractice();
                Hud.Toast("연습 침공! 마을 동쪽을 하루와 함께 지켜요 — 마법을 섞으면 조합이 터져요");
                Sfx.Play(Erth.Fx.SoundBank.InvasionWarn);
            }
            practiceFoes.RemoveAll(e => e == null || e.Hp <= 0);
            var wave = practice.Tick(dt, practiceFoes.Count);
            if (wave != null) {
                practiceFoes.AddRange(Spawner.SpawnPractice(wave.Count, Data.Invasion.Practice.ShootRate));
            }
            if (practice.State == InvasionState.Won) {
                practiceDone = true;   // 다음 AdvanceGuide 에서 목표를 넘기고 보상을 준다
                practice = null;
            }
        }
    }
}
