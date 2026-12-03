using System.Collections.Generic;
using UnityEngine;

namespace _Project.Scripts.Objects
{
    public class Door : MonoBehaviour
    {
        [SerializeField] private BoxCollider2D blockingCollider;
        [SerializeField] private SpriteRenderer doorSprite;
        [SerializeField] private Sprite openSprite;
        [SerializeField] private Sprite closedSprite;
        [SerializeField] private BoxCollider2D openLeafCollider;
        [SerializeField] private SpriteRenderer openLeafVisual;
        [SerializeField] private bool preventClosingOnPlayer;
        [SerializeField] private bool locked;

        private readonly List<Collider2D> occupants = new();

        internal bool IsOpen => !blockingCollider.enabled;
        internal BoxCollider2D ClosedBarrier => blockingCollider;
        internal SpriteRenderer Visual => doorSprite;

        internal void Unlock() => locked = false;

        private void Awake()
        {
            if (closedSprite == null && doorSprite != null)
                closedSprite = doorSprite.sprite;
        }

        public void openDoor()
        {
            if (locked)
                return;

            if (openLeafCollider != null)
            {
                if (ContainsPlayer(openLeafCollider))
                    return;
                openLeafCollider.enabled = true;
            }
            blockingCollider.enabled = false;
            doorSprite.enabled = openLeafVisual == null && openSprite != null;
            if (openLeafVisual != null)
                openLeafVisual.enabled = true;
            else if (openSprite != null)
                doorSprite.sprite = openSprite;
        }

        public void closeDoor()
        {
            if (preventClosingOnPlayer && ContainsPlayer(blockingCollider))
                return;
            if (openLeafCollider != null)
                openLeafCollider.enabled = false;
            if (openLeafVisual != null)
                openLeafVisual.enabled = false;
            blockingCollider.enabled = true;
            doorSprite.enabled = true;
            doorSprite.sprite = closedSprite;
        }

        public void ToggleDoor()
        {
            if (IsOpen)
                closeDoor();
            else
                openDoor();
        }

        private bool ContainsPlayer(BoxCollider2D area)
        {
            Transform zone = area.transform;
            Vector3 scale = zone.lossyScale;
            Vector2 size = Vector2.Scale(area.size, new Vector2(Mathf.Abs(scale.x), Mathf.Abs(scale.y)));
            var filter = new ContactFilter2D { useTriggers = false };
            Physics2D.OverlapBox(zone.TransformPoint(area.offset), size, zone.eulerAngles.z, filter, occupants);
            foreach (Collider2D occupant in occupants)
                if (occupant.TryGetComponent(out PlayerMovement _))
                    return true;
            return false;
        }
    }
}
