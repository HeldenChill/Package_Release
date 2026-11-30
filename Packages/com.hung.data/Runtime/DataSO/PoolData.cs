using Hung.Base;
using Hung.DesignPattern;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Hung.Data
{
    [CreateAssetMenu(fileName = "PoolData", menuName = "ScriptableObjects/Pool")]
    public class PoolData : ScriptableObject
    {
        [SerializeField]
        SerializedDictionary<PoolType, GameUnit> units = new();
        public Dictionary<PoolType, GameUnit> Units => units.Value;
        [SerializeField]
        SerializedDictionary<VFX, ParticleSystem> vfxs = new();
        public Dictionary<VFX, ParticleSystem> VFXs => vfxs.Value;
    }
}
