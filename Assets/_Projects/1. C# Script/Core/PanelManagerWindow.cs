#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;

public class PanelManagerWindow : EditorWindow
{
    private PanelManager panelManager;
    private Vector2 scroll;
    private int selectedIndex = -1;

    [MenuItem("Window/Panel Manager")]
    public static void Open(){
        PanelManagerWindow w = GetWindow<PanelManagerWindow>("Panel Manager");
        w.minSize = new Vector2(260f, 200f);
        w.Show();
    }

    void OnEnable(){
        RefreshPanelManager();
        EditorApplication.hierarchyChanged += RefreshPanelManager;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    void OnDisable(){
        EditorApplication.hierarchyChanged -= RefreshPanelManager;
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
    }

    void OnPlayModeChanged(PlayModeStateChange state){
        RefreshPanelManager();
    }

    void RefreshPanelManager(){
        if(Application.isPlaying){
            panelManager = PanelManager.Instance;
        }
        else{
            panelManager = FindAnyObjectByType<PanelManager>();
        }
        Repaint();
    }

    void OnGUI(){
        EditorGUILayout.Space(6);

        if(panelManager == null){
            EditorGUILayout.HelpBox("No PanelManager found in the active scene.", MessageType.Warning);
            if(GUILayout.Button("Refresh")) RefreshPanelManager();
            return;
        }

        EditorGUILayout.ObjectField("Panel Manager", panelManager, typeof(PanelManager), true);
        EditorGUILayout.Space(6);

        if(panelManager.panels == null || panelManager.panels.Length == 0){
            EditorGUILayout.HelpBox("No panels assigned on the PanelManager.", MessageType.Info);
            return;
        }

        if(!Application.isPlaying){
            EditorGUILayout.HelpBox("Edit mode: only toggles SetActive. Runtime hooks (OnPanelToggled, PanelManager state) will not run.", MessageType.Info);
        }

        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField("Panels", EditorStyles.boldLabel);

        scroll = EditorGUILayout.BeginScrollView(scroll);

        for(int i = 0; i < panelManager.panels.Length; i++){
            PanelManager.Panel panel = panelManager.panels[i];
            if(panel == null || panel.panelObj == null) continue;

            bool isActive = panel.panelObj.activeSelf;
            bool isSelected = (i == selectedIndex);

            Color prev = GUI.backgroundColor;
            if(isActive) GUI.backgroundColor = new Color(0.4f, 0.9f, 0.4f);
            else if(isSelected) GUI.backgroundColor = new Color(0.4f, 0.6f, 0.9f);

            EditorGUILayout.BeginHorizontal();

            if(GUILayout.Button(panel.panelName, GUILayout.Height(24f))){
                selectedIndex = i;
                TogglePanel(panel.panelName);
            }

            if(GUILayout.Button(isActive ? "●" : "○", GUILayout.Width(28f), GUILayout.Height(24f))){
                selectedIndex = i;
                SetPanel(panel.panelName, !isActive);
            }

            if(GUILayout.Button("Ping", GUILayout.Width(40f), GUILayout.Height(24f))){
                selectedIndex = i;
                EditorGUIUtility.PingObject(panel.panelObj);
            }

            EditorGUILayout.EndHorizontal();
            GUI.backgroundColor = prev;
        }

        EditorGUILayout.EndScrollView();

        EditorGUILayout.Space(6);

        EditorGUILayout.BeginHorizontal();

        if(GUILayout.Button("Disable All", GUILayout.Height(24f))){
            DisableAll();
        }

        if(GUILayout.Button("Refresh", GUILayout.Height(24f))){
            RefreshPanelManager();
        }

        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(6);

        EditorGUILayout.BeginHorizontal();

        if(GUILayout.Button("Ping Selected", GUILayout.Height(24f))){
            PingSelected();
        }

        if(GUILayout.Button("Clear Selection", GUILayout.Height(24f))){
            selectedIndex = -1;
            Repaint();
        }

        EditorGUILayout.EndHorizontal();
    }

    void PingSelected(){
        if(panelManager == null) return;
        if(selectedIndex < 0 || selectedIndex >= panelManager.panels.Length) return;

        PanelManager.Panel p = panelManager.panels[selectedIndex];
        if(p == null || p.panelObj == null) return;

        EditorGUIUtility.PingObject(p.panelObj);
    }

    void TogglePanel(string panelName){
        if(panelManager == null) return;

        if(Application.isPlaying){
            panelManager.TogglePanel(panelName);
            return;
        }

        foreach(PanelManager.Panel p in panelManager.panels){
            if(p == null || p.panelObj == null) continue;
            if(string.Equals(p.panelName, panelName, System.StringComparison.OrdinalIgnoreCase)){
                bool target = !p.panelObj.activeSelf;
                if(target) DisableOthersInEditMode(p);
                p.panelObj.SetActive(target);
                break;
            }
        }
        MarkSceneDirty();
    }

    void SetPanel(string panelName, bool active){
        if(panelManager == null) return;

        if(Application.isPlaying){
            if(active) panelManager.ShowPanel(panelName);
            else       panelManager.HidePanel(panelName);
            return;
        }

        foreach(PanelManager.Panel p in panelManager.panels){
            if(p == null || p.panelObj == null) continue;
            if(string.Equals(p.panelName, panelName, System.StringComparison.OrdinalIgnoreCase)){
                if(active) DisableOthersInEditMode(p);
                p.panelObj.SetActive(active);
                break;
            }
        }
        MarkSceneDirty();
    }

    void DisableOthersInEditMode(PanelManager.Panel keep){
        foreach(PanelManager.Panel p in panelManager.panels){
            if(p == null || p.panelObj == null) continue;
            if(p == keep) continue;
            if(p.panelObj.activeSelf) p.panelObj.SetActive(false);
        }
    }

    void DisableAll(){
        if(panelManager == null) return;

        if(Application.isPlaying){
            panelManager.HideAllPanels();
            return;
        }

        foreach(PanelManager.Panel p in panelManager.panels){
            if(p == null || p.panelObj == null) continue;
            p.panelObj.SetActive(false);
        }
        MarkSceneDirty();
    }

    void MarkSceneDirty(){
        Scene active = SceneManager.GetActiveScene();
        if(active.IsValid()) UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(active);
    }
}
#endif