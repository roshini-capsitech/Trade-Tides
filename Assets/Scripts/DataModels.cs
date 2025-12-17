using System;

// 1. Resources
[Serializable]
public class InventoryData
{
    public int wood;
    public int stone;
    public int gold;
    public int coal;
}

// 2. Achievements 
[Serializable]
public class AchievementsData
{
    public bool first_purchase;
    public bool first_sale;
    public bool trader_lvl_1;
    public int trade_count;
}

// 3. User Profile 
[Serializable]
public class UserData
{
    public string username;
    public int coins;
    public InventoryData inventory;
    public AchievementsData achievements;
    public string deviceId;

    // Constructor to set defaults when a new user joins
    public UserData(string name)
    {
        username = name;
        coins = 200;

        inventory = new InventoryData();
        inventory.wood = 0;
        inventory.stone = 0;
        inventory.gold = 0;
        inventory.coal = 0;

        // Initialize Achievements
        achievements = new AchievementsData();
        achievements.first_purchase = false;
        achievements.first_sale = false;
        achievements.trader_lvl_1 = false;
        achievements.trade_count = 0;
    }
}

// 4. Market Listing
[Serializable]
public class MarketListing
{
    public string listingId;
    public string sellerId;
    public string username;
    public string itemName;
    public int quantity;
    public int price;
    public long timestamp;
    public string status;

    public MarketListing() { }

    public MarketListing(string sId, string user, string item, int qty, int cost)
    {
        sellerId = sId;
        username = user;
        itemName = item;
        quantity = qty;
        price = cost;
        status = "available";
        timestamp = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }
}

// 5. Purchase History Item
[Serializable]
public class TradeHistoryRecord
{
    public string itemName;
    public int quantity;
    public int price;
    public string type;
    public long timestamp;

    public TradeHistoryRecord(string item, int qty, int cost, string tradeType)
    {
        itemName = item;
        quantity = qty;
        price = cost;
        type = tradeType;
        timestamp = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }
}
