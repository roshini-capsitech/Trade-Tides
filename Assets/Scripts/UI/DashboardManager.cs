using Firebase.Database;
using TMPro;
using UnityEngine;

public class DashboardManager : MonoBehaviour
{
    public static DashboardManager Instance { get; private set; }
    public string CurrentUserId { get; private set; }

    // DASHBOARD UI
    [Header("Dashboard UI")]
    public TextMeshProUGUI usernameText;
    public TextMeshProUGUI coinsText;
    public TextMeshProUGUI woodText;
    public TextMeshProUGUI stoneText;
    public TextMeshProUGUI goldText;
    public TextMeshProUGUI coalText;

    // MARKET UI
    [Header("Market UI")]
    public GameObject sellPopup;
    public TMP_InputField quantityInput;
    public TMP_InputField priceInput;
    private string selectedItemToSell = "wood";

    // PROFILE UI
    [Header("Profile UI")]
    public GameObject profilePanel;
    public TextMeshProUGUI achPurchaseText;
    public TextMeshProUGUI achSaleText;
    public TextMeshProUGUI achLevelText;

    private DatabaseReference _userRef;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public void Initialize(string userId)
    {
        CurrentUserId = userId; // Store the stable ID
        _userRef = FirebaseDatabase.DefaultInstance.GetReference("users").Child(userId);
        _userRef.ValueChanged += HandleDataChanged;
    }

    // Firebase Data Handler (Data Listener)
    private void HandleDataChanged(object sender, ValueChangedEventArgs args)
    {
        if (args.DatabaseError != null) return;
        DataSnapshot snapshot = args.Snapshot;
        string json = snapshot.GetRawJsonValue();
        if (!string.IsNullOrEmpty(json))
        {
            UserData data = JsonUtility.FromJson<UserData>(json);
            UpdateUI(data);
            UpdateAchievementsUI(data);
        }
    }

    void UpdateUI(UserData data)
    {
        usernameText.text = data.username;
        coinsText.text = "Coins: " + data.coins;
        woodText.text = "Wood: " + data.inventory.wood;
        stoneText.text = "Stone: " + data.inventory.stone;
        goldText.text = "Gold:" + data.inventory.gold;
        coalText.text = "Coal:" + data.inventory.coal;
    }

    void UpdateAchievementsUI(UserData data)
    {
        if (data.achievements == null) return;
        UpdateSingleAch(achPurchaseText, "First Purchase", data.achievements.first_purchase);
        UpdateSingleAch(achSaleText, "First Sale", data.achievements.first_sale);
        bool levelUnlocked = data.achievements.trader_lvl_1;
        int count = data.achievements.trade_count;
        string levelTitle = levelUnlocked ? "Trader Lvl 1" : $"Trader Lvl 1 ({count}/5 Trades)";
        UpdateSingleAch(achLevelText, levelTitle, levelUnlocked);
    }

    void UpdateSingleAch(TextMeshProUGUI textObj, string title, bool unlocked)
    {
        if (unlocked)
        {
            textObj.text = title + " [UNLOCKED]";
            textObj.color = Color.green;
        }
        else
        {
            textObj.text = title + " [LOCKED]";
            textObj.color = Color.red;
        }
    }

    // BUTTON FUNCTIONS 
    public void GatherResource(string resourceName)
    {
        if (string.IsNullOrEmpty(CurrentUserId)) return;
        DatabaseReference resourceRef = _userRef.Child("inventory").Child(resourceName);
        resourceRef.RunTransaction(mutableData =>
        {
            int currentCount = 0;
            if (mutableData.Value != null) currentCount = int.Parse(mutableData.Value.ToString());
            mutableData.Value = currentCount + 1;
            return TransactionResult.Success(mutableData);
        });
    }

    // SELL POPUP FUNCTIONS
    public void OpenSellPopup() { sellPopup.SetActive(true); }
    public void CloseSellPopup() { sellPopup.SetActive(false); }
    public void SelectItemWood() { selectedItemToSell = "wood"; }
    public void SelectItemStone() { selectedItemToSell = "stone"; }
    public void SelectItemGold() { selectedItemToSell = "gold"; }
    public void SelectItemCoal() { selectedItemToSell = "coal"; }
    public void ConfirmSell()
    {
        if (string.IsNullOrEmpty(quantityInput.text) || string.IsNullOrEmpty(priceInput.text))
        {
            Debug.LogError("Validation Error: Please enter both quantity and price.");
            return;
        }
        int qty = int.Parse(quantityInput.text);
        int price = int.Parse(priceInput.text);
        if (qty <= 0 || price <= 0)
        {
            Debug.LogError("Validation Error: Quantity and price must be greater than zero.");
            return;
        }
        MarketManager.Instance.CreateListing(CurrentUserId, usernameText.text, selectedItemToSell, qty, price);
        CloseSellPopup();
    }

    public void OpenProfile() { profilePanel.SetActive(true); }
    public void CloseProfile() { profilePanel.SetActive(false); }

    void OnDestroy()
    {
        if (_userRef != null) _userRef.ValueChanged -= HandleDataChanged;
    }
}