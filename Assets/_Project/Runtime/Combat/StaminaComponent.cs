using UnityEngine;

namespace Souls.Combat
{
    [DisallowMultipleComponent]
    public sealed class StaminaComponent : MonoBehaviour
    {
        [SerializeField] float maxStamina = 100f;
        [SerializeField] float regenRate = 45f;
        [SerializeField] float regenDelay = 0.55f;
        [SerializeField] float guardDrainPerSecond = 6f;

        float lastSpendTime = float.NegativeInfinity;
        bool isDraining;

        public float Max => maxStamina;
        public float Current { get; private set; }
        public bool IsExhausted => Current <= 0f;
        public float Percent => maxStamina > 0f ? Current / maxStamina : 0f;

        void Awake() => Current = maxStamina;

        /// <summary>Returns false and spends nothing when stamina is insufficient — callers must not pre-consume.</summary>
        public bool TrySpend(float amount)
        {
            if (amount <= 0f) return true;
            if (Current < amount)
            {
                Current = 0f;
                lastSpendTime = Time.time;
                return false;
            }
            Current -= amount;
            lastSpendTime = Time.time;
            return true;
        }

        public void SetGuardDraining(bool draining) => isDraining = draining;

        void Update()
        {
            if (isDraining)
            {
                Current = Mathf.Max(0f, Current - guardDrainPerSecond * Time.deltaTime);
                lastSpendTime = Time.time;
                return;
            }
            if (Current >= maxStamina) return;
            if (Time.time - lastSpendTime < regenDelay) return;
            Current = Mathf.Min(maxStamina, Current + regenRate * Time.deltaTime);
        }

        public void Refill() => Current = maxStamina;
    }
}
