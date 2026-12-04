using UnityEngine;
using Nova;

public class ExitPanelUI : MonoBehaviour
{
    [Header("BUTTONS")]
    [SerializeField] private CoreButton exitButton;

    void Awake(){
        exitButton.OnClick.AddListener(OnExit);
    }

    void OnExit(){
        #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            Application.Quit();
        #endif
    }
}