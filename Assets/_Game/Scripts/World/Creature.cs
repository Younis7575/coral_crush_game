using UnityEngine;

namespace EndlessRunner
{
    /// <summary>How a decorative animal moves. The swimming itself is done by the shader.</summary>
    public sealed class Creature : MonoBehaviour
    {
        [Tooltip("Metres per second along its own heading.")]
        public float speed = 2f;
        public float minSide = 7f, maxSide = 16f, minHeight = 2f, maxHeight = 7f;
        public float bob = 0.4f, bobRate = 0.8f;
        [Tooltip("Largest angle between its heading and the direction of the track.")]
        public float turn = 70f;
    }
}
