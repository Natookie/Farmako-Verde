using UnityEngine;

public enum ItemTier
{
    Common = 0,
    Uncommon = 1,
    Rare = 2,
    Epic = 3,
    Legendary = 4,
}

[CreateAssetMenu(fileName = "Item Tier Table", menuName = "Inventory/Item Tier Table")]
public class ItemTierTable : ScriptableObject
{
    [System.Serializable]
    public struct TierEntry
    {
        public ItemTier tier;
        public int points;
        public int defaultSellPrice;
        public Color displayColor;
    }

    [Header("TIER TABLE")]
    [SerializeField] private TierEntry[] tiers = new TierEntry[] {
        new TierEntry { tier = ItemTier.Common,    points = 1,  defaultSellPrice = 10,  displayColor = new Color(0.8f, 0.8f, 0.8f) },
        new TierEntry { tier = ItemTier.Uncommon,  points = 3,  defaultSellPrice = 25,  displayColor = new Color(0.3f, 0.8f, 0.3f) },
        new TierEntry { tier = ItemTier.Rare,      points = 9,  defaultSellPrice = 60,  displayColor = new Color(0.3f, 0.5f, 1.0f) },
        new TierEntry { tier = ItemTier.Epic,      points = 27, defaultSellPrice = 150, displayColor = new Color(0.7f, 0.3f, 0.9f) },
        new TierEntry { tier = ItemTier.Legendary, points = 81, defaultSellPrice = 400, displayColor = new Color(1.0f, 0.7f, 0.2f) },
    };

    [Header("DERIVATION THRESHOLDS")]
    [Tooltip("Total points >= threshold → tier. Must be ascending order.")]
    [SerializeField] private int[] thresholdPoints = new int[] { 3, 9, 27, 81 };

    private int[] cachedThresholds;

    public TierEntry[] Tiers => tiers;

    public TierEntry GetEntry(ItemTier tier){
        for(int i = 0; i < tiers.Length; i++)
            if(tiers[i].tier == tier) return tiers[i];

        return tiers.Length > 0 ? tiers[0] : default;
    }

    public int GetPoints(ItemTier tier) => GetEntry(tier).points;
    public int GetDefaultSellPrice(ItemTier tier) => GetEntry(tier).defaultSellPrice;
    public Color GetColor(ItemTier tier) => GetEntry(tier).displayColor;

    public ItemTier GetTierFromPoints(int totalPoints){
        if(totalPoints <= 0) return ItemTier.Common;

        EnsureThresholds();

        if(totalPoints < cachedThresholds[0]) return ItemTier.Common;

        for(int i = 0; i < cachedThresholds.Length; i++){
            if(totalPoints < cachedThresholds[i])
                return (ItemTier)i;
        }

        return ItemTier.Legendary;
    }

    void EnsureThresholds(){
        if(cachedThresholds != null && cachedThresholds.Length == thresholdPoints.Length) return;
        cachedThresholds = new int[thresholdPoints.Length];
        System.Array.Copy(thresholdPoints, cachedThresholds, thresholdPoints.Length);
    }

    void OnValidate(){
        cachedThresholds = null;
    }
}