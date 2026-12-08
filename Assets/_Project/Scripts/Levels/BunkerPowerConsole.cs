using UnityEngine;
using UnityEngine.InputSystem;

namespace _Project.Scripts.Levels
{
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class BunkerPowerConsole : MonoBehaviour
    {
        [SerializeField] private Rigidbody2D player;
        [SerializeField] private BoxCollider2D useZone;
        [SerializeField] private BoxCollider2D exitTrigger;
        [SerializeField] private GameObject standbyIndicators;
        [SerializeField] private GameObject poweredIndicators;
        [SerializeField] private InputAction restorePower = new("Restore bunker power", InputActionType.Button, "<Keyboard>/e");

        public bool IsPowered { get; private set; }

        public void Configure(Rigidbody2D actor, BoxCollider2D use, BoxCollider2D exit, GameObject standby, GameObject powered)
        {
            player = actor;
            useZone = use;
            exitTrigger = exit;
            standbyIndicators = standby;
            poweredIndicators = powered;
        }

        private void Awake() => restorePower.AddBinding("<Gamepad>/buttonNorth");

        private void OnEnable() => restorePower.Enable();
        private void OnDisable() => restorePower.Disable();
        private void OnDestroy() => restorePower.Dispose();

        private void Update()
        {
            if (IsPowered || !restorePower.WasPressedThisFrame() || !useZone.OverlapPoint(player.position))
                return;

            IsPowered = true;
            standbyIndicators.SetActive(false);
            poweredIndicators.SetActive(true);
            exitTrigger.enabled = true;
        }
    }
}
