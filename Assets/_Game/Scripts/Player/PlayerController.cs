using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Owns the motor, moves the player object and swaps character and board models.</summary>
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Transform boardRoot;
        [SerializeField] private GameObject jetpackModel, bootsModel, bootsModelRight, magnetModel, shieldModel;
        [SerializeField] private float leanAngle = 17f;
        private GameObject characterInstance, boardInstance; private CharacterData shownCharacter; private HoverboardData shownBoard;
        private float lean, boardTime, shieldPop, swim; private SkinData skin;

        public PlayerMotor Motor { get; private set; }
        public CharacterVisual Visual { get; private set; }
        public bool OnBoard { get; private set; }
        /// <summary>Raised on each foot contact.</summary>
        public event System.Action FootDown;

        /// <summary>Creates the simulation. Called once by the composition root.</summary>
        public void Initialize(GameplayConfig cfg, IGroundProvider ground)
        {
            Motor = new PlayerMotor(cfg, ground);
            Motor.Jumped += () => Visual?.OnJump();
            Motor.Landed += v => Visual?.OnLand(v, OnBoard);
            Motor.SlideStarted += r => Visual?.OnSlide(r && !OnBoard);
            Motor.SlideEnded += () => Visual?.OnSlideEnd();
            SetAttachments(false, false, false); SetShield(false);
        }

        /// <summary>Colours the runner's outfit. Kept when the character changes.</summary>
        public void SetSkin(SkinData s) { skin = s; if (characterInstance == null || s == null || s.material == null) return; foreach (var r in characterInstance.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.sharedMaterial = s.material; }
        /// <summary>Shows the protective bubble.</summary>
        public void SetShield(bool on) { if (shieldModel == null || shieldModel.activeSelf == on) return; shieldPop = 0f; shieldModel.transform.localScale = Vector3.zero; shieldModel.SetActive(on); }

        public void SetCharacter(CharacterData c)
        {
            if (c == null || c == shownCharacter || c.prefab == null) return;
            if (Visual != null) Visual.FootDown -= RaiseFoot;
            Dock(jetpackModel, null); Dock(bootsModel, null); Dock(bootsModelRight, null); Dock(magnetModel, null);
            if (characterInstance != null) Destroy(characterInstance);
            shownCharacter = c; characterInstance = Instantiate(c.prefab, visualRoot);
            characterInstance.transform.localPosition = Vector3.zero; characterInstance.transform.localRotation = Quaternion.identity;
            // The new instance is still in its bind pose here, so gear keeps its authored offset from each bone.
            Dock(jetpackModel, "Chest"); Dock(bootsModel, "FootL"); Dock(bootsModelRight, "FootR"); Dock(magnetModel, "HandR");
            Visual = characterInstance.GetComponentInChildren<CharacterVisual>();
            if (Visual != null) { Visual.FootDown += RaiseFoot; Visual.OnIdle(); }
            SetSkin(skin);
        }

        public void SetBoardModel(HoverboardData b)
        {
            if (b == null || b == shownBoard || b.prefab == null) return;
            if (boardInstance != null) Destroy(boardInstance);
            shownBoard = b; boardInstance = Instantiate(b.prefab, boardRoot); boardInstance.transform.localPosition = Vector3.zero;
            boardRoot.gameObject.SetActive(OnBoard);
        }

        public void SetOnBoard(bool on) { OnBoard = on; boardTime = 0f; boardRoot.gameObject.SetActive(on); }
        public void SetAttachments(bool jetpack, bool boots, bool magnet)
        {
            if (jetpackModel != null) jetpackModel.SetActive(jetpack);
            if (bootsModel != null) bootsModel.SetActive(boots);
            if (bootsModelRight != null) bootsModelRight.SetActive(boots);
            if (magnetModel != null) magnetModel.SetActive(magnet);
        }

        public void ResetRun() { Motor.Reset(); SetOnBoard(false); SetAttachments(false, false, false); SetShield(false); lean = 0f; visualRoot.localRotation = Quaternion.identity; Apply(0f); }

        /// <summary>Advances the simulation and presentation by one frame.</summary>
        public void Tick(float dt, float speed) { Motor.Tick(dt, speed); Visual?.Tick(Motor, OnBoard, speed, dt); Apply(dt); }

        private void Apply(float dt)
        {
            transform.position = new Vector3(Motor.X, Motor.Y, Motor.Z);
            float target = Motor.ChangingLane ? Mathf.Clamp(Motor.LaneX(Motor.Lane) - Motor.X, -1f, 1f) : 0f;
            lean = Mathf.Lerp(lean, target, 1f - Mathf.Exp(-14f * dt)); boardTime += dt;
            bool riding = OnBoard && !Motor.Flying; if (boardRoot.gameObject.activeSelf != riding) boardRoot.gameObject.SetActive(riding);
            if (shieldModel != null && shieldModel.activeSelf && shieldPop < 1f) { shieldPop = Mathf.Min(1f, shieldPop + dt * 4f); shieldModel.transform.localScale = Vector3.one * Mathf.SmoothStep(0f, 1f, shieldPop); }
            float bob = riding ? 0.24f + Mathf.Sin(boardTime * 5f) * 0.035f : 0f;
            visualRoot.localPosition = new Vector3(0f, bob, 0f);
            // The runner turns the hips toward the new lane and leans into the curve.
            swim = Mathf.Lerp(swim, Motor.Swimming ? Mathf.Clamp((Motor.SwimHeight(Motor.Depth) - Motor.Y) * -16f, -26f, 26f) : 0f, 1f - Mathf.Exp(-10f * dt));
            visualRoot.localRotation = Quaternion.Euler(swim, lean * leanAngle * (OnBoard ? 0.8f : 1.1f), -lean * leanAngle * (OnBoard ? 1.2f : 0.85f));
        }

        private readonly System.Collections.Generic.Dictionary<GameObject, Vector3> gearHome = new System.Collections.Generic.Dictionary<GameObject, Vector3>();
        private void Dock(GameObject gear, string bone)
        {
            if (gear == null) return;
            if (!gearHome.TryGetValue(gear, out var home)) gearHome[gear] = home = gear.transform.localPosition;
            gear.transform.SetParent(visualRoot, false); gear.transform.localPosition = home; gear.transform.localRotation = Quaternion.identity; gear.transform.localScale = Vector3.one;
            var target = bone == null ? null : FindDeep(characterInstance.transform, bone);
            if (target != null) gear.transform.SetParent(target, true);
        }
        private static Transform FindDeep(Transform t, string n)
        {
            if (t.name == n) return t;
            for (int i = 0; i < t.childCount; i++) { var r = FindDeep(t.GetChild(i), n); if (r != null) return r; }
            return null;
        }

        public void TickMenu(float dt) => Visual?.TickMenu(dt);
        /// <summary>Turns the model in the menu preview.</summary>
        public void Spin(float degrees) => visualRoot.Rotate(0f, degrees, 0f, Space.Self);

        /// <summary>Shows the runner standing on the board, for the shop.</summary>
        public void PoseOnBoard(bool on) { SetOnBoard(on); visualRoot.localPosition = new Vector3(0f, on ? 0.24f : 0f, 0f); if (on) Visual?.OnBoardPose(); else Visual?.OnIdle(); }
        public void FaceFront() => visualRoot.localRotation = Quaternion.identity;

        private void RaiseFoot() { if (Motor.Grounded && !OnBoard && !Motor.Sliding) FootDown?.Invoke(); }
    }
}
