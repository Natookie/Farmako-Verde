using UnityEngine;
using System.Collections.Generic;
using NaughtyAttributes;

public class PanelManager : MonoBehaviour
{
    public static PanelManager Instance { get; private set; }

    [System.Serializable]
    public class Panel{
        public string panelName;
        public GameObject panelObj;
    }

    [Header("LIST OF PANELS")]
    public Panel[] panels;

    [Header("HUD / OVERLAY")]
    public GameObject hudUI;
    public GameObject blurOverlay;

    [Header("QUICK DEBUG")]
    [ReadOnly] public string currentPanelName;
    public bool IsAnyPanelOpen { get; private set; }
    private GameObject currentOpenPanel;
    private Dictionary<string, GameObject> panelDictionary;

    public System.Action<string, bool> OnPanelToggled;

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }

        panelDictionary = new Dictionary<string, GameObject>();
        foreach(Panel panel in panels)
            if(!string.IsNullOrEmpty(panel.panelName) && panel.panelObj != null)
                panelDictionary[panel.panelName] = panel.panelObj;
    }

    void Start(){
        HideAllPanels();
        UpdatePanelState();
        UpdateHudAndOverlay();
    }

    void Update(){
        UpdatePanelState();
        UpdateHudAndOverlay();
    }

    void UpdateHudAndOverlay(){
        if(hudUI != null && hudUI.activeSelf == IsAnyPanelOpen) hudUI.SetActive(!IsAnyPanelOpen);

        if(blurOverlay == null) return;
        if(blurOverlay.activeSelf == IsAnyPanelOpen) return;

        if(IsAnyPanelOpen) blurOverlay.SetActive(true);
        else{
            PanelAnimator overlayAnimator = blurOverlay.GetComponent<PanelAnimator>();
            if(overlayAnimator != null) overlayAnimator.CloseAndDisable();
            else blurOverlay.SetActive(false);
        }
    }

    void UpdatePanelState(){
        bool anyOpen = false;
        GameObject latestOpen = null;
        string latestName = "";

        foreach(Panel panel in panels){
            if(panel.panelObj != null && panel.panelObj.activeSelf){
                anyOpen = true;
                latestOpen = panel.panelObj;
                latestName = panel.panelName;
                break;
            }
        }

        IsAnyPanelOpen = anyOpen;
        currentOpenPanel = latestOpen;
        currentPanelName = latestName;
    }

    void OnValidate(){
        foreach(Panel panel in panels)
            if(panel.panelObj == null)
                Debug.LogWarning($"Panel '{panel.panelName}' is not assigned in the inspector.", this);
    }

    public void TogglePanel(string panelName){
        if(panelDictionary.TryGetValue(panelName, out GameObject panel)){
            SetPanelActive(panelName, panel, !panel.activeSelf);
        }
    }

    public void ShowPanel(string panelName){
        if(panelDictionary.TryGetValue(panelName, out GameObject panel)){
            SetPanelActive(panelName, panel, true);
        }
    }

    public void HidePanel(string panelName){
        if(panelDictionary.TryGetValue(panelName, out GameObject panel)){
            SetPanelActive(panelName, panel, false);
        }
    }

    public void HideAllPanels(){
        foreach(Panel panel in panels){
            if(panel.panelObj == null) continue;
            if(panel.panelObj.activeSelf){
                ClosePanel(panel.panelName, panel.panelObj);
                OnPanelToggled?.Invoke(panel.panelName, false);
            }
        }
        UpdatePanelState();
    }

    public void CloseCurrentPanel(){
        if(currentOpenPanel != null){
            string name = currentPanelName;
            ClosePanel(name, currentOpenPanel);
            OnPanelToggled?.Invoke(name, false);
            UpdatePanelState();
        }
    }

    void SetPanelActive(string panelName, GameObject panel, bool active){
        if(panel.activeSelf == active) return;

        if(active){
            foreach(Panel p in panels){
                if(p.panelObj == null) continue;
                if(p.panelObj == panel) continue;
                if(p.panelObj.activeSelf){
                    ClosePanel(p.panelName, p.panelObj);
                    OnPanelToggled?.Invoke(p.panelName, false);
                }
            }
            panel.SetActive(true);
        }
        else ClosePanel(panelName, panel);

        UpdatePanelState();
        OnPanelToggled?.Invoke(panelName, active);
    }

    void ClosePanel(string panelName, GameObject panel){
        PanelAnimator animator = panel.GetComponent<PanelAnimator>();
        if(animator != null) animator.CloseAndDisable();
        else panel.SetActive(false);
    }

    public void ToggleOrderBoard() => TogglePanel("OrderBoard");
    public void ToggleDialogue() => TogglePanel("Dialogue");
    public void ToggleInventory() => TogglePanel("Inventory");
    public void ToggleBrewing() => TogglePanel("Brewing");
    public void ToggleShrine() => TogglePanel("Shrine");
    public void ToggleCave() => TogglePanel("Cave");
    public void ToggleShop() => TogglePanel("Shop");
}