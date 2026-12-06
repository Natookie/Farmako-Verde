using UnityEngine;
using Nova;

[SerializeField]
public class SlotItemView : ItemVisuals
{
    public UIBlock2D itemBlock;
    public UIBlock2D itemIcon; 
    public TextBlock itemCountText;   
    public TextBlock itemNameText;
    [Space(10)]
    public GameObject qtyBlock;
}
