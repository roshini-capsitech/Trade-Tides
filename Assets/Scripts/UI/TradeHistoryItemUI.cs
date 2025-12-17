using System;
using TMPro;
using UnityEngine;

public class TradeHistoryItemUI : MonoBehaviour
{
    public TextMeshProUGUI itemText;
    public TextMeshProUGUI qtyText;
    public TextMeshProUGUI priceText;
    public TextMeshProUGUI typeText;
    public TextMeshProUGUI timeText;

    public void Setup(TradeHistoryRecord record)
    {
        itemText.text = record.itemName;
        qtyText.text = "Qty: " + record.quantity;
        priceText.text = "Coins: " + record.price;

        typeText.text = record.type.ToUpper();
        typeText.color = record.type == "buy" ? Color.green : Color.red;

        DateTime time = DateTimeOffset
            .FromUnixTimeSeconds(record.timestamp)
            .LocalDateTime;

        timeText.text = time.ToString("dd/MM/yy - hh:mm tt");
    }
}
