using UnityEngine;

namespace EndlessRunner
{
    /// <summary>A goal with a counter. Used by daily and weekly missions and by achievements.</summary>
    [CreateAssetMenu(menuName = "Coral Rush/Mission")]
    public sealed class MissionData : ScriptableObject
    {
        public string id;
        [Tooltip("{0} is replaced by the target.")]
        public string description;
        public StatType stat;
        public GoalPeriod period;
        public int target = 100;
        public int reward = 200;
        public int gems;
        public int xp = 40;
        public string Text => string.Format(description, target.ToString("N0"));
        /// <summary>True when progress is a personal best instead of a sum.</summary>
        public static bool KeepsBest(StatType s) => s == StatType.CleanDistance || s == StatType.Combo;
    }
}
