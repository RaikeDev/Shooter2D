using _Project.Scripts.Levels;
using UnityEngine;
using UnityEngine.InputSystem;
namespace _Project.Scripts.Objects.Player
{
    public class PlayerInteraction : MonoBehaviour
    {
        [SerializeField] private InputActionReference interaction;
        [SerializeField] private BunkerLevel ladderExit;

        private Door nearDoor;
        private PistolPickupSequence pistolPickup;

        private void Awake()
        {
            if (!TryGetComponent(out pistolPickup))
                pistolPickup = gameObject.AddComponent<PistolPickupSequence>();
        }
        private void OnTriggerEnter2D(Collider2D other)
        {
            Door door = other.GetComponentInParent<Door>();
            if (door != null)
                nearDoor = door;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            Door door = other.GetComponentInParent<Door>();
            if (door == nearDoor)
                nearDoor = null;
        }

        public void OnEnable()
        {
            if (interaction != null)
            {
                interaction.action.Enable();
            }
        }
        public void OnDisable(){
            if (interaction != null)
            {
                interaction.action.Disable();
            }
        }

        private void Update()
        {
            if (interaction == null || !interaction.action.WasPressedThisFrame())
                return;

            if (pistolPickup.IsBusy)
                return;

            if (ladderExit != null && ladderExit.TryDescend())
                return;

            Vector2 playerPosition = transform.position;
            WeaponPickup nearestPickup = null;
            float nearestDistance = float.PositiveInfinity;

            foreach (Collider2D collider in Physics2D.OverlapCircleAll(playerPosition, 0.88f))
            {
                WeaponPickup pickup = collider.GetComponentInParent<WeaponPickup>();
                if (pickup == null || pickup.Weapon == null || pickup.IsReserved)
                    continue;

                float radius = pickup.Weapon is Pistol && pistolPickup.HasCharacterAnimation ? .88f : .5f;
                if ((collider.ClosestPoint(playerPosition) - playerPosition).sqrMagnitude > radius * radius)
                    continue;

                float distance = Vector2.Distance(playerPosition, pickup.transform.position);
                if (distance < nearestDistance)
                {
                    nearestPickup = pickup;
                    nearestDistance = distance;
                }
            }
            
            if (nearestPickup != null && nearestPickup.Weapon is Pistol && pistolPickup.HasCharacterAnimation)
            {
                if (pistolPickup.TryBegin(nearestPickup))
                    return;
                nearestPickup = null;
            }

            if (nearestPickup == null)
            {
                if (nearDoor != null)
                    nearDoor.ToggleDoor();

                return;
            }
            
            PlayerAttack playerAttack = GetComponent<PlayerAttack>();
            FireWeapon newWeapon = nearestPickup.Weapon;
            FireWeapon oldWeapon = playerAttack.CurrentWeapon as FireWeapon;

            if (oldWeapon == newWeapon)
                return;

            playerAttack.EquipWeapon(newWeapon);

            if (oldWeapon != null)
                nearestPickup.SetWeapon(oldWeapon);
            else
                Destroy(nearestPickup.gameObject);
        }
    }
}
