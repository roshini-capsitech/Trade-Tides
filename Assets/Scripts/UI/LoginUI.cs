using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LoginUI : MonoBehaviour
{
    [Header("UI References")]
    public TMP_InputField emailInput;
    public TMP_InputField passwordInput;
    public Button loginButton;
    public Button registerButton;
    public Button guestButton;
    public Button forgotPasswordButton;
    public TextMeshProUGUI statusText;

    [Header("Forgot Password UI")]
    public GameObject forgotPasswordPanel;
    public TMP_InputField forgotEmailInput;
    public Button sendResetButton;
    public Button closeForgotPanelButton;
    public TextMeshProUGUI forgotStatusText;

    void Start()
    {
        // Specific button listeners
        loginButton.onClick.AddListener(OnLoginClicked);
        registerButton.onClick.AddListener(OnRegisterClicked);
        guestButton.onClick.AddListener(OnGuestClicked);
        forgotPasswordButton.onClick.AddListener(OnForgotPasswordClicked);
        forgotPasswordPanel.SetActive(false);
        forgotPasswordButton.onClick.AddListener(OpenForgotPasswordPanel);
        sendResetButton.onClick.AddListener(OnSendResetClicked);
        sendResetButton.interactable = false;
        forgotEmailInput.onValueChanged.AddListener(OnForgotEmailChanged);
        closeForgotPanelButton.onClick.AddListener(CloseForgotPasswordPanel);
        AuthManager.Instance.OnPasswordResetResult += HandlePasswordResetResult;
        AuthManager.Instance.OnDeviceWarning += ShowDeviceWarning;

        // Listen to the AuthManager events to know when to change screens
        if (AuthManager.Instance != null)
        {
            AuthManager.Instance.OnLoginSuccess += HandleLoginSuccess;
            AuthManager.Instance.OnLoginFailed += HandleLoginError;
        }
    }

    void OnLoginClicked()
    {
        string email = emailInput.text;
        string pass = passwordInput.text;
        AuthManager.Instance.LoginEmail(email, pass);
        UpdateStatus("Logging in...");
    }

    void OnRegisterClicked()
    {
        string email = emailInput.text;
        string pass = passwordInput.text;
        AuthManager.Instance.RegisterEmail(email, pass);
        UpdateStatus("Registering...");
    }

    void OnGuestClicked()
    {
        AuthManager.Instance.LoginAnonymously();
        UpdateStatus("Logging in as Guest...");
    }

    void OnForgotPasswordClicked()
    {
        string email = emailInput.text;
        AuthManager.Instance.ResetPassword(email);
    }

    void OpenForgotPasswordPanel()
    {
        forgotPasswordPanel.SetActive(true);
        forgotStatusText.text = "";
        forgotEmailInput.text = "";
    }

    void CloseForgotPasswordPanel()
    {
        forgotPasswordPanel.SetActive(false);
    }

    void OnSendResetClicked()
    {
        string email = forgotEmailInput.text;

        if (string.IsNullOrEmpty(email))
        {
            forgotStatusText.text = "Please enter your email.";
            return;
        }
        forgotStatusText.text = "Sending reset email...";
        AuthManager.Instance.ResetPassword(email);
    }

    void HandlePasswordResetResult(string message)
    {
        if (!forgotPasswordPanel.activeSelf) return;
        forgotStatusText.text = message;
        // Auto-close only on success
        if (message.ToLower().Contains("sent"))
        {
            StartCoroutine(AutoCloseForgotPanel());
        }
    }

    void OnForgotEmailChanged(string value)
    {
        sendResetButton.interactable = !string.IsNullOrEmpty(value);
    }

    void HandleLoginSuccess(string message)
    {
        if (forgotPasswordPanel.activeSelf)
        {
            forgotStatusText.text = message;
            return;
        }
        UpdateStatus(message);
        gameObject.SetActive(false);
    }

    void HandleLoginError(string error)
    {
        if (forgotPasswordPanel.activeSelf)
        {
            forgotStatusText.text = error;
            return;
        }
        UpdateStatus("" + error);
    }

    void UpdateStatus(string msg)
    {
        if (statusText != null) statusText.text = msg;
        Debug.Log(msg);
    }

    void ShowDeviceWarning(string message)
    {
        statusText.text = message;
        statusText.color = Color.yellow;
    }

    IEnumerator AutoCloseForgotPanel()
    {
        yield return new WaitForSeconds(2f);
        CloseForgotPasswordPanel();
    }
}
