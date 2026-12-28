using System;
using System.IO;
using System.Linq;
using Erth.Art;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Fx;
using Erth.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Erth.EditorTools {
    /// <summary>
    /// 타이틀 · 캐릭터 만들기 · 프롤로그 · 플레이 씬에 빠진 조각(주인공 그림 · 단계 점 · 선택지 · 건설 막대)만 놓는다.
    /// 이미 있는 것은 건드리지 않아 옮기고 고친 배치가 남는다.
    /// </summary>
    public static class FlowScenesFill {
        private const float SwatchSize = 28f;
        private const float ChipHeight = 24f;
        private const float Gap = 6f;

        [MenuItem("erth/씬에 빠진 조각 채우기", false, 31)]
        public static void FillScenes() {
            AssetBaker.BakeHeroParts();
            AssetBaker.BakeAudio();
            Play();
            Patch<TitleScreen>(SetupPaths.TitleScene, Title);
            Patch<CharacterCreator>(SetupPaths.CharacterScene, Character);
            Patch<PrologueScreen>(SetupPaths.PrologueScene, Prologue);
            AlignDialogues();   // 대화창은 어느 씬에서 열려도 프롤로그에서 맞춘 배치 그대로
            AssetDatabase.SaveAssets();
        }

        /// <summary>기본 주인공 미리보기 그림(타이틀 · 프롤로그 · 캐릭터 만들기)을 부품 그림에서 다시 굽는다. 씬은 같은 파일을 가리키므로 편집 화면도 바로 바뀐다.</summary>
        public static void BakeDefaultHeroPreviews() {
            var spec = LoadSpec();
            var frames = HeroArt.Build(Look.Default, spec);
            Bake("hero_default_idle", frames.Idle);
            Bake("hero_default_front", frames.Front.Idle);
        }

        // 프롤로그 씬 대화창에서 손본 크기 · 배치를 기준으로 삼아, 플레이 씬 대화창에 그대로 복사한다 (프롤로그는 건드리지 않음)
        [MenuItem("erth/대화창 배치 맞추기 (프롤로그 기준)", false, 32)]
        public static void AlignDialogues() {
            var layout = ReadDialogueLayout(SetupPaths.PrologueScene, out var labels);
            if (layout == null) {
                Debug.LogWarning("[erth] 프롤로그 씬에서 대화창을 찾지 못해 배치를 맞추지 못했어요.");
                return;
            }
            string path = SetupPaths.MainScene;
            bool wasOpen = SceneManager.GetSceneByPath(path).isLoaded;
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            var box = scene.GetRootGameObjects().Select(o => o.GetComponentInChildren<DialogueBox>(true)).FirstOrDefault(c => c != null && c.panel != null);
            if (box != null) {
                var targets = DialogueRects(box);
                for (int i = 0; i < targets.Length; i++) {
                    layout[i].ApplyTo(targets[i]);
                    EditorUtility.SetDirty(targets[i]);
                }
                // 버튼 글자 (예: > · >>) 도 프롤로그에서 고친 대로
                var texts = ButtonTexts(box);
                for (int i = 0; i < texts.Length; i++) {
                    labels[i].ApplyTo(texts[i]);
                    EditorUtility.SetDirty(texts[i]);
                }
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            if (!wasOpen) {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static RectTransform[] DialogueRects(DialogueBox box) {
            return new[] {
                box.panel, box.nextButton.GetComponent<RectTransform>(), box.skipButton.GetComponent<RectTransform>(),
                box.speakerTag.GetComponent<RectTransform>(), box.speaker.rectTransform, box.portrait.rectTransform, box.body.rectTransform
            };
        }

        private static Text[] ButtonTexts(DialogueBox box) {
            return new[] { box.nextButton.GetComponentInChildren<Text>(true), box.skipButton.GetComponentInChildren<Text>(true) };
        }

        private readonly struct TextValues {
            private readonly string text;
            private readonly int size;
            private readonly Color color;

            public TextValues(Text t) {
                text = t.text;
                size = t.fontSize;
                color = t.color;
            }

            public void ApplyTo(Text t) {
                t.text = text;
                t.fontSize = size;
                t.color = color;
            }
        }

        private static RectValues[] ReadDialogueLayout(string path, out TextValues[] labels) {
            bool wasOpen = SceneManager.GetSceneByPath(path).isLoaded;
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            var box = scene.GetRootGameObjects().Select(o => o.GetComponentInChildren<DialogueBox>(true)).FirstOrDefault(c => c != null && c.panel != null);
            var values = box == null ? null : DialogueRects(box).Select(r => new RectValues(r)).ToArray();
            labels = box == null ? null : ButtonTexts(box).Select(t => new TextValues(t)).ToArray();
            if (!wasOpen) {
                EditorSceneManager.CloseScene(scene, true);
            }
            return values;
        }

        private readonly struct RectValues {
            private readonly Vector2 anchorMin, anchorMax, pivot, position, size;

            public RectValues(RectTransform r) {
                anchorMin = r.anchorMin;
                anchorMax = r.anchorMax;
                pivot = r.pivot;
                position = r.anchoredPosition;
                size = r.sizeDelta;
            }

            public void ApplyTo(RectTransform r) {
                r.anchorMin = anchorMin;
                r.anchorMax = anchorMax;
                r.pivot = pivot;
                r.anchoredPosition = position;
                r.sizeDelta = size;
            }
        }

        private static void Play() {
            string path = SetupPaths.MainScene;
            bool wasOpen = SceneManager.GetSceneByPath(path).isLoaded;
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            UiKit.Theme = UiAssets.EnsureTheme();
            UiKit.SetFont(UiAssets.LoadFont());
            bool changed = false;
            if (!scene.GetRootGameObjects().Any(o => o.GetComponentInChildren<BuildBarView>(true) != null)) {
                var canvas = UiKit.MakeCanvas(null, "BuildBar Canvas", 11);
                SceneManager.MoveGameObjectToScene(canvas.gameObject, scene);
                BuildBarView.Create(canvas.transform, LoadConfig().Buildings);
                changed = true;
            }
            // 예전에 놓은 건설 막대에는 접기 버튼만 더한다
            var bar = scene.GetRootGameObjects().Select(o => o.GetComponentInChildren<BuildBarView>(true)).FirstOrDefault(c => c != null);
            if (bar != null && (bar.EnsureToggle() | bar.EnsureMove() | bar.AddMissingSlots(LoadConfig().Buildings))) {
                EditorUtility.SetDirty(bar);
                changed = true;
            }
            changed |= FillJoystick(scene);
            changed |= FillDialogue(scene);
            changed |= FillSound(scene);
            changed |= FillWardrobe(scene);
            changed |= FillLife(scene);
            changed |= FillLiving(scene);
            changed |= FillHud(scene);
            changed |= FillOverlays(scene);
            changed |= FillTouch(scene);
            changed |= FillBuildArrows(scene);
            changed |= FillGuide(scene);
            changed |= FillFirstMinutes(scene);
            if (changed) {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            if (!wasOpen) {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private const string JoystickPrefab = "Assets/Joystick Pack/Prefabs/Fixed Joystick.prefab";

        // `TouchControls` 아래에 조이스틱을 놓는다 (이미 이어져 있으면 그대로)
        private static bool FillJoystick(Scene scene) {
            var controls = scene.GetRootGameObjects().Select(o => o.GetComponentInChildren<TouchControls>(true)).FirstOrDefault(c => c != null);
            if (controls == null) {
                var game = scene.GetRootGameObjects().FirstOrDefault(o => o.name == SceneNames.GameRoot);
                if (game == null) {
                    return false;
                }
                var slot = game.transform.Find(SceneNames.Touch);
                if (slot == null) {
                    slot = new GameObject(SceneNames.Touch).transform;
                    slot.SetParent(game.transform, false);
                }
                controls = slot.gameObject.AddComponent<TouchControls>();
            }
            if (controls.joystick != null) {
                return false;
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(JoystickPrefab);
            if (prefab == null) {
                Debug.LogWarning("[erth] 조이스틱 프리팹이 없어요: " + JoystickPrefab);
                return false;
            }
            var canvas = UiKit.MakeCanvas(controls.transform, "JoystickCanvas", 21);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, canvas.transform);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.anchoredPosition = new Vector2(72f, 72f);
            rect.sizeDelta = new Vector2(96f, 96f);
            var handle = (RectTransform)rect.Find("Handle");
            if (handle != null) {
                handle.sizeDelta = new Vector2(40f, 40f);
            }
            controls.joystick = go.GetComponent<global::Joystick>();
            EditorUtility.SetDirty(controls);
            return true;
        }

        // 씬의 Game 아래 같은 이름의 자리(빈 오브젝트)가 이미 있으면 거기에 붙이고, 없을 때만 새로 만든다 (같은 이름이 둘 생기지 않게)
        private static T FindOrAddSlot<T>(Scene scene, string slotName) where T : Component {
            var found = scene.GetRootGameObjects().Select(o => o.GetComponentInChildren<T>(true)).FirstOrDefault(c => c != null);
            if (found != null) {
                return found;
            }
            var game = scene.GetRootGameObjects().FirstOrDefault(o => o.name == SceneNames.GameRoot);
            if (game == null) {
                Debug.LogWarning("[erth] 플레이 씬에 Game 이 없어 '" + slotName + "' 을 놓지 못했어요.");
                return null;
            }
            var slot = game.transform.Find(slotName);
            if (slot == null) {
                slot = new GameObject(slotName).transform;
                slot.SetParent(game.transform, false);
            }
            return slot.gameObject.AddComponent<T>();
        }

        // 연못 · 찌 · 손님 조각을 씬에 놓는다 (이미 있는 것은 그대로)
        private static bool FillLiving(Scene scene) {
            var living = FindOrAddSlot<Erth.World.LivingWorld>(scene, SceneNames.Living);
            if (living == null || !living.EnsurePieces()) {
                return false;
            }
            EditorUtility.SetDirty(living);
            return true;
        }

        // 건설 화살표를 씬에 놓는다 (크기 · 색 · 그림을 하이어라키에서 고치게)
        private static bool FillBuildArrows(Scene scene) {
            var mode = scene.GetRootGameObjects().Select(o => o.GetComponentInChildren<Erth.Village.BuildMode>(true)).FirstOrDefault(c => c != null);
            if (mode == null || !mode.EnsureArrows()) {
                return false;
            }
            EditorUtility.SetDirty(mode);
            return true;
        }

        // 요리 · 진열 화면 조각을 씬에 놓는다 (이미 있으면 그대로)
        private static bool FillLife(Scene scene) {
            var screen = scene.GetRootGameObjects().Select(o => o.GetComponentInChildren<LifeScreen>(true)).FirstOrDefault(c => c != null);
            if (screen == null) {
                var game = scene.GetRootGameObjects().FirstOrDefault(o => o.name == SceneNames.GameRoot);
                if (game == null) {
                    return false;
                }
                var go = new GameObject(SceneNames.Life);
                go.transform.SetParent(game.transform, false);
                screen = go.AddComponent<LifeScreen>();
            }
            if (screen.root != null) {
                if (screen.bubble != null) {
                    return false;
                }
                screen.CreatePrompt(screen.root.transform.parent);
                EditorUtility.SetDirty(screen);
                return true;
            }
            var canvas = UiKit.MakeCanvas(screen.transform, "LifeCanvas", 61);
            screen.CreateLayout(canvas.transform);
            EditorUtility.SetDirty(screen);
            return true;
        }

        // 옷장 조각을 씬에 놓는다 (이미 있으면 그대로)
        private static bool FillWardrobe(Scene scene) {
            var screen = FindOrAddSlot<WardrobeScreen>(scene, SceneNames.Wardrobe);
            if (screen == null) {
                return false;
            }
            if (screen.root != null) {
                bool styled = screen.EnsureShopStyle();
                if (styled) {
                    EditorUtility.SetDirty(screen);
                }
                return styled;
            }
            var canvas = UiKit.MakeCanvas(screen.transform, "WardrobeCanvas", 60);
            screen.CreateLayout(canvas.transform);
            EditorUtility.SetDirty(screen);
            return true;
        }

        // HUD 조각(목표 · 체력 · 자원 · 시계 · 오늘의 의뢰 · 수호자 체력)을 씬에 놓는다 (이미 있으면 그대로)
        private static bool FillHud(Scene scene) {
            var hud = FindOrAddSlot<Hud>(scene, SceneNames.Hud);
            if (hud == null) {
                return false;
            }
            if (hud.canvas != null) {
                bool moved = hud.EnsureCompactLayout() | hud.EnsureQuestIcon() | hud.EnsureEnvelope() | hud.EnsureSettingsButton() | hud.EnsureGear() | hud.EnsureSmallMarks() | hud.EnsureLvArrow() | hud.EnsureObjectiveArrows() | hud.EnsureObjectivePreview() | hud.EnsureGroups();
                if (moved) {
                    EditorUtility.SetDirty(hud);
                }
                return moved;
            }
            hud.canvas = UiKit.MakeCanvas(hud.transform, "HudCanvas", 10);
            hud.CreateLayout(hud.canvas.transform);
            EditorUtility.SetDirty(hud);
            return true;
        }

        // 메뉴 화면 조각(일시정지 · 설정 · 도감 · 클리어 · 잠자기 · 하루 정산)을 씬에 놓는다 (이미 있으면 그대로). 화면은 모두 꺼진 채 놓인다
        private static bool FillOverlays(Scene scene) {
            var menus = FindOrAddSlot<Overlays>(scene, SceneNames.Menus);
            if (menus == null) {
                return false;
            }
            if (menus.canvas != null) {
                // 예전에 놓은 화면에는 큰 목표 · 정산의 X 만 더한다
                bool added = menus.EnsureBigGoal() | menus.EnsureDexButton() | menus.EnsureCloseDocked() | menus.EnsureSummaryCard();
                if (added) {
                    EditorUtility.SetDirty(menus);
                }
                return added;
            }
            menus.canvas = UiKit.MakeCanvas(menus.transform, "OverlayCanvas", 100);
            menus.CreateLayout(menus.canvas.transform);
            EditorUtility.SetDirty(menus);
            return true;
        }

        // 터치 버튼 조각(공격 · 점프 · 구르기 · 마법 · 속성 · 무기 · 건설 · 일시정지)을 씬에 놓는다. 조이스틱 프리팹이 먼저 놓여야 코드 스틱이 겹치지 않는다
        private static bool FillTouch(Scene scene) {
            var touch = FindOrAddSlot<TouchControls>(scene, SceneNames.Touch);
            if (touch == null || touch.canvas != null) {
                return false;
            }
            touch.canvas = UiKit.MakeCanvas(touch.transform, "TouchCanvas", 20);
            touch.CreateLayout(touch.canvas.transform);
            EditorUtility.SetDirty(touch);
            return true;
        }

        // 조작 익히기 안내 화면 조각을 씬에 놓는다 (처음엔 꺼진 채). 키 칸은 실행 때 단계마다 그려진다
        private static bool FillGuide(Scene scene) {
            var guide = FindOrAddSlot<ControlsGuide>(scene, SceneNames.Guide);
            if (guide == null || guide.canvas != null) {
                return false;
            }
            guide.canvas = UiKit.MakeCanvas(guide.transform, "GuideCanvas", 120);
            guide.CreateLayout(guide.canvas.transform);
            EditorUtility.SetDirty(guide);
            return true;
        }

        // 첫 5분 안내 조각(노란 화살표 · 움직이기 그림 자리 · 보상 글)을 씬에 놓는다. 크기 · 색은 씬에서 고치고, 코드는 위치만 정한다
        private static bool FillFirstMinutes(Scene scene) {
            var hud = FindOrAddSlot<FirstMinutesHud>(scene, SceneNames.FirstMinutes);
            if (hud == null || hud.canvas != null) {
                return false;
            }
            hud.canvas = UiKit.MakeCanvas(hud.transform, "FirstMinutesCanvas", 40);
            hud.CreateLayout(hud.canvas.transform);
            EditorUtility.SetDirty(hud);
            return true;
        }

        // `Sound (Sfx)` 아래에 재생기(Music · Voice)를 놓고, 소리 파일을 인스펙터 칸에 끼운다. 이미 채워진 칸은 그대로 둔다
        private static bool FillSound(Scene scene) {
            var holder = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Transform>(true))
                .FirstOrDefault(t => t.name == SceneNames.Sound);
            if (holder == null) {
                Debug.LogWarning("[erth] 플레이 씬에 '" + SceneNames.Sound + "' 오브젝트가 없어 소리를 채우지 못했어요.");
                return false;
            }
            FillSoundParts(holder.GetComponent<Sfx>() ?? holder.gameObject.AddComponent<Sfx>());
            return true;
        }

        // 재생기(Music · Voice)와 소리 파일 칸을 채운다 (이미 채워진 칸은 그대로)
        private static void FillSoundParts(Sfx sfx) {
            sfx.PlaceParts();
            sfx.fieldMusic = sfx.fieldMusic != null ? sfx.fieldMusic : LoadSound(SoundBank.FieldMusic);
            sfx.bossMusic = sfx.bossMusic != null ? sfx.bossMusic : LoadSound(SoundBank.BossMusic);
            sfx.nightMusic = sfx.nightMusic != null ? sfx.nightMusic : LoadSound(SoundBank.NightMusic);
            var slots = (sfx.sounds ?? new Sfx.SoundSlot[0]).ToList();
            foreach (var name in SoundBank.Names.Where(n => n != SoundBank.FieldMusic && n != SoundBank.BossMusic).OrderBy(n => n)) {
                var slot = slots.FirstOrDefault(s => s.name == name);
                if (slot == null) {
                    slots.Add(slot = new Sfx.SoundSlot { name = name });
                }
                slot.clip = slot.clip != null ? slot.clip : LoadSound(name);
            }
            sfx.sounds = slots.ToArray();
            EditorUtility.SetDirty(sfx);
        }

        // 타이틀 · 캐릭터 만들기 · 프롤로그의 배경음 오브젝트 (이미 있으면 곡이 비었을 때만 채움)
        private static void PlaceMusic(Component screen, string clipName) {
            var scene = screen.gameObject.scene;
            var music = scene.GetRootGameObjects().Select(o => o.GetComponentInChildren<SceneMusic>(true)).FirstOrDefault(c => c != null);
            if (music == null) {
                var go = new GameObject("Music (SceneMusic)");
                SceneManager.MoveGameObjectToScene(go, scene);
                music = go.AddComponent<SceneMusic>();
            }
            // 비었거나 예전 기본곡(플레이 곡)이면 새 기본곡으로 바꾼다. 직접 고른 다른 곡은 그대로 둔다
            bool isOldDefault = music.clip != null && music.clip == LoadSound(SoundBank.FieldMusic) && clipName != SoundBank.FieldMusic;
            music.clip = music.clip == null || isOldDefault ? LoadSound(clipName) : music.clip;
            EditorUtility.SetDirty(music);
        }

        // 프롤로그에는 Game 이 없어 대사 글자 소리를 낼 Sound (Sfx) 를 따로 둔다 (배경음은 SceneMusic 이 맡음)
        private static void PlaceSound(PrologueScreen screen) {
            var scene = screen.gameObject.scene;
            var sfx = scene.GetRootGameObjects().Select(o => o.GetComponentInChildren<Sfx>(true)).FirstOrDefault(c => c != null);
            if (sfx == null) {
                var go = new GameObject(SceneNames.Sound);
                SceneManager.MoveGameObjectToScene(go, scene);
                sfx = go.AddComponent<Sfx>();
                sfx.playsMusic = false;
            }
            FillSoundParts(sfx);
            screen.sfx = sfx;
        }

        public static AudioClip LoadSound(string name) {
            // 긴 곡은 mp3 로 넣기도 한다
            string path = AssetBaker.AudioFolder + "/" + name;
            var wav = AssetDatabase.LoadAssetAtPath<AudioClip>(path + ".wav");
            return wav != null ? wav : AssetDatabase.LoadAssetAtPath<AudioClip>(path + ".mp3");
        }

        // 대화창 조각(상자 · 그림 · 이름표 · 글 · 버튼)을 `Game/Dialogue (DialogueBox)` 아래에 놓는다. 이미 있으면 건드리지 않는다
        private static bool FillDialogue(Scene scene) {
            var box = FindOrAddSlot<DialogueBox>(scene, SceneNames.Dialogue);
            if (box == null) {
                return false;
            }
            if (box.panel != null) {
                return false;
            }
            PlaceDialogue(box);
            return true;
        }

        /// <summary>대화창 조각을 box 아래에 놓는다 (플레이 · 프롤로그 씬 공통).</summary>
        public static void PlaceDialogue(DialogueBox box) {
            var canvas = UiKit.MakeCanvas(box.transform, "DialogueCanvas", 50);
            box.CreateLayout(canvas.transform);
            EditorUtility.SetDirty(box);
        }

        /// <summary>프롤로그 씬: 주인공 · 모닥불 · 할머니 그림과 대화창 조각을 채운다 (이미 있으면 그대로).</summary>
        public static void Prologue(PrologueScreen screen) {
            var spec = LoadSpec();
            AssetBaker.BakeArt(LoadConfig());
            Show(screen.heroImage, Bake("hero_default_idle", HeroArt.Build(Look.Default, spec).Idle)[0], "Hero");
            screen.fireFrames = Load("fire", 3);
            screen.grandmaFrames = Load("grandma", 2);
            Show(screen.fireImage, screen.fireFrames[0], "Campfire");
            Show(screen.grandmaImage, screen.grandmaFrames[0], "Grandma");
            PlaceMusic(screen, SoundBank.NightMusic);
            PlaceSound(screen);
            if (screen.dialogue != null && screen.dialogue.panel == null) {
                PlaceDialogue(screen.dialogue);
            }
            EditorUtility.SetDirty(screen);
        }

        public static void Title(TitleScreen screen) {
            var spec = LoadSpec();
            Show(screen.heroImage, Bake("hero_default_idle", HeroArt.Build(Look.Default, spec).Idle)[0], "Hero");
            PlaceMusic(screen, SoundBank.MenuMusic);
            Motion(screen);
            screen.EnsureMenu();
            screen.EnsureSimpleMenu();
            screen.EnsureCloseX();
            screen.EnsureVolumeLayout();
            EditorUtility.SetDirty(screen);
        }

        // 타이틀의 모닥불 · 불씨 · 할머니를 잇는다. 주인공만 두므로 예전 하루 그림은 치운다
        private static void Motion(TitleScreen screen) {
            AssetBaker.BakeArt(LoadConfig());
            var all = screen.gameObject.scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Image>(true)).ToList();
            var haru = all.FirstOrDefault(i => i.name == "Haru");
            if (haru != null) {
                UnityEngine.Object.DestroyImmediate(haru.gameObject);
            }
            screen.fireImage = all.FirstOrDefault(i => i != null && i.name == "Campfire");
            screen.grandmaImage = all.FirstOrDefault(i => i != null && i.name == "Grandma");
            screen.fireFrames = Load("fire", 3);
            screen.grandmaFrames = Load("grandma", 2);
            if (screen.fireImage == null || (screen.sparks != null && screen.sparks.Length > 0)) {
                return;
            }
            var fire = screen.fireImage.rectTransform;
            screen.sparks = new RectTransform[5];
            for (int i = 0; i < screen.sparks.Length; i++) {
                var dot = UiKit.Box(fire.parent, "Spark " + (i + 1), fire.anchorMin, fire.anchoredPosition + new Vector2((i % 3 - 1) * 4f, 8f),
                    new Vector2(2f, 2f), i % 2 == 0 ? new Color(1f, 0.83f, 0.25f) : new Color(1f, 0.54f, 0.16f));
                dot.sprite = null;
                dot.raycastTarget = false;
                screen.sparks[i] = dot.rectTransform;
            }
        }

        private static Sprite[] Load(string name, int count) {
            return Enumerable.Range(0, count).Select(i => AssetDatabase.LoadAssetAtPath<Sprite>($"{AssetBaker.ArtFolder}/{name}_{i}.png")).ToArray();
        }

        public static void Character(CharacterCreator creator) {
            var spec = LoadSpec();
            UiKit.Theme = creator.theme;
            UiKit.SetFont(creator.font);
            Show(creator.preview, Bake("hero_default_front", HeroArt.Build(Look.Default, spec).Front.Idle)[0], "Preview");
            PlaceMusic(creator, SoundBank.MenuMusic);
            if (creator.viewPrevButton == null) {
                PlaceViewArrows(creator);
            }
            if (creator.dotsArea.childCount == 0) {
                PlaceDots(creator.dotsArea);
            }
            if (creator.optionsArea.GetComponentsInChildren<LookOption>(true).Length == 0) {
                PlaceOptions(creator.optionsArea, spec);
            }
        }

        // 미리보기 아래 양쪽에 ◀ ▶ 와 방향 이름을 놓는다 (미리보기와 같은 자리의 빈 묶음 안)
        private static void PlaceViewArrows(CharacterCreator creator) {
            var src = creator.preview.rectTransform;
            var box = UiKit.Area(src.parent, "View Arrows", src.anchorMin, src.anchoredPosition, src.sizeDelta);
            box.anchorMax = src.anchorMax;
            box.pivot = src.pivot;
            box.anchoredPosition = src.anchoredPosition;
            box.sizeDelta = src.sizeDelta;
            var size = new Vector2(28f, 24f);
            creator.viewPrevButton = UiKit.MakeButton(box, "View Prev", new Vector2(0f, 0f), new Vector2(6f, 6f), size, "◀", null);
            creator.viewNextButton = UiKit.MakeButton(box, "View Next", new Vector2(1f, 0f), new Vector2(-6f, 6f), size, "▶", null);
            creator.viewLabel = UiKit.Label(box, "View Label", new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(120f, 18f), 12, TextAnchor.MiddleCenter, UiKit.Paper, CharacterCreator.ViewNames[0]);
            EditorUtility.SetDirty(creator);
        }

        private static void Patch<T>(string path, Action<T> fill) where T : Component {
            bool wasOpen = SceneManager.GetSceneByPath(path).isLoaded;
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            var found = scene.GetRootGameObjects().Select(o => o.GetComponentInChildren<T>(true)).FirstOrDefault(c => c != null);
            if (found == null) {
                Debug.LogWarning($"[erth] {path} 에 {typeof(T).Name} 가 없어 채우지 못했어요.");
            } else {
                fill(found);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            if (!wasOpen) {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static LookSpec LoadSpec() {
            return LoadConfig().Look;
        }

        private static GameConfig LoadConfig() {
            if (SceneServices.LoadConfig() is Result<GameConfig, ConfigFailure>.Success ok) {
                return ok.Data;
            }
            throw new IOException("데이터 파일을 읽지 못해 화면을 채울 수 없어요.");
        }

        // 기본 주인공 미리보기 그림은 부품 그림에서 매번 다시 구워 파일로 남긴다 (부품을 고치면 편집 화면에도 바로 반영, 같은 파일이라 씬 연결은 유지)
        private static Sprite[] Bake(string name, Sprite[] drawn) {
            SetupPaths.EnsureFolder(AssetBaker.ArtFolder);
            var saved = new Sprite[drawn.Length];
            for (int i = 0; i < drawn.Length; i++) {
                string path = $"{AssetBaker.ArtFolder}/{name}_{i}.png";
                byte[] bytes = drawn[i].texture.EncodeToPNG();
                if (!File.Exists(path) || !File.ReadAllBytes(path).SequenceEqual(bytes)) {
                    File.WriteAllBytes(path, bytes);
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                    AssetBaker.ApplyPivot(path, drawn[i]);
                }
                saved[i] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            return saved;
        }

        private static void Show(Image image, Sprite sprite, string name) {
            if (image == null) {
                return;
            }
            image.name = name;
            image.sprite = sprite;
            image.color = Color.white;
            EditorUtility.SetDirty(image);
        }

        private static void PlaceDots(RectTransform area) {
            int n = CreatorSteps.All.Count;
            const float size = 12f, space = 18f;
            for (int i = 0; i < n; i++) {
                var x = (i - (n - 1) / 2f) * space;
                var color = i == 0 ? UiKit.Theme.button : UiKit.Theme.ghostButton;
                UiKit.Circle(area, "Dot" + (i + 1), new Vector2(0.5f, 0.5f), new Vector2(x, 0f), size, color);
            }
        }

        // 단계마다 묶음 하나. 편집 화면에서는 첫 단계만 켜 둔다
        private static void PlaceOptions(RectTransform area, LookSpec spec) {
            float width = area.sizeDelta.x;
            for (int step = 0; step < CreatorSteps.All.Count; step++) {
                var s = CreatorSteps.All[step];
                if (s.IsName) {
                    continue;
                }
                var group = UiKit.Stretch(area, "Step " + (step + 1));
                group.offsetMin = group.offsetMax = Vector2.zero;
                float y = 0f;
                foreach (var (part, label) in s.Parts) {
                    UiKit.Label(group, "Label " + part, new Vector2(0f, 1f), new Vector2(0f, -y), new Vector2(width, 16f), 12, TextAnchor.UpperLeft, UiKit.Gold, label);
                    y += 18f;
                    y = CreatorSteps.IsColor(part) ? PlaceSwatches(group, part, spec, y, width) : PlaceChips(group, part, spec, y, width);
                    y += Gap * 2f;
                }
                group.gameObject.SetActive(step == 0);
            }
        }

        private static float PlaceSwatches(RectTransform group, LookPart part, LookSpec spec, float y, float width) {
            var colors = CreatorSteps.Colors(part, spec);
            float x = 0f;
            for (int i = 0; i < colors.Count; i++) {
                if (x + SwatchSize > width) {
                    x = 0f;
                    y += SwatchSize + Gap;
                }
                var img = UiKit.Circle(group, $"{part} {i}", new Vector2(0f, 1f), new Vector2(x, -y), SwatchSize, Pal.Hex(colors[i]));
                img.gameObject.AddComponent<Button>();
                Mark(img.gameObject, part, i);
                x += SwatchSize + Gap;
            }
            return y + SwatchSize;
        }

        private static float PlaceChips(RectTransform group, LookPart part, LookSpec spec, float y, float width) {
            float x = 0f;
            for (int i = 0; i < Look.CountOf(part, spec); i++) {
                string name = CreatorSteps.NameOf(part, i, spec);
                float w = Mathf.Max(44f, name.Length * 13f + 18f);
                if (x + w > width) {
                    x = 0f;
                    y += ChipHeight + Gap;
                }
                var b = UiKit.MakeButton(group, $"{part} {i}", new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(w, ChipHeight), name, null);
                b.GetComponentInChildren<Text>().fontSize = 12;
                UiKit.Highlight(b, i == 0);
                Mark(b.gameObject, part, i);
                x += w + Gap;
            }
            return y + ChipHeight;
        }

        private static void Mark(GameObject go, LookPart part, int value) {
            var option = go.AddComponent<LookOption>();
            option.part = part;
            option.value = value;
        }
    }

    /// <summary>타이틀 씬을 열거나 코드가 컴파일되면 메뉴를 새 배치로 맞춘다 — ▶ 를 누르지 않아도 편집 화면이 같게. 저장은 사용자가 한다.</summary>
    internal static class TitleMenuSync {
        [InitializeOnLoadMethod]
        private static void Watch() {
            EditorSceneManager.sceneOpened += (scene, mode) => Apply(scene);
            EditorApplication.delayCall += () => {
                for (int i = 0; i < SceneManager.sceneCount; i++) {
                    Apply(SceneManager.GetSceneAt(i));
                }
            };
        }

        private static void Closed(UnityEngine.UI.Button b, Scene scene) {
            if (Erth.UI.UiKit.DockClose(b)) {
                foreach (var piece in b.GetComponentsInChildren<Component>(true)) {
                    EditorUtility.SetDirty(piece);
                }
                EditorSceneManager.MarkSceneDirty(scene);
            }
        }

        private static void Apply(Scene scene) {
            UiSpreadMenu.ApplyMobilePreview(scene);
            if (EditorApplication.isPlayingOrWillChangePlaymode || !scene.isLoaded) {
                return;
            }
            foreach (var root in scene.GetRootGameObjects()) {
                var title = root.GetComponentInChildren<Erth.UI.TitleScreen>(true);
                if (title != null && (title.EnsureMenu() | title.EnsureSimpleMenu() | title.EnsureCloseX() | title.EnsureVolumeLayout() | title.EnsureCoopButton() | title.EnsureIcons())) {
                    EditorUtility.SetDirty(title);
                    EditorSceneManager.MarkSceneDirty(scene);
                }
                foreach (var touch in root.GetComponentsInChildren<Erth.UI.TouchControls>(true)) {
                    if (touch.EnsureButtonNames()) {
                        EditorSceneManager.MarkSceneDirty(scene);
                    }
                }
                foreach (var screens in root.GetComponentsInChildren<Erth.UI.Overlays>(true)) {
                    if (screens.EnsurePanelNames()) {
                        EditorSceneManager.MarkSceneDirty(scene);
                    }
                }
                foreach (var sound in root.GetComponentsInChildren<Erth.Fx.Sfx>(true)) {
                    if (sound.RemoveSpareVoices()) {
                        EditorSceneManager.MarkSceneDirty(scene);
                    }
                }
                foreach (var hud in root.GetComponentsInChildren<Erth.UI.Hud>(true)) {
                    if (hud.questButton != null && (hud.EnsureEnvelope() | (hud.settingsButton != null && hud.EnsureGear()) | hud.EnsureSmallMarks() | hud.EnsureLvArrow() | hud.EnsureObjectivePreview() | hud.EnsureGroups())) {
                        EditorUtility.SetDirty(hud);
                        EditorSceneManager.MarkSceneDirty(scene);
                    }
                }
                foreach (var menus in root.GetComponentsInChildren<Erth.UI.Overlays>(true)) {
                    if (menus.okButton != null && (menus.EnsureCloseDocked() | menus.EnsureSummaryCard())) {
                        foreach (var piece in menus.GetComponentsInChildren<Component>(true)) {
                            if (piece != null) {   // 스크립트가 빠진 조각은 null 로 온다
                                EditorUtility.SetDirty(piece);
                            }
                        }
                        EditorSceneManager.MarkSceneDirty(scene);
                    }
                }
                foreach (var life in root.GetComponentsInChildren<Erth.UI.LifeScreen>(true)) {
                    Closed(life.closeButton, scene);
                    if (life.EnsureFrame() | life.EnsureSmallKeys()) {
                        EditorUtility.SetDirty(life);
                        EditorSceneManager.MarkSceneDirty(scene);
                    }
                }
                foreach (var shop in root.GetComponentsInChildren<Erth.UI.WardrobeScreen>(true)) {
                    Closed(shop.closeButton, scene);
                    if (shop.root != null && shop.EnsureShopStyle()) {
                        EditorUtility.SetDirty(shop);
                        EditorSceneManager.MarkSceneDirty(scene);
                    }
                }
            }
        }
    }
}
