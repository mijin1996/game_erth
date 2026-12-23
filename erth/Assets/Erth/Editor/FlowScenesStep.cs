using System;
using System.IO;
using Erth.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Erth.EditorTools {
    /// <summary>
    /// 타이틀 · 캐릭터 만들기 · 프롤로그 씬을 만든다. 화면 조각(배경 · 글자 · 버튼 · 미리보기 칸)은 씬 오브젝트로 저장되어
    /// 하이어라키에서 옮기고 인스펙터에서 고칠 수 있다. 이미 있는 씬은 건드리지 않는다 (다시 만들려면 파일을 지우고 Setup).
    /// </summary>
    public sealed class FlowScenesStep : ISetupStep {
        private const string ArtFolder = SetupPaths.Root + "/Resources/Art/";
        public static readonly Color Sky = new Color(0.663f, 0.863f, 0.961f);
        public static readonly Color Grass = new Color(0.498f, 0.749f, 0.416f);
        private static readonly Color Night = new Color(0.102f, 0.11f, 0.173f);

        public string Name => "타이틀 · 캐릭터 만들기 · 프롤로그 씬 만들기";

        public bool IsDone() {
            return File.Exists(SetupPaths.TitleScene) && File.Exists(SetupPaths.CharacterScene) && File.Exists(SetupPaths.PrologueScene);
        }

        public void Apply() {
            if (!File.Exists(SetupPaths.TitleScene)) {
                Create(SetupPaths.TitleScene, BuildTitle);
            }
            if (!File.Exists(SetupPaths.CharacterScene)) {
                Create(SetupPaths.CharacterScene, BuildCharacter);
            }
            if (!File.Exists(SetupPaths.PrologueScene)) {
                Create(SetupPaths.PrologueScene, BuildPrologue);
            }
        }

        // 지금 열린 씬은 그대로 두고, 새 씬을 덧붙여 만든 뒤 저장하고 닫는다
        private static void Create(string path, Action<Transform, UiTheme, Font> build) {
            var active = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(active.path) && active.isDirty) {
                Debug.LogWarning("[erth] 저장 안 된 Untitled 씬이 열려 있어 " + path + " 를 만들지 않았어요. 씬을 저장하거나 닫고 erth → Setup Project 를 눌러 주세요.");
                return;
            }
            var theme = UiAssets.EnsureTheme();
            var font = UiAssets.LoadFont();
            UiKit.Theme = theme;
            UiKit.SetFont(font);
            SetupPaths.EnsureFolder(SetupPaths.ScenesFolder);
            bool single = string.IsNullOrEmpty(active.path);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, single ? NewSceneMode.Single : NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            MakeCamera();
            var canvas = UiKit.MakeCanvas(null, "Screen (Canvas)", 0);
            build(canvas.transform, theme, font);
            EditorSceneManager.SaveScene(scene, path);
            AssetDatabase.ImportAsset(path);
            if (single) {
                EditorSceneManager.OpenScene(SetupPaths.MainScene);
            } else {
                if (active.IsValid()) {
                    SceneManager.SetActiveScene(active);
                }
                EditorSceneManager.CloseScene(scene, true);
            }
            Debug.Log("[erth] 씬을 만들었어요: " + path);
        }

        private static void MakeCamera() {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Night;
            go.transform.position = new Vector3(0f, 0f, -10f);
            go.AddComponent<AudioListener>();
        }

        // ---------- 타이틀 ----------
        private static void BuildTitle(Transform root, UiTheme theme, Font font) {
            Note(root.gameObject, "타이틀 화면. 조각을 자유롭게 옮기고 고쳐도 돼요. 버튼이 하는 일은 '타이틀 (TitleScreen)' 컴포넌트에 연결돼 있어요.");
            UiKit.Fill(root, "Sky", Sky);
            var ground = UiKit.Fill(root, "Ground", Grass);
            ground.rectTransform.anchorMax = new Vector2(1f, 0.38f);
            var deco = UiKit.Area(root, "Decor", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Art(deco, "Tree 1", "tree", new Vector2(-250f, -62f), 64f);
            Art(deco, "Tree 2", "tree", new Vector2(-205f, -105f), 56f);
            Art(deco, "Tree 3", "tree", new Vector2(235f, -72f), 64f);
            Art(deco, "Tree 4", "tree", new Vector2(268f, -118f), 52f);
            Art(deco, "Rock", "rock", new Vector2(-150f, -130f), 30f);
            Art(deco, "Campfire", "fire_0", new Vector2(0f, -122f), 34f);
            Art(deco, "Grandma", "grandma_0", new Vector2(-42f, -116f), 38f);
            var hero = UiKit.Picture(deco, "Hero", new Vector2(0.5f, 0.5f), new Vector2(44f, -112f), new Vector2(46f, 46f), null);

            var logo = UiKit.Label(root, "Logo", new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(420f, 64f), 54, TextAnchor.MiddleCenter, theme.gold, "erth");
            var thick = logo.GetComponent<Outline>();
            if (thick != null) {
                thick.effectDistance = new Vector2(3f, -3f);
            }
            UiKit.Label(root, "Subtitle", new Vector2(0.5f, 1f), new Vector2(0f, -84f), new Vector2(520f, 18f), 14, TextAnchor.MiddleCenter, theme.paper, "숲의 이야기");

            var menu = UiKit.Box(root, "Menu", new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(230f, 140f), theme.panel).transform;
            var solo = UiKit.MakeButton(menu, "Solo Button", new Vector2(0.5f, 0.5f), new Vector2(0f, 48f), new Vector2(200f, 26f), "혼자 하기 (하루는 AI)", null);
            var coop = UiKit.MakeButton(menu, "Coop Button", new Vector2(0.5f, 0.5f), new Vector2(0f, 16f), new Vector2(200f, 26f), "둘이 하기 (한 화면)", null);
            var cont = UiKit.MakeButton(menu, "Continue Button", new Vector2(0.5f, 0.5f), new Vector2(0f, -16f), new Vector2(200f, 26f), "이어 하기", null);
            var quit = UiKit.MakeButton(menu, "Quit Button", new Vector2(0.5f, 0.5f), new Vector2(0f, -48f), new Vector2(200f, 26f), "끝내기", null);
            UiKit.Ghost(quit);
            UiKit.Label(root, "Controls Line", new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(620f, 14f), 10, TextAnchor.LowerCenter, new Color(1f, 1f, 1f, 0.8f),
                "WASD 이동 · F 공격 · Space 점프 · C 구르기 · V 마법 · 게임 중 H 조작법");

            var screen = new GameObject("Title (TitleScreen)").AddComponent<TitleScreen>();
            screen.theme = theme;
            screen.font = font;
            screen.soloButton = solo;
            screen.coopButton = coop;
            screen.continueButton = cont;
            screen.quitButton = quit;
            screen.heroImage = hero;
            FlowScenesFill.Title(screen);
            Note(screen.gameObject, "버튼 → 기능 연결. 버튼을 바꾸면 여기 칸에 새 버튼을 끌어다 넣으세요.");
        }

        // ---------- 프롤로그 ----------
        private static void BuildPrologue(Transform root, UiTheme theme, Font font) {
            Note(root.gameObject, "프롤로그 화면 (모닥불 앞 회상). 그림을 자유롭게 옮기고 고쳐도 돼요. 대화창 조각은 'Dialogue (DialogueBox)' 아래에 있어요.");
            UiKit.Fill(root, "Background", Night);
            var glow = UiKit.Circle(root, "Glow", new Vector2(0.5f, 0.5f), new Vector2(0f, 26f), 230f, new Color(0.91f, 0.81f, 0.78f, 0.85f));
            glow.raycastTarget = false;
            var deco = UiKit.Area(root, "Decor", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var grandma = UiKit.Picture(deco, "Grandma", new Vector2(0.5f, 0.5f), new Vector2(-58f, 30f), new Vector2(44f, 44f), null);
            var hero = UiKit.Picture(deco, "Hero", new Vector2(0.5f, 0.5f), new Vector2(-14f, 20f), new Vector2(46f, 46f), null);
            var fire = UiKit.Picture(deco, "Campfire", new Vector2(0.5f, 0.5f), new Vector2(26f, 24f), new Vector2(40f, 40f), null);

            var dialogue = new GameObject(SceneNames.Dialogue).AddComponent<DialogueBox>();
            var screen = new GameObject("Prologue (PrologueScreen)").AddComponent<PrologueScreen>();
            screen.theme = theme;
            screen.font = font;
            screen.dialogue = dialogue;
            screen.heroImage = hero;
            screen.fireImage = fire;
            screen.grandmaImage = grandma;
            FlowScenesFill.Prologue(screen);
            Note(screen.gameObject, "인트로 대화(데이터 intro)를 보여 준 뒤 플레이 씬으로 가요. 그림 칸을 바꾸면 여기 칸에 끌어다 넣으세요.");
        }

        // ---------- 캐릭터 만들기 ----------
        private static void BuildCharacter(Transform root, UiTheme theme, Font font) {
            Note(root.gameObject, "캐릭터 만들기 화면 (6단계). 조각을 옮기고 고쳐도 돼요. 선택지(색 동그라미 · 칩)는 Options 안 단계 묶음에 있어요.");
            UiKit.Fill(root, "Background", Night);
            UiKit.Label(root, "Heading", new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(400f, 32f), 24, TextAnchor.MiddleCenter, theme.gold, "나를 만들어요");
            var dots = UiKit.Area(root, "Step Dots", new Vector2(0.5f, 1f), new Vector2(0f, -46f), new Vector2(200f, 14f));

            var frame = UiKit.Box(root, "Preview Frame", new Vector2(0.5f, 0.5f), new Vector2(-165f, 6f), new Vector2(180f, 200f), theme.panel).transform;
            var sky = UiKit.Fill(frame, "Sky", Sky);
            Inset(sky.rectTransform, 6f);
            var grass = UiKit.Fill(frame, "Ground", Grass);
            Inset(grass.rectTransform, 6f);
            grass.rectTransform.anchorMax = new Vector2(1f, 0.32f);
            var preview = UiKit.Picture(frame, "Preview", new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(150f, 150f), null);
            var random = UiKit.MakeButton(root, "Random Button", new Vector2(0.5f, 0.5f), new Vector2(-165f, -108f), new Vector2(120f, 24f), "무작위", null);
            UiKit.Ghost(random);

            var panel = UiKit.Box(root, "Choice Panel", new Vector2(0.5f, 0.5f), new Vector2(95f, 6f), new Vector2(330f, 200f), theme.panel).transform;
            var title = UiKit.Label(panel, "Step Name", new Vector2(0f, 1f), new Vector2(12f, -8f), new Vector2(306f, 22f), 18, TextAnchor.UpperLeft, theme.gold, "1. 피부");
            var hint = UiKit.Label(panel, "Hint", new Vector2(0f, 1f), new Vector2(12f, -30f), new Vector2(306f, 14f), 11, TextAnchor.UpperLeft, theme.muted, "마음에 드는 피부색을 골라요");
            var options = UiKit.Area(panel, "Options", new Vector2(0f, 1f), new Vector2(12f, -52f), new Vector2(306f, 140f));
            var nameGroup = UiKit.Area(panel, "Name Group", new Vector2(0f, 1f), new Vector2(12f, -60f), new Vector2(306f, 60f));
            var field = MakeInput(nameGroup, theme);
            nameGroup.gameObject.SetActive(false);

            var prev = UiKit.MakeButton(root, "Back Button", new Vector2(0.5f, 0f), new Vector2(-200f, 14f), new Vector2(120f, 26f), "타이틀로", null);
            UiKit.Ghost(prev);
            var quick = UiKit.MakeButton(root, "Quick Start Button", new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(150f, 26f), "바로 시작", null);
            UiKit.Ghost(quick);
            var next = UiKit.MakeButton(root, "Next Button", new Vector2(0.5f, 0f), new Vector2(200f, 14f), new Vector2(120f, 26f), "다음 ▶", null);

            var creator = new GameObject("Character Creator (CharacterCreator)").AddComponent<CharacterCreator>();
            creator.theme = theme;
            creator.font = font;
            creator.preview = preview;
            creator.stepTitle = title;
            creator.stepHint = hint;
            creator.optionsArea = options;
            creator.dotsArea = dots;
            creator.nameGroup = nameGroup.gameObject;
            creator.nameField = field;
            creator.prevButton = prev;
            creator.nextButton = next;
            creator.randomButton = random;
            creator.quickStartButton = quick;
            FlowScenesFill.Character(creator);
            Note(creator.gameObject, "단계 순서 · 묶음은 Scripts/Presentation/UI/CreatorSteps.cs. 버튼을 바꾸면 여기 칸에 끌어다 넣으세요.");
        }

        private static InputField MakeInput(Transform parent, UiTheme theme) {
            var box = UiKit.Box(parent, "Name Input", new Vector2(0f, 1f), Vector2.zero, new Vector2(220f, 30f), theme.paper);
            var text = UiKit.Label(box.transform, "Text", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(206f, 26f), 15, TextAnchor.MiddleCenter, theme.ink);
            UiKit.SetOutline(text, false);
            text.supportRichText = false;
            var hint = UiKit.Label(box.transform, "Placeholder", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(206f, 26f), 13, TextAnchor.MiddleCenter, new Color(0.35f, 0.35f, 0.4f, 0.8f), "이름 (8자까지)");
            UiKit.SetOutline(hint, false);
            var f = box.gameObject.AddComponent<InputField>();
            f.textComponent = text;
            f.placeholder = hint;
            f.characterLimit = 8;
            return f;
        }

        // ---------- 도움 ----------
        private static void Art(Transform parent, string name, string sprite, Vector2 pos, float size) {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + sprite + ".png");
            if (s != null) {
                UiKit.Picture(parent, name, new Vector2(0.5f, 0.5f), pos, new Vector2(size, size), s);
            }
        }

        private static void Inset(RectTransform r, float px) {
            r.offsetMin = new Vector2(px, px);
            r.offsetMax = new Vector2(-px, -px);
        }

        private static void Note(GameObject go, string text) {
            go.AddComponent<SceneNote>().note = text;
        }
    }
}
