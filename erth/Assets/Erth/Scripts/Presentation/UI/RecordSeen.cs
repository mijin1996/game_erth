namespace Erth.UI {
    /// <summary>탭마다 '마지막으로 본 개수'를 맡아 두는 곳 (저장 방식은 밖에서 정한다).</summary>
    public interface IRecordSeenStore {
        int Get(RecordTab tab);
        void Set(RecordTab tab, int count);
    }

    /// <summary>책갈피의 빨간 N 규칙: 마지막으로 그 탭을 본 뒤 개수가 늘었으면 새 항목이 있다. 목표 · 재능은 해당 없음.</summary>
    public sealed class RecordSeen {
        private readonly IRecordSeenStore store;

        public RecordSeen(IRecordSeenStore store) {
            this.store = store;
        }

        public static bool CountsNew(RecordTab tab) {
            return tab == RecordTab.Story || tab == RecordTab.Collection || tab == RecordTab.Magic;
        }

        public bool HasNew(RecordTab tab, int count) {
            return CountsNew(tab) && count > store.Get(tab);
        }

        public void MarkSeen(RecordTab tab, int count) {
            if (CountsNew(tab)) {
                store.Set(tab, count);
            }
        }
    }

    /// <summary>PlayerPrefs 에 적는 보관소 — 저장 파일은 건드리지 않는다.</summary>
    public sealed class PlayerPrefsRecordSeenStore : IRecordSeenStore {
        private static string Key(RecordTab tab) => "erth.record.seen." + tab;

        public int Get(RecordTab tab) => UnityEngine.PlayerPrefs.GetInt(Key(tab), 0);

        public void Set(RecordTab tab, int count) {
            UnityEngine.PlayerPrefs.SetInt(Key(tab), count);
        }
    }
}
