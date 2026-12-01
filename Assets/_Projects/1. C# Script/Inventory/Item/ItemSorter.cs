using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;

public class ItemSorter
{
    private const string ITEMS_ROOT = "Assets/_Projects/3. Game Data/Entity Data/Items";
    private const string DATABASE_PATH = "Assets/_Projects/3. Game Data/Entity Data/_Item Database.asset";
    
    private static readonly Dictionary<string, ItemCategory> FolderToCategory = new Dictionary<string, ItemCategory>
    {
        { "Crops",        ItemCategory.Crops },
        { "Minerals",     ItemCategory.Minerals },
        { "MonsterLoots", ItemCategory.MonsterLoots },
        { "Potions",      ItemCategory.Potions },
        { "Tools",        ItemCategory.Tools },
        { "Eggs",         ItemCategory.Eggs },
        { "Special",      ItemCategory.Special },
    };

    [MenuItem("Tools/Sort Items By Folder")]
    public static void SortItems(){
        string[] guids = AssetDatabase.FindAssets("t:ItemData", new[] { ITEMS_ROOT });
        List<ItemData> allItems = new List<ItemData>();
        int sortedCount = 0;
        int skippedCount = 0;

        foreach(string guid in guids){
            string path = AssetDatabase.GUIDToAssetPath(guid);
            ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
            
            if(item == null) continue;

            allItems.Add(item);

            string folderName = Path.GetFileName(Path.GetDirectoryName(path));
            
            if(FolderToCategory.TryGetValue(folderName, out ItemCategory category)){
                if(item.category != category){
                    item.category = category;
                    EditorUtility.SetDirty(item);
                    sortedCount++;
                }
            }
            else{
                skippedCount++;
                Debug.LogWarning($"[ItemSorter] Unknown folder '{folderName}' for {item.itemName}");
            }
        }

        ItemDatabase database = AssetDatabase.LoadAssetAtPath<ItemDatabase>(DATABASE_PATH);
        if(database == null){
            Debug.LogError($"[ItemSorter] Database not found at: {DATABASE_PATH}");
            return;
        }

        database.Items.Clear();
        database.Items.AddRange(allItems);
        EditorUtility.SetDirty(database);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        
        Debug.Log($"[ItemSorter] Done! Sorted: {sortedCount}, Skipped: {skippedCount}, Database items: {allItems.Count}");
    }
}