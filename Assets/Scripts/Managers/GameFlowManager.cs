using UnityEngine;

public class GameFlowManager : MonoBehaviour
{
    public GameObject loginPanel;
    public GameObject dashboardPanel;
    public DashboardManager dashboardScript;

    void Start()
    {
        // Start with only Login visible
        loginPanel.SetActive(true);
        dashboardPanel.SetActive(false);
        // Listen for successful login
        AuthManager.Instance.OnLoginSuccess += OnLoginSuccess;
        AuthManager.Instance.OnLoginFailed += OnLogout;
    }

    void OnLoginSuccess(string userId)
    {
        Debug.Log("Login Successful! Switching screens...");
        loginPanel.SetActive(false);
        dashboardPanel.SetActive(true);
        dashboardScript.Initialize(userId);
        if (MarketManager.Instance != null)
        {
            MarketManager.Instance.FetchInitialListings();
        }
    }

    void OnLogout(string message)
    {
        Debug.Log("Logging out and returning to login screen.");
        // Hide the Dashboard
        dashboardPanel.SetActive(false);
        // Show the Login Screen
        loginPanel.SetActive(true);
    }
}