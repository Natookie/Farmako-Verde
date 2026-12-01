using Nova;
using UnityEngine;

public class HUDUI : MonoBehaviour
{
    [SerializeField] private TextBlock primogemUI;

    public void UpdateCurrency(int value) => primogemUI.Text = "Bicol: " + value;
}
