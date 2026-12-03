using UnityEngine;

public class InventoryCategoryButtons : MonoBehaviour
{
    [Header("BUTTONS")]
    [SerializeField] private CoreButton allButton;
    [SerializeField] private CoreButton cropsButton;
    [SerializeField] private CoreButton mineralsButton;
    [SerializeField] private CoreButton monsterLootsButton;
    [SerializeField] private CoreButton potionsButton;
    [SerializeField] private CoreButton toolsButton;
    [SerializeField] private CoreButton eggsButton;
    [SerializeField] private CoreButton specialButton;

    void Awake(){
        if(allButton != null) allButton.OnClicked += OnAllClicked;
        if(cropsButton != null) cropsButton.OnClicked += OnCropsClicked;
        if(mineralsButton != null) mineralsButton.OnClicked += OnMineralsClicked;
        if(monsterLootsButton != null) monsterLootsButton.OnClicked += OnMonsterLootsClicked;
        if(potionsButton != null) potionsButton.OnClicked += OnPotionsClicked;
        if(toolsButton != null) toolsButton.OnClicked += OnToolsClicked;
        if(eggsButton != null) eggsButton.OnClicked += OnEggsClicked;
        if(specialButton != null) specialButton.OnClicked += OnSpecialClicked;
    }

    void OnDestroy(){
        if(allButton != null) allButton.OnClicked -= OnAllClicked;
        if(cropsButton != null) cropsButton.OnClicked -= OnCropsClicked;
        if(mineralsButton != null) mineralsButton.OnClicked -= OnMineralsClicked;
        if(monsterLootsButton != null) monsterLootsButton.OnClicked -= OnMonsterLootsClicked;
        if(potionsButton != null) potionsButton.OnClicked -= OnPotionsClicked;
        if(toolsButton != null) toolsButton.OnClicked -= OnToolsClicked;
        if(eggsButton != null) eggsButton.OnClicked -= OnEggsClicked;
        if(specialButton != null) specialButton.OnClicked -= OnSpecialClicked;
    }

    void OnEnable(){
        if(InventoryUI.Instance != null)
            RefreshSelected(InventoryUI.Instance.currentCategory);
    }

    void OnAllClicked() => Select(ItemCategory.All);
    void OnCropsClicked() => Select(ItemCategory.Crops);
    void OnMineralsClicked() => Select(ItemCategory.Minerals);
    void OnMonsterLootsClicked() => Select(ItemCategory.MonsterLoots);
    void OnPotionsClicked() => Select(ItemCategory.Potions);
    void OnToolsClicked() => Select(ItemCategory.Tools);
    void OnEggsClicked() => Select(ItemCategory.Eggs);
    void OnSpecialClicked() => Select(ItemCategory.Special);

    void Select(ItemCategory category){
        if(InventoryUI.Instance == null) return;
        InventoryUI.Instance.SetCategory(category);
        RefreshSelected(category);
    }

    void RefreshSelected(ItemCategory category){
        SetSelected(allButton, category == ItemCategory.All);
        SetSelected(cropsButton, category == ItemCategory.Crops);
        SetSelected(mineralsButton, category == ItemCategory.Minerals);
        SetSelected(monsterLootsButton, category == ItemCategory.MonsterLoots);
        SetSelected(potionsButton, category == ItemCategory.Potions);
        SetSelected(toolsButton, category == ItemCategory.Tools);
        SetSelected(eggsButton, category == ItemCategory.Eggs);
        SetSelected(specialButton, category == ItemCategory.Special);
    }

    void SetSelected(CoreButton button, bool selected){
        if(button != null) button.SetSelected(selected);
    }

    void Start(){
        SetSelected(allButton, true);
    }
}