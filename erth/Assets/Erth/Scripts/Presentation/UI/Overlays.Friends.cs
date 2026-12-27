using UnityEngine;
using UnityEngine.UI;

namespace Erth.UI {
    /// <summary>이웃 창 — 일시정지의 '이웃' 카드로 연다. 주민 카드(이름 · 호감 · 좋아하는 것 · 생일 · 소식)를 보여 준다.</summary>
    public sealed partial class Overlays {
        public const string FriendsPanelName = "Friends Panel";
        public const string FriendsButtonName = "Friends";

        public GameObject friends;
        public Button friendsButton, friendsClose;

        /// <summary>일시정지의 이웃 카드. 씬에 있으면 그대로 쓰고, 없을 때만 만든다. 새로 만들었으면 true.</summary>
        public bool EnsureFriendsButton() {
            if (pause == null) {
                return false;
            }
            if (friendsButton == null) {
                var found = pause.transform.Find(FriendsButtonName);
                friendsButton = found != null ? found.GetComponent<Button>() : null;
            }
            if (friendsButton != null) {
                return false;
            }
            friendsButton = MenuButton(pause.transform, FriendsButtonName, new Vector2(0.5f, 0.5f), new Vector2(-150f, -150f), new Vector2(170f, 26f), "이웃", null);
            return true;
        }

        /// <summary>이웃 창 조각. 씬에 "Friends Panel" 이 있으면 그것을 쓰고, 없을 때만 만든다. 새로 만들었으면 true.</summary>
        public bool EnsureFriends(Transform canvasT) {
            if (friends != null) {
                return false;
            }
            var found = canvasT.Find(FriendsPanelName);
            bool created = found == null;
            friends = created ? MakeScreen(canvasT, FriendsPanelName, 0.94f) : found.gameObject;
            var t = friends.transform;
            if (t.Find("Heading") == null) {
                Heading(t, "이웃", -18f, 20);
            }
            var closePiece = t.Find("Close");
            friendsClose = closePiece != null ? closePiece.GetComponent<Button>() : CenterButton(t, "Close", -150f, "X", null);
            friends.SetActive(false);
            return created;
        }

        /// <summary>실행 때만 만들어지던 메뉴 조각(카드 · 줄 · 창)을 한꺼번에 놓는다. 씬에 있는 것은 그대로 두고 빠진 것만 만든다. 만든 것이 있으면 true.</summary>
        public bool EnsurePieces(Transform canvasT) {
            int before = canvasT.GetComponentsInChildren<Transform>(true).Length;
            EnsureMorningButton();
            EnsureBigGoal();
            EnsureDexButton();
            EnsurePhotoButton();
            EnsureDifficultyButton();
            EnsureControlsButton();
            EnsureDepthButton();
            EnsureFriendsButton();
            EnsureFriends(canvasT);
            EnsureHomeEnterButton();
            EnsureHome(canvasT);
            EnsureBranchButton();
            EnsureTalentButton();
            EnsureSummaryCard();
            EnsureRecord(canvasT);
            return canvasT.GetComponentsInChildren<Transform>(true).Length != before;
        }

        private void OpenFriends() {
            var g = Game.I;
            if (g == null) {
                return;
            }
            returnTo = pause;
            pause.SetActive(false);
            FriendsScreen.Fill(friends.transform, g.FriendCardList());
            Open(friends);
        }

        private void CloseFriends() {
            friends.SetActive(false);
            Open(pause);
            UiKit.Select(friendsButton);   // 나온 자리(이웃 카드)에 선택을 돌려둔다
        }

        public bool IsFriendsOpen => friends != null && friends.activeSelf;
    }
}
