using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Streams of light around the runner inside an ocean current.</summary>
    public sealed class CurrentTunnel : MonoBehaviour
    {
        private static readonly int Strength = Shader.PropertyToID("_CR_Flow");
        [SerializeField] private Renderer tunnel;
        private float shown;
        public bool On { get; set; }
        public void Tick(Vector3 runner, float dt)
        {
            shown = Mathf.MoveTowards(shown, On ? 1f : 0f, dt * 2f); bool visible = shown > 0f; if (tunnel.enabled != visible) tunnel.enabled = visible; if (!visible) return;
            Shader.SetGlobalFloat(Strength, shown); transform.position = new Vector3(0f, 3.2f, runner.z - 9f);
        }
        public void Clear() { On = false; shown = 0f; if (tunnel != null) tunnel.enabled = false; }
    }
}
