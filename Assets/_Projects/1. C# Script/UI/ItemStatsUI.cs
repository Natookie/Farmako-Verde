using UnityEngine;
using Nova;
using System.Reflection;
using System.Text;

public class ItemStatsUI : MonoBehaviour
{
    [System.Serializable]
    public class Banners{
        public CoreButton Banner;
        public string bannerID; 
    }
    [Header("BANNERS")]
    [SerializeField] private Banners[] banners;

    [Header("ITEM IDENTITY")]
    [SerializeField] private UIBlock2D itemIconBlock;
    [SerializeField] private TextBlock itemNameText;
    [SerializeField] private TextBlock itemDescriptionText;
    [Space(5)]
    [SerializeField] private TextBlock sellPriceText;
    [SerializeField] private TextBlock buyPriceText;

    [Header("ITEM STATS")]
    [SerializeField] private GameObject statPanel;
    [SerializeField] private TextBlock statsText;
    [SerializeField] private TextBlock valueText;
    

    public void ShowBanner(string bannerID){
        foreach(Banners b in banners){
            if(b.bannerID == bannerID) b.Banner.SetInteractable(true);
        }
    }

    public void RefreshVisual(ItemData item, PlayerStatModifier modifier = null, ItemTierTable tierTable = null){
        if(item == null) return;

        itemIconBlock.SetImage(item.itemIcon);
        itemNameText.Text = item.itemName;
        itemDescriptionText.Text = item.itemDescription.Equals("") ? item.itemDescription : "No Description Available";
        sellPriceText.Text = item.GetSellPrice(tierTable).ToString();
        buyPriceText.Text = (item.buyPrice > 0) ? item.buyPrice.ToString() : "Unavailable";

        HideAllBanners();

        statPanel.SetActive(item.statModifier);
        if(item.statModifier != null){
            ShowStatsModifier(modifier);
            if(item.category.ToString().Equals("Tools")) ShowBanner("Equipable");
            if(item.category.ToString().Equals("Potions")) ShowBanner("Consumable");
        }
        else{
            statsText.Text = "";
            valueText.Text = "";
        }

        if(item.category.ToString().Equals("Crops") && item.cropData != null) ShowBanner("Plantable");
        if(item.recipe.Count > 0) ShowBanner("Craftable");
    }

    void HideAllBanners(){
        foreach(Banners b in banners) b.Banner.SetInteractable(false);
    }

    void ShowStatsModifier(PlayerStatModifier modifier){
        StringBuilder statsSb = new StringBuilder();
        StringBuilder valueSb = new StringBuilder();

        if(modifier != null){
            FieldInfo[] fields = typeof(PlayerStatModifier).GetFields(BindingFlags.Public | BindingFlags.Instance);

            foreach(FieldInfo field in fields){
                if(field.FieldType != typeof(float)) continue;

                float value = (float)field.GetValue(modifier);
                if(value == 0f) continue;

                string fieldName = field.Name;
                bool isPercent = fieldName.StartsWith("percent");
                bool isFlat = fieldName.StartsWith("flat");
                if(!isPercent && !isFlat) continue;

                string rawName = isPercent ? fieldName.Substring("percent".Length) : fieldName.Substring("flat".Length);
                string displayName = AddSpaces(rawName);

                if(isFlat){
                    statsSb.AppendLine(displayName);
                    valueSb.AppendLine(value.ToString("0.##"));
                }
                else{
                    statsSb.AppendLine(displayName);
                    valueSb.AppendLine(value.ToString("0.##") + "%");
                }
            }
        }

        statsText.Text = statsSb.ToString();
        valueText.Text = valueSb.ToString();
    }

    string AddSpaces(string input){
        StringBuilder sb = new StringBuilder();
        for(int i = 0; i < input.Length; i++){
            if(i > 0 && char.IsUpper(input[i])) sb.Append(' ');
            sb.Append(input[i]);
        }
        return sb.ToString();
    }
}