using UnityEngine;

[RequireComponent(typeof(Collider))]
public class ShopStation : MonoBehaviour, IInteractable
{
    [Header("REFERENCES")]
    [SerializeField] private ShopConfig shopConfig;

    void IInteractable.Interact(){
        if(shopConfig == null){
            Debug.LogWarning($"{name}: shopConfig is missing.", this);
            return;
        }

        if(ShopUI.Instance == null){
            Debug.LogWarning($"{name}: no ShopUI instance in scene.", this);
            return;
        }

        ShopUI.Instance.Open(shopConfig);
    }

    string IInteractable.GetPrompt() => shopConfig != null ? $"Browse {shopConfig.shopName}" : "Browse shop";

    void IInteractable.OnHoverEnter() { }
    void IInteractable.OnHoverExit() { }
}