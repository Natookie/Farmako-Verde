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

    [Header("QUICK DEBUG")]
    [ShowIf("state", OrderSlotState.Empty)] [SerializeField, ReadOnly] private long debugNextSpawnUnix;

    private OrderBoardManager orderBoard;
    private int slotIndex = -1;
    private int price;
    private string storedCustomerName;
    private string storedItemName;
    private string storedDescription;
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
    public void SetBoard(OrderBoardManager board){
        orderBoard = board;
    }

    public void SetSlotIndex(int index){
        slotIndex = index;
    }

    public void SetFilled(string name, string item, int orderPrice, Sprite icon, string description){
        state = OrderSlotState.Filled;

        storedCustomerName = name;
        storedItemName = item;
        storedIcon = icon;
        storedDescription = description ?? "";

        ApplyStateVisuals();

        if(customerName != null) customerName.Text = name;
        if(itemLabel != null) itemLabel.Text = BuildItemLabel(item, orderPrice);
        if(itemIcon != null && icon != null) itemIcon.SetImage(icon);
        if(customerDescription != null) customerDescription.Text = storedDescription;

        this.price = orderPrice;

        RefreshButtonStates();
    }

    public void RestoreFilled(string name, string item, int orderPrice, Sprite icon, string description){
        state = OrderSlotState.Filled;

        storedCustomerName = name;
        storedItemName = item;
        storedIcon = icon;
        storedDescription = description ?? "";

        ApplyStateVisuals();

        if(customerName != null) customerName.Text = name;
        if(itemLabel != null) itemLabel.Text = BuildItemLabel(item, orderPrice);
        if(itemIcon != null && icon != null) itemIcon.SetImage(icon);
        if(customerDescription != null) customerDescription.Text = storedDescription;

        this.price = orderPrice;

        RefreshButtonStates();
    }

    public void SetEmpty(long spawnUnix){
        state = OrderSlotState.Empty;

        storedCustomerName = "";
        storedItemName = "";
        storedDescription = "";
        storedIcon = null;
        price = 0;
        nextSpawnUnix = spawnUnix;
        debugNextSpawnUnix = spawnUnix;

        ApplyStateVisuals();
        UpdateCountdownText();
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
    string BuildItemLabel(string item, int orderPrice){
        return string.IsNullOrEmpty(item) ? $"[bicol: {orderPrice}]" : $"{item} [bicol: {orderPrice}]";
    }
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
        if(slotIndex < 0){
            Debug.LogWarning($"{name}: slotIndex is not set.");
            return;
        }

        orderBoard.CompleteOrder(slotIndex);
    }

    void OnTrashClicked(){
        if(state != OrderSlotState.Filled) return;
        if(orderBoard == null){
            Debug.LogWarning($"{name}: orderBoard reference is null when discarding.");
            return;
        }
        if(slotIndex < 0){
            Debug.LogWarning($"{name}: slotIndex is not set.");
            return;
        }

        orderBoard.DiscardOrder(slotIndex);
    }
    #endregion

    public int GetPrice() => price;
    public string CustomerName => storedCustomerName;
    public string OrderName => storedItemName;
    public string OrderDescription => storedDescription;
    public Sprite ItemIcon => storedIcon;
    public long NextSpawnUnix => nextSpawnUnix;
    public int SlotIndex => slotIndex;
}