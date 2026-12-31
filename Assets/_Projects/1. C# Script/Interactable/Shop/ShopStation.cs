using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(Collider))]
public class ShopStation : MonoBehaviour, IInteractable
{
    [Header("REFERENCES")]
    [SerializeField] private string shopId;
    [SerializeField] private ShopConfig shopConfig;

    public string ShopId => shopId;

    private static readonly Dictionary<string, ShopStation> registry = new Dictionary<string, ShopStation>();

    void OnEnable(){
        if(!string.IsNullOrEmpty(shopId)) registry[shopId] = this;
    }

    void OnDisable(){
        if(!string.IsNullOrEmpty(shopId) && registry.TryGetValue(shopId, out ShopStation s) && s == this)
            registry.Remove(shopId);
    }

    public static ShopStation Find(string id){
        if(string.IsNullOrEmpty(id)) return null;
        return registry.TryGetValue(id, out ShopStation s) ? s : null;
    }

    void IInteractable.Interact(){
        QuestEvents.Interacted(shopId);
        if(shopConfig == null){
            Debug.LogWarning($"{name}: shopConfig is missing.", this);
            return;
        }

        if(ShopUI.Instance == null){
            Debug.LogWarning($"{name}: no ShopUI instance in scene.", this);
            return;
        }

        ShopUI.Instance.Open(shopConfig);
        ShopUI.Instance.SetTopRow(shopConfig);
    }

    string IInteractable.GetPrompt() => shopConfig != null ? $"Browse {shopConfig.shopName}" : "Browse shop";

    void IInteractable.OnHoverEnter() { }
    void IInteractable.OnHoverExit() { }
}