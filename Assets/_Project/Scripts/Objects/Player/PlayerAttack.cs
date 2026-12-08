namespace _Project.Scripts.Objects.Player
{
    using UnityEngine;
    using Sibir128;
    using UnityEngine.InputSystem;
    using _Project.Scripts.Objects;

    public class PlayerAttack : MonoBehaviour
    {
        [SerializeField] private InputActionReference attackAction;
        [SerializeField] private Weapon weapon;
        [SerializeField] private GameObject axeVisual;
        [SerializeField] private Camera aimCamera;
        [SerializeField] private Transform aimPivot;
        [SerializeField] private InputActionReference reloadAction;

        private bool pickupFacing;
        private bool gamepadAim;
        private Sibir128Character character;
        private InputAction lookAction;
        private Vector2 aimDirection = Vector2.right;

        private Vector3 AimOrigin => aimPivot != null ? aimPivot.position : transform.position;

        public void SetPickupFacing(Vector2 direction)
        {
            pickupFacing = true;
            character?.OverrideFacing(direction);
            if (aimPivot != null)
                aimPivot.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        }

        public void EndPickupFacing()
        {
            pickupFacing = false;
            character?.ClearFacingOverride();
            ShowEquippedVisual();
        }

        private void OnEnable()
        {
            attackAction?.action?.Enable();
            lookAction?.Enable();
            reloadAction?.action?.Enable();
        }

        private void OnDisable()
        {
            attackAction?.action?.Disable();
            lookAction?.Disable();
            reloadAction?.action?.Disable();
            if (gamepadAim && !pickupFacing)
                character?.ClearFacingOverride();
        }

        private void Update()
        {
            bool showAxe = weapon is Axe;
            if (axeVisual != null && axeVisual.activeSelf != showAxe)
                axeVisual.SetActive(showAxe);
            
            if (pickupFacing)
                return;

            if (weapon is FireWeapon gun && reloadAction?.action?.WasPressedThisFrame() == true)
                gun.reload();

            InputAction attack = attackAction?.action;
            UpdateAim(attack);
            if (weapon != null && attack != null &&
                (attack.WasPressedThisFrame() || (weapon is MachineGun && attack.IsPressed())))
                weapon.Attack(aimDirection);
        }

        private void UpdateAim(InputAction attack)
        {
            bool wasGamepadAim = gamepadAim;
            Mouse mouse = Mouse.current;
            Vector2 stick = lookAction?.activeControl?.device is Gamepad
                ? lookAction.ReadValue<Vector2>()
                : Vector2.zero;

            if (stick.sqrMagnitude > 0.0001f)
            {
                gamepadAim = true;
                aimDirection = stick.normalized;
                if (aimCamera != null)
                {
                    Vector2 screenOrigin = aimCamera.WorldToScreenPoint(AimOrigin);
                    // Match the stick's screen direction when the camera is tilted.
                    aimDirection = DirectionToScreenPoint(screenOrigin + 100f * aimDirection, aimDirection);
                }
            }
            else if (mouse != null && (mouse.delta.ReadValue() != Vector2.zero || mouse.leftButton.wasPressedThisFrame))
            {
                gamepadAim = false;
            }
            else if (attack?.activeControl?.device is Gamepad && attack.WasPressedThisFrame())
            {
                gamepadAim = true;
            }

            if (!gamepadAim && mouse != null)
                aimDirection = DirectionToScreenPoint(mouse.position.ReadValue(), aimDirection);

            if (aimPivot != null)
            {
                float angle = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;
                aimPivot.rotation = Quaternion.Euler(0f, 0f, angle);
            }

            if (gamepadAim)
                character?.OverrideFacing(aimDirection);
            else if (wasGamepadAim)
                character?.ClearFacingOverride();
        }

        private Vector2 DirectionToScreenPoint(Vector2 screenPosition, Vector2 fallback)
        {
            if (aimCamera == null)
                return fallback;

            Vector3 origin = AimOrigin;
            Ray ray = aimCamera.ScreenPointToRay(screenPosition);
            var plane = new Plane(Vector3.forward, origin);
            if (!plane.Raycast(ray, out float distance))
                return fallback;

            Vector2 direction = ray.GetPoint(distance) - origin;
            return direction.sqrMagnitude > 0.0001f ? direction.normalized : fallback;
        }

        private void Awake()
        {
            character = GetComponent<Sibir128Character>();
            lookAction = attackAction?.action?.actionMap?.FindAction("Look");
            if (aimPivot != null && ((Vector2)aimPivot.right).sqrMagnitude > 0.0001f)
                aimDirection = ((Vector2)aimPivot.right).normalized;
        }

        private void Start()
        {
            EquipWeapon(weapon);
        }

        public void EquipWeapon(Weapon newWeapon)
        {
            if (weapon is FireWeapon oldGun)
                oldGun.SetEquipped(false);

            weapon = newWeapon;

            if (!pickupFacing)
                ShowEquippedVisual();
        }

        private void ShowEquippedVisual()
        {
            string look = weapon is Pistol ? "pistol" : "unarmed";
            bool baked = character != null && character.SetEquipmentLook(look) && look == "pistol";
            if (weapon is FireWeapon equippedGun)
                equippedGun.SetEquipped(!baked);
        }
        
        public Weapon CurrentWeapon => weapon;
    }
}
