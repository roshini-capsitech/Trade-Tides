using Firebase.Database;
using System.Collections;
using UnityEngine;

public class TradeHistoryManager : MonoBehaviour
{
    [Header("History UI")]
    public Transform historyContent;
    public GameObject historyItemPrefab;

    private DatabaseReference _dbRef;
    private bool isListening = false;

    void OnEnable()
    {
        // Profile panel just opened, start listening now
        StartCoroutine(WaitForUserAndStartListener());
        GameObject test = Instantiate(historyItemPrefab, historyContent);
        test.transform.localScale = Vector3.one;
    }

    IEnumerator WaitForUserAndStartListener()
    {
        // Wait until DashboardManager and user ID are Ready
        yield return new WaitUntil(() =>
            DashboardManager.Instance != null &&
            !string.IsNullOrEmpty(DashboardManager.Instance.CurrentUserId));

        if (isListening) yield break; // Prevent double listeners

        isListening = true;

        _dbRef = FirebaseDatabase.DefaultInstance.RootReference;

        string userId = DashboardManager.Instance.CurrentUserId;

        _dbRef.Child("users")
              .Child(userId)
              .Child("history")
              .LimitToLast(30)
              .ValueChanged += HandleHistoryChanged;

        Debug.Log(" History listener attached for user: " + userId);
    }

    void HandleHistoryChanged(object sender, ValueChangedEventArgs args)
    {
        if (args.DatabaseError != null)
        {
            Debug.LogError("History Load Error: " + args.DatabaseError.Message);
            return;
        }

        // Clear old UI
        foreach (Transform child in historyContent)
            Destroy(child.gameObject);

        if (!args.Snapshot.Exists)
        {
            Debug.Log(" No history found yet.");
            return;
        }

        foreach (var snap in args.Snapshot.Children)
        {
            TradeHistoryRecord record =
                JsonUtility.FromJson<TradeHistoryRecord>(snap.GetRawJsonValue());

            GameObject obj = Instantiate(historyItemPrefab, historyContent);
            obj.GetComponent<TradeHistoryItemUI>().Setup(record);
        }

        Debug.Log(" History UI updated on screen.");
    }
}
