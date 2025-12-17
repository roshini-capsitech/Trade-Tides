using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ListingItemUI : MonoBehaviour
{
    public TextMeshProUGUI infoText;
    public TextMeshProUGUI sellerText;
    public Button buyButton;

    private MarketListing _listingData;
    public void Setup(MarketListing data, string currentUserId)
    {
        _listingData = data;

        infoText.text = $"{data.quantity} {data.itemName} for {data.price} Coins";
        sellerText.text = "Seller: " + data.username;

        // Identity Check: Disables the button if it's the current user's item
        if (data.sellerId == currentUserId)
        {
            buyButton.interactable = false;
            sellerText.text += " (You)";
        }
        else
        {
            buyButton.interactable = true;
        }

        buyButton.onClick.RemoveAllListeners();
        buyButton.onClick.AddListener(OnBuyClicked);
    }
    void OnBuyClicked()
    {
        Debug.Log("Buying item: " + _listingData.listingId);
        MarketManager.Instance.BuyItem(_listingData);
    }
}