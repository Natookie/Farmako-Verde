using UnityEngine;

public class AutoSave : MonoBehaviour
{
    [Header("SETTINGS")]
    [SerializeField] private float autoSaveInterval = 60f;
    [SerializeField] private bool saveOnApplicationQuit = true;

    private float timer;

    void Update(){
        timer += Time.deltaTime;
        if(timer >= autoSaveInterval){
            timer = 0f;
            SaveManager.Instance.SaveGame();
        }
    }

    void OnApplicationQuit(){
        if(saveOnApplicationQuit) SaveManager.Instance.SaveGame();
    }

    void OnApplicationPause(bool pauseStatus){
        if(pauseStatus) SaveManager.Instance.SaveGame();
    }
}