using UnityEngine;
using Nova;

public class MainMenuUI : MonoBehaviour
{
    [Header("UI REFERENCES")]
    [SerializeField] private CoreButton startButton;
    [SerializeField] private CoreButton settingButton;
    [SerializeField] private CoreButton exitButton;

    void Awake(){
        if(startButton != null) startButton.OnClick.AddListener(OnStartClicked);
        if(settingButton != null) settingButton.OnClick.AddListener(OnSettingClicked);
        if(exitButton != null) exitButton.OnClick.AddListener(OnExitClicked);
    }

    void OnStartClicked() => SceneHandler.Instance.ShowSecondary();
    void OnSettingClicked() => Debug.Log("Settings clicked");
    void OnExitClicked(){
        #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            Application.Quit();
        #endif
    }
}