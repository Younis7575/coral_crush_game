using System;

namespace EndlessRunner
{
    /// <summary>Timers for power-ups, the hoverboard and invulnerability.</summary>
    public sealed class PowerUpManager
    {
        private const int Count = 4;
        private readonly GameCatalog catalog; private readonly SaveSystem save;
        private readonly float[] left = new float[Count], total = new float[Count];
        private float board, invulnerable;
        public PowerUpManager(GameCatalog c, SaveSystem s) { catalog = c; save = s; }

        public event Action<PowerUpType> Activated;
        public event Action<PowerUpType> Expired;
        /// <summary>Raised with true when the board starts, false when it runs out or breaks.</summary>
        public event Action<bool> BoardChanged;

        public bool IsActive(PowerUpType t) => left[(int)t] > 0f;
        public float TimeLeft(PowerUpType t) => left[(int)t];
        /// <summary>Remaining share, 1 to 0, for HUD rings.</summary>
        public float Fraction(PowerUpType t) => total[(int)t] > 0f ? left[(int)t] / total[(int)t] : 0f;
        public bool BoardActive => board > 0f;
        public float BoardFraction => board / catalog.gameplay.boardDuration;
        public bool Invulnerable => invulnerable > 0f;
        public int ScoreFactor => IsActive(PowerUpType.ScoreMultiplier) ? 2 : 1;

        public float DurationOf(PowerUpType t) { var u = catalog.Upgrade(t); return u != null ? u.Duration(save.Data.upgradeLevels[(int)t]) : 8f; }

        /// <summary>Starts or refreshes a power-up.</summary>
        public void Activate(PowerUpType t) { int i = (int)t; left[i] = total[i] = DurationOf(t); Activated?.Invoke(t); }

        /// <summary>Consumes one board charge if possible.</summary>
        public bool TryBoard()
        {
            if (BoardActive || IsActive(PowerUpType.Jetpack) || save.Data.boardCharges <= 0) return false;
            save.Data.boardCharges--; board = catalog.gameplay.boardDuration; BoardChanged?.Invoke(true); return true;
        }

        /// <summary>Destroys the board and grants brief protection.</summary>
        public void BreakBoard() { if (!BoardActive) return; board = 0f; GrantInvulnerability(catalog.gameplay.boardBreakInvulnerability); BoardChanged?.Invoke(false); }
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
