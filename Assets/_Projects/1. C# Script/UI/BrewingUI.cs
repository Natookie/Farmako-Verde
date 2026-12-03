using UnityEngine;
using System.Collections.Generic;
using Nova;
using NaughtyAttributes;

public class BrewingUI : MonoBehaviour
{
    public static BrewingUI Instance { get; private set; }

    [Header("RECIPE LIST")]
    [SerializeField] private Transform recipeListParent;
    [SerializeField] private ItemDatabase itemDatabase;
    [SerializeField] private Color craftableBorderColor = new Color(0.3f, 1f, 0.3f);
    [SerializeField] private Color notCraftableBorderColor = new Color(0.5f, 0.5f, 0.5f);

    [Header("POTION PANEL")]
    [SerializeField] private GameObject potionPanel;
    [SerializeField] private TextBlock potionNameText;
    [SerializeField] private TextBlock potionDescriptionText;
    [SerializeField] private TextBlock potionDurationText;
    [SerializeField] private Transform ingredientParent;
    [SerializeField] private Color ingredientOkColor = new Color(0.4f, 0.9f, 0.4f);
    [SerializeField] private Color ingredientMissingColor = new Color(0.9f, 0.4f, 0.4f);

    [Header("BUTTONS")]
    [SerializeField] private CoreButton brewButton;
    [SerializeField] private CoreButton speedUpButton;

    [Header("DETAIL PANEL")]
    [SerializeField] private GameObject detailPanel;
    [SerializeField] private TextBlock brewingStatusText;
    [SerializeField] private TextBlock remainingTimeText;

    [Header("STATUS TEXT")]
    [SerializeField] private string[] brewingStatuses = new string[] {
        "Stirring",
        "Adding Love",
        "Crushing Herbs",
        "Infusing Essence",
        "Heating the Cauldron",
        "Measuring Spices",
        "Whisking",
        "Blessing the Brew"
    };
    [SerializeField] private string brewingStatusFormat = "{0} {1}...";
    [SerializeField] private string catalyzingFormat = "Catalyzing {0}...";
    [SerializeField] private float minStatusInterval = 1f;
    [SerializeField] private float maxStatusInterval = 2f;

    [Header("MINIGAME")]
    [SerializeField] private BrewingMinigame minigame;

    private GameObject cachedSlotPrefab;
    private List<ItemSlotUI> spawnedRecipes = new List<ItemSlotUI>();
    private List<ItemSlotUI> spawnedIngredientRows = new List<ItemSlotUI>();
    private ItemData selectedRecipe;
    private float statusTimer;
    private int lastStatusIndex = -1;
    private bool lastBrewingState;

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

