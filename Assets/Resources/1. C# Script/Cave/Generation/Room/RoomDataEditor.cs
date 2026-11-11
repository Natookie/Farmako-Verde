#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

[CustomEditor(typeof(RoomData))]
public class RoomDataEditor : Editor
{
    private const float CELL_SIZE = 22f;
    private int selectedPaletteIndex = 0;

    public override void OnInspectorGUI(){
        RoomData room = (RoomData)target;

        DrawDefaultInspector();

        EditorGUILayout.Space(12);
        EditorGUILayout.LabelField("Grid Placement", EditorStyles.boldLabel);

        if(room.prefabPalette == null || room.prefabPalette.Count == 0){
            EditorGUILayout.HelpBox("Add prefabs to the palette above to start placing.", MessageType.Info);
            return;
        }

        DrawPaletteSelector(room);

        EditorGUILayout.Space(6);
        EditorGUILayout.HelpBox("Left-click: place selected prefab. Left-click filled cell: clear.", MessageType.Info);

        DrawGrid(room);
    }

    void DrawPaletteSelector(RoomData room){
        EditorGUILayout.LabelField("Palette", EditorStyles.miniBoldLabel);

        EditorGUILayout.BeginHorizontal();
        for(int i = 0; i < room.prefabPalette.Count; i++){
            GameObject prefab = room.prefabPalette[i];
            string label = prefab != null ? prefab.name : $"#{i}";

            Color prev = GUI.backgroundColor;
            if(i == selectedPaletteIndex) GUI.backgroundColor = Color.cyan;

            if(GUILayout.Button(label, GUILayout.Width(100))){
                selectedPaletteIndex = i;
            }
            GUI.backgroundColor = prev;
        }
        EditorGUILayout.EndHorizontal();

        if(selectedPaletteIndex >= room.prefabPalette.Count)
            selectedPaletteIndex = 0;
    }

    void DrawGrid(RoomData room){
        Dictionary<(int, int), RoomObjectPlacement> lookup = new Dictionary<(int, int), RoomObjectPlacement>();
        foreach(RoomObjectPlacement p in room.interactables){
            if(p.x < 0 || p.y < 0) continue;
            if(p.x >= room.width || p.y >= room.height) continue;
            lookup[(p.x, p.y)] = p;
        }

        // Draw top row first
        for(int y = room.height - 1; y >= 0; y--){
            EditorGUILayout.BeginHorizontal();

            // Indent to center-ish
            GUILayout.Space(20);

            for(int x = 0; x < room.width; x++){
                bool hasObj = lookup.ContainsKey((x, y));
                bool isOutline = x == 0 || y == 0 || x == room.width - 1 || y == room.height - 1;

                Color prev = GUI.backgroundColor;
                if(hasObj) GUI.backgroundColor = new Color(0.4f, 0.9f, 0.4f);
                else if(isOutline) GUI.backgroundColor = new Color(0.35f, 0.35f, 0.35f);
                else GUI.backgroundColor = new Color(0.8f, 0.8f, 0.8f);

                string label = hasObj ? "◆" : "";

                if(GUILayout.Button(label, GUILayout.Width(CELL_SIZE), GUILayout.Height(CELL_SIZE))){
                    HandleCellClick(room, x, y, lookup);
                }

                GUI.backgroundColor = prev;
            }

            EditorGUILayout.EndHorizontal();
        }
    }

    void HandleCellClick(RoomData room, int x, int y, Dictionary<(int, int), RoomObjectPlacement> lookup){
        if(lookup.TryGetValue((x, y), out RoomObjectPlacement existing)){
            room.interactables.Remove(existing);
        }
        else{
            GameObject prefab = (selectedPaletteIndex >= 0 && selectedPaletteIndex < room.prefabPalette.Count)
                ? room.prefabPalette[selectedPaletteIndex]
                : null;

            room.interactables.Add(new RoomObjectPlacement { x = x, y = y, prefab = prefab });
        }

        EditorUtility.SetDirty(room);
    }
}
#endif