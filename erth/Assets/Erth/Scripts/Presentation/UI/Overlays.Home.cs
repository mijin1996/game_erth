using System.Collections.Generic;
using Erth.Domain.Model;
using UnityEngine;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>집 안 방 — 집 앞 창의 `집 안으로` 버튼으로 연다 (명세 add-home-furniture-stage1). 규칙은 Game · HomeService, 그림은 HomeScreen.</summary>
    public sealed partial class Overlays {
        public const string HomePanelName = "Home Panel";
        public const string HomeEnterButtonName = "Home Enter";

        public GameObject home;
        public Button homeEnterButton, homeClose;
        private HomeScreen homeScreen;

        /// <summary>집 앞 창의 `집 안으로` 버튼. 씬에 있으면 그대로 쓰고, 없을 때만 만든다. 새로 만들었으면 true.</summary>
        public bool EnsureHomeEnterButton() {
            if (sleep == null) {
                return false;
            }
            if (homeEnterButton == null) {
                var found = sleep.transform.Find(HomeEnterButtonName);
                homeEnterButton = found != null ? found.GetComponent<Button>() : null;
            }
            if (homeEnterButton != null) {
                return false;
            }
            // 집에서는 모모의 팁 버튼이 없으니 같은 자리를 쓴다
            homeEnterButton = CenterButton(sleep.transform, HomeEnterButtonName, -54f, "집 안으로", null);
            return true;
        }

        /// <summary>방 창 조각. 씬에 "Home Panel" 이 있으면 그것을 쓰고, 없을 때만 만든다. 새로 만들었으면 true.</summary>
        public bool EnsureHome(Transform canvasT) {
            if (home != null) {
                homeScreen = homeScreen ?? new HomeScreen(home.transform);   // 씬에 구운 창으로 시작하면 화면 도우미가 아직 없다
                return false;
            }
            var found = canvasT.Find(HomePanelName);
            bool created = found == null;
            home = created ? MakeScreen(canvasT, HomePanelName, 0.9f) : found.gameObject;
            var t = home.transform;
            if (t.Find("Heading") == null) {
                Heading(t, "우리 집", -18f, 20);
            }
            var closePiece = t.Find("Close");
            homeClose = closePiece != null ? closePiece.GetComponent<Button>() : CenterButton(t, "Close", -150f, "X", null);
            UiKit.DockClose(homeClose);
            homeScreen = new HomeScreen(t);
            home.SetActive(false);
            return created;
        }

        /// <summary>편집기: 방 창의 틀(바닥 · 모드 줄 · 가구 칸 · 쪽 바꾸기)까지 씬에 놓는다. 만든 것이 있으면 true.</summary>
        public bool BakeHomeFrame(HomeSpec spec, IReadOnlyList<FurnitureSpec> furniture) {
            if (home == null || homeScreen == null || furniture.Count == 0) {
                return false;
            }
            int before = home.GetComponentsInChildren<Transform>(true).Length;
            homeScreen.Bake(spec, furniture);
            return home.GetComponentsInChildren<Transform>(true).Length != before;
        }

        private void BindHome() {
            homeEnterButton.onClick.AddListener(() => playClick());
            homeClose.onClick.AddListener(() => playClick());
            homeEnterButton.onClick.AddListener(OpenHome);
            homeClose.onClick.AddListener(CloseHome);
        }

        private void OpenHome() {
            var g = Game.I;
            if (g == null || g.Data.Furniture.Count == 0) {
                return;
            }
            g.RequestPause(home);
            CloseSleep();
            homeScreen.Show();
            home.SetActive(true);
            var middle = home.transform.Find(HomeScreen.GridName + "/Cell 5,4");
            UiKit.Select(middle != null ? middle.GetComponent<Button>() : home.GetComponentInChildren<Button>());
        }

        /// <summary>보관함이 열려 있으면 그것만 닫고, 아니면 방을 닫는다.</summary>
        private void CloseHome() {
            if (!IsHomeOpen) {
                return;
            }
            if (homeScreen.CloseStorageIfOpen()) {
                return;
            }
            home.SetActive(false);
            if (Game.I != null) {
                Game.I.ReleasePause(home);
            }
        }

        public bool IsHomeOpen => home != null && home.activeSelf;
    }
}
