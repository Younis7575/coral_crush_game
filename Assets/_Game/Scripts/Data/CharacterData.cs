using UnityEngine;

namespace EndlessRunner
{
    /// <summary>One playable runner.</summary>
    [CreateAssetMenu(menuName = "Coral Rush/Character")]
    public sealed class CharacterData : ScriptableObject
    {
        public string id;
        public string displayName;
        public string tagline;
        public int price;
        public Color accent = Color.white;
        [Tooltip("Model with the shared rig and an Animator.")]
        public GameObject prefab;
    }
}
