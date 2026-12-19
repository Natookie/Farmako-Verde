using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using Nova;
using NaughtyAttributes;

public class SlotRowList : MonoBehaviour
{
    [Header("OVERRIDES (optional)")]
    [SerializeField] private UIBlock2D rowPrefabOverride;
    [SerializeField] private GameObject slotPrefabOverride;

    [Header("LAYOUT")]
    [SerializeField] private int itemsPerRow = 5;
    [SerializeField] private int settleFramesAfterSet = 3;

    [Header("QUICK DEBUG")]
    [SerializeField, ReadOnly] private float cachedSpacing;
    [SerializeField, ReadOnly] private int activeRowCount;
    [SerializeField, ReadOnly] private int activeSlotCount;
    [SerializeField, ReadOnly] private int totalInstantiatedRows;
    [SerializeField, ReadOnly] private int totalInstantiatedSlots;

    private readonly List<UIBlock2D> allRows = new List<UIBlock2D>();
    private readonly List<ItemSlotUI> allSlots = new List<ItemSlotUI>();
    private readonly List<ItemSlotUI> activeSlots = new List<ItemSlotUI>();

    private UIBlock2D cachedRowPrefab;
    private GameObject cachedSlotPrefab;
    private bool prefabsResolved;

    private int settleFrames;

    public IReadOnlyList<ItemSlotUI> Slots => activeSlots;
    public int ItemsPerRow => itemsPerRow;

    public void SetItems(int count, Action<ItemSlotUI, int> setupSlot){
        if(count < 0) count = 0;

        EnsurePrefabs();
        if(cachedRowPrefab == null || cachedSlotPrefab == null){
            activeSlots.Clear();
            activeRowCount = 0;
            activeSlotCount = 0;
            return;
        }

        int perRow = Mathf.Max(1, itemsPerRow);
        int rowsNeeded = count > 0 ? (count + perRow - 1) / perRow : 0;

        EnsureRows(rowsNeeded);
        EnsureSlots(rowsNeeded * perRow);

        cachedSpacing = ComputeSpacing();

        for(int r = 0; r < rowsNeeded; r++){
            UIBlock2D row = allRows[r];
            row.AutoLayout.AutoSpace = false;
            row.AutoLayout.Spacing = cachedSpacing;
            row.gameObject.SetActive(true);
        }

        activeSlots.Clear();

        for(int i = 0; i < count; i++){
            ItemSlotUI slot = allSlots[i];
            if(slot == null) continue;

            slot.gameObject.SetActive(true);
            slot.SetSlotIndex(i);
            setupSlot?.Invoke(slot, i);
            activeSlots.Add(slot);
        }

        for(int i = count; i < allSlots.Count; i++){
            if(allSlots[i] == null) continue;
            if(allSlots[i].gameObject.activeSelf)
                allSlots[i].gameObject.SetActive(false);
        }

        for(int r = rowsNeeded; r < allRows.Count; r++){
            if(allRows[r] == null) continue;
            if(allRows[r].gameObject.activeSelf)
                allRows[r].gameObject.SetActive(false);
        }

        activeRowCount = rowsNeeded;
        activeSlotCount = count;

        settleFrames = Mathf.Max(1, settleFramesAfterSet);
    }

    public void Clear(){
        for(int i = 0; i < activeSlots.Count; i++){
            if(activeSlots[i] != null)
                activeSlots[i].gameObject.SetActive(false);
        }
        activeSlots.Clear();

        for(int r = 0; r < allRows.Count; r++){
            if(allRows[r] != null)
                allRows[r].gameObject.SetActive(false);
        }

        activeRowCount = 0;
        activeSlotCount = 0;
        settleFrames = 0;
    }

    void LateUpdate(){
        if(settleFrames <= 0) return;
        settleFrames--;
        if(activeRowCount <= 0) return;
        if(allRows.Count == 0) return;

        float spacing = ComputeSpacing();
        if(Mathf.Approximately(spacing, cachedSpacing)) return;

        cachedSpacing = spacing;
        ApplySpacing(spacing);
    }

    void ApplySpacing(float spacing){
        for(int r = 0; r < activeRowCount; r++){
            if(r >= allRows.Count || allRows[r] == null) continue;

            allRows[r].AutoLayout.AutoSpace = false;
            allRows[r].AutoLayout.Spacing = spacing;
        }
    }

    void EnsurePrefabs(){
        if(prefabsResolved) return;

        cachedRowPrefab = ResolveRowPrefab();
        cachedSlotPrefab = ResolveSlotPrefab();
        prefabsResolved = true;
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

    void EnsureRows(int rowsNeeded){
        while(allRows.Count < rowsNeeded){
            int rowIndex = allRows.Count;
            UIBlock2D row = Instantiate(cachedRowPrefab, transform);
            row.name = $"Row {rowIndex}";
            row.gameObject.SetActive(false);
            allRows.Add(row);
        }

        totalInstantiatedRows = allRows.Count;
    }

    void EnsureSlots(int slotsNeeded){
        int perRow = Mathf.Max(1, itemsPerRow);

        while(allSlots.Count < slotsNeeded){
            int slotIndex = allSlots.Count;
            int rowIndex = slotIndex / perRow;

            if(rowIndex >= allRows.Count){
                allSlots.Add(null);
                continue;
            }

            GameObject slotObj = Instantiate(cachedSlotPrefab, allRows[rowIndex].transform);
            slotObj.name = $"Slot {slotIndex}";
            slotObj.SetActive(false);

            ItemSlotUI slotUI = slotObj.GetComponent<ItemSlotUI>();
            allSlots.Add(slotUI);
        }

        totalInstantiatedSlots = allSlots.Count;
    }

    float ComputeSpacing(){
        if(itemsPerRow <= 1) return 0f;
        if(allRows.Count == 0) return 0f;

        UIBlock2D firstRow = allRows[0];
        if(firstRow == null) return 0f;

        UIBlock2D containerBlock = GetComponent<UIBlock2D>();
        if(containerBlock != null) containerBlock.CalculateLayout();

        firstRow.CalculateLayout();
        float rowWidth = firstRow.CalculatedSize.X.Value;
        if(rowWidth <= 0f) return 0f;

        UIBlock2D slotBlock = cachedSlotPrefab != null ? cachedSlotPrefab.GetComponent<UIBlock2D>() : null;
        if(slotBlock == null) return 0f;
        float slotWidth = slotBlock.Size.X.Value;
        if(slotWidth <= 0f) return 0f;

        float spacing = (rowWidth - itemsPerRow * slotWidth) / (itemsPerRow - 1);
        return Mathf.Max(0f, spacing);
    }
}