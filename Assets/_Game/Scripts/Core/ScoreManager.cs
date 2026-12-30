using System;

namespace EndlessRunner
{
    /// <summary>Distance, score, coins and pickup combos for the current run.</summary>
    public sealed class ScoreManager
    {
        private readonly EconomyConfig rules; private double score; private float comboTimer;
        public ScoreManager(EconomyConfig economy) => rules = economy;
        public int Score => (int)Math.Min(int.MaxValue, score);
        public int Coins { get; private set; }
        public int Gems { get; private set; }
        public float Distance { get; private set; }
        /// <summary>Permanent multiplier earned from mission sets.</summary>
        public int BaseMultiplier { get; private set; } = 1;
        public int Multiplier { get; private set; } = 1;
        public int Combo { get; private set; }
        public event Action<int> CoinsChanged;
        public event Action<int> GemsChanged;
        public event Action<int> MultiplierChanged;
        /// <summary>Raised at every tenth coin of a streak.</summary>
        public event Action<int> ComboReached;

        public void Reset(int baseMultiplier)
        {
            score = 0; Coins = Gems = Combo = 0; Distance = comboTimer = 0f; BaseMultiplier = Math.Max(1, baseMultiplier); Multiplier = 0; SetFactor(1); CoinsChanged?.Invoke(0); GemsChanged?.Invoke(0);
        }
        public void SetFactor(int factor) { int m = BaseMultiplier * factor; if (m == Multiplier) return; Multiplier = m; MultiplierChanged?.Invoke(m); }
        public void SetBase(int value) { int f = Multiplier / Math.Max(1, BaseMultiplier); BaseMultiplier = Math.Max(1, value); SetFactor(Math.Max(1, f)); }
        public void Tick(float distance, float dt)
        {
            float d = distance - Distance; if (d > 0f) { score += d * 5.0 * Multiplier; Distance = distance; }
            if (comboTimer > 0f && (comboTimer -= dt) <= 0f) Combo = 0;
        }
        /// <summary>Rewards skill: near misses, rings and escapes.</summary>
        public int AddBonus(int points) { int p = points * Multiplier; score += p; return p; }
        /// <summary>Raises the bonus for coins in a row.</summary>
        public int ComboFactor { get; set; } = 1;
        public void AddCoin()
        {
            Coins++; Combo++; comboTimer = 1.2f; score += 2 * Multiplier; CoinsChanged?.Invoke(Coins);
            if (Combo % 10 == 0) { score += rules.comboBonus * (Math.Min(Combo, rules.comboCap) / 10) * Multiplier * ComboFactor; ComboReached?.Invoke(Combo); }
        }
        public void AddGem() { Gems++; score += 100 * Multiplier; GemsChanged?.Invoke(Gems); }
    }
}
