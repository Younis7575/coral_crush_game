namespace EndlessRunner
{
    /// <summary>Top level application states.</summary>
    public enum GameState { Menu, Running, Paused, Crashed, GameOver }

    public enum Currency { Coins, Gems }
    public enum Rarity { Common, Rare, Epic, Legendary }

    /// <summary>Timed power-ups found on the track.</summary>
    public enum PowerUpType { CoinMagnet, Jetpack, HighJumpBoots, ScoreMultiplier, Shield, Boost }

    /// <summary>How the player can deal with one lane of one obstacle row.</summary>
    public enum CellType { Empty, JumpBarrier, SlideBarrier, Block, Vehicle, MovingVehicle, RampVehicle }

    /// <summary>Statistic that a mission or achievement counts. CleanDistance and Combo keep the best value; the others add up.</summary>
    public enum StatType { Coins, Jumps, Slides, Distance, PowerUps, BoardsUsed, Runs, LaneSwitches, Gems, CleanDistance, Combo, CloseCalls, Rings, Pearls, Escapes, Flows }

    /// <summary>How often a goal starts again.</summary>
    public enum GoalPeriod { Daily, Weekly, Lifetime }

    /// <summary>Discrete player commands.</summary>
    public enum PlayerCommand { None, Left, Right, Jump, Slide, Hoverboard }

    /// <summary>Every sound the game can request.</summary>
    public enum SoundId { Footstep, Jump, Land, Slide, Coin, Combo, PowerUp, BoardOn, BoardBreak, Stumble, Crash, Click, Purchase, Denied, Reward, LaneChange, Gem, Shield, ShieldBreak, Boost, LevelUp, Current, Ring, Bounce, Crystal, Resonance, Lantern, Pearl, CloseCall, Flow, Warning, SharkBite, Escape, Pillar }

    /// <summary>Things on the track that are touched and are neither coins nor power-ups.</summary>
    public enum SpecialKind { Ring, Bounce, Crystal, Lantern, Pearl }
    /// <summary>Stretches of track with their own rules.</summary>
    public enum SectionKind { None, Current, Hunt }
    /// <summary>What makes a world play differently.</summary>
    public enum WorldTrait { None, Bubbles, Falling, Crystals, Darkness }
    /// <summary>The small talent of each character.</summary>
    public enum Perk { None, Flow, Treasure, NightEyes, Daring, Steady, Armoured, Lustre, Charger, Rider, Rhythm, Engineer, Tide }

    /// <summary>User selectable rendering tiers.</summary>
    public enum QualityTier { Low, Medium, High }

    /// <summary>Stable ids of consumables.</summary>
    public static class ItemId { public const string Revive = "revive", BoardCharge = "board_charge", HeadStart = "head_start", Pearl = "pearl", ReefStage = "reef_stage"; }

    /// <summary>Stable ids of permanent upgrades.</summary>
    public static class UpgradeId
    {
        public const string MagnetRange = "magnet_range", StartBoost = "start_boost";
        /// <summary>Upgrade that sets the duration of a power-up.</summary>
        public static string For(PowerUpType t) => t switch { PowerUpType.CoinMagnet => "magnet", PowerUpType.Jetpack => "jetpack", PowerUpType.HighJumpBoots => "boots", PowerUpType.ScoreMultiplier => "double", PowerUpType.Shield => "shield", _ => "boost" };
    }
}
