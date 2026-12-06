using UnityEngine;
using Nova;

public class PromptUI : MonoBehaviour
{
    [SerializeField] private PanelAnimator promptBlock;
    [SerializeField] private TextBlock promptInteraction;

    private string currentPrompt = "";

    public void SetInteraction(string value){
        value ??= "";
        if(value == currentPrompt) return;
        currentPrompt = value;

        if(value.Length == 0){
            promptBlock.ShowOriginal();
            return;
        }

        promptBlock.ShowTarget();
        promptInteraction.Text = value;
    }
}