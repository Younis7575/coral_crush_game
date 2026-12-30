using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Permanent upgrade track.</summary>
    [CreateAssetMenu(menuName = "Coral Rush/Upgrade")]
    public sealed class UpgradeData : ScriptableObject
    {
        /// <summary>Highest level any track may have.</summary>
        public const int MaxLevel = 6;
        public string id;
        public string displayName;
        public string description;
        public string icon;
        public Color color = Color.white;
        [Tooltip("Shown after the value, for example s or m.")]
        public string unit = "s";
        [Tooltip("Effect at level 0 and at each level after it.")]
        public float[] values = { 8f, 10f, 12f, 14f, 17f, 20f, 24f };
        [Tooltip("Coin price of each level.")]
        public int[] costs = { 400, 900, 1800, 3500, 6500, 11000 };

        /// <summary>Levels that can be bought.</summary>
        public int Levels => Mathf.Min(MaxLevel, Mathf.Min(costs.Length, values.Length - 1));
        public float Value(int level) => values[Mathf.Clamp(level, 0, values.Length - 1)];
        /// <summary>Price for moving up from <paramref name="level"/>, or -1 when maxed.</summary>
        public int CostFrom(int level) => level < 0 || level >= Levels ? -1 : costs[level];
    }
}
