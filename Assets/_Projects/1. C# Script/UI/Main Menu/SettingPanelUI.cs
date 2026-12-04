using UnityEngine;
using Nova;

public class SettingPanelUI : MonoBehaviour
{
    [Header("BUTTONS")]
    [SerializeField] private CoreButton fullScreenToggle;

    void Awake(){
        // fullScreenToggle.OnClick.AddListener(OnFullScreenToggle);
    }

    void OnFullScreenToggle(){

    }
}