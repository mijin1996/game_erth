using System;
using System.Collections.Generic;
using System.Linq;
using Erth.Domain.Model;
using Erth.Domain.Service;
using Erth.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.Tests.UI {
    public class RecordBookTests {
        // ---------- 탭 · 배치
        private static readonly RecordBookLayout[] Both = { RecordBookLayout.Landscape, RecordBookLayout.Portrait };

        private static Rect Inside(RecordBookLayout l) => new Rect(0f, 0f, l.Window.x, l.Window.y);

        [Test]
        public void 탭은_이야기_목표_수집_마법_재능_순서로_다섯_개다() {
            Assert.AreEqual(new[] { "이야기", "목표", "수집", "마법", "재능" }, RecordLayout.TabNames);
            Assert.AreEqual(RecordTab.Collection, (RecordTab)2);
            Assert.AreEqual(RecordTab.Magic, (RecordTab)3);
        }

        [TestCaseSource(nameof(Both))]
        public void 탭은_서로_겹치지_않고_고른_탭이_더_튀어나오며_배지는_탭에_걸친다(RecordBookLayout l) {
            for (int i = 0; i < RecordLayout.TabCount; i++) {
                var plain = l.TabRect(i, false);
                var chosen = l.TabRect(i, true);
                Assert.AreEqual(chosen, l.TabSlot(i), "자리는 고른 탭 크기로 고정");
                Assert.Less(l.IsPortrait ? chosen.y : chosen.x, l.IsPortrait ? plain.y : plain.x, "고른 탭이 더 나온다");
                Assert.IsTrue(Inside(l).Contains(chosen.min) && Inside(l).Contains(chosen.max - Vector2.one * 0.01f), "창 안");
                Assert.IsTrue(l.BadgeRect(i).Overlaps(chosen), "배지가 탭에 걸친다");
                Assert.GreaterOrEqual(l.BadgeRect(i).x, 0f);
                Assert.GreaterOrEqual(l.BadgeRect(i).y, -3f);
                if (i > 0) {
                    Assert.IsFalse(l.TabSlot(i).Overlaps(l.TabSlot(i - 1)), "탭끼리 겹치지 않는다");
                }
            }
        }

        [TestCaseSource(nameof(Both))]
        public void 격자는_다섯_열_네_줄_스무_칸이고_쪽_안에서_겹치지_않는다(RecordBookLayout l) {
            Assert.AreEqual(5, RecordBookLayout.Columns);
            Assert.AreEqual(20, RecordBookLayout.GridPerPage);
            var cells = Enumerable.Range(0, RecordBookLayout.GridPerPage).Select(i => l.GridCell(i)).ToList();
            foreach (var c in cells) {
                Assert.GreaterOrEqual(c.x, l.ContentMinX);
                Assert.LessOrEqual(c.xMax, l.ContentMaxX);
                Assert.LessOrEqual(c.yMax, l.GridBottom);
            }
            for (int i = 0; i < cells.Count; i++) {
                for (int j = i + 1; j < cells.Count; j++) {
                    Assert.IsFalse(cells[i].Overlaps(cells[j]), $"{i} 과 {j}");
                }
            }
        }

        [TestCaseSource(nameof(Both))]
        public void 목록은_한_줄에_한_칸이고_한_쪽에_여섯_줄이며_쪽_안에_들어간다(RecordBookLayout l) {
            Assert.AreEqual(RecordBookLayout.ListPerPage, RecordBookLayout.PerPage(1));
            Assert.AreEqual(RecordBookLayout.GridPerPage, RecordBookLayout.PerPage(5));
            for (int i = 0; i < RecordBookLayout.ListPerPage; i++) {
                var row = l.ListCell(i);
                Assert.LessOrEqual(row.yMax, l.GridBottom);
                Assert.GreaterOrEqual(row.x, l.ContentMinX);
                Assert.LessOrEqual(row.xMax, l.ContentMaxX);
                if (i > 0) {
                    Assert.IsFalse(row.Overlaps(l.ListCell(i - 1)));
                }
            }
        }

        [TestCaseSource(nameof(Both))]
        public void 글_자리는_서로_겹치지_않고_창_안에_있다(RecordBookLayout l) {
            var named = new (string, Rect)[] {
                ("제목", l.Title), ("개수", l.Count), ("닫기", l.Close), ("이전", l.Prev), ("다음", l.Next), ("왼쪽 번호", l.LeftNumber), ("오른쪽 번호", l.RightNumber),
                ("그림", l.Picture), ("이름", l.DetailTitle), ("줄", l.DetailLines), ("본문", l.Body), ("상자", l.Note), ("하루", l.Haru),
            };
            foreach (var (name, r) in named) {
                Assert.IsTrue(Inside(l).Contains(r.min) && Inside(l).Contains(r.max - Vector2.one * 0.01f), name + " 창 안");
            }
            for (int i = 0; i < named.Length; i++) {
                for (int j = i + 1; j < named.Length; j++) {
                    Assert.IsFalse(named[i].Item2.Overlaps(named[j].Item2), $"{named[i].Item1} 과 {named[j].Item1} 이 겹친다");
                }
            }
            for (int c = 0; c < RecordBookLayout.MaxChips; c++) {
                Assert.IsFalse(l.ChipRect(c).Overlaps(l.Title) || l.ChipRect(c).Overlaps(l.Count) || l.ChipRect(c).Overlaps(l.GridCell(0)), "분류 " + c);
                Assert.LessOrEqual(l.ChipRect(c).xMax, l.ContentMaxX + 8f);
            }
        }

        [Test]
        public void 세로_화면은_쌓인_자리이고_폭에_맞춰_키우며_가로는_그대로다() {
            Assert.AreSame(RecordBookLayout.Portrait, RecordBookLayout.For(new Vector2(360f, 640f)));
            Assert.AreSame(RecordBookLayout.Landscape, RecordBookLayout.For(new Vector2(640f, 360f)));
            var tall = RecordBookLayout.Portrait;
            var canvas = new Vector2(640f, 1138f);   // 360×640 화면을 기준 폭 640 으로 늘린 캔버스
            float scale = tall.FitScale(canvas);
            Assert.Greater(scale, 1.5f, "가로 모양 그대로 작게 뜨지 않는다");
            Assert.LessOrEqual(tall.Window.x * scale, canvas.x + 0.01f);
            Assert.LessOrEqual(tall.Window.y * scale, canvas.y + 0.01f);
            Assert.Greater(tall.Window.x * scale, canvas.x * 0.9f, "폭을 거의 채운다");
            Assert.Less(tall.Picture.y, tall.Window.y);
            Assert.Greater(tall.Picture.y, tall.GridBottom, "아래 쪽은 위 쪽 밑에 쌓인다");
            Assert.AreEqual(1f, RecordBookLayout.Landscape.FitScale(new Vector2(1000f, 500f)));
        }

        [Test]
        public void 작은_칸의_잠긴_글은_뜻이_남는_짧은_말이고_두_줄_안에_들어온다() {
            Assert.AreEqual("하루", new BookTile { Hint = "하루를 만나면" }.ShortHint, "조사를 뗀 한 단어");
            Assert.AreEqual("마을의 씨앗", new BookTile { Hint = "'마을의 씨앗' 완성 시" }.ShortHint, "따옴표 안 이름");
            Assert.AreEqual("밭", new BookTile { Hint = "밭 · 봄" }.ShortHint, "첫 마디만");
            var tooLong = new BookTile { Hint = "'아주아주 길고 긴 이야기 이름' 완성 시" }.ShortHint;
            Assert.LessOrEqual(tooLong.Length, BookTile.ShortHintMax + 1);
            StringAssert.EndsWith("…", tooLong);
            foreach (var text in new[] { "하루를 만나면", "'마을의 씨앗' 완성 시", "밭 · 봄", "" }) {
                var hint = new BookTile { Hint = text }.ShortHint;
                StringAssert.DoesNotContain("…", hint, text + " 는 줄임 없이 보여야 한다");
            }
        }

        [Test]
        public void 잠긴_마법_칸은_몇_쪽_완성_또는_하루_만남으로_짧게_뜻이_보인다() {
            var els = new[] {
                new ElementSpec("fire", "fire", "fire", "불꽃", SpellShape.Bolt, new[] { "#fff", "#fff", "#fff" }, 3, 4, 1f, 1f, 1f, 0f, 0f, UnlockType.Stage, 4, "d", "l"),
                new ElementSpec("frost", "frost", "frost", "서리", SpellShape.Bolt, new[] { "#fff", "#fff", "#fff" }, 3, 4, 1f, 1f, 1f, 0f, 0f, UnlockType.Page, 1, "d", "l"),
            };
            var page = RecordPages.Magic(els, new HashSet<string>(), i => "곰 아저씨네 빵 냄새", new ComboSpec[0], id => id, new HashSet<string>(), 0);
            Assert.AreEqual("하루 만남", page.Tiles[0].ShortHint);
            Assert.AreEqual("2쪽 완성", page.Tiles[1].ShortHint);
            StringAssert.Contains("빵 냄새", page.Tiles[1].Hint, "자세한 조건은 그대로 상세 쪽에");
        }

        [TestCaseSource(nameof(Both))]
        public void 아래_줄_단추는_서로_간격이_있고_쪽_번호와도_붙지_않는다(RecordBookLayout l) {
            var buttons = new[] { l.Prev, l.Close, l.Next };
            for (int i = 0; i < buttons.Length; i++) {
                for (int j = i + 1; j < buttons.Length; j++) {
                    Assert.GreaterOrEqual(HorizontalGap(buttons[i], buttons[j]), RecordBookLayout.MinButtonGap, $"단추 {i} 와 {j}");
                }
            }
            Assert.GreaterOrEqual(HorizontalGap(l.Close, l.LeftNumber), RecordBookLayout.MinButtonGap, "닫기와 왼쪽 번호");
            Assert.GreaterOrEqual(HorizontalGap(l.Close, l.RightNumber), RecordBookLayout.MinButtonGap, "닫기와 오른쪽 번호");
        }

        private static float HorizontalGap(Rect a, Rect b) {
            return Mathf.Max(a.xMin - b.xMax, b.xMin - a.xMax);
        }

        [TestCaseSource(nameof(Both))]
        public void 글_칸과_단추는_쪽_안에_있어_표지와_종이_단면에_가려지지_않는다(RecordBookLayout l) {
            var rects = new List<(string, Rect)> {
                ("제목", l.Title), ("개수", l.Count), ("닫기", l.Close), ("이전", l.Prev), ("다음", l.Next), ("그림", l.Picture), ("본문", l.Body), ("상자", l.Note),
            };
            for (int i = 0; i < RecordBookLayout.GridPerPage; i++) {
                rects.Add(("격자 " + i, l.GridCell(i)));
            }
            for (int i = 0; i < RecordBookLayout.ListPerPage; i++) {
                rects.Add(("목록 " + i, l.ListCell(i)));
            }
            for (int i = 0; i < RecordBookLayout.MaxChips; i++) {
                rects.Add(("분류 " + i, l.ChipRect(i)));
            }
            foreach (var (name, r) in rects) {
                Assert.IsTrue(l.PageArea.Contains(r.min) && l.PageArea.Contains(r.max - Vector2.one * 0.01f), name + " 이 쪽 밖으로 나간다");
            }
        }

        [TestCase(1)]
        [TestCase(RecordBookLayout.Columns)]
        public void 세로는_칸이_적으면_칸이_늘어_위_쪽이_덜_비고_칸끼리_겹치거나_쪽을_넘지_않는다(int columns) {
            var l = RecordBookLayout.Portrait;
            int rows = columns <= 1 ? RecordBookLayout.ListPerPage : RecordBookLayout.GridRows;
            float fullBottom = l.CellRect((rows - 1) * columns, columns).yMax;
            for (int used = rows; used >= 1; used--) {
                float s = l.Stretch(columns, used * columns);
                Assert.GreaterOrEqual(s, 1f);
                var last = l.CellRect((used - 1) * columns, columns, s);
                Assert.LessOrEqual(last.yMax, fullBottom + 0.01f, $"{used} 줄 — 원래 자리보다 아래로 안 내려간다");
                for (int r = 1; r < used; r++) {
                    Assert.IsFalse(l.CellRect((r - 1) * columns, columns, s).Overlaps(l.CellRect(r * columns, columns, s)), $"{used} 줄 — {r} 줄째 겹침");
                }
                float blank = fullBottom - last.yMax;
                Assert.LessOrEqual(blank, (rows - used) * 60f, "비는 높이는 줄어든 줄 수에 비해 작다");
            }
            Assert.AreEqual(1f, l.Stretch(columns, rows * columns), "가득이면 그대로");
            Assert.AreEqual(1f, RecordBookLayout.Landscape.Stretch(columns, 1), "가로는 그대로");
            if (columns <= 1) {
                float blank3 = fullBottom - l.CellRect(2, 1, l.Stretch(1, 3)).yMax;
                Assert.LessOrEqual(blank3, 60f, "목표(세 줄)의 빈 곳");
            }
        }

        // ---------- 쪽 넘김
        [Test]
        public void 칸_25개는_두_쪽이고_첫_쪽에서_이전은_눌리지_않는다() {
            Assert.AreEqual(2, RecordBookLayout.PageCount(25, 20));
            Assert.AreEqual(1, RecordBookLayout.PageCount(20, 20));
            Assert.AreEqual(1, RecordBookLayout.PageCount(0, 20), "빈 책도 한 쪽");
            var state = new RecordBookState();

            Assert.IsFalse(state.CanPrev);
            Assert.IsTrue(state.CanNext(25, 20));
            state.NextPage(25, 20);

            Assert.AreEqual(1, state.Page);
            Assert.AreEqual(20, state.Selected, "넘긴 쪽의 첫 칸이 골라진다");
            Assert.IsFalse(state.CanNext(25, 20), "마지막 쪽에서 다음은 눌리지 않는다");
            Assert.IsTrue(state.CanPrev);
            state.NextPage(25, 20);
            Assert.AreEqual(1, state.Page, "끝을 넘어가지 않는다");
            state.PrevPage(20);
            Assert.AreEqual(0, state.Page);
            Assert.AreEqual(0, state.Selected);
        }

        [Test]
        public void 쪽_번호는_한_장_펼침에_왼쪽_홀수_오른쪽_짝수다() {
            Assert.AreEqual((1, 2), RecordBookLayout.PageNumbers(0));
            Assert.AreEqual((3, 4), RecordBookLayout.PageNumbers(1));
        }

        [Test]
        public void 탭이나_분류를_바꾸면_쪽과_고른_칸이_처음으로_돌아간다() {
            var state = new RecordBookState();
            state.NextPage(25, 20);

            state.SelectChip(2);
            Assert.AreEqual((2, 0, 0), (state.Chip, state.Page, state.Selected));
            state.NextPage(25, 20);
            state.SelectTab(RecordTab.Magic);
            Assert.AreEqual((RecordTab.Magic, 0, 0, 0), (state.Tab, state.Chip, state.Page, state.Selected));
        }

        [Test]
        public void 위아래로_고른_칸을_옮기면_끝에서_멈추고_쪽이_따라간다() {
            var state = new RecordBookState();
            state.MoveSelection(5, 25, 20);
            Assert.AreEqual(5, state.Selected);
            state.MoveSelection(100, 25, 20);
            Assert.AreEqual(24, state.Selected, "마지막 칸에서 멈춘다");
            Assert.AreEqual(1, state.Page, "고른 칸이 있는 쪽으로 넘어간다");
            state.MoveSelection(-100, 25, 20);
            Assert.AreEqual((0, 0), (state.Selected, state.Page));
        }

        // ---------- N 배지
        private sealed class MemoryStore : IRecordSeenStore {
            public readonly Dictionary<RecordTab, int> Seen = new Dictionary<RecordTab, int>();
            public int Get(RecordTab tab) => Seen.TryGetValue(tab, out var v) ? v : 0;
            public void Set(RecordTab tab, int count) => Seen[tab] = count;
        }

        [Test]
        public void 마지막으로_본_뒤_개수가_늘면_N이_붙고_그_탭을_보면_사라진다() {
            var tracker = new RecordSeen(new MemoryStore());
            tracker.MarkSeen(RecordTab.Collection, 3);

            Assert.IsFalse(tracker.HasNew(RecordTab.Collection, 3));
            Assert.IsTrue(tracker.HasNew(RecordTab.Collection, 4));
            tracker.MarkSeen(RecordTab.Collection, 4);
            Assert.IsFalse(tracker.HasNew(RecordTab.Collection, 4));
        }

        [Test]
        public void 개수가_줄어도_N이_아니고_목표와_재능은_배지가_없다() {
            var tracker = new RecordSeen(new MemoryStore());
            tracker.MarkSeen(RecordTab.Magic, 5);

            Assert.IsFalse(tracker.HasNew(RecordTab.Magic, 2), "새 게임으로 줄었을 때");
            Assert.IsFalse(tracker.HasNew(RecordTab.Goal, 9));
            Assert.IsFalse(tracker.HasNew(RecordTab.Talent, 9));
        }

        [Test]
        public void 한_번도_본_적_없는_탭에_얻은_것이_있으면_N이다() {
            var tracker = new RecordSeen(new MemoryStore());

            Assert.IsTrue(tracker.HasNew(RecordTab.Story, 1));
            Assert.IsFalse(tracker.HasNew(RecordTab.Story, 0));
        }

        // ---------- 쪽 내용
        private static BookTile Tile(BookPage page, int i) => page.Tiles[i];

        [Test]
        public void 수집_분류는_작물_요리_물고기_기념이고_칸_수는_8_5_9_8이다() {
            Assert.AreEqual(new[] { "작물", "요리", "물고기", "기타" }, RecordPages.Collection(0, 0, ForgeState.None, 0).Chips);
            var counts = Enumerable.Range(0, 4).Select(c => RecordPages.Collection(0, 0, ForgeState.None, c).Tiles.Length).ToArray();
            Assert.AreEqual(new[] { 8, 5, 9, 8 }, counts);
        }

        [Test]
        public void 못_얻은_수집_칸은_이름을_비우고_얻는_곳만_보이며_오른쪽_쪽에도_이름을_가린다() {
            var page = RecordPages.Collection(0, 0, ForgeState.None, 0);

            foreach (var tile in page.Tiles) {
                Assert.IsTrue(tile.IsLocked);
                Assert.IsEmpty(tile.Label, "이름은 가린다 (칸에는 자물쇠 그림)");
                Assert.IsNotEmpty(tile.Hint);
                Assert.AreEqual(RecordPages.UnknownTitle, tile.Detail.Title);
                StringAssert.DoesNotContain("?", tile.Detail.Title);
                CollectionAssert.Contains(tile.Detail.Lines, tile.Hint);
            }
        }

        [Test]
        public void 딸기를_얻으면_딸기_칸이_이름과_그림을_보이고_얻은_수가_센다() {
            var page = RecordPages.Collection(1 << (int)ItemId.Strawberry, 0, ForgeState.None, 0);

            Assert.IsFalse(Tile(page, 0).IsLocked);
            Assert.AreEqual(LifeService.NameOf(ItemId.Strawberry), Tile(page, 0).Label);
            Assert.AreEqual(ItemId.Strawberry, Tile(page, 0).Item);
            Assert.AreEqual(LifeService.NameOf(ItemId.Strawberry), Tile(page, 0).Detail.Title);
            Assert.AreEqual(1, page.FoundCount);
            Assert.AreEqual("1 / 8", page.CountText);
        }

        [Test]
        public void 기타_분류는_야간_재료_네_칸이_뒤에_붙는다() {
            var forge = ForgeState.None.WithMaterial(0, 2);
            var page = RecordPages.Collection(0, 1, forge, 3);

            Assert.AreEqual(8, page.Tiles.Length);
            Assert.IsFalse(page.Tiles[0].IsLocked, "기념품 하나");
            Assert.IsFalse(page.Tiles[4].IsLocked, "야간 재료를 가졌다");
            Assert.IsTrue(page.Tiles[5].IsLocked);
            Assert.AreEqual(2, page.FoundCount);
        }

        private static ElementSpec Element(string id, string spell, UnlockType type, int value) {
            return new ElementSpec(id, id, id, spell, SpellShape.Bolt, new[] { "#111111", "#222222", "#333333" }, 3, 4, 1f, 1f, 1f, 0f, 0f, type, value, "설명", "배웠다");
        }

        [Test]
        public void 마법_탭은_속성과_조합_두_분류이고_배운_것만_이름이_보인다() {
            var elements = new[] { Element("fire", "불꽃", UnlockType.Page, 0), Element("wind", "바람", UnlockType.Page, 1) };
            var combos = new[] { new ComboSpec("fire", "wind", "blaze", "불길", ComboShape.Burst, 5, 1f, 1f, 1, new[] { "#444444" }) };
            Func<int, string> pageTitle = i => "쪽" + i;
            Func<string, string> elementName = id => id;
            var learned = new HashSet<string> { "fire" };

            var spells = RecordPages.Magic(elements, learned, pageTitle, combos, elementName, new HashSet<string>(), 0);
            var mixes = RecordPages.Magic(elements, learned, pageTitle, combos, elementName, new HashSet<string> { "blaze" }, 1);

            Assert.AreEqual(new[] { "속성", "조합" }, spells.Chips);
            Assert.AreEqual("불꽃", spells.Tiles[0].Label);
            Assert.IsTrue(spells.Tiles[1].IsLocked);
            Assert.IsEmpty(spells.Tiles[1].Label);
            Assert.AreEqual(1, mixes.Tiles.Length);
            Assert.AreEqual("불길", mixes.Tiles[0].Label);
            Assert.AreEqual(1, spells.FoundCount, "배운 속성 1 + 찾은 조합 0");
            Assert.AreEqual(2, mixes.FoundCount, "배운 속성 1 + 찾은 조합 1 — 분류와 상관없이 탭 전체");
        }

        [Test]
        public void 이야기_탭은_끝낸_쪽에_표시하고_지금_읽는_쪽을_첫_안_끝낸_쪽으로_고른다() {
            var groups = new List<StoryGroup> {
                new StoryGroup("숲의 이야기", new List<StoryPageInfo> {
                    new StoryPageInfo("첫 쪽", "나무를 모아요", true),
                    new StoryPageInfo("둘째 쪽", "슬라임을 잡아요", false),
                    new StoryPageInfo("셋째 쪽", "집을 지어요", false),
                })
            };

            var page = RecordPages.Story(groups, 0, "세상의 색 40%", "");

            Assert.IsTrue(page.Tiles[0].IsMarked);
            Assert.IsTrue(page.Tiles[1].IsNow);
            Assert.IsFalse(page.Tiles[2].IsNow);
            Assert.AreEqual(1, page.StartSelected);
            Assert.AreEqual(1, page.FoundCount);
            Assert.AreEqual("1 / 3", page.CountText);
            Assert.AreEqual("슬라임을 잡아요", page.Tiles[1].Detail.Body);
            Assert.AreEqual("세상의 색 40%", page.Tiles[1].Detail.Note);
            Assert.IsEmpty(page.Chips, "권이 하나면 분류 칸이 없다");
        }

        [Test]
        public void 이야기_권이_둘_이상이면_분류_칸으로_권을_고른다() {
            var groups = new List<StoryGroup> {
                new StoryGroup("숲의 이야기", new List<StoryPageInfo> { new StoryPageInfo("가", "a", true) }),
                new StoryGroup("2권", new List<StoryPageInfo> { new StoryPageInfo("나", "b", false), new StoryPageInfo("다", "c", false) })
            };

            var page = RecordPages.Story(groups, 1, "", "");

            Assert.AreEqual(new[] { "숲의 이야기", "2권" }, page.Chips);
            Assert.AreEqual(2, page.Tiles.Length);
            Assert.AreEqual("나", page.Tiles[0].Label);
        }

        [Test]
        public void 재능_탭은_한_줄씩_여섯_칸이고_주력인_칸이_처음_골라진다() {
            var state = GrowthState.None.WithFocus((int)TalentId.Bow);

            var page = RecordPages.Talent(state);

            Assert.AreEqual(1, page.Columns);
            Assert.AreEqual(GrowthState.TalentCount + 1, page.Tiles.Length);
            Assert.AreEqual(TalentScreen.FocusCell(state), page.StartSelected);
            Assert.IsTrue(page.Tiles[(int)TalentId.Bow + 1].IsMarked);
            Assert.IsFalse(page.Tiles[0].IsMarked);
            StringAssert.Contains("궁술", page.Tiles[(int)TalentId.Bow + 1].Label);
            Assert.IsEmpty(page.Chips);
        }

        [Test]
        public void 쪽을_만들어도_받은_상태는_바뀌지_않는다() {
            var growth = GrowthState.None.WithFocus(1);
            var forge = ForgeState.None.WithMaterial(1, 3);

            RecordPages.Talent(growth);
            RecordPages.Collection(7, 3, forge, 3);

            Assert.AreEqual(GrowthState.None.WithFocus(1), growth);
            Assert.AreEqual(3, forge.MaterialCount(1));
        }

        // ---------- 책 화면
        [Test]
        public void 넘김_중에는_옛_내용이_보이다가_쪽이_세워질_때_새_내용으로_바뀐다() {
            WithBook((book, canvas) => {
                var state = new RecordBookState();
                state.SelectTab(RecordTab.Collection);
                var first = PageOf(7);
                var second = PageOf(7);
                second.Title = "다음 도감";
                book.Show(first, state, new bool[5]);
                book.Show(second, state, new bool[5], PageTurnKind.PageNext);

                Assert.IsTrue(book.Turn.IsTurning);
                Assert.AreEqual("수집 도감", book.Title.text, "아직 옛 쪽");
                book.Tick(0.05f);
                Assert.AreEqual("수집 도감", book.Title.text);
                book.Tick(0.2f);
                Assert.AreEqual("다음 도감", book.Title.text, "넘김이 끝나면 새 쪽");
                Assert.IsFalse(book.Turn.IsTurning);
            });
        }

        [Test]
        public void 연타하면_마지막_목적지가_바로_보이고_넘김_중_다른_Show_도_안전하다() {
            WithBook((book, canvas) => {
                var state = new RecordBookState();
                state.SelectTab(RecordTab.Collection);
                var a = PageOf(7); a.Title = "가";
                var b = PageOf(7); b.Title = "나";
                var c = PageOf(7); c.Title = "다";
                book.Show(a, state, new bool[5]);
                book.Show(b, state, new bool[5], PageTurnKind.PageNext);
                book.Show(c, state, new bool[5], PageTurnKind.PageNext);
                Assert.AreEqual("다", book.Title.text, "연타: 마지막 목적지가 곧바로");
                book.Tick(0.3f);
                Assert.AreEqual("다", book.Title.text, "끝나도 옛 목적지로 덮어쓰지 않는다");

                book.Show(b, state, new bool[5], PageTurnKind.PagePrev);
                var d = PageOf(7); d.Title = "라";
                Assert.DoesNotThrow(() => book.Show(d, state, new bool[5]));
                Assert.AreEqual("라", book.Title.text, "넘김 중 일반 Show 는 바로 적용되고 넘김은 멈춘다");
                Assert.IsFalse(book.Turn.IsTurning);
                book.Tick(0.3f);
                Assert.AreEqual("라", book.Title.text);
            });
        }

        [Test]
        public void 책을_처음_열_때와_닫을_때는_넘김_없이_바로_보이고_탭_바꿈은_짧게_넘어간다() {
            WithBook((book, canvas) => {
                var state = new RecordBookState();
                state.SelectTab(RecordTab.Collection);
                book.Show(PageOf(7), state, new bool[5], PageTurnKind.PageNext);   // 닫혀 있던 책
                Assert.IsFalse(book.Turn.IsTurning, "열 때는 넘기지 않는다");
                book.Show(PageOf(7), state, new bool[5], PageTurnKind.TabNext);
                Assert.IsTrue(book.Turn.IsTurning);
                book.Tick(PageTurn.TabSeconds + 0.01f);
                Assert.IsFalse(book.Turn.IsTurning, "탭 사이는 0.1초 안에 끝난다");
                book.Show(PageOf(7), state, new bool[5], PageTurnKind.PageNext);
                book.Hide();
                Assert.IsFalse(book.Turn.IsTurning, "닫으면 넘김도 멈춘다");
            });
        }

        [TestCaseSource(nameof(Both))]
        public void 쪽_넘김_그림_여섯_장은_쪽_자리_크기이고_모서리_단추는_쪽_안에서_다른_단추와_안_겹친다(RecordBookLayout l) {
            for (int i = 1; i <= RecordBookLayout.TurnFrames; i++) {
                var sprite = Erth.Art.SpriteStore.Find(l.TurnKey + i);
                Assert.IsNotNull(sprite, l.TurnKey + i);
                Assert.AreEqual(l.PageArea.width, sprite.rect.width, 0.01f, "폭 " + i);
                Assert.AreEqual(l.PageArea.height, sprite.rect.height, 0.01f, "높이 " + i);
            }
            Assert.AreEqual(l.Window.x, Erth.Art.SpriteStore.Find(l.FrameKey).rect.width, 0.01f);
            Assert.AreEqual(l.Window.y, Erth.Art.SpriteStore.Find(l.FrameKey).rect.height, 0.01f);
            foreach (var corner in new[] { l.CornerPrev, l.CornerNext }) {
                Assert.IsTrue(l.PageArea.Contains(corner.min) && l.PageArea.Contains(corner.max - Vector2.one * 0.01f), "모서리 단추가 쪽 안");
                foreach (var other in new[] { l.Prev, l.Next, l.Close, l.Haru }) {
                    Assert.IsFalse(corner.Overlaps(other), "모서리 단추가 다른 단추와 겹친다");
                }
            }
            Assert.GreaterOrEqual(l.BadgeRect(0).x, 0f, "N 배지가 창 왼쪽 밖으로 잘리지 않는다");
        }

        private static void WithBook(System.Action<RecordBook, GameObject> body) {
            var canvas = new GameObject("canvas", typeof(RectTransform));
            try {
                body(RecordBook.Build(canvas.transform), canvas);
            } finally {
                UnityEngine.Object.DestroyImmediate(canvas);
            }
        }

        private static BookPage PageOf(int tiles, int columns = 5, int chips = 0) {
            var page = new BookPage { Tab = RecordTab.Collection, Title = "수집 도감", CountText = "1 / " + tiles, Columns = columns, Chips = Enumerable.Range(0, chips).Select(i => "분류" + i).ToArray() };
            page.Tiles = Enumerable.Range(0, tiles).Select(i => new BookTile { Label = i % 2 == 1 ? "" : "칸" + i, IsLocked = i % 2 == 1, Detail = new BookDetail { Title = "이름" + i, Lines = new[] { "줄" + i } } }).ToArray();
            return page;
        }

        [Test]
        public void 책은_탭_다섯_개와_칸_스무_개를_만들고_다시_만들어도_씬_것을_그대로_쓴다() {
            WithBook((book, canvas) => {
                book.Tabs[0].GetComponent<RectTransform>().anchoredPosition = new Vector2(5f, 7f);   // 씬에서 옮긴 값

                var again = RecordBook.Build(canvas.transform);

                Assert.AreEqual(RecordLayout.TabCount, again.Tabs.Length);
                Assert.AreEqual(RecordBookLayout.GridPerPage, again.Cells.Length);
                Assert.AreEqual(1, canvas.transform.Cast<Transform>().Count(c => c.name == RecordBook.RootName), "책을 두 번 만들지 않는다");
                Assert.AreSame(book.Tabs[0], again.Tabs[0]);
                Assert.AreEqual(new Vector2(5f, 7f), ((RectTransform)again.Tabs[0].transform).anchoredPosition, "씬 값을 덮지 않는다");
            });
        }

        [Test]
        public void 책을_보이면_고른_탭만_금색이고_N은_새_탭에만_뜨며_맨_앞에_온다() {
            WithBook((book, canvas) => {
                new GameObject("later", typeof(RectTransform)).transform.SetParent(canvas.transform, false);
                var state = new RecordBookState();
                state.SelectTab(RecordTab.Collection);

                book.Show(PageOf(7), state, new[] { false, false, false, true, false });

                Assert.IsTrue(book.IsShown);
                Assert.AreEqual(canvas.transform.childCount - 1, book.Root.GetSiblingIndex());
                var sprites = book.Tabs.Select(t => t.image.sprite).ToArray();
                Assert.AreEqual(1, sprites.Count(s => s == sprites[(int)RecordTab.Collection]) , "고른 탭 하나만 다른 모양");
                Assert.IsFalse(book.Badges[(int)RecordTab.Collection].gameObject.activeSelf);
                Assert.IsTrue(book.Badges[(int)RecordTab.Magic].gameObject.activeSelf);
                Assert.IsFalse(book.Badges[(int)RecordTab.Story].gameObject.activeSelf);
                book.Hide();
                Assert.IsFalse(book.IsShown);
            });
        }

        [Test]
        public void 칸이_스물_다섯_개면_첫_쪽에_스무_칸만_보이고_다음_쪽을_누를_수_있다() {
            WithBook((book, canvas) => {
                var state = new RecordBookState();
                state.SelectTab(RecordTab.Collection);

                book.Show(PageOf(25), state, new bool[5]);

                Assert.AreEqual(20, book.Cells.Count(c => c.gameObject.activeSelf));
                Assert.IsTrue(book.Next.interactable);
                Assert.IsFalse(book.Prev.interactable);
                state.NextPage(25, 20);
                book.Show(PageOf(25), state, new bool[5]);
                Assert.AreEqual(5, book.Cells.Count(c => c.gameObject.activeSelf));
                Assert.IsFalse(book.Next.interactable);
                Assert.IsTrue(book.Prev.interactable);
                Assert.AreEqual("3", book.LeftNumber.text);
            });
        }

        [Test]
        public void 잠긴_칸은_자물쇠를_보이고_고른_칸의_내용이_오른쪽_쪽에_뜬다() {
            WithBook((book, canvas) => {
                var state = new RecordBookState();
                state.SelectTab(RecordTab.Collection);
                state.Selected = 1;

                book.Show(PageOf(3), state, new bool[5]);

                Assert.IsEmpty(book.Cells[1].GetComponentInChildren<Text>().text);
                Assert.IsTrue(book.Cells[1].transform.Find("Icon").gameObject.activeSelf, "자물쇠 그림");
                Assert.IsFalse(book.Cells[0].transform.Find("Icon").gameObject.activeSelf, "그림 없는 얻은 칸");
                Assert.AreEqual("칸0", book.Cells[0].GetComponentInChildren<Text>().text);
                Assert.AreEqual("이름1", book.DetailTitle.text);
                StringAssert.Contains("줄1", book.DetailLines.text);
                Assert.AreEqual("수집 도감", book.Title.text);
                Assert.AreEqual("1 / 3", book.Count.text);
            });
        }

        [Test]
        public void 분류_칸은_있는_만큼만_보이고_고른_분류만_금색이다() {
            WithBook((book, canvas) => {
                var state = new RecordBookState();
                state.SelectChip(1);

                book.Show(PageOf(3, 5, 3), state, new bool[5]);

                Assert.AreEqual(3, book.Chips.Count(c => c.gameObject.activeSelf));
                var sprites = book.Chips.Where(c => c.gameObject.activeSelf).Select(c => c.image.sprite).ToArray();
                Assert.AreEqual(1, sprites.Count(s => s == sprites[1]));
            });
        }

        [Test]
        public void 목록_탭은_한_줄_한_칸으로_놓이고_칸_수만큼만_보인다() {
            WithBook((book, canvas) => {
                var state = new RecordBookState();

                book.Show(PageOf(6, 1), state, new bool[5]);

                Assert.AreEqual(6, book.Cells.Count(c => c.gameObject.activeSelf));
                var a = (RectTransform)book.Cells[0].transform;
                var b = (RectTransform)book.Cells[1].transform;
                Assert.AreEqual(a.anchoredPosition.x, b.anchoredPosition.x, 0.01f, "같은 열");
                Assert.Less(b.anchoredPosition.y, a.anchoredPosition.y, "아래로");
            });
        }
    }
}
