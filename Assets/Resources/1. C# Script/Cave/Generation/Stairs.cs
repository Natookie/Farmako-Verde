using UnityEngine;
using Nova;

public class Stairs : MonoBehaviour
{
    void OnMouseDown() => FloorManager.Instance.GenerateFloor();
}