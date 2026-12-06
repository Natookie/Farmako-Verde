using UnityEngine;
using System.Collections.Generic;
using Nova;
using NaughtyAttributes;

public class CaveUI : MonoBehaviour
{
    public static CaveUI Instance { get; private set; }

    [SerializeField] private GameObject CavePanel;

    [Header("PLAYER COMBAT STATS")]
    [SerializeField] private UIBlock2D enemyKilledBlock;
    [SerializeField] private UIBlock2D mineralMinedBlock;
    [SerializeField] private UIBlock2D damageDealtBlock;
    [SerializeField] private UIBlock2D damageTakenBlock;
    [SerializeField] private UIBlock2D damageRatioBlock;

    [Foldout("Combat Stats Text"), ReadOnly] public TextBlock enemyKilledText;
    [Foldout("Combat Stats Text"), ReadOnly] public TextBlock mineralMinedText;
    [Foldout("Combat Stats Text"), ReadOnly] public TextBlock damageDealtText;
    [Foldout("Combat Stats Text"), ReadOnly] public TextBlock damageTakenText;
    [Foldout("Combat Stats Text"), ReadOnly] public TextBlock damageRatioText;

    [Header("DUNGEON STATS")]
    [SerializeField] private UIBlock2D floorLevelBlock;
    [SerializeField] private UIBlock2D roomGeneratedBlock;

    [Foldout("Dungeon Stats Text"), ReadOnly] public TextBlock floorLevelText;
    [Foldout("Dungeon Stats Text"), ReadOnly] public TextBlock roomGeneratedText;

    [Header("TOTAL ITEMS LOOT")]
    [SerializeField] private UIBlock2D itemLootParent;

    [Header("BUTTONS")]
    [SerializeField] private CoreButton enterButton;
    [SerializeField] private CoreButton exitButton;

    private List<ItemSlotUI> lootSlots = new List<ItemSlotUI>();

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }

        if(enterButton != null) enterButton.OnClick.AddListener(DelveDeeper);
        if(exitButton != null) exitButton.OnClick.AddListener(ExitCave);
    }

    void Start(){
        if(PanelManager.Instance != null)
            PanelManager.Instance.OnPanelToggled += HandlePanelToggled;

        if(CaveRunStats.Instance != null)
            CaveRunStats.Instance.OnChanged += HandleStatsChanged;
    }

    void OnDestroy(){
        if(PanelManager.Instance != null)
            PanelManager.Instance.OnPanelToggled -= HandlePanelToggled;

        if(CaveRunStats.Instance != null)
            CaveRunStats.Instance.OnChanged -= HandleStatsChanged;
    }

    void HandlePanelToggled(string panelName, bool isOpen){
        if(panelName != "Cave") return;
        if(isOpen) UpdateCaveStats();
    }

    void HandleStatsChanged(){
        if(CavePanel == null) return;
        if(!CavePanel.activeSelf) return;
        UpdateCaveStats();
    }

    public void ToggleCavePanel(){
        if(PanelManager.Instance != null) PanelManager.Instance.ToggleCave();
        else if(CavePanel != null) CavePanel.SetActive(!CavePanel.activeSelf);
    }

    void UpdateCaveStats(){
        if(CaveRunStats.Instance == null) return;

        CaveRunStats s = CaveRunStats.Instance;

        if(enemyKilledText != null)   enemyKilledText.Text = $"{s.EnemiesKilled}";
        if(mineralMinedText != null)  mineralMinedText.Text = $"{s.MineralsMined}";
        if(damageDealtText != null)   damageDealtText.Text = $"{s.DamageDealt:0}";
        if(damageTakenText != null)   damageTakenText.Text = $"{s.DamageTaken:0}";
        if(damageRatioText != null)   damageRatioText.Text = $"{s.DamageRatio * 100f:0}%";
        if(floorLevelText != null)    floorLevelText.Text = $"{s.FloorLevel}";
        if(roomGeneratedText != null) roomGeneratedText.Text = $"{s.RoomsGenerated}";

        RefreshLootDisplay(s);
    }

    void RefreshLootDisplay(CaveRunStats s){
        if(itemLootParent == null) return;
        if(GameAssets.Instance == null || GameAssets.Instance.itemSlotPrefab == null) return;

        foreach(ItemSlotUI slot in lootSlots)
            if(slot != null) Destroy(slot.gameObject);
        lootSlots.Clear();

        foreach(var kv in s.Loot){
            ItemData item = InventoryManager.Instance != null ? InventoryManager.Instance.GetItemData(kv.Key) : null;
            if(item == null) continue;

            GameObject row = Instantiate(GameAssets.Instance.itemSlotPrefab, itemLootParent.transform);
            ItemSlotUI slotUI = row.GetComponent<ItemSlotUI>();
            if(slotUI == null) continue;

            slotUI.Setup(item, null, SlotType.Brewing);
            slotUI.SetCountText(kv.Value.ToString());
            slotUI.SetInteractable(false);
            slotUI.SetBorderColor(new Color(0.5f, 0.5f, 0.5f));

            lootSlots.Add(slotUI);
        }
    }

    void DelveDeeper(){
        if(CaveRunStats.Instance.FloorLevel < 3) FloorManager.Instance.GenerateFloor();
        else{
            ExitCave();
            return;
        }
        ToggleCavePanel();
    }

    void ExitCave(){
        if(CaveRunStats.Instance != null) CaveRunStats.Instance.FlushLootToInventory();
        RegionManager.Instance.Goto_Village();
        ToggleCavePanel();
    }

    [Button("APPLY TEXTBLOCKS")]
    public void ApplyTextBlocks(){
        if(enemyKilledBlock != null) enemyKilledText = enemyKilledBlock.GetComponentInChildren<TextBlock>();
        if(mineralMinedBlock != null) mineralMinedText = mineralMinedBlock.GetComponentInChildren<TextBlock>();
        if(damageDealtBlock != null) damageDealtText = damageDealtBlock.GetComponentInChildren<TextBlock>();
        if(damageTakenBlock != null) damageTakenText = damageTakenBlock.GetComponentInChildren<TextBlock>();
        if(damageRatioBlock != null) damageRatioText = damageRatioBlock.GetComponentInChildren<TextBlock>();

        if(floorLevelBlock != null) floorLevelText = floorLevelBlock.GetComponentInChildren<TextBlock>();
        if(roomGeneratedBlock != null) roomGeneratedText = roomGeneratedBlock.GetComponentInChildren<TextBlock>();
    }
}