using UnityEngine;
using Nova;

public class HomePanelUI : MonoBehaviour
{
    [Header("BUTTONS")]
    [SerializeField] private CoreButton playButton;

    void Awake(){
        playButton.OnClick.AddListener(OnPlay);
    }

    void OnPlay(){
        SceneHandler.Instance.ShowSecondary();
    }
}