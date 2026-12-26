using UnityEngine;

[CreateAssetMenu(fileName = "Shop Config", menuName = "Shop/Shop Config")]
public class ShopConfig : ScriptableObject
{
    [Header("IDENTITY")]
    public string shopName;
    public Speaker speaker;
    public string[] shopDescription;

    [Header("FILTER")]
    public ItemCategory category = ItemCategory.All;
    public ItemTier maxTier = ItemTier.Common;
}