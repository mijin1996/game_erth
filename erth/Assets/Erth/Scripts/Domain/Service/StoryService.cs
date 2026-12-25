using System;
using Erth.Domain.Model;

namespace Erth.Domain.Service {
    /// <summary>스토리 진행이 세계에서 알아야 하는 것만 묻는 창구 (ISP: 필요한 3가지만).</summary>
    public interface IStoryWorld {
        bool IsNight { get; }
        bool AnyPlayerInForest { get; }
        int CountBuilt(string id);
    }

    /// <summary>프롤로그부터 이야기책 1권까지의 진행 규칙. 페이지 조건은 데이터의 PageType으로 판단.</summary>
    public sealed class StoryService {
        private readonly GameConfig config;
        private bool[] pages;

        public StoryStage Stage { get; private set; }
        public float NightSeconds { get; private set; }
        public bool BoriFound { get; private set; }
        public bool BoriHome { get; private set; }
        public bool GuardianPurified { get; private set; }
        public float Gray { get; private set; }

        public event Action<StoryStage> StageChanged;
        public event Action<int> PageCompleted;
        public event Action BookCompleted;
        public event Action BoriMovedIn;

        public StoryService(GameConfig config) {
            this.config = config;
            pages = new bool[config.Story.Pages.Count];
            Gray = config.Rules.GrayStart;
            Stage = StoryStage.Intro;
        }

        public int PageCount => pages.Length;

        public int CompletedCount {
            get {
                int n = 0;
                foreach (bool p in pages) {
                    if (p) {
                        n++;
                    }
                }
                return n;
            }
        }

        public int NextPageIndex => Array.IndexOf(pages, false);

        public bool RiftsOpen => Stage != StoryStage.Done;

        public bool IsPageDone(int i) {
            return i >= 0 && i < pages.Length && pages[i];
        }

        public void FinishIntro() {
            if (Stage == StoryStage.Intro) {
                SetStage(StoryStage.TalkToGrandma);
            }
        }

        /// <summary>할머니에게 꽃씨를 받는다. 처음 한 번만 true.</summary>
        public bool TalkToGrandma(WalletService wallet) {
            if (Stage != StoryStage.TalkToGrandma) {
                return false;
            }
            foreach (var gift in config.Story.SeedGift) {
                wallet.Add(gift.Res, gift.Amount);
            }
            SetStage(StoryStage.PlantFlower);
            return true;
        }

        public void MeetHaru() {
            if (Stage == StoryStage.FindForest) {
                SetStage(StoryStage.Book);
            }
        }

        public void FindBori() {
            BoriFound = true;
        }

        public void PurifyGuardian() {
            GuardianPurified = true;
        }

        public void Restore(StorySnapshot s) {
            Stage = s.Stage;
            pages = new bool[config.Story.Pages.Count];
            if (s.Pages != null) {
                Array.Copy(s.Pages, pages, Math.Min(s.Pages.Length, pages.Length));
            }
            NightSeconds = s.NightSeconds;
            BoriFound = s.BoriFound;
            BoriHome = s.BoriHome;
            GuardianPurified = s.Guardian;
            Gray = Math.Max(0f, Math.Min(1f, s.Gray));
        }

        public StorySnapshot Snapshot() {
            return new StorySnapshot(Stage, (bool[])pages.Clone(), NightSeconds, BoriFound, BoriHome, GuardianPurified, Gray);
        }

        public void Tick(IStoryWorld world, float dt) {
            if (Stage == StoryStage.PlantFlower && world.CountBuilt("flower") >= 1) {
                Gray = config.Rules.GrayAfterBloom;
                SetStage(StoryStage.FindForest);
            }
            if (Stage != StoryStage.Book) {
                return;
            }
            if (BoriFound && !BoriHome && world.CountBuilt("house") > 0) {
                BoriHome = true;
                BoriMovedIn?.Invoke();
            }
            for (int i = 0; i < pages.Length && Stage == StoryStage.Book; i++) {
                if (!pages[i] && IsPageMet(config.Story.Pages[i], world, dt)) {
                    CompletePage(i);
                }
            }
            // 마지막 장 저장이 완성(Done)보다 먼저라, 그 틈에 끈 저장은 모든 장이 끝난 채 Book 에 남는다
            if (Stage == StoryStage.Book && pages.Length > 0 && NextPageIndex < 0) {
                FinishBook();
            }
        }

        private bool IsPageMet(PageSpec page, IStoryWorld world, float dt) {
            switch (page.Type) {
                case PageType.BuildCount:
                    return world.CountBuilt(page.Target) >= page.Count;
                case PageType.RescueNpc:
                    return BoriHome;
                case PageType.PurifyBoss:
                    return GuardianPurified;
                case PageType.NightInZone:
                    if (world.IsNight && world.AnyPlayerInForest) {
                        NightSeconds += dt;
                    }
                    return NightSeconds >= page.Seconds;
                default:
                    return false;
            }
        }

        private void CompletePage(int i) {
            pages[i] = true;
            Gray = Math.Max(0f, Gray - config.Rules.GrayPerPage);
            PageCompleted?.Invoke(i);
            if (NextPageIndex < 0) {
                FinishBook();
            }
        }

        private void FinishBook() {
            Gray = 0f;
            SetStage(StoryStage.Done);
            BookCompleted?.Invoke();
        }

        private void SetStage(StoryStage stage) {
            Stage = stage;
            StageChanged?.Invoke(stage);
        }
    }
}
