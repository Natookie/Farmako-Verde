using UnityEngine;
using NaughtyAttributes;

public class SettingManager : MonoBehaviour
{
    public static SettingManager Instance { get; private set; }

    private AudioManager audioManager;

    [Header("AUDIO DEFAULTS")]
    [SerializeField, Range(0f, 1f)] private float defaultMaster = 1f;
    [SerializeField, Range(0f, 1f)] private float defaultBGM = 0.7f;
    [SerializeField, Range(0f, 1f)] private float defaultSFX = 1f;

    [Header("CAMERA DEFAULT")]
    [SerializeField] private int defaultCameraControlIndex = 0;

    [Header("QUALITY")]
    [SerializeField] private int defaultQualityLevel = 2;

    [Header("QUICK DEBUG")]
    [ReadOnly] public float masterVolume;
    [ReadOnly] public float bgmVolume;
    [ReadOnly] public float sfxVolume;
    [ReadOnly] public bool isFullscreen;
    [ReadOnly] public int qualityLevel;
    [ReadOnly] public int cameraControlIndex;

    private const string KeyMaster = "setting_master";
    private const string KeyBGM = "setting_bgm";
    private const string KeySFX = "setting_sfx";
    private const string KeyFullscreen = "setting_fullscreen";
    private const string KeyQuality = "setting_quality";
    private const string KeyCameraControl = "setting_camera_control";

    void Awake(){
        if(Instance == null){
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else{
            Destroy(gameObject);
            return;
        }
    }

    void Start(){
        if(audioManager == null) audioManager = AudioManager.Instance;

        LoadSettings();
        ApplyAll();
    }

    #region LOAD / SAVE
    void LoadSettings(){
        masterVolume = PlayerPrefs.GetFloat(KeyMaster, defaultMaster);
        bgmVolume = PlayerPrefs.GetFloat(KeyBGM, defaultBGM);
        sfxVolume = PlayerPrefs.GetFloat(KeySFX, defaultSFX);
        isFullscreen = PlayerPrefs.GetInt(KeyFullscreen, Screen.fullScreen ? 1 : 0) == 1;
        cameraControlIndex = PlayerPrefs.GetInt(KeyCameraControl, defaultCameraControlIndex);

        int maxQuality = QualitySettings.names.Length - 1;
        int storedQuality = PlayerPrefs.GetInt(KeyQuality, Mathf.Clamp(defaultQualityLevel, 0, maxQuality));
        qualityLevel = Mathf.Clamp(storedQuality, 0, maxQuality);
    }

    void SaveSettings(){
        PlayerPrefs.SetFloat(KeyMaster, masterVolume);
        PlayerPrefs.SetFloat(KeyBGM, bgmVolume);
        PlayerPrefs.SetFloat(KeySFX, sfxVolume);
        PlayerPrefs.SetInt(KeyFullscreen, isFullscreen ? 1 : 0);
        PlayerPrefs.SetInt(KeyQuality, qualityLevel);
        PlayerPrefs.SetInt(KeyCameraControl, cameraControlIndex);
        PlayerPrefs.Save();
    }

    void ApplyAll(){
        ApplyMasterVolume();
        ApplyBGMVolume();
        ApplySFXVolume();
        ApplyFullscreen();
        ApplyQuality();
        ApplyCameraControl();
    }
    #endregion

    #region AUDIO
    public void SetMasterVolume(float value){
        masterVolume = Mathf.Clamp01(value);
        ApplyMasterVolume();
        SaveSettings();
    }

    public void SetBGMVolume(float value){
        bgmVolume = Mathf.Clamp01(value);
        ApplyBGMVolume();
        SaveSettings();
    }

    public void SetSFXVolume(float value){
        sfxVolume = Mathf.Clamp01(value);
        ApplySFXVolume();
        SaveSettings();
    }

    void ApplyMasterVolume(){
        if(audioManager != null) audioManager.SetMasterVolume(masterVolume);
    }

    void ApplyBGMVolume(){
        if(audioManager != null) audioManager.SetBGMVolume(bgmVolume);
    }

    void ApplySFXVolume(){
        if(audioManager != null) audioManager.SetSFXVolume(sfxVolume);
    }
    #endregion

    #region FULLSCREEN
    public void SetFullscreen(bool value){
        isFullscreen = value;
        ApplyFullscreen();
        SaveSettings();
    }

    public void ToggleFullscreen() => SetFullscreen(!isFullscreen);

    void ApplyFullscreen(){
        if(Screen.fullScreen == isFullscreen) return;

        Screen.fullScreen = isFullscreen;

        if(isFullscreen){
            Resolution current = Screen.currentResolution;
            Screen.SetResolution(current.width, current.height, FullScreenMode.FullScreenWindow);
        }
        else{
            Screen.fullScreenMode = FullScreenMode.Windowed;
        }
    }
    #endregion

    #region QUALITY
    public void SetQuality(int level){
        int maxQuality = QualitySettings.names.Length - 1;
        qualityLevel = Mathf.Clamp(level, 0, maxQuality);
        ApplyQuality();
        SaveSettings();
    }

    public void CycleQuality(int step){
        int maxQuality = QualitySettings.names.Length - 1;
        int next = ((qualityLevel + step) % (maxQuality + 1) + (maxQuality + 1)) % (maxQuality + 1);
        SetQuality(next);
    }

    void ApplyQuality(){
        QualitySettings.SetQualityLevel(qualityLevel, true);
    }

    public string GetQualityName(){
        int maxQuality = QualitySettings.names.Length - 1;
        if(qualityLevel < 0 || qualityLevel > maxQuality) return "Unknown";
        return QualitySettings.names[qualityLevel];
    }
    #endregion

    #region CAMERA
    public void SetCameraControl(int index){
        cameraControlIndex = Mathf.Clamp(index, 0, 1);
        ApplyCameraControl();
        SaveSettings();
    }

    public void ApplyCameraControl(){
        if(CameraController.Instance == null) return;
        if(CameraController.Instance.OrbitalCamera == null) return;

        var mode = cameraControlIndex == 1
            ? CinemachineOrbitCameraControl.CameraMoveMode.RightMouseDrag
            : CinemachineOrbitCameraControl.CameraMoveMode.DeadZone;

        CameraController.Instance.OrbitalCamera.SetMoveMode(mode);
    }
    #endregion

    #region RESET
    [Button("Reset Settings")]
    public void ResetSettings(){
        masterVolume = defaultMaster;
        bgmVolume = defaultBGM;
        sfxVolume = defaultSFX;
        isFullscreen = Screen.fullScreen;
        qualityLevel = Mathf.Clamp(defaultQualityLevel, 0, QualitySettings.names.Length - 1);
        cameraControlIndex = defaultCameraControlIndex;

        ApplyAll();
        SaveSettings();
    }
    #endregion
}