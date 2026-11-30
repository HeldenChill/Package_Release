using System.Collections.Generic;
using Hung.StatusEffect;
using UnityEngine;

namespace Hung.Combat
{
    [CreateAssetMenu(fileName = "StatusEffectModuleConfig", menuName = "ScriptableObjects/Gameplay/StatusEffectModuleConfig", order = 2)]
    public class StatusEffectModuleConfigSO : ScriptableObject
    {
        public List<SynergyDefinitionSO> Synergies = new();

        [Header("Shock / Overload")]
        public int ShockFirstOverloadThreshold = 100;
        public float ShockOverloadThresholdMultiplier = 2f;
        public float ShockOverloadDuration = 1f;

        [Header("Poison")]
        public float PoisonTickInterval = 2f;
        public float PoisonDamagePerStack = 1f;
        [Range(0f, 1f)]
        public float PoisonDecayFraction = 0.5f;

        [Header("Bleed")]
        public float BleedDamageTakenPerStack = 0.05f;
        public int BleedMaxStacks = 30;

        public List<SynergyDefinitionData> BuildDefinitionList()
        {
            var list = new List<SynergyDefinitionData>();
            for (int i = 0; i < Synergies.Count; i++)
            {
                if (Synergies[i] != null)
                {
                    list.Add(Synergies[i].ToData());
                }
            }

            return list;
        }
    }
}
