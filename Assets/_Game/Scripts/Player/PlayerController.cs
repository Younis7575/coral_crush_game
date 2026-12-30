using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Owns the motor, moves the player object and swaps character and board models.</summary>
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Transform boardRoot;
        [SerializeField] private GameObject jetpackModel, bootsModel, bootsModelRight, magnetModel;
        [SerializeField] private float leanAngle = 13f;
        private GameObject characterInstance, boardInstance; private CharacterData shownCharacter; private HoverboardData shownBoard;
        private float lean, boardTime;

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
            Motor.LaneChanged += d => Visual?.OnDodge(d, Motor, OnBoard);
            SetAttachments(false, false, false);
        }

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

        public void ResetRun() { Motor.Reset(); SetOnBoard(false); SetAttachments(false, false, false); lean = 0f; Apply(0f); }

        /// <summary>Advances the simulation and presentation by one frame.</summary>
        public void Tick(float dt, float speed) { Motor.Tick(dt, speed); Visual?.Tick(Motor, OnBoard, speed, dt); Apply(dt); }

        private void Apply(float dt)
        {
            transform.position = new Vector3(Motor.X, Motor.Y, Motor.Z);
            float target = Motor.ChangingLane ? Mathf.Clamp(Motor.LaneX(Motor.Lane) - Motor.X, -1f, 1f) : 0f;
            lean = Mathf.Lerp(lean, target, 1f - Mathf.Exp(-14f * dt)); boardTime += dt;
            bool riding = OnBoard && !Motor.Flying; if (boardRoot.gameObject.activeSelf != riding) boardRoot.gameObject.SetActive(riding);
            float bob = riding ? 0.24f + Mathf.Sin(boardTime * 5f) * 0.035f : 0f;
            visualRoot.localPosition = new Vector3(0f, bob, 0f);
            visualRoot.localRotation = Quaternion.Euler(0f, lean * leanAngle, -lean * leanAngle * (OnBoard ? 1.4f : 0.5f));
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

        private void RaiseFoot() { if (Motor.Grounded && !OnBoard && !Motor.Sliding) FootDown?.Invoke(); }
    }
}
