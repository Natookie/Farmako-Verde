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
    #pragma warning restore CS0414

    private Scene _primaryScene;
    private Scene _secondaryScene;
    private bool _scenesLoaded;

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

    void Start() => StartCoroutine(LoadScenesRoutine());

    IEnumerator LoadScenesRoutine(){
        isLoading = true;

        if(!SceneManager.GetSceneByName(primarySceneName).isLoaded){
            AsyncOperation op = SceneManager.LoadSceneAsync(primarySceneName, LoadSceneMode.Additive);
            while(!op.isDone) yield return null;
        }
        _primaryScene = SceneManager.GetSceneByName(primarySceneName);

        if(!SceneManager.GetSceneByName(secondarySceneName).isLoaded){
            AsyncOperation op = SceneManager.LoadSceneAsync(secondarySceneName, LoadSceneMode.Additive);
            while(!op.isDone) yield return null;
        }
        _secondaryScene = SceneManager.GetSceneByName(secondarySceneName);

        SetSceneActive(_primaryScene, startWithMainMenu);
        SetSceneActive(_secondaryScene, !startWithMainMenu);
        isPrimaryActive = startWithMainMenu;

        _scenesLoaded = true;
        isLoading = false;
    }

    public void ToggleScene(){
        if(!_scenesLoaded || isLoading) return;
        SetSceneActive(_primaryScene, !isPrimaryActive);
        SetSceneActive(_secondaryScene, isPrimaryActive);
        isPrimaryActive = !isPrimaryActive;
    }

    [Button("Show Primary Scene", EButtonEnableMode.Always)]
    public void ShowPrimary() => SetActive(primary: true);
    [Button("Show Secondary Scene", EButtonEnableMode.Always)]
    public void ShowSecondary() => SetActive(primary: false);

    void SetActive(bool primary){
        if(!_scenesLoaded || isLoading) return;
        if(primary == isPrimaryActive) return;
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

    public void LoadBootstrappedScenes(){
        if(isLoading || _scenesLoaded) return;
        StartCoroutine(LoadScenesRoutine());
    }

    public bool IsPrimaryActive() => isPrimaryActive;
    public bool ScenesLoaded() => _scenesLoaded;
}