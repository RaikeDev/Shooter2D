using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace _Project.Scripts.Objects
{
    public class Weapon : MonoBehaviour
    {
        [SerializeField, Min(1)] private int damage;
        protected int DamageAmount => damage;

        public virtual void Attack(Vector2 direction)
        {
            Debug.DrawRay(transform.position, direction * 5f, Color.green, 0.5f);
        }
    }
}