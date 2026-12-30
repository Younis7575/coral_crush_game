using System;

namespace EndlessRunner
{
    /// <summary>
    /// Timers for power-ups, the hoverboard and invulnerability. Different power-ups run together; collecting the
    /// same one again restarts its timer. Timers only advance while the run is being ticked, so pausing stops them.
    /// </summary>
    public sealed class PowerUpManager
    {
        public const int Count = 6;
        public const float BoostSpeed = 1.8f, JetpackSpeed = 1.35f, HeadStartSeconds = 8f;
        private readonly GameCatalog catalog; private readonly EconomyService economy; private readonly PlayerStore store;
        private readonly float[] left = new float[Count], total = new float[Count];
        private float board, invulnerable;
        public PowerUpManager(GameCatalog c, EconomyService e, PlayerStore s) { catalog = c; economy = e; store = s; }

        public event Action<PowerUpType> Activated;
        public event Action<PowerUpType> Expired;
        /// <summary>Raised with true when the board starts, false when it runs out or breaks.</summary>
        public event Action<bool> BoardChanged;

        /// <summary>Talent of the current runner.</summary>
        public Perk Perk { get; set; }
        public bool IsActive(PowerUpType t) => left[(int)t] > 0f;
        public float TimeLeft(PowerUpType t) => left[(int)t];
        /// <summary>Remaining share, 1 to 0, for HUD rings.</summary>
        public float Fraction(PowerUpType t) => total[(int)t] > 0f ? left[(int)t] / total[(int)t] : 0f;
        public bool BoardActive => board > 0f;
        public float BoardFraction => board / BoardSeconds;
        public bool Invulnerable => invulnerable > 0f || IsActive(PowerUpType.Boost);
        /// <summary>True when the next crash will be absorbed.</summary>
        public bool Protected => BoardActive || IsActive(PowerUpType.Shield);
        /// <summary>Double score doubles points only. Coins and gems are always counted once.</summary>
        public int ScoreFactor => IsActive(PowerUpType.ScoreMultiplier) ? 2 : 1;
        public float SpeedFactor => IsActive(PowerUpType.Boost) ? BoostSpeed : IsActive(PowerUpType.Jetpack) ? JetpackSpeed : 1f;
        public float MagnetRange => economy.Value(UpgradeId.MagnetRange, 14f);

        public float DurationOf(PowerUpType t) => economy.Value(UpgradeId.For(t), 8f) * (Perk == Perk.Charger ? 1.15f : Perk == Perk.Engineer && t == PowerUpType.Jetpack ? 1.35f : 1f);
        private float BoardSeconds => catalog.gameplay.boardDuration * (Perk == Perk.Rider ? 1.25f : 1f);
        /// <summary>Ends a power-up early.</summary>
        public void Cancel(PowerUpType t) { if (left[(int)t] <= 0f) return; left[(int)t] = 0f; Expired?.Invoke(t); }

        /// <summary>Starts or restarts a power-up. A shorter duration never cuts a longer one that is running.</summary>
        public void Activate(PowerUpType t, float seconds = 0f) { int i = (int)t; float d = Math.Max(left[i], seconds > 0f ? seconds : DurationOf(t)); left[i] = total[i] = d; Activated?.Invoke(t); }

        /// <summary>Consumes one board charge if possible.</summary>
        public bool TryBoard()
        {
            if (BoardActive || IsActive(PowerUpType.Jetpack) || !store.Consume(ItemId.BoardCharge)) return false;
            board = BoardSeconds; BoardChanged?.Invoke(true); return true;
        }

        /// <summary>Uses up the protection that absorbed a crash: the board first, then the shield.</summary>
        public bool AbsorbHit(out bool wasBoard)
        {
            wasBoard = BoardActive; if (!Protected) return false; GrantInvulnerability(catalog.gameplay.boardBreakInvulnerability);
            if (wasBoard) { board = 0f; BoardChanged?.Invoke(false); } else { left[(int)PowerUpType.Shield] = 0f; Expired?.Invoke(PowerUpType.Shield); }
            return true;
        }
        public void GrantInvulnerability(float seconds) => invulnerable = Math.Max(invulnerable, seconds);

        public void Tick(float dt)
        {
            if (invulnerable > 0f) invulnerable = Math.Max(0f, invulnerable - dt);
            if (board > 0f) { board -= dt; if (board <= 0f) { board = 0f; BoardChanged?.Invoke(false); } }
            for (int i = 0; i < Count; i++)
            {
                if (left[i] <= 0f) continue;
                left[i] -= dt; if (left[i] <= 0f) { left[i] = 0f; Expired?.Invoke((PowerUpType)i); }
            }
        }

        /// <summary>Ends everything without events, for a new run.</summary>
        public void Clear() { for (int i = 0; i < Count; i++) left[i] = total[i] = 0f; board = invulnerable = 0f; }
    }
}
