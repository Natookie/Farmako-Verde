using UnityEngine;

[CreateAssetMenu(menuName = "Dialogue/Actions/Open Shop")]
public class OpenShopAction : DialogueAction
{
    public string shopId;

    public override void Execute(){
        ShopStation station = ShopStation.Find(shopId);
        if(station == null){
            Debug.LogWarning($"OpenShopAction: no ShopStation with id '{shopId}'.");
            return;
        }

        ((IInteractable)station).Interact();
    }
}