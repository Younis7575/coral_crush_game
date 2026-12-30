using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Six level upgrade track for one power-up.</summary>
    [CreateAssetMenu(menuName = "Coral Rush/Upgrade")]
    public sealed class UpgradeData : ScriptableObject
    {
        /// <summary>Highest purchasable level.</summary>
        public const int MaxLevel = 6;
        public PowerUpType type;
        public string displayName;
        [TextArea] public string description;
        public Sprite icon;
        public Color color = Color.white;
        [Tooltip("Active seconds at level 0 to 6.")]
        public float[] durations = { 8f, 10f, 12f, 14f, 17f, 20f, 24f };
        [Tooltip("Price of level 1 to 6.")]
        public int[] costs = { 400, 900, 1800, 3500, 6500, 11000 };

        /// <summary>Seconds the power-up lasts at <paramref name="level"/>.</summary>
        public float Duration(int level) => durations[Mathf.Clamp(level, 0, durations.Length - 1)];
        /// <summary>Price for moving up from <paramref name="level"/>, or -1 when maxed.</summary>
        public int CostFrom(int level) => level < 0 || level >= Mathf.Min(MaxLevel, costs.Length) ? -1 : costs[level];
    }
}
