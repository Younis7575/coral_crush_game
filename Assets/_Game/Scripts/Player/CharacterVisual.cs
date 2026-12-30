using UnityEngine;

namespace EndlessRunner
{
    /// <summary>
    /// Drives a character's Animator from motor events. Contains no gameplay rules.
    /// Every running clip covers one stride at the ground speed in its name, so the blend by real speed keeps the feet planted.
    /// </summary>
    public sealed class CharacterVisual : MonoBehaviour
    {
        /// <summary>Ground speeds in m/s that running clips exist for, and the length of one stride in seconds.</summary>
        public static readonly float[] RunSpeeds = { 8f, 11f, 14f, 18f, 22f, 26f, 32f };
        private static readonly float[] Stride = { 31f / 60f, 29f / 60f, 27f / 60f, 25f / 60f, 23f / 60f, 22f / 60f, 22f / 60f };
        public static readonly int SpeedParameter = Animator.StringToHash("Speed"), RateParameter = Animator.StringToHash("Rate");
        private static readonly int Idle = Hash("Idle"), Look = Hash("IdleLook"), Hello = Hash("Wave"), Run = Hash("Run"), Jump = Hash("Jump"), JumpR = Hash("JumpR"), Fall = Hash("Fall"), Land = Hash("Land"), Slide = Hash("Slide"), Roll = Hash("Roll"),
            StumbleState = Hash("Stumble"), CrashState = Hash("Crash"), VictoryState = Hash("Victory"), Board = Hash("Hoverboard"), Jet = Hash("Jetpack"), Swim = Hash("Swim");
        private const float RisePhase = 0.76f, HighestRate = 1.25f;
        [SerializeField] private Animator animator;
        private int current; private float hold, speed = 11f, lastPhase, idleTimer; private bool lookNext;

        /// <summary>Raised when a foot touches the ground while running.</summary>
        public event System.Action FootDown;
        public Animator Animator => animator;
        private static int Hash(string s) => Animator.StringToHash(s);
        private void Awake() { if (animator == null) animator = GetComponentInChildren<Animator>(); }

        /// <summary>Animator values that make the feet cover the given ground speed.</summary>
        public static void Gait(float metresPerSecond, out float blend, out float rate)
        {
            blend = Mathf.Clamp(metresPerSecond, RunSpeeds[0], RunSpeeds[RunSpeeds.Length - 1]); rate = Mathf.Clamp(metresPerSecond / blend, 0.6f, HighestRate);
        }
        private float StrideTime { get { for (int i = 1; i < RunSpeeds.Length; i++) if (speed <= RunSpeeds[i]) return Mathf.Lerp(Stride[i - 1], Stride[i], Mathf.InverseLerp(RunSpeeds[i - 1], RunSpeeds[i], speed)); return Stride[Stride.Length - 1]; } }
        private bool Striding => current == Run || current == Land || current == StumbleState;
        /// <summary>Position in the stride, 0 to 1. The left foot lands at 0 and the right foot at 0.5.</summary>
        private float Phase { get { var s = animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0); return Mathf.Repeat(s.normalizedTime, 1f); } }

        /// <summary>Chooses the looping state each frame unless a one-shot is still playing.</summary>
        public void Tick(PlayerMotor m, bool onBoard, float metresPerSecond, float dt)
        {
            if (animator == null) return;
            Gait(metresPerSecond, out speed, out float rate); animator.SetFloat(SpeedParameter, speed); animator.SetFloat(RateParameter, rate);
            if (Striding) { float p = Phase; if (p < lastPhase - 0.5f || lastPhase < 0.5f && p >= 0.5f) FootDown?.Invoke(); lastPhase = p; }
            hold -= dt;
            if (m.Flying) { Play(m.Swimming ? Swim : Jet, 0.2f, 0f); return; }
            if (hold > 0f) return;
            if (!m.Grounded && !onBoard) Play(Fall, 0.15f, 0f);
            else if (!m.Sliding)
            {
                if (onBoard) Play(Board, 0.12f, 0f);
                // Landing and stumbling are full strides, so running simply continues them.
                else if (current != Run) { bool stride = Striding; float at = stride ? Phase : RisePhase; lastPhase = at; Play(Run, stride ? 0.06f : 0.12f, 0f, at * StrideTime); }
            }
        }

        /// <summary>Keeps the runner alive in the menu with a glance around or a wave from time to time.</summary>
        public void TickMenu(float dt)
        {
            if (animator == null || current == Board) return; hold -= dt; if (hold > 0f) return; if (current != Idle) { Play(Idle, 0.25f, 0f); idleTimer = Random.Range(4f, 7f); }
            if ((idleTimer -= dt) > 0f) return; lookNext = !lookNext; if (lookNext) Play(Look, 0.25f, 3.2f); else Play(Hello, 0.25f, 1.9f);
        }
        /// <summary>A short reaction to a tap or a new outfit.</summary>
        public void Greet(bool cheer) { if (current == Board || hold > 0.6f) return; if (cheer) Play(VictoryState, 0.12f, 1.55f); else Play(Hello, 0.15f, 1.9f); }

        // The leg that is behind the body pushes off.
        public void OnJump() { bool left = true; if (Striding) { float p = Phase; left = p < 0.35f || p > 0.85f; } Play(left ? Jump : JumpR, 0.05f, 0.4f); }
        public void OnLand(float impact, bool onBoard) { if (onBoard || impact < 3f) { hold = 0f; return; } lastPhase = 0f; Play(Land, 0.05f, StrideTime * 0.94f); }
        public void OnSlide(bool roll) => Play(roll ? Roll : Slide, roll ? 0.04f : 0.07f, 0.6f);
        public void OnSlideEnd() => hold = 0f;
        public void OnStumble() { float at = Striding ? Phase : 0f; lastPhase = 0f; Play(StumbleState, at < 0.25f || at > 0.75f ? 0.06f : 0.12f, StrideTime * 0.94f); }
        public void OnCrash() => Play(CrashState, 0.05f, 99f);
        public void OnVictory() => Play(VictoryState, 0.1f, 1.55f);
        public void OnIdle() { hold = 0f; idleTimer = Random.Range(4f, 7f); Play(Idle, 0.15f, 0f); }
        public void OnBoardPose() { hold = 0f; Play(Board, 0.2f, 0f); }
        public void OnRun() { hold = 0f; current = 0; lastPhase = 0f; Play(Run, 0.15f, 0f); }

        private void Play(int state, float fade, float holdFor, float offset = 0f)
        {
            hold = holdFor;
            if (animator == null || current == state && holdFor <= 0f) return;
            current = state; animator.CrossFadeInFixedTime(state, fade, 0, offset);
        }
    }
}
