namespace EndlessRunner
{
    /// <summary>Top level application states.</summary>
    public enum GameState { Menu, Running, Paused, Crashed, GameOver }

    /// <summary>The four timed power-ups.</summary>
    public enum PowerUpType { CoinMagnet, Jetpack, HighJumpBoots, ScoreMultiplier }

    /// <summary>How the player can deal with one lane of one obstacle row.</summary>
    public enum CellType { Empty, JumpBarrier, SlideBarrier, Block, Vehicle, MovingVehicle, RampVehicle }

    /// <summary>Statistic that a mission or achievement counts.</summary>
    public enum StatType { Coins, Jumps, Slides, Distance, PowerUps, BoardsUsed, Runs }

    /// <summary>Discrete player commands.</summary>
    public enum PlayerCommand { None, Left, Right, Jump, Slide, Hoverboard }

    /// <summary>Every sound the game can request.</summary>
    public enum SoundId { Footstep, Jump, Land, Slide, Coin, Combo, PowerUp, BoardOn, BoardBreak, Stumble, Crash, Click, Purchase, Denied, Reward, LaneChange }

    /// <summary>User selectable rendering tiers.</summary>
    public enum QualityTier { Low, Medium, High }
}
