using UnityEngine;
using Nova;
using NaughtyAttributes;

public enum OrderSlotState { Empty, Filled }

public class OrderList : MonoBehaviour
{
    [Header("STATE")]
    [SerializeField] private OrderSlotState state = OrderSlotState.Empty;

    [Header("REFERENCES")]
    [ShowIf("state", OrderSlotState.Filled)] [SerializeField] private GameObject filledRoot;
    [ShowIf("state", OrderSlotState.Empty)]  [SerializeField] private GameObject emptyRoot;

    [Header("FILLED REFERENCES")]
    [ShowIf("state", OrderSlotState.Filled)] [SerializeField] private TextBlock customerName;
    [ShowIf("state", OrderSlotState.Filled)] [SerializeField] private TextBlock customerDescription;
    [ShowIf("state", OrderSlotState.Filled)] [SerializeField] private TextBlock itemLabel;
    [ShowIf("state", OrderSlotState.Filled)] [SerializeField] private UIBlock2D itemIcon;

    [Header("EMPTY REFERENCES")]
    [ShowIf("state", OrderSlotState.Empty)] [SerializeField] private TextBlock countdownText;

    [Header("BUTTONS")]
    [ShowIf("state", OrderSlotState.Filled)] [SerializeField] private CoreButton completeButton;
    [ShowIf("state", OrderSlotState.Filled)] [SerializeField] private CoreButton trashButton;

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
    [ShowIf("state", OrderSlotState.Empty)] [SerializeField, ReadOnly] private long debugNextSpawnUnix;

    private ItemData itemData;
    private OrderBoard orderBoard;
    private int price;
    private string storedCustomerName;
    private string storedItemName;
    private Sprite storedIcon;
    private long nextSpawnUnix;

    public bool IsFilled => state == OrderSlotState.Filled;
    public OrderSlotState State => state;

    void Awake(){
        if(completeButton != null) completeButton.OnClick.AddListener(OnCompleteClicked);
        if(trashButton != null) trashButton.OnClick.AddListener(OnTrashClicked);

        ApplyStateVisuals();
    }

    void OnValidate(){
        ApplyStateVisuals();
    }

    void OnEnable(){
        if(InventoryManager.Instance != null) InventoryManager.Instance.OnInventoryChanged += RefreshButtonStates;
        RefreshButtonStates();
        UpdateCountdownText();
    }

    void OnDisable(){
        if(InventoryManager.Instance != null) InventoryManager.Instance.OnInventoryChanged -= RefreshButtonStates;
    }

    void OnDestroy(){
        if(completeButton != null) completeButton.OnClick.RemoveListener(OnCompleteClicked);
        if(trashButton != null) trashButton.OnClick.RemoveListener(OnTrashClicked);
    }

    void Update(){
        if(state == OrderSlotState.Filled) return;
        UpdateCountdownText();
    }

    void ApplyStateVisuals(){
        bool isFilled = state == OrderSlotState.Filled;

        if(filledRoot != null) filledRoot.SetActive(isFilled);
        if(emptyRoot != null) emptyRoot.SetActive(!isFilled);
    }

    #region STATE
    public void SetBoard(OrderBoard board){
        orderBoard = board;
    }

    public void SetFilled(string name, string item, float price, Sprite icon){
        state = OrderSlotState.Filled;

        storedCustomerName = name;
        storedItemName = item;
        storedIcon = icon;

        ApplyStateVisuals();

        if(customerName != null) customerName.Text = name;
        if(itemLabel != null) itemLabel.Text = BuildItemLabel(item, price);
        if(itemIcon != null && icon != null) itemIcon.SetImage(icon);

        this.price = Mathf.RoundToInt(price);

        RefreshDescription();
        RefreshButtonStates();
    }

    public void RestoreFilled(string name, string item, int price, Sprite icon, string description){
        state = OrderSlotState.Filled;

        storedCustomerName = name;
        storedItemName = item;
        storedIcon = icon;

        ApplyStateVisuals();

        if(customerName != null) customerName.Text = name;
        if(itemLabel != null) itemLabel.Text = BuildItemLabel(item, price);
        if(itemIcon != null && icon != null) itemIcon.SetImage(icon);

        this.price = price;
        if(customerDescription != null) customerDescription.Text = description ?? "";

        RefreshButtonStates();
    }

    public void SetEmpty(long spawnUnix){
        state = OrderSlotState.Empty;

        storedCustomerName = "";
        storedItemName = "";
        storedIcon = null;
        itemData = null;
        price = 0;
        nextSpawnUnix = spawnUnix;
        debugNextSpawnUnix = spawnUnix;

        ApplyStateVisuals();
        UpdateCountdownText();
    }

    public void SetOrderData(ItemData data, OrderBoard board){
        itemData = data;
        orderBoard = board;

        if(itemData != null && string.IsNullOrEmpty(storedItemName)){
            storedItemName = itemData.itemName;
            if(itemLabel != null) itemLabel.Text = BuildItemLabel(storedItemName, price);
        }

        RefreshButtonStates();
    }
    #endregion

    #region COUNTDOWN
    void UpdateCountdownText(){
        if(countdownText == null) return;

        long now = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        long remaining = nextSpawnUnix - now;
        if(remaining < 0) remaining = 0;

        long minutes = remaining / 60;
        long seconds = remaining % 60;
        countdownText.Text = $"{minutes}:{seconds:00}";
    }
    #endregion

    #region TEXT
    string BuildItemLabel(string item, float itemPrice){
        int rounded = Mathf.RoundToInt(itemPrice);
        return string.IsNullOrEmpty(item) ? $"[bicol: {rounded}]" : $"{item} [bicol: {rounded}]";
    }

    void RefreshDescription(){
        if(customerDescription == null) return;

        string resolved = BuildDescription(storedItemName);
        customerDescription.Text = resolved;
    }

    string BuildDescription(string item){
        if(descriptionTemplates == null || descriptionTemplates.Length == 0) return "";

        string template = descriptionTemplates[Random.Range(0, descriptionTemplates.Length)];
        if(string.IsNullOrEmpty(template)) return "";
        if(string.IsNullOrEmpty(item)) return template;

        return template.Replace("{item}", item);
    }

    public string GetResolvedDescription() => customerDescription != null ? customerDescription.Text : "";
    #endregion

    #region BUTTONS
    void RefreshButtonStates(){
        if(completeButton == null) return;

        if(state != OrderSlotState.Filled){
            completeButton.SetInteractable(false);
            return;
        }

        bool hasItem = !string.IsNullOrEmpty(storedItemName)
            && InventoryManager.Instance != null
            && InventoryManager.Instance.HasItem(storedItemName, 1);

        completeButton.SetInteractable(hasItem);
    }

    void OnCompleteClicked(){
        if(state != OrderSlotState.Filled) return;
        if(orderBoard == null){
            Debug.LogWarning($"{name}: orderBoard reference is null when completing.");
            return;
        }

        orderBoard.CompleteOrder(this);
    }

    void OnTrashClicked(){
        if(state != OrderSlotState.Filled) return;
        if(orderBoard == null){
            Debug.LogWarning($"{name}: orderBoard reference is null when discarding.");
            return;
        }

        orderBoard.DiscardOrder(this);
    }
    #endregion

    public int GetPrice() => price;
    public string CustomerName => storedCustomerName;
    public string OrderName => storedItemName;
    public string OrderDescription => customerDescription != null ? customerDescription.Text : "";
    public Sprite ItemIcon => storedIcon;
    public long NextSpawnUnix => nextSpawnUnix;
}