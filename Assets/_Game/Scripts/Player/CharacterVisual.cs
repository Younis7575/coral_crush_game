using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Drives a character's Animator from motor events. Contains no gameplay rules.</summary>
    public sealed class CharacterVisual : MonoBehaviour
    {
        private static readonly int Idle = Animator.StringToHash("Idle"), Run = Animator.StringToHash("Run"), Jump = Animator.StringToHash("Jump"),
            Fall = Animator.StringToHash("Fall"), Land = Animator.StringToHash("Land"), Slide = Animator.StringToHash("Slide"), Roll = Animator.StringToHash("Roll"),
            DodgeLeft = Animator.StringToHash("DodgeLeft"), DodgeRight = Animator.StringToHash("DodgeRight"), StumbleState = Animator.StringToHash("Stumble"),
            CrashState = Animator.StringToHash("Crash"), VictoryState = Animator.StringToHash("Victory"), Board = Animator.StringToHash("Hoverboard"),
            Jet = Animator.StringToHash("Jetpack"), RunSpeed = Animator.StringToHash("RunSpeed");
        [SerializeField] private Animator animator;
        private int current; private float hold;

        /// <summary>Raised by the Run clip's animation events.</summary>
        public event System.Action FootDown;

        public Animator Animator => animator;
        private void Awake() { if (animator == null) animator = GetComponentInChildren<Animator>(); }
        /// <summary>Animation event receiver.</summary>
        public void Footstep() => FootDown?.Invoke();

        /// <summary>Chooses the looping state each frame unless a one-shot is still playing.</summary>
        public void Tick(PlayerMotor m, bool onBoard, float speed, float dt)
        {
            if (animator == null) return;
            animator.SetFloat(RunSpeed, Mathf.Clamp(speed / 8.5f, 0.9f, 2.4f));
            hold -= dt;
            if (m.Flying) { Play(Jet, 0.2f, 0f); return; }
            if (hold > 0f) return;
            if (!m.Grounded && !onBoard) Play(Fall, 0.15f, 0f);
            else if (!m.Sliding) Play(onBoard ? Board : Run, 0.12f, 0f);
        }

        public void OnJump() => Play(Jump, 0.06f, 0.5f);
        public void OnLand(float impact, bool onBoard) { if (!onBoard && impact > 14f) Play(Land, 0.05f, 0.16f); else hold = 0f; }
        public void OnSlide(bool roll) => Play(roll ? Roll : Slide, 0.06f, 0.6f);
        public void OnSlideEnd() => hold = 0f;
        public void OnDodge(int dir, PlayerMotor m, bool onBoard) { if (m.Grounded && !m.Sliding && !onBoard) Play(dir < 0 ? DodgeLeft : DodgeRight, 0.05f, 0.2f); }
        public void OnStumble() => Play(StumbleState, 0.05f, 0.5f);
        public void OnCrash() => Play(CrashState, 0.05f, 99f);
        public void OnVictory() => Play(VictoryState, 0.1f, 1.2f);
        public void OnIdle() { hold = 0f; Play(Idle, 0.15f, 0f); }
        public void OnBoardPose() { hold = 0f; Play(Board, 0.2f, 0f); }
        public void OnRun() { hold = 0f; current = 0; Play(Run, 0.15f, 0f); }

        private void Play(int state, float fade, float holdFor)
        {
            hold = holdFor;
            if (animator == null || current == state && holdFor <= 0f) return;
            current = state; animator.CrossFadeInFixedTime(state, fade, 0, 0f);
        }
    }
}
