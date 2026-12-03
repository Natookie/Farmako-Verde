using Nova;
using UnityEngine;

public class HUDUI : MonoBehaviour
{
    [SerializeField] private TextBlock bicolText;
    [SerializeField] private TextBlock timeText;

    public void UpdateCurrency(int value) => bicolText.Text = "Bicol: " + value;

    public void UpdateTime(string display){
        if(timeText != null) timeText.Text = display;
    }

    public void UpdateTime(int minuteOfDay){
        if(timeText != null) timeText.Text = TimeOfDay.FormatAmPm(minuteOfDay);
    }
}