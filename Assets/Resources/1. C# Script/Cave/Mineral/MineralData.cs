using UnityEngine;

[CreateAssetMenu(fileName = "Mineral Data", menuName = "Procedural/Mineral Data")]
public class MineralData : ScriptableObject
{
    [Header("WORLD OBJECT")]
    public Sprite worldSprite;
    public float maxHealth = 10f;

    [Header("DROP")]
    public LootTable lootTable;
}