using UnityEngine;
using System.Collections.Generic;

public class ShopRowList : MonoBehaviour
{
    [Header("REFERENCES")]
    [SerializeField] private ShopRowUI rowPrefabOverride;

    private readonly List<ShopRowUI> allRows = new List<ShopRowUI>();
    private readonly List<ShopRowUI> activeRows = new List<ShopRowUI>();

    public IReadOnlyList<ShopRowUI> Rows => activeRows;

    public void SetItems(int count, System.Action<ShopRowUI, int> setupRow){
        if(count < 0) count = 0;
        if(rowPrefabOverride == null){
            activeRows.Clear();
            return;
        }

        EnsureRows(count);
        activeRows.Clear();

        for(int i = 0; i < count; i++){
            ShopRowUI row = allRows[i];
            if(row == null) continue;

            row.gameObject.SetActive(true);
            setupRow?.Invoke(row, i);
            activeRows.Add(row);
        }

        for(int i = count; i < allRows.Count; i++){
            if(allRows[i] == null) continue;
            if(allRows[i].gameObject.activeSelf)
                allRows[i].gameObject.SetActive(false);
        }
    }

    public void Clear(){
        for(int i = 0; i < activeRows.Count; i++){
            if(activeRows[i] != null)
                activeRows[i].gameObject.SetActive(false);
        }
        activeRows.Clear();
    }

    void EnsureRows(int rowsNeeded){
        while(allRows.Count < rowsNeeded){
            ShopRowUI row = Instantiate(rowPrefabOverride, transform);
            row.name = $"ShopRow {allRows.Count}";
            row.gameObject.SetActive(false);
            allRows.Add(row);
        }
    }
}