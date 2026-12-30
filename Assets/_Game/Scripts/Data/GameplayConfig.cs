using UnityEngine;

namespace EndlessRunner
{
    /// <summary>All gameplay tuning. Distances are metres, times are seconds.</summary>
    [CreateAssetMenu(menuName = "Coral Rush/Gameplay Config")]
    public sealed class GameplayConfig : ScriptableObject
    {
        [Header("Speed")]
        public float startSpeed = 11f;
        public float maxSpeed = 26f;
        [Tooltip("Seconds until about 63% of the speed range is reached.")]
        public float speedRampTime = 110f;

        [Header("Lanes")]
        public float laneWidth = 2.4f;
        public float laneChangeTime = 0.18f;

        [Header("Jump and slide")]
        public float jumpHeight = 1.75f;
        public float bootsJumpHeight = 3.6f;
        public float jumpDuration = 0.62f;
        public float slideDuration = 0.7f;
        public float fastFallSpeed = 24f;
        public float inputBuffer = 0.15f;
        public float coyoteTime = 0.08f;
        public float stepHeight = 0.35f;
        public float standHeight = 1.6f;
        public float slideHeight = 0.75f;

        [Header("Touch")]
        [Tooltip("Swipe length as a fraction of the shorter screen side.")]
        [Range(0.01f, 0.3f)] public float swipeThreshold = 0.06f;
        public float doubleTapTime = 0.3f;

        [Header("Track")]
        public float firstRowDistance = 45f;
        public float spawnAhead = 170f;
        public float despawnBehind = 18f;
        public float segmentLength = 40f;
        [Tooltip("Gap between obstacle rows, in seconds of running, at the lowest and highest difficulty.")]
        public float easyGapSeconds = 1.75f;
        public float hardGapSeconds = 1.15f;
        public float movingVehicleRange = 70f;
        [Range(0f, 1f)] public float movingVehicleRatio = 0.55f;
        public float coinSpacing = 1.6f;
        public float themeLength = 600f;
        public float powerUpInterval = 260f;

        [Header("Forgiveness")]
        public float reviveInvulnerability = 2.5f;
        public float boardBreakInvulnerability = 1.5f;
        public float stumbleWindow = 5f;
        public float boardDuration = 30f;
        public float jetpackHeight = 7f;

        [Header("Ocean current and shark hunt")]
        public float firstSectionDistance = 320f;
        [Tooltip("Normal track between two sections.")]
        public float sectionInterval = 520f;
        public float currentSeconds = 9f;
        public float currentSpeed = 1.2f;
        public float huntSeconds = 13f;
        public float swimLowest = 0.9f;
        public float swimStep = 1.8f;
        [Tooltip("Height that a bubble throws the runner to.")]
        public float bounceHeight = 4.4f;

        [Header("Skill")]
        [Tooltip("A dodge this many seconds before the obstacle counts as a close call.")]
        public float closeCallTime = 0.3f;
        public float flowSeconds = 7f;

        /// <summary>Gravity that yields exactly <see cref="jumpHeight"/> over <see cref="jumpDuration"/>.</summary>
        public float Gravity => 8f * jumpHeight / (jumpDuration * jumpDuration);

        /// <summary>Take-off velocity needed to reach <paramref name="height"/>.</summary>
        public float JumpVelocity(float height) => Mathf.Sqrt(2f * Gravity * height);

        private void OnValidate()
        {
            startSpeed = Mathf.Max(1f, startSpeed); maxSpeed = Mathf.Max(startSpeed, maxSpeed);
            jumpDuration = Mathf.Max(0.1f, jumpDuration); laneChangeTime = Mathf.Max(0.02f, laneChangeTime);
        }
    }
}