        if(brewButton != null) brewButton.OnClick.AddListener(BrewSelected);
        if(speedUpButton != null) speedUpButton.OnClick.AddListener(HandleSpeedUpClicked);
    }

    void OnDestroy(){
        if(PanelManager.Instance != null)
            PanelManager.Instance.OnPanelToggled -= HandlePanelToggled;

        if(InventoryManager.Instance != null)
            InventoryManager.Instance.OnInventoryChanged -= UpdateRecipeBorders;

        if(brewButton != null) brewButton.OnClick.RemoveListener(BrewSelected);
        if(speedUpButton != null) speedUpButton.OnClick.RemoveListener(HandleSpeedUpClicked);
    }

    void HandlePanelToggled(string panelName, bool isOpen){
        if(panelName != "Brewing" || !isOpen) return;

        RefreshRecipeList();

        ItemData autoSelect = null;

        if(BrewingManager.Instance != null && BrewingManager.Instance.isBrewing)
            autoSelect = BrewingManager.Instance.CurrentRecipe;

        if(autoSelect == null && spawnedRecipes.Count > 0 && spawnedRecipes[0] != null)
            autoSelect = spawnedRecipes[0].ItemData;

        if(autoSelect != null) OnRecipeClicked(autoSelect);
        else{
            selectedRecipe = null;
            if(potionPanel != null) potionPanel.SetActive(false);
        }

        UpdateButtonStates();
    }

    void Update(){
        if(BrewingManager.Instance == null) return;

        UpdateDetailPanel();
        UpdateButtonStates();
        UpdateRecipeLock();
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

        UpdateRecipeLock();
    }

    void UpdateRecipeBorders(){
        if(spawnedRecipes.Count > 0){
            foreach(ItemSlotUI slot in spawnedRecipes){
                if(slot == null || slot.ItemData == null) continue;
                bool canBrew = BrewingManager.Instance.CanBrew(slot.ItemData);
                slot.SetBorderColor(canBrew ? craftableBorderColor : notCraftableBorderColor);
            }
        }

        UpdateButtonStates();
    }

    void UpdateRecipeLock(){
        if(BrewingManager.Instance == null) return;

        bool brewing = BrewingManager.Instance.isBrewing;
        ItemData current = BrewingManager.Instance.CurrentRecipe;

        for(int i = 0; i < spawnedRecipes.Count; i++){
            ItemSlotUI slot = spawnedRecipes[i];
            if(slot == null) continue;

            bool isCurrent = brewing && current != null && slot.ItemData == current;
            bool enable = !brewing || isCurrent;
            slot.SetInteractable(enable);
        }
    }

    void ClearRecipeList(){
        foreach(ItemSlotUI s in spawnedRecipes)
            if(s != null) Destroy(s.gameObject);
        spawnedRecipes.Clear();
    }

    public void OnRecipeClicked(ItemData recipe){
        if(BrewingManager.Instance != null && BrewingManager.Instance.isBrewing){
            ItemData current = BrewingManager.Instance.CurrentRecipe;
            if(current != recipe) return;
        }

        selectedRecipe = recipe;
        ShowRecipeDetail(recipe);
        UpdateButtonStates();
    }

    void BrewSelected(){
        if(selectedRecipe == null) return;
        if(BrewingManager.Instance == null) return;
        if(!BrewingManager.Instance.CanBrew(selectedRecipe)) return;

        BrewingManager.Instance.StartBrewing(selectedRecipe);

        if(detailPanel != null) detailPanel.SetActive(true);

        statusTimer = 0f;
        lastStatusIndex = -1;

        UpdateButtonStates();
    }
    #endregion

    #region DETAIL PANEL
    void ShowRecipeDetail(ItemData recipe){
        if(potionPanel == null) return;

        potionPanel.SetActive(true);
        ClearIngredientRows();

        if(potionNameText != null) potionNameText.Text = recipe.itemName;
        if(potionDescriptionText != null) potionDescriptionText.Text = recipe.itemDescription;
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

            slotUI.BaseArea.Size.X.Value = 100f;
            string qty = slotUI.QtyTextBlock.Text;
            slotUI.QtyTextBlock.Text = $"<size=200>{qty}</size>";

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
        if(BrewingManager.Instance == null) return;

        bool brewing = BrewingManager.Instance.isBrewing;

        if(brewing){
            if(!detailPanel.activeSelf) detailPanel.SetActive(true);

            bool minigameActive = minigame != null && minigame.isActive;

            if(brewingStatusText != null){
                if(minigameActive){
                    brewingStatusText.Text = string.Format(catalyzingFormat, BrewingManager.Instance.currentRecipeName);
                }
                else{
                    statusTimer -= Time.deltaTime;
                    if(statusTimer <= 0f){
                        statusTimer = Random.Range(minStatusInterval, maxStatusInterval);
                        lastStatusIndex = PickNextStatusIndex();
                        string phrase = (brewingStatuses != null && brewingStatuses.Length > 0)
                            ? brewingStatuses[lastStatusIndex]
                            : "Brewing";
                        brewingStatusText.Text = string.Format(brewingStatusFormat, phrase, BrewingManager.Instance.currentRecipeName);
                    }
                }
            }

            if(remainingTimeText != null)
                remainingTimeText.Text = $"[{BrewingManager.Instance.remainingBrewingTime:F1}s]";
        }
        else{
            if(detailPanel.activeSelf) detailPanel.SetActive(false);
            if(minigame != null) minigame.StopMinigame();
            statusTimer = 0f;
            lastStatusIndex = -1;
        }

        if(lastBrewingState != brewing){
            lastBrewingState = brewing;

            if(speedUpButton != null){
                if(brewing){
                    speedUpButton.Text = "Speed Up";
                }
                else{
                    speedUpButton.Text = "Speed Up";
                    if(minigame != null) minigame.StopMinigame();
                }
            }
        }
    }

    int PickNextStatusIndex(){
        if(brewingStatuses == null || brewingStatuses.Length == 0) return -1;
        if(brewingStatuses.Length == 1) return 0;

        int pick = Random.Range(0, brewingStatuses.Length);
        if(pick == lastStatusIndex) pick = (pick + 1) % brewingStatuses.Length;
        return pick;
    }
    #endregion

    #region BUTTONS
    void HandleSpeedUpClicked(){
        if(minigame == null) return;
        if(BrewingManager.Instance == null) return;
        if(!BrewingManager.Instance.isBrewing) return;

        if(minigame.isActive) minigame.StopMinigame();
        else                  minigame.StartMinigame();
    }

    void UpdateButtonStates(){
        if(BrewingManager.Instance == null) return;

        bool brewing = BrewingManager.Instance.isBrewing;
        bool minigameActive = minigame != null && minigame.isActive;

        if(brewButton != null){
            bool canBrew = selectedRecipe != null && BrewingManager.Instance.CanBrew(selectedRecipe);
            brewButton.SetInteractable(canBrew);
        }

        if(speedUpButton != null){
            speedUpButton.SetInteractable(brewing);
            speedUpButton.Text = minigameActive ? "Stop" : "Speed Up";
        }
    }
    #endregion

    [Button("Refresh Recipe List", EButtonEnableMode.Playmode)]
    public void DebugRefresh() => RefreshRecipeList();
}