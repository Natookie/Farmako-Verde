using UnityEngine;
using UnityEngine.SceneManagement;
using NaughtyAttributes;
using System.Collections;

public class SceneHandler : MonoBehaviour
{
    public static SceneHandler Instance { get; private set; }

    [Header("SCENES")]
    [SerializeField] private string primarySceneName = "Menu";
    [SerializeField] private string secondarySceneName = "Game";
    [SerializeField] private bool startWithMainMenu = true;

    #pragma warning disable CS0414
    [Header("QUICK DEBUG")]
    [SerializeField] private bool enableDebugInfo = true;
    [ShowIf("enableDebugInfo")] [ReadOnly] public bool isPrimaryActive;
    [ShowIf("enableDebugInfo")] [ReadOnly] public bool isLoading;
    [ShowIf("enableDebugInfo")] [ReadOnly] public bool secondaryLoaded;
    #pragma warning restore CS0414

    private Scene _primaryScene;
    private Scene _secondaryScene;
    private bool _primaryLoaded;
    private bool _secondaryLoaded;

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

    void Start() => StartCoroutine(LoadPrimaryRoutine());

    IEnumerator LoadPrimaryRoutine(){
        isLoading = true;

        if(!SceneManager.GetSceneByName(primarySceneName).isLoaded){
            AsyncOperation op = SceneManager.LoadSceneAsync(primarySceneName, LoadSceneMode.Additive);
            while(!op.isDone) yield return null;
        }
        _primaryScene = SceneManager.GetSceneByName(primarySceneName);
        _primaryLoaded = true;

        if(startWithMainMenu){
            SetSceneActive(_primaryScene, true);
            isPrimaryActive = true;
        }
        else{
            SetSceneActive(_primaryScene, false);
            isPrimaryActive = false;
            yield return StartCoroutine(LoadSecondaryRoutine());
        }

        isLoading = false;
    }

    IEnumerator LoadSecondaryRoutine(){
        if(_secondaryLoaded) yield break;

        isLoading = true;

        if(!SceneManager.GetSceneByName(secondarySceneName).isLoaded){
            AsyncOperation op = SceneManager.LoadSceneAsync(secondarySceneName, LoadSceneMode.Additive);
            while(!op.isDone) yield return null;
        }
        _secondaryScene = SceneManager.GetSceneByName(secondarySceneName);
        _secondaryLoaded = true;
        secondaryLoaded = true;

        isLoading = false;
    }

    public void ToggleScene(){
        if(isLoading) return;
        SwitchTo(!isPrimaryActive);
    }

    [Button("Show Primary Scene", EButtonEnableMode.Playmode)]
    public void ShowPrimary() => SwitchTo(true);
    [Button("Show Secondary Scene", EButtonEnableMode.Playmode)]
    public void ShowSecondary() => SwitchTo(false);

    void SwitchTo(bool primary){
        if(isLoading) return;
        if(primary == isPrimaryActive) return;

        if(primary && !_primaryLoaded){
            Debug.LogWarning("SceneHandler: primary scene not loaded yet.");
            return;
        }

        if(!primary && !_secondaryLoaded){
            StartCoroutine(SwitchToSecondaryRoutine());
            return;
        }

        ApplySwitch(primary);
    }

    IEnumerator SwitchToSecondaryRoutine(){
        yield return StartCoroutine(LoadSecondaryRoutine());
        ApplySwitch(false);
    }

    void ApplySwitch(bool primary){
        SetSceneActive(_primaryScene, primary);
        SetSceneActive(_secondaryScene, !primary);
        isPrimaryActive = primary;
    }

    void SetSceneActive(Scene scene, bool active){
        if(!scene.isLoaded) return;

        GameObject[] roots = scene.GetRootGameObjects();
        foreach(GameObject go in roots) go.SetActive(active);
        if(active) SceneManager.SetActiveScene(scene);
    }

    public bool IsPrimaryActive() => isPrimaryActive;
    public bool ScenesLoaded() => _primaryLoaded && _secondaryLoaded;
}