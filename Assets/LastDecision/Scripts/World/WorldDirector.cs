using UnityEngine;
using LastDecision.Core;
using LastDecision.Scripts.Core;

namespace LastDecision.Gameplay
{
    public sealed class WorldDirector : MonoBehaviour
    {
        public static WorldDirector Instance { get; private set; }
        [SerializeField] private Renderer[] reactiveObjects;

        private void Awake()
        {
            Instance = this;
        }

        public void ReactToDecision(DecisionOption option)
        {
            if (reactiveObjects == null) return;
            float intensity = Mathf.Clamp01((GameManager.Instance.Player.reputation + GameManager.Instance.Player.influence) / 200f);
            foreach (var renderer in reactiveObjects)
            {
                if (renderer != null && renderer.material.HasProperty("_BaseColor"))
                {
                    var c = renderer.material.GetColor("_BaseColor");
                    renderer.material.SetColor("_BaseColor", Color.Lerp(c, Color.white, intensity * 0.08f));
                }
            }
        }
    }
}
