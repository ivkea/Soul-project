using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ShopCatalog", menuName = "Shop/Catalog")]
public class ShopCatalogSO : ScriptableObject
{
    [SerializeField] private List<ShopOfferConfig> offers = new();

    public IReadOnlyList<ShopOfferConfig> Offers => offers;
}