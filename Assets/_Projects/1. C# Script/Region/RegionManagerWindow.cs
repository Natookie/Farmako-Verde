#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;

public class RegionManagerWindow : EditorWindow
{
    private RegionManager regionManager;
    private Vector2 scroll;

    [MenuItem("Window/Region Manager")]
    public static void Open(){
        RegionManagerWindow w = GetWindow<RegionManagerWindow>("Region Manager");
        w.minSize = new Vector2(260f, 200f);
        w.Show();
    }

    void OnEnable(){
        RefreshRegionManager();
        EditorApplication.hierarchyChanged += RefreshRegionManager;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    void OnDisable(){
        EditorApplication.hierarchyChanged -= RefreshRegionManager;
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
    }

    void OnPlayModeChanged(PlayModeStateChange state){
        RefreshRegionManager();
    }

    void RefreshRegionManager(){
        if(Application.isPlaying){
            regionManager = RegionManager.Instance;
        }
        else{
            regionManager = FindAnyObjectByType<RegionManager>();
        }
        Repaint();
    }

    void OnGUI(){
        EditorGUILayout.Space(6);

        if(regionManager == null){
            EditorGUILayout.HelpBox("No RegionManager found in the active scene.", MessageType.Warning);
            if(GUILayout.Button("Refresh")) RefreshRegionManager();
            return;
        }

        EditorGUILayout.ObjectField("Region Manager", regionManager, typeof(RegionManager), true);
        EditorGUILayout.Space(6);

        RegionData[] regions = regionManager.Regions;

        if(regions == null || regions.Length == 0){
            EditorGUILayout.HelpBox("No regions assigned on the RegionManager.", MessageType.Info);
            return;
        }

        if(!Application.isPlaying){
            EditorGUILayout.HelpBox("Edit mode: only toggles SetActive. Runtime hooks (FloorManager, GameManager) will not run.", MessageType.Info);
        }

        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField("Regions", EditorStyles.boldLabel);

        scroll = EditorGUILayout.BeginScrollView(scroll);

        foreach(RegionData entry in regions){
            if(entry == null || entry.region == null) continue;

            GameObject region = entry.region;

            bool isActive = region.activeSelf;
            Color prev = GUI.backgroundColor;
            if(isActive) GUI.backgroundColor = new Color(0.4f, 0.9f, 0.4f);

            EditorGUILayout.BeginHorizontal();

            if(GUILayout.Button(region.name, GUILayout.Height(24f))){
                GotoRegion(region.name);
            }

            if(GUILayout.Button(isActive ? "●" : "○", GUILayout.Width(28f), GUILayout.Height(24f))){
                region.SetActive(!isActive);
                MarkSceneDirty();
            }

            EditorGUILayout.EndHorizontal();
            GUI.backgroundColor = prev;
        }

        EditorGUILayout.EndScrollView();

        EditorGUILayout.Space(6);
        if(GUILayout.Button("Refresh")) RefreshRegionManager();
    }

    void GotoRegion(string dest){
        if(regionManager == null) return;

        if(Application.isPlaying){
            regionManager.GotoRegion(dest);
            return;
        }

        foreach(RegionData entry in regionManager.Regions){
            if(entry == null || entry.region == null) continue;
            bool isTarget = string.Equals(entry.region.name, dest, System.StringComparison.OrdinalIgnoreCase);
            entry.region.SetActive(isTarget);
        }
        MarkSceneDirty();
    }

    void MarkSceneDirty(){
        Scene active = SceneManager.GetActiveScene();
        if(active.IsValid()) UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(active);
    }
}
#endif