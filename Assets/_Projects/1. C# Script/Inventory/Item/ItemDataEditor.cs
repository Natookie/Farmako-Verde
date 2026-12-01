#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(ItemData))]
public class ItemDataEditor : Editor
{
    public override void OnInspectorGUI(){
        ItemData item = (ItemData)target;

        serializedObject.Update();

        DrawPropertiesExcluding(serializedObject,
            "toolType",
            "cropData",
            "brewingDuration",
            "ritualDuration",
            "eggDropPool",
            "itemID"
        );

        switch(item.category){
            case ItemCategory.Tools:
                EditorGUILayout.PropertyField(serializedObject.FindProperty("toolType"));
                break;
            case ItemCategory.Crops:
                EditorGUILayout.PropertyField(serializedObject.FindProperty("cropData"));
                break;
            case ItemCategory.Potions:
                EditorGUILayout.PropertyField(serializedObject.FindProperty("brewingDuration"));
                break;
            case ItemCategory.Eggs:
                EditorGUILayout.PropertyField(serializedObject.FindProperty("ritualDuration"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("eggDropPool"));
                break;
        }

        EditorGUILayout.Space(5);
        EditorGUILayout.LabelField("Quick Debug", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("Item ID", item.itemID);
        if(GUILayout.Button("Generate ID from file name")){
            item.itemName = System.IO.Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(item));
            item.itemID = item.itemName.ToLower().Replace(" ", "_");
            EditorUtility.SetDirty(item);
        }

        if(string.IsNullOrEmpty(item.itemID) && !string.IsNullOrEmpty(item.itemName)){
            item.itemID = item.itemName.ToLower().Replace(" ", "_");
            EditorUtility.SetDirty(item);
        }

        serializedObject.ApplyModifiedProperties();
    }
}
#endif