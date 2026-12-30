using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Sits beside the Animator and forwards clip events to the visual.</summary>
    public sealed class AnimationEventRelay : MonoBehaviour
    {
        private CharacterVisual visual;
        private void Awake() => visual = GetComponentInParent<CharacterVisual>();
        /// <summary>Called by the Run clip.</summary>
        public void Footstep() { if (visual != null) visual.Footstep(); }
    }
}
