using UnityEngine;
using System.Collections.Generic;
using Nova;
using NaughtyAttributes;

public class BrewingUI : MonoBehaviour
{
    public static BrewingUI Instance { get; private set; }

    [Header("RECIPE LIST")]
    private GameObject cachedSlotPrefab;
    [SerializeField] private Transform recipeListParent;
    [SerializeField] private ItemDatabase itemDatabase;
    [SerializeField] private Color craftableBorderColor = new Color(0.3f, 1f, 0.3f);
    [SerializeField] private Color notCraftableBorderColor = new Color(0.5f, 0.5f, 0.5f);

    [Header("POTION PANEL")]
    [SerializeField] private GameObject potionPanel;
    [SerializeField] private TextBlock potionNameText;
    [SerializeField] private TextBlock potionDurationText;
    [SerializeField] private Transform ingredientParent;
    [SerializeField] private UIBlock2D brewButton;
    [SerializeField] private Color brewEnabledColor = new Color(0.3f, 1f, 0.3f);
    [SerializeField] private Color brewDisabledColor = new Color(0.5f, 0.5f, 0.5f);
    [SerializeField] private Color ingredientOkColor = new Color(0.4f, 0.9f, 0.4f);
    [SerializeField] private Color ingredientMissingColor = new Color(0.9f, 0.4f, 0.4f);

    [Header("DETAIL PANEL")]
    [SerializeField] private GameObject detailPanel;
    [SerializeField] private TextBlock brewingStatusText;
    [SerializeField] private TextBlock remainingTimeText;

    [Header("MINIGAME")]
    [SerializeField] private BrewingMinigame minigame;

