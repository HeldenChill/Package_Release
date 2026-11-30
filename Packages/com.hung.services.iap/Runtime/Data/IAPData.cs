using Hung.Base;
using System.Collections.Generic;
using UnityEngine;

namespace Hung.IAP
{
    [CreateAssetMenu(fileName = "IAP Products", menuName = "ScriptableObjects/IAP Data")]
    public class IAPData : ScriptableObject
    {
        [SerializeField]
        protected SerializedDictionary<IAP_ITEM, IAPItem> purchaseProducts = new();

        public Dictionary<IAP_ITEM, IAPItem> PurchaseProducts => purchaseProducts.Value;
    }
}
