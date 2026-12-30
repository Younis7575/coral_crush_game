using UnityEngine;

namespace EndlessRunner
{
    /// <summary>A goal with a counter. Used by missions and achievements.</summary>
    [CreateAssetMenu(menuName = "Coral Rush/Mission")]
    public sealed class MissionData : ScriptableObject
    {
        public string id;
        [Tooltip("{0} is replaced by the target.")]
        public string description;
        public StatType stat;
        public int target = 100;
        public int reward = 200;
        public string Text => string.Format(description, target.ToString("N0"));
    }
}
