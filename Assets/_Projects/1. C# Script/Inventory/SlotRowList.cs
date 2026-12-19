using UnityEngine;
using System;
using System.Collections.Generic;
using Nova;
using NaughtyAttributes;

public class SlotRowList : MonoBehaviour
{
    [Header("OVERRIDES")]
    [SerializeField] private UIBlock2D rowPrefabOverride;
    [SerializeField] private GameObject slotPrefabOverride;

    [Header("LAYOUT")]
    [SerializeField] private int itemsPerRow = 5;

    [Header("QUICK DEBUG")]
    [SerializeField, ReadOnly] private float cachedSpacing;
    [SerializeField, ReadOnly] private int spawnedRowCount;
    [SerializeField, ReadOnly] private int spawnedSlotCount;

    private readonly List<UIBlock2D> spawnedRows = new List<UIBlock2D>();
    private readonly List<ItemSlotUI> spawnedSlots = new List<ItemSlotUI>();

    public IReadOnlyList<ItemSlotUI> Slots => spawnedSlots;
    public int ItemsPerRow => itemsPerRow;

    public void SetItems(int count, Action<ItemSlotUI, int> setupSlot){
        Clear();
        if(count <= 0) return;

        UIBlock2D rowPrefab = ResolveRowPrefab();
        GameObject slotPrefab = ResolveSlotPrefab();
        if(rowPrefab == null || slotPrefab == null) return;

        int perRow = Mathf.Max(1, itemsPerRow);
        UIBlock2D firstRow = null;
        UIBlock2D currentRow = null;
        int col = 0;

        for(int i = 0; i < count; i++){
            if(col == 0){
                currentRow = Instantiate(rowPrefab, transform);
                currentRow.name = $"Row {spawnedRows.Count}";

                if(firstRow == null){
                    firstRow = currentRow;
                    cachedSpacing = ComputeSpacing(currentRow, slotPrefab);
                }

                currentRow.AutoLayout.AutoSpace = false;
                currentRow.AutoLayout.Spacing = cachedSpacing;
                spawnedRows.Add(currentRow);
            }

            GameObject slotObj = Instantiate(slotPrefab, currentRow.transform);
            ItemSlotUI slotUI = slotObj.GetComponent<ItemSlotUI>();
            if(slotUI != null){
                slotUI.SetSlotIndex(i);
                setupSlot?.Invoke(slotUI, i);
                spawnedSlots.Add(slotUI);
            }

            col++;
            if(col >= perRow) col = 0;
        }

        spawnedRowCount = spawnedRows.Count;
        spawnedSlotCount = spawnedSlots.Count;
    }

    public void Clear(){
        foreach(UIBlock2D row in spawnedRows)
            if(row != null) Destroy(row.gameObject);
        spawnedRows.Clear();
        spawnedSlots.Clear();
        spawnedRowCount = 0;
        spawnedSlotCount = 0;
    }

    UIBlock2D ResolveRowPrefab(){
        if(rowPrefabOverride != null) return rowPrefabOverride;
        if(GameAssets.Instance != null && GameAssets.Instance.itemRowPrefab != null)
            return GameAssets.Instance.itemRowPrefab.GetComponent<UIBlock2D>();
        return null;
    }

    GameObject ResolveSlotPrefab(){
        if(slotPrefabOverride != null) return slotPrefabOverride;
        if(GameAssets.Instance != null) return GameAssets.Instance.itemSlotPrefab;
        return null;
    }

    float ComputeSpacing(UIBlock2D row, GameObject slotPrefab){
        if(itemsPerRow <= 1) return 0f;

        UIBlock2D containerBlock = GetComponent<UIBlock2D>();
        if(containerBlock != null) containerBlock.CalculateLayout();

        row.CalculateLayout();
        float rowWidth = row.CalculatedSize.X.Value;
        if(rowWidth <= 0f) return 0f;

        UIBlock2D slotBlock = slotPrefab.GetComponent<UIBlock2D>();
        if(slotBlock == null) return 0f;
        float slotWidth = slotBlock.Size.X.Value;
        if(slotWidth <= 0f) return 0f;

        float spacing = (rowWidth - itemsPerRow * slotWidth) / (itemsPerRow - 1);
        return Mathf.Max(0f, spacing);
    }
}