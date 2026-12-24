using System.Collections.Generic;
using System.Linq;
using Erth.Domain.Model;
using Erth.Domain.Service;

namespace Erth {
    /// <summary>Game 의 이야기책 2권부터: 열림 · 장 진행 · 목표 글 (명세 add-volume-2-sea-story). 권 번호는 데이터의 id 이고, 바다 권의 id 는 지역 id 와 같다.</summary>
    public sealed partial class Game {
        private const int SeaNightPage = 2;   // 이 장(밤 물고기)을 끝내야 거북의 만이 열린다

        private VolumeState volumes = VolumeState.None;

        public VolumeState Volumes => volumes;
        public IReadOnlyList<string> CompletedVolumeIds => VolumeService.CompletedIds(Data.Volumes, volumes);
        private bool IsBookOneDone => Story.Stage == StoryStage.Done;

        private void RestoreVolumes(VolumeState state) {
            volumes = state ?? VolumeState.None;
        }

        public bool IsVolumeOpen(string id) {
            return id != null && VolumeService.IsOpen(Data.Volumes, volumes, id, IsBookOneDone);
        }

        public bool IsVolumePageDone(string id, int page) {
            return VolumeService.IsPageDone(Data.Volumes, volumes, id, page);
        }

        /// <summary>지금 하는 권(열렸고 아직 안 끝난 첫 권)과 그 권의 다음 장.</summary>
        public bool TryVolumePage(out VolumeSpec spec, out PageSpec page, out VolumeProgress progress) {
            foreach (var v in Data.Volumes) {
                int next = VolumeService.NextPage(v, volumes);
                if (next >= 0 && IsVolumeOpen(v.Id)) {
                    spec = v;
                    page = v.Pages[next];
                    progress = VolumeService.Of(volumes, v.Id);
                    return true;
                }
            }
            spec = null;
            page = null;
            progress = null;
            return false;
        }

        /// <summary>왼쪽 위 목표 창의 제목과 목표.</summary>
        public bool TryVolumeQuest(out (string title, string objective) quest) {
            quest = default;
            if (!TryVolumePage(out var spec, out var page, out var progress)) {
                return false;
            }
            int done = 0;
            foreach (bool p in progress.Pages) {
                done += p ? 1 : 0;
            }
            quest = ($"{spec.Name} {done}/{spec.Pages.Count}", VolumeService.Objective(page, progress));
            return true;
        }

        private void UpdateVolumes() {
            if (Dialogue.IsOpen) {
                return;
            }
            var step = VolumeService.Tick(Data.Volumes, volumes, IsBookOneDone, regions);
            volumes = step.State;
            foreach (var (id, index) in step.Completed) {
                var spec = Data.Volumes.First(v => v.Id == id);
                Fx.Play("page", Players[0].Position, 0f, "STORY!");
                Hud.Toast($"{spec.Name} 「{spec.Pages[index].Title}」 완성!");
                Save();
            }
            foreach (var spec in Data.Volumes) {
                if (IsVolumeOpen(spec.Id) && !VolumeService.Of(volumes, spec.Id).IsOpened) {
                    volumes = VolumeService.MarkOpened(Data.Volumes, volumes, spec.Id);
                    Fx.Play("page", Players[0].Position, 0f, "NEW BOOK");
                    SayDialogue("volume" + char.ToUpperInvariant(spec.Id[0]) + spec.Id.Substring(1), Save);
                    return;
                }
            }
        }

        private void RecordNightCatch() {
            volumes = VolumeService.RecordNightCatch(Data.Volumes, volumes);
        }
    }
}
