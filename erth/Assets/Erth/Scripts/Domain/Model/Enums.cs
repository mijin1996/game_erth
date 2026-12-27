namespace Erth.Domain.Model {
    public enum BuildingEffect {
        None,
        MaxHp,
        Gather,
        Damage,
        Turret,
        Heal,
        Magic,
        Deco
    }

    public enum BulletPattern {
        Spread3,
        Ring8,
        BossCycle,
        // 바다 (뒤에만 더한다)
        Lightning,
        TurtleCycle,
        // 시장 (뒤에만 더한다)
        Charge,
        ScaleCycle,
        // 축제 (뒤에만 더한다)
        ClownCycle,
        // 마지막 장 (뒤에만 더한다)
        AshCycle,
        // 계절 몬스터 (뒤에만 더한다)
        Spores,
        // 틈새 동굴 (뒤에만 더한다)
        CaveCycle
    }

    public enum PageType {
        Unknown,
        BuildCount,
        RescueNpc,
        NightInZone,
        PurifyBoss,
        // 2권부터 (뒤에만 더한다)
        RepairRegion,
        NightCatch,
        // 3권 (뒤에만 더한다)
        SellCount,
        CookKinds,
        // 4권 (뒤에만 더한다)
        FriendCount
    }

    public enum SpellShape {
        Bolt,
        Wave,
        Shard,
        Strike
    }

    public enum ComboShape {
        Tornado,
        Burst,
        Overload,
        Blizzard,
        Storm,
        Chain
    }

    public enum UnlockType {
        Stage,
        Page
    }

    public enum StoryStage {
        Intro = 0,
        TalkToGrandma = 1,
        PlantFlower = 2,
        FindForest = 3,
        Book = 4,
        Done = 5
    }
}