    private List<ItemSlotUI> spawnedRecipes = new List<ItemSlotUI>();
    private List<ItemSlotUI> spawnedIngredientRows = new List<ItemSlotUI>();
    private ItemData selectedRecipe;

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }

        if(potionPanel != null) potionPanel.SetActive(false);
    }

    void Start(){
        if(GameAssets.Instance != null) cachedSlotPrefab = GameAssets.Instance.itemSlotPrefab;
        if(cachedSlotPrefab == null) Debug.LogError("GameAssets.itemSlotPrefab is not assigned!");

        if(PanelManager.Instance != null) PanelManager.Instance.OnPanelToggled += HandlePanelToggled;
        if(InventoryManager.Instance != null) InventoryManager.Instance.OnInventoryChanged += UpdateRecipeBorders;
        if(brewButton != null) brewButton.AddGestureHandler<Gesture.OnClick>(_ => BrewSelected());
    }

    void OnDestroy(){
        if(PanelManager.Instance != null)
            PanelManager.Instance.OnPanelToggled -= HandlePanelToggled;

        if(InventoryManager.Instance != null)
            InventoryManager.Instance.OnInventoryChanged -= UpdateRecipeBorders;
    }

    void HandlePanelToggled(string panelName, bool isOpen){
        if(panelName != "Brewing" || !isOpen) return;

        RefreshRecipeList();
        selectedRecipe = null;
        if(potionPanel != null) potionPanel.SetActive(false);
        UpdateBrewButtonState();
    }

    void Update(){
        if(BrewingManager.Instance == null) return;
        UpdateDetailPanel();
    }

    #region RECIPE LIST
    public void RefreshRecipeList(){
        ClearRecipeList();

        if(itemDatabase == null) return;

        List<ItemData> potions = itemDatabase.GetItemsByCategory(ItemCategory.Potions);
        if(potions == null || potions.Count == 0) return;

        foreach(ItemData potion in potions){
            if(potion == null) continue;
            if(potion.recipe == null || potion.recipe.Count == 0) continue;
            if(cachedSlotPrefab == null) return;

            GameObject btn = Instantiate(cachedSlotPrefab, recipeListParent);
            ItemSlotUI slotUI = btn.GetComponent<ItemSlotUI>();
            if(slotUI == null) continue;

            slotUI.Setup(potion, null, SlotType.Brewing);

            bool canBrew = BrewingManager.Instance.CanBrew(potion);
            slotUI.SetBorderColor(canBrew ? craftableBorderColor : notCraftableBorderColor);

            spawnedRecipes.Add(slotUI);
        }
    }

    void UpdateRecipeBorders(){
        if(spawnedRecipes.Count > 0){
            foreach(ItemSlotUI slot in spawnedRecipes){
                if(slot == null || slot.ItemData == null) continue;
                bool canBrew = BrewingManager.Instance.CanBrew(slot.ItemData);
                slot.SetBorderColor(canBrew ? craftableBorderColor : notCraftableBorderColor);
            }
        }

        UpdateBrewButtonState();
    }

    void ClearRecipeList(){
        foreach(ItemSlotUI s in spawnedRecipes)
            if(s != null) Destroy(s.gameObject);
        spawnedRecipes.Clear();
    }

    public void OnRecipeClicked(ItemData recipe){
        selectedRecipe = recipe;
        ShowRecipeDetail(recipe);
        UpdateBrewButtonState();
    }

    void BrewSelected(){
        if(selectedRecipe == null) return;
        if(!BrewingManager.Instance.CanBrew(selectedRecipe)) return;

        BrewingManager.Instance.StartBrewing(selectedRecipe);

        if(detailPanel != null) detailPanel.SetActive(true);
        if(minigame != null) minigame.StopMinigame();
    }

    void UpdateBrewButtonState(){
        if(brewButton == null) return;
        bool canBrew = selectedRecipe != null && BrewingManager.Instance.CanBrew(selectedRecipe);
        brewButton.Border.Color = canBrew ? brewEnabledColor : brewDisabledColor;
    }
    #endregion

    #region DETAIL PANEL
    void ShowRecipeDetail(ItemData recipe){
        if(potionPanel == null) return;

        potionPanel.SetActive(true);
        ClearIngredientRows();

        if(potionNameText != null) potionNameText.Text = recipe.itemName;
        if(potionDurationText != null)
            potionDurationText.Text = $"Duration: {BrewingManager.Instance.GetBaseDuration(recipe):F0}s";

        foreach(IngredientRequirement req in recipe.recipe){
            if(req.ingredient == null) continue;

            int have = InventoryManager.Instance.GetItemQuantity(req.ingredient.itemName);
            bool ok = have >= req.amount;

            if(cachedSlotPrefab == null) break;

            GameObject row = Instantiate(cachedSlotPrefab, ingredientParent);
            ItemSlotUI slotUI = row.GetComponent<ItemSlotUI>();
            if(slotUI == null) continue;

            slotUI.SetupIngredient(req.ingredient, have, req.amount);
            slotUI.SetBorderColor(ok ? ingredientOkColor : ingredientMissingColor);

            spawnedIngredientRows.Add(slotUI);
        }
    }

    void ClearIngredientRows(){
        foreach(ItemSlotUI s in spawnedIngredientRows)
            if(s != null) Destroy(s.gameObject);
        spawnedIngredientRows.Clear();
    }
    #endregion

    #region BREW PANEL
    void UpdateDetailPanel(){
        if(detailPanel == null) return;

        if(BrewingManager.Instance.isBrewing){
            if(!detailPanel.activeSelf) detailPanel.SetActive(true);
            if(brewingStatusText != null) brewingStatusText.Text = $"Brewing {BrewingManager.Instance.currentRecipeName}...";
            if(remainingTimeText != null) remainingTimeText.Text = $"Remaining: {BrewingManager.Instance.remainingBrewingTime:F1}s";
        }
        else{
            if(detailPanel.activeSelf) detailPanel.SetActive(false);
            if(minigame != null) minigame.StopMinigame();
        }
    }
    #endregion

    [Button("Refresh Recipe List", EButtonEnableMode.Playmode)]
    public void DebugRefresh() => RefreshRecipeList();
}