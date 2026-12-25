using System;
using System.Collections.Generic;
using System.Linq;
using Erth.Domain.Model;

namespace Erth.Domain.Service {
    /// <summary>Tick 의 결과: 새 상태와 이번에 끝난 장 (권 · 장 번호).</summary>
    public sealed record VolumeStep(VolumeState State, IReadOnlyList<(string Volume, int Page)> Completed);

    /// <summary>2권부터의 이야기책 규칙 (순수 함수). 1권(숲)은 StoryService 가 맡는다.</summary>
    public static class VolumeService {
        public const string FirstId = "forest";

        public static VolumeProgress Of(VolumeState state, string id) {
            foreach (var v in state.List) {
                if (v.Id == id) {
                    return v;
                }
            }
            return new VolumeProgress(id, new bool[0]);
        }

        /// <summary>앞 권을 끝내야 열린다. 1권(FirstId)은 bookOneDone, 그 밖에는 앞 권의 완성.</summary>
        public static bool IsOpen(IReadOnlyList<VolumeSpec> specs, VolumeState state, string id, bool bookOneDone) {
            var spec = specs.FirstOrDefault(v => v.Id == id);
            if (spec == null) {
                return false;
            }
            if (spec.OpensAfter == FirstId) {
                return bookOneDone;
            }
            var before = specs.FirstOrDefault(v => v.Id == spec.OpensAfter);
            return before != null && IsComplete(before, state);
        }

        public static bool IsComplete(VolumeSpec spec, VolumeState state) {
            return NextPage(spec, state) < 0;
        }

        /// <summary>아직 못 끝낸 첫 장 (모두 끝났으면 -1).</summary>
        public static int NextPage(VolumeSpec spec, VolumeState state) {
            var pages = Of(state, spec.Id).Pages;
            for (int i = 0; i < spec.Pages.Count; i++) {
                if (i >= pages.Count || !pages[i]) {
                    return i;
                }
            }
            return -1;
        }

        public static bool IsPageDone(IReadOnlyList<VolumeSpec> specs, VolumeState state, string id, int page) {
            var pages = Of(state, id).Pages;
            return page >= 0 && page < pages.Count && pages[page];
        }

        /// <summary>모든 권의 끝낸 장 수 (위협도에 더한다).</summary>
        public static int CompletedPages(IReadOnlyList<VolumeSpec> specs, VolumeState state) {
            return specs.Sum(s => Of(state, s.Id).Pages.Count(p => p));
        }

        public static IReadOnlyList<string> CompletedIds(IReadOnlyList<VolumeSpec> specs, VolumeState state) {
            return specs.Where(s => IsComplete(s, state)).Select(s => s.Id).ToList();
        }

        /// <summary>열린 권마다 앞 장부터 차례로, 조건을 채운 장을 끝낸다. 앞 장이 안 끝났으면 뒤 장은 기다린다.</summary>
        public static VolumeStep Tick(IReadOnlyList<VolumeSpec> specs, VolumeState state, bool bookOneDone, RegionState regions) {
            return Tick(specs, state, bookOneDone, new VolumeWorld(regions));
        }

        public static VolumeStep Tick(IReadOnlyList<VolumeSpec> specs, VolumeState state, bool bookOneDone, VolumeWorld world) {
            var completed = new List<(string, int)>();
            foreach (var spec in specs) {
                if (!IsOpen(specs, state, spec.Id, bookOneDone)) {
                    continue;
                }
                var progress = Fit(Of(state, spec.Id), spec);
                var pages = progress.Pages.ToArray();
                bool changed = false;
                for (int i = 0; i < pages.Length; i++) {
                    if (pages[i]) {
                        continue;
                    }
                    if (!IsMet(spec.Pages[i], progress, world)) {
                        break;
                    }
                    pages[i] = true;
                    completed.Add((spec.Id, i));
                    changed = true;
                }
                state = changed || progress.Pages.Count != Of(state, spec.Id).Pages.Count
                    ? state.With(progress with { Pages = pages }) : state;
            }
            return new VolumeStep(state, completed);
        }

        /// <summary>밤 물고기를 한 마리 잡았다. 열린 권의 지금 장이 밤 물고기일 때만 센다.</summary>
        public static VolumeState RecordNightCatch(IReadOnlyList<VolumeSpec> specs, VolumeState state) {
            foreach (var spec in specs) {
                int next = NextPage(spec, state);
                if (next < 0 || spec.Pages[next].Type != PageType.NightCatch) {
                    continue;
                }
                var progress = Fit(Of(state, spec.Id), spec);
                if (progress.Catch < spec.Pages[next].Count) {
                    state = state.With(progress with { Catch = progress.Catch + 1 });
                }
            }
            return state;
        }

