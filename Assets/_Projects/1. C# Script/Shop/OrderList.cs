using UnityEngine;
using Nova;

public class OrderList : MonoBehaviour
{
    [Header("REFERENCES")]
    [SerializeField] private TextBlock customerName;
    [SerializeField] private TextBlock customerDescription;
    [SerializeField] private TextBlock itemLabel;
    [SerializeField] private UIBlock2D itemIcon;

    [Header("BUTTONS")]
    [SerializeField] private CoreButton completeButton;
    [SerializeField] private CoreButton trashButton;

    [Header("DESCRIPTION POOL")]
    [SerializeField] private string[] descriptionTemplates = new string[]{
        "I would like to have {item}, please.",
        "Could you get me {item}?",
        "I'm looking for {item}.",
        "Do you happen to have {item}?",
        "One {item}, if you don't mind.",
        "I need {item} for something important.",
    };

    [Header("QUICK DEBUG")]
    [SerializeField] private string resolvedDescription;

    private ItemData itemData;
    private OrderBoard orderBoard;
    private int price;
    private string storedCustomerName;
    private string storedItemName;
    private Sprite storedIcon;

    void Awake(){
        if(completeButton != null) completeButton.OnClick.AddListener(OnCompleteClicked);
        else Debug.LogError($"{name}: completeButton is not assigned.", this);

        if(trashButton != null) trashButton.OnClick.AddListener(OnTrashClicked);
        else Debug.LogError($"{name}: trashButton is not assigned.", this);
    }

    void OnEnable(){
        if(InventoryManager.Instance != null) InventoryManager.Instance.OnInventoryChanged += RefreshButtonStates;
        RefreshButtonStates();
    }

    void OnDisable(){
        if(InventoryManager.Instance != null) InventoryManager.Instance.OnInventoryChanged -= RefreshButtonStates;
    }

    void OnDestroy(){
        if(completeButton != null) completeButton.OnClick.RemoveListener(OnCompleteClicked);
        if(trashButton != null) trashButton.OnClick.RemoveListener(OnTrashClicked);
    }

    public void SetOrderItem(string name, string item, float price, Sprite icon){
        storedCustomerName = name;
        storedItemName = item;
        storedIcon = icon;

        customerName.Text = name;
        itemLabel.Text = BuildItemLabel(item, price);

        if(itemIcon != null && icon != null) itemIcon.SetImage(icon);

        this.price = Mathf.RoundToInt(price);

        RefreshDescription();
        RefreshButtonStates();
    }

    public void RestoreOrder(string name, string item, int price, Sprite icon, string description){
        storedCustomerName = name;
        storedItemName = item;
        storedIcon = icon;

        customerName.Text = name;
        itemLabel.Text = BuildItemLabel(item, price);

        if(itemIcon != null && icon != null) itemIcon.SetImage(icon);

        this.price = price;

        resolvedDescription = description ?? "";
        if(customerDescription != null) customerDescription.Text = resolvedDescription;

        RefreshButtonStates();
    }

    public void SetOrderData(ItemData data, OrderBoard board){
        itemData = data;
        orderBoard = board;

        if(itemData != null && string.IsNullOrEmpty(storedItemName)){
            storedItemName = itemData.itemName;
            itemLabel.Text = BuildItemLabel(storedItemName, price);
        }

        RefreshButtonStates();
    }

    public void SetBoard(OrderBoard board){
        orderBoard = board;
    }

    string BuildItemLabel(string item, float itemPrice){
        int rounded = Mathf.RoundToInt(itemPrice);
        return string.IsNullOrEmpty(item) ? $"[bicol: {rounded}]" : $"{item} [bicol: {rounded}]";
    }

    void RefreshDescription(){
        if(customerDescription == null) return;

        resolvedDescription = BuildDescription(storedItemName);
        customerDescription.Text = resolvedDescription;
    }

    string BuildDescription(string item){
        if(descriptionTemplates == null || descriptionTemplates.Length == 0)
            return "";

        string template = descriptionTemplates[Random.Range(0, descriptionTemplates.Length)];
        if(string.IsNullOrEmpty(template)) return "";
        if(string.IsNullOrEmpty(item)) return template;

        return template.Replace("{item}", item);
    }

    void RefreshButtonStates(){
        if(completeButton == null) return;

        bool hasItem = !string.IsNullOrEmpty(storedItemName)
            && InventoryManager.Instance != null
            && InventoryManager.Instance.HasItem(storedItemName, 1);

        completeButton.SetInteractable(hasItem);
    }

    void OnCompleteClicked(){
        if(orderBoard == null){
            Debug.LogWarning($"{name}: orderBoard reference is null when completing.");
            return;
        }

        orderBoard.CompleteOrder(this);
    }

    void OnTrashClicked(){
        if(orderBoard == null){
            Debug.LogWarning($"{name}: orderBoard reference is null when discarding.");
            return;
        }

        orderBoard.DiscardOrder(this);
    }

    public int GetPrice() => price;
    public string CustomerName => storedCustomerName;
    public string OrderName => storedItemName;
    public string OrderDescription => resolvedDescription;
    public Sprite ItemIcon => storedIcon;
}