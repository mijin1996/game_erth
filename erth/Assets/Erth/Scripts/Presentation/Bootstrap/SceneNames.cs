namespace Erth {
    /// <summary>
    /// 하이어라키 · 씬 이름 한곳 모음. 오브젝트 · 파일 이름은 영어만 쓴다 (한글 이름은 빌드 · 버전 관리 · 다른 도구에서 문제가 날 수 있음).
    /// 형식: "하는 일 (붙는 클래스)" 을 영어로. 게임(Game.Add)과 에디터 셋업이 같은 이름을 쓴다.
    /// </summary>
    public static class SceneNames {
        // 씬 (Assets/Scenes/*.unity, 빌드 순서 = 이 순서)
        public const string TitleScene = "Title";
        public const string CharacterScene = "Character";
        public const string PrologueScene = "Prologue";
        public const string PlayScene = "Play";

        public const string Bootstrap = "GameBootstrap";
        public const string GameRoot = "Game";
        public const string Map = "MapPreview";
        public const string Player1 = "Player1 (PlayerSlot)";
        public const string Player2 = "Player2 Haru (PlayerSlot)";

        public const string Fx = "Effects (FxSystem)";
        public const string Sound = "Sound (Sfx)";
        public const string DayNight = "DayNight";
        public const string DepthLook = "DepthLook";
        public const string World = "World (WorldView)";
        public const string Village = "Village (VillageView)";
        public const string Build = "BuildMode";
        public const string Enemies = "Enemies (EnemySpawner)";
        public const string Story = "Story (StoryDirector)";
        public const string Dialogue = "Dialogue (DialogueBox)";
        public const string Hud = "HUD (Hud)";
        public const string Touch = "TouchControls";
        public const string Menus = "Menus (Overlays)";
        public const string Wardrobe = "Wardrobe (WardrobeScreen)";
        public const string Life = "Life (LifeScreen)";
        public const string Living = "Living (LivingWorld)";
        public const string Guide = "ControlsGuide";
        public const string FirstMinutes = "FirstMinutes (FirstMinutesHud)";
        public const string Regions = "Regions (RegionView)";
        public const string Plaza = "Plaza (PlazaWorld)";
        public const string Recognition = "Recognition (VillageScreens)";
        public const string Forge = "Forge (ForgeScreen)";
        public const string CaveRoom = "CaveRoom (CaveRoomView)";

        /// <summary>예전 이름(짧은 영어 · 한글) → 지금 이름 (이미 만든 씬을 열 때 바꿔 준다).</summary>
        public static readonly (string old, string now)[] Renamed = {
            ("게임 시작 (GameBootstrap)", Bootstrap), ("게임 (Game)", GameRoot),
            ("맵 편집 (MapPreview)", Map), ("맵 편집 (미리보기)", Map),
            ("1P 주인공 (PlayerSlot)", Player1), ("Player1 (주인공)", Player1),
            ("2P 하루 (PlayerSlot)", Player2), ("Player2 (하루)", Player2),
            ("이펙트 (FxSystem)", Fx), ("Fx", Fx),
            ("소리 (Sfx)", Sound), ("Sfx", Sound),
            ("낮밤 · 조명 (DayNight)", DayNight),
            ("월드 (WorldView)", World), ("World", World),
            ("마을 건물 (VillageView)", Village), ("VillageView", Village),
            ("건설 모드 (BuildMode)", Build),
            ("괴물 (EnemySpawner)", Enemies), ("Enemies", Enemies),
            ("이야기 (StoryDirector)", Story), ("Story", Story),
            ("대화 상자 (DialogueBox)", Dialogue), ("Dialogue", Dialogue),
            ("Hud", Hud),
            ("터치 조작 (TouchControls)", Touch),
            ("메뉴 화면 (Overlays)", Menus), ("Overlays", Menus),
            ("조작법 안내 (ControlsGuide)", Guide),
        };
    }
}