        /// <summary>손님에게 하나 팔았다. 열린 권의 지금 장이 "판매"일 때만 센다.</summary>
        public static VolumeState RecordSale(IReadOnlyList<VolumeSpec> specs, VolumeState state, bool bookOneDone) {
            foreach (var spec in specs) {
                int next = NextPage(spec, state);
                if (next < 0 || spec.Pages[next].Type != PageType.SellCount || !IsOpen(specs, state, spec.Id, bookOneDone)) {
                    continue;
                }
                var progress = Fit(Of(state, spec.Id), spec);
                if (progress.Sold < spec.Pages[next].Count) {
                    state = state.With(progress with { Sold = progress.Sold + 1 });
                }
            }
            return state;
        }

        /// <summary>요리를 만들었다. 지금 장이 "요리 종류"일 때만, 같은 요리는 한 번만 센다.</summary>
        public static VolumeState RecordDish(IReadOnlyList<VolumeSpec> specs, VolumeState state, ItemId dish) {
            if (!LifeService.IsDish(dish)) {
                return state;
            }
            foreach (var spec in specs) {
                int next = NextPage(spec, state);
                if (next < 0 || spec.Pages[next].Type != PageType.CookKinds) {
                    continue;
                }
                var progress = Fit(Of(state, spec.Id), spec);
                state = state.With(progress with { Dishes = progress.Dishes | 1 << (int)dish });
            }
            return state;
        }

        /// <summary>만든 요리 종류 수.</summary>
        public static int DishKinds(VolumeProgress progress) {
            int n = 0;
            for (int bits = progress.Dishes; bits != 0; bits &= bits - 1) {
                n++;
            }
            return n;
        }

        public static VolumeState MarkOpened(IReadOnlyList<VolumeSpec> specs, VolumeState state, string id) {
            var spec = specs.FirstOrDefault(v => v.Id == id);
            return spec == null ? state : state.With(Fit(Of(state, id), spec) with { IsOpened = true });
        }

        /// <summary>화면에 보일 장의 목표 글. 밤 물고기는 센 수를 덧붙인다.</summary>
        public static string Objective(PageSpec page, VolumeProgress progress, VolumeWorld world = null) {
            switch (page.Type) {
                case PageType.BuildCount:
                    return $"{page.Objective} {Math.Min(world?.Built(page.Target) ?? 0, page.Count)}/{page.Count}";
                case PageType.FriendCount:
                    return $"{page.Objective} {Math.Min(world?.Friends ?? 0, page.Count)}/{page.Count}";
                case PageType.NightCatch:
                    return $"{page.Objective} {Math.Min(progress.Catch, page.Count)}/{page.Count}";
                case PageType.SellCount:
                    return $"{page.Objective} {Math.Min(progress.Sold, page.Count)}/{page.Count}";
                case PageType.CookKinds:
                    return $"{page.Objective} {Math.Min(DishKinds(progress), page.Count)}/{page.Count}";
                default:
                    return page.Objective;
            }
        }

        private static VolumeProgress Fit(VolumeProgress p, VolumeSpec spec) {
            if (p.Pages.Count == spec.Pages.Count) {
                return p;
            }
            var pages = new bool[spec.Pages.Count];
            for (int i = 0; i < Math.Min(pages.Length, p.Pages.Count); i++) {
                pages[i] = p.Pages[i];
            }
            return p with { Pages = pages };
        }

        private static bool IsMet(PageSpec page, VolumeProgress progress, VolumeWorld world) {
            var regions = world.Regions;
            switch (page.Type) {
                case PageType.RepairRegion:
                    return regions.Contains(page.Target);
                case PageType.RescueNpc:
                case PageType.PurifyBoss:
                    return regions.HasCleared(page.Target);
                case PageType.NightCatch:
                    return progress.Catch >= page.Count;
                case PageType.SellCount:
                    return progress.Sold >= page.Count;
                case PageType.CookKinds:
                    return DishKinds(progress) >= page.Count;
                case PageType.BuildCount:
                    return world.Built(page.Target) >= page.Count;
                case PageType.FriendCount:
                    return world.Friends >= page.Count;
                default:
                    return false;
            }
        }
    }
}
