using UnityEngine;
using NaughtyAttributes;

public class SettingPanelUI : MonoBehaviour
{
    [Header("AUDIO SLIDERS")]
    [SerializeField] private CoreSlider masterSlider;
    [SerializeField] private CoreSlider bgmSlider;
    [SerializeField] private CoreSlider sfxSlider;

    [Header("SEGMENTED CONTROLS")]
    [SerializeField] private CoreSegmentedControl fullscreenControl;
    [SerializeField] private CoreSegmentedControl qualityControl;
    [SerializeField] private CoreSegmentedControl cameraControl;

    [Header("QUICK DEBUG")]
    [ReadOnly] public string currentQualityName;
    [ReadOnly] public int currentFullscreenIndex;
    [ReadOnly] public int currentCameraIndex;

    void Start(){
        if(masterSlider != null) masterSlider.OnValueChanged.AddListener(OnMasterChanged);
        if(bgmSlider != null) bgmSlider.OnValueChanged.AddListener(OnBGMChanged);
        if(sfxSlider != null) sfxSlider.OnValueChanged.AddListener(OnSFXChanged);

        if(fullscreenControl != null) fullscreenControl.OnValueChanged.AddListener(OnFullscreenChanged);
        if(qualityControl != null) qualityControl.OnValueChanged.AddListener(OnQualityChanged);
        if(cameraControl != null) cameraControl.OnValueChanged.AddListener(OnCameraChanged);

        SyncFromSettings();
    }

    void OnEnable(){
        SyncFromSettings();
    }

    void OnDestroy(){
        if(masterSlider != null) masterSlider.OnValueChanged.RemoveListener(OnMasterChanged);
        if(bgmSlider != null) bgmSlider.OnValueChanged.RemoveListener(OnBGMChanged);
        if(sfxSlider != null) sfxSlider.OnValueChanged.RemoveListener(OnSFXChanged);

        if(fullscreenControl != null) fullscreenControl.OnValueChanged.RemoveListener(OnFullscreenChanged);
        if(qualityControl != null) qualityControl.OnValueChanged.RemoveListener(OnQualityChanged);
        if(cameraControl != null) cameraControl.OnValueChanged.RemoveListener(OnCameraChanged);
    }

    void SyncFromSettings(){
        if(SettingManager.Instance == null) return;

        if(masterSlider != null) masterSlider.SetNormalizedValue(SettingManager.Instance.masterVolume, notify: false);
        if(bgmSlider != null) bgmSlider.SetNormalizedValue(SettingManager.Instance.bgmVolume, notify: false);
        if(sfxSlider != null) sfxSlider.SetNormalizedValue(SettingManager.Instance.sfxVolume, notify: false);

        if(fullscreenControl != null)
            fullscreenControl.SetIndex(SettingManager.Instance.isFullscreen ? 1 : 0, notify: false);

        if(qualityControl != null)
            qualityControl.SetIndex(SettingManager.Instance.qualityLevel, notify: false);

        if(cameraControl != null)
            cameraControl.SetIndex(SettingManager.Instance.cameraControlIndex, notify: false);

        RefreshDebug();
    }

    void RefreshDebug(){
        if(SettingManager.Instance == null) return;

        currentQualityName = SettingManager.Instance.GetQualityName();
        currentFullscreenIndex = SettingManager.Instance.isFullscreen ? 1 : 0;
        currentCameraIndex = SettingManager.Instance.cameraControlIndex;
    }

    #region AUDIO
    void OnMasterChanged(float value){
        if(SettingManager.Instance != null) SettingManager.Instance.SetMasterVolume(value);
    }

    void OnBGMChanged(float value){
        if(SettingManager.Instance != null) SettingManager.Instance.SetBGMVolume(value);
    }

    void OnSFXChanged(float value){
        if(SettingManager.Instance != null) SettingManager.Instance.SetSFXVolume(value);
    }
    #endregion

    #region SEGMENTED
    void OnFullscreenChanged(int index){
        if(SettingManager.Instance == null) return;
        SettingManager.Instance.SetFullscreen(index == 1);
        RefreshDebug();
    }

    void OnQualityChanged(int index){
        if(SettingManager.Instance == null) return;
        SettingManager.Instance.SetQuality(index);
        RefreshDebug();
    }

    void OnCameraChanged(int index){
        if(SettingManager.Instance == null) return;
        SettingManager.Instance.SetCameraControl(index);
        RefreshDebug();
    }
    #endregion
}