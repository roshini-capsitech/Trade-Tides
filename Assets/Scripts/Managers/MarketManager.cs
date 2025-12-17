using Firebase.Database;
using Firebase.Extensions;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class MarketManager : MonoBehaviour
{
    public static MarketManager Instance;
    private DatabaseReference _dbRef;

    [Header("Market Display")]
    public Transform marketContentHolder;
    public GameObject listingPrefab;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        _dbRef = FirebaseDatabase.DefaultInstance.RootReference;
        _dbRef.Child("listings").LimitToLast(20).ValueChanged += HandleListingsChanged;
        FetchInitialListings();
    }

    public void FetchInitialListings()
    {
        _dbRef.Child("listings").LimitToLast(20).GetValueAsync().ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted || task.IsCanceled) return;

            // Get stable ID from DashboardManager (if available)
            string currentUserId = DashboardManager.Instance?.CurrentUserId;

            // If we don't have a stable id yet, skip processing (or you can wait/retry)
            if (string.IsNullOrEmpty(currentUserId)) return;

            // Process the snapshot directly using the same helper as the event handler
            ProcessListingsSnapshot(task.Result, currentUserId);
        });
    }

    // Original event handler from Firebase
    void HandleListingsChanged(object sender, ValueChangedEventArgs args)
    {
        if (args.DatabaseError != null) return;

        string currentUserId = DashboardManager.Instance?.CurrentUserId;
        if (string.IsNullOrEmpty(currentUserId)) return;

        ProcessListingsSnapshot(args.Snapshot, currentUserId);
    }

    // New helper: process any DataSnapshot (either from initial fetch or event)
    private void ProcessListingsSnapshot(DataSnapshot snapshot, string currentUserId)
    {
        // Clear existing UI
        foreach (Transform child in marketContentHolder) Destroy(child.gameObject);

        if (snapshot == null || !snapshot.Exists)
        {
            // Nothing to show
            LayoutRebuilder.ForceRebuildLayoutImmediate(marketContentHolder as RectTransform);
            return;
        }

        foreach (DataSnapshot child in snapshot.Children)
        {
            string json = child.GetRawJsonValue();
            MarketListing listing = JsonUtility.FromJson<MarketListing>(json);

            if (listing == null) continue;

            // Optional: set listingId from the snapshot key if needed
            listing.listingId = child.Key;

            if (listing.status == "available")
            {
                GameObject newItem = Instantiate(listingPrefab, marketContentHolder);
                var ui = newItem.GetComponent<ListingItemUI>();
                if (ui != null) ui.Setup(listing, currentUserId);
            }
        }

        // Force layout rebuild (safe cast)
        var rect = marketContentHolder as RectTransform;
        if (rect != null) LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
    }

    // SELLING LOGIC 
    public void CreateListing(string userId, string username, string itemType, int quantity, int price)
    {
        StartCoroutine(CreateListingRoutine(userId, username, itemType, quantity, price));
    }

    private IEnumerator CreateListingRoutine(string userId, string username, string itemType, int quantity, int price)
    {
        DatabaseReference inventoryRef = _dbRef.Child("users").Child(userId).Child("inventory").Child(itemType);

        var task = inventoryRef.RunTransaction(mutableData =>
        {
            int currentAmount = 0;
            if (mutableData.Value != null) currentAmount = int.Parse(mutableData.Value.ToString());

            if (currentAmount < quantity)
            {
                throw new Exception("Not enough items");
            }

            mutableData.Value = currentAmount - quantity;
            return TransactionResult.Success(mutableData);
        });

        yield return new WaitUntil(() => task.IsCompleted);

        if (task.IsFaulted)
        {
            Debug.LogWarning("Sale Failed: " + task.Exception.Flatten().InnerException.Message);
        }
        else
        {
            PostToMarketplace(userId, username, itemType, quantity, price);
        }
    }

    private void PostToMarketplace(string userId, string username, string itemType, int quantity, int price)
    {
        string key = _dbRef.Child("listings").Push().Key;
        MarketListing newListing = new MarketListing(userId, username, itemType, quantity, price);
        newListing.listingId = key;
        string json = JsonUtility.ToJson(newListing);
        _dbRef.Child("listings").Child(key).SetRawJsonValueAsync(json);
    }

    // BUYING LOGIC (Atomic Update)
    public void BuyItem(MarketListing listing)
    {
        if (DashboardManager.Instance == null || string.IsNullOrEmpty(DashboardManager.Instance.CurrentUserId))
        {
            Debug.LogError("Error: Cannot buy, user ID not initialized.");
            return;
        }

        string buyerId = DashboardManager.Instance.CurrentUserId;
        StartCoroutine(BuyItemRoutine(listing, buyerId));
    }

    private IEnumerator BuyItemRoutine(MarketListing listing, string buyerId)
    {
        var getDataTask = _dbRef.GetValueAsync();
        yield return new WaitUntil(() => getDataTask.IsCompleted);

        if (getDataTask.IsFaulted) yield break;

        DataSnapshot rootSnapshot = getDataTask.Result;
        DataSnapshot listingSnapshot = rootSnapshot.Child("listings").Child(listing.listingId);
        DataSnapshot buyerSnapshot = rootSnapshot.Child("users").Child(buyerId);
        DataSnapshot sellerSnapshot = rootSnapshot.Child("users").Child(listing.sellerId);

        // Validation Checks

        if (!listingSnapshot.Exists || listingSnapshot.Child("status").Value.ToString() != "available") yield break;

        long buyerCoins = 0;
        if (buyerSnapshot.Child("coins").Exists)
            buyerCoins = long.Parse(buyerSnapshot.Child("coins").Value.ToString());

        if (buyerCoins < listing.price) yield break;

        // Prepare Atomic Update
        Dictionary<string, object> updates = new Dictionary<string, object>();

        // MONEY & INVENTORY UPDATES
        updates[$"/users/{buyerId}/coins"] = buyerCoins - listing.price;

        long currentCount = 0;
        if (buyerSnapshot.Child("inventory").Child(listing.itemName).Exists)
            currentCount = long.Parse(buyerSnapshot.Child("inventory").Child(listing.itemName).Value.ToString());
        updates[$"/users/{buyerId}/inventory/{listing.itemName}"] = currentCount + listing.quantity;

        if (sellerSnapshot.Exists)
        {
            long sellerCoins = 0;
            if (sellerSnapshot.Child("coins").Exists)
                sellerCoins = long.Parse(sellerSnapshot.Child("coins").Value.ToString());
            updates[$"/users/{listing.sellerId}/coins"] = sellerCoins + listing.price;
        }

        updates[$"/listings/{listing.listingId}/status"] = "sold";
        updates[$"/listings/{listing.listingId}/buyerId"] = buyerId;

        // ACHIEVEMENTS LOGIC 

        // A. Buyer Achievement: "First Purchase"
        DataSnapshot buyerFirstPurchaseSnap = buyerSnapshot.Child("achievements").Child("first_purchase");
        if (!buyerFirstPurchaseSnap.Exists || Convert.ToBoolean(buyerFirstPurchaseSnap.Value) == false)
        {
            updates[$"/users/{buyerId}/achievements/first_purchase"] = true;
            Debug.Log("Unlocking Achievement: First Purchase!");
        }

        // B. Trader Level 1
        long tradeCount = 0;
        DataSnapshot tradeCountSnap = buyerSnapshot.Child("achievements").Child("trade_count");
        if (tradeCountSnap.Exists)
            tradeCount = long.Parse(tradeCountSnap.Value.ToString());

        tradeCount++;
        updates[$"/users/{buyerId}/achievements/trade_count"] = tradeCount;
        if (tradeCount >= 5)
        {
            updates[$"/users/{buyerId}/achievements/trader_lvl_1"] = true;
        }

        // C. Seller Achievement: "First Sale" 
        if (sellerSnapshot.Exists)
        {
            bool firstSaleAchieved = false;
            DataSnapshot firstSaleSnap = sellerSnapshot.Child("achievements").Child("first_sale");

            if (firstSaleSnap.Exists)
            {
                // Use Convert.ToBoolean for safe reading of the current value
                firstSaleAchieved = Convert.ToBoolean(firstSaleSnap.Value);
            }

            if (!firstSaleAchieved)
            {
                updates[$"/users/{listing.sellerId}/achievements/first_sale"] = true;
                Debug.Log("Unlocking Achievement: First Sale!");
            }
        }

        // PURCHASE HISTORY SAVE 

        // Buyer history entry
        Dictionary<string, object> buyerHistory = new Dictionary<string, object>();
        buyerHistory["itemName"] = listing.itemName;
        buyerHistory["quantity"] = listing.quantity;
        buyerHistory["price"] = listing.price;
        buyerHistory["type"] = "buy";
        buyerHistory["timestamp"] = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        // Seller history entry
        Dictionary<string, object> sellerHistory = new Dictionary<string, object>();
        sellerHistory["itemName"] = listing.itemName;
        sellerHistory["quantity"] = listing.quantity;
        sellerHistory["price"] = listing.price;
        sellerHistory["type"] = "sell";
        sellerHistory["timestamp"] = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        // Generate Firebase keys
        string buyerHistoryId = _dbRef
            .Child("users")
            .Child(buyerId)
            .Child("history")
            .Push().Key;

        string sellerHistoryId = _dbRef
            .Child("users")
            .Child(listing.sellerId)
            .Child("history")
            .Push().Key;

        // Add directly to atomic update dictionary
        updates[$"/users/{buyerId}/history/{buyerHistoryId}"] = buyerHistory;
        updates[$"/users/{listing.sellerId}/history/{sellerHistoryId}"] = sellerHistory;

        // EXECUTE ATOMIC COMMIT
        var updateTask = _dbRef.UpdateChildrenAsync(updates);
        yield return new WaitUntil(() => updateTask.IsCompleted);

        if (!updateTask.IsFaulted) Debug.Log("Trade & Achievements Updated!");
        else Debug.LogError("Purchase Failed (Network): " + updateTask.Exception);
    }
}
