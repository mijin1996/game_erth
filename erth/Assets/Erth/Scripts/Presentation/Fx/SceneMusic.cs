using Erth.Data.Repository;
using UnityEngine;

namespace Erth.Fx {
    /// <summary>
    /// 타이틀 · 캐릭터 만들기 · 프롤로그 씬의 배경음. 곡은 인스펙터의 clip, 재생은 같은 오브젝트의 AudioSource.
    /// 다음 씬에도 같은 곡이면 끊지 않고 이어 가고, 다른 곡이면 바꾼다. 플레이 씬(Sfx)이 시작되면 멈춘다.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class SceneMusic : MonoBehaviour {
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 0.35f;

        private static SceneMusic current;

        private void Awake() {
            if (current != null && current.clip == clip) {
                Destroy(gameObject);   // 같은 곡: 이미 나오는 것을 이어 간다
                return;
            }
            if (current != null) {
                Destroy(current.gameObject);
            }
            current = this;
            var source = GetComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.playOnAwake = false;
            source.volume = volume * new PlayerPrefsSettingsRepository().Load().Music;
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
            if (clip != null) {
                source.Play();
            }
        }

        /// <summary>음량 창에서 바꾼 음악 크기를 지금 나오는 곡에 바로 적용한다.</summary>
        public static void SetVolume(float level) {
            if (current != null) {
                current.GetComponent<AudioSource>().volume = current.volume * level;
            }
        }

        public static void StopAll() {
            if (current != null) {
                Destroy(current.gameObject);
            }
            current = null;
        }
    }
}
