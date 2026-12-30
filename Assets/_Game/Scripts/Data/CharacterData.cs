using UnityEngine;

namespace EndlessRunner
{
    /// <summary>One playable runner.</summary>
    [CreateAssetMenu(menuName = "Coral Rush/Character")]
    public sealed class CharacterData : ShopItem
    {
        public Color accent = Color.white;
        [Tooltip("Model with the shared rig and an Animator.")]
        public GameObject prefab;
    }
}
