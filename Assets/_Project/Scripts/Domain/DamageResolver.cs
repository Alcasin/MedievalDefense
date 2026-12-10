using System;
using UnityEngine;

namespace MedievalDefense.Domain
{
    public enum DamageType { Physical, Magical }

    public static class DamageResolver
    {
        public static float Resolve(float rawDamage, float physicalArmor, DamageType type)
        {
            if (!Finite(rawDamage) || rawDamage < 0 || !Finite(physicalArmor) || physicalArmor < 0 ||
                (type != DamageType.Physical && type != DamageType.Magical))
                throw new ArgumentOutOfRangeException(nameof(rawDamage));
            return type == DamageType.Magical ? rawDamage : Mathf.Max(rawDamage * 0.2f, rawDamage - physicalArmor);
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
