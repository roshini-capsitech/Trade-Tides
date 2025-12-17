using Firebase;
using Firebase.Auth;
using Firebase.Database;
using Firebase.Extensions;
using System;
using UnityEngine;

public class AuthManager : MonoBehaviour
{
    public static AuthManager Instance;

    private FirebaseAuth _auth;
    private DatabaseReference _dbReference;
    private FirebaseUser _user;

    public event Action<string> OnLoginSuccess;
    public event Action<string> OnLoginFailed;
    public event Action<string> OnPasswordResetResult;
    public event Action<string> OnDeviceWarning;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
        {
            if (task.Result == DependencyStatus.Available)
            {
                InitializeFirebase();
            }
            else
            {
                Debug.LogError("Firebase dependency error: " + task.Result);
            }
        });
    }

    void InitializeFirebase()
    {
        _auth = FirebaseAuth.DefaultInstance;
        _dbReference = FirebaseDatabase.DefaultInstance.RootReference;
        _auth.StateChanged += AuthStateChanged;
        Debug.Log("Firebase Initialized");
    }

    void AuthStateChanged(object sender, EventArgs eventArgs)
    {
        if (_auth.CurrentUser != _user)
        {
            _user = _auth.CurrentUser;
            if (_user != null)
                Debug.Log("User logged in: " + _user.UserId);
        }
    }

    // Login and Registration
    public void LoginEmail(string email, string password)
    {
        _auth.SignInWithEmailAndPasswordAsync(email, password)
            .ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted || task.IsCanceled)
                {
                    OnLoginFailed?.Invoke("Login failed.");
                    return;
                }
                StartCoroutine(CheckAndCreateProfile(task.Result.User.UserId, "Trader"));
            });
    }

    public void RegisterEmail(string email, string password)
    {
        _auth.CreateUserWithEmailAndPasswordAsync(email, password)
            .ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted || task.IsCanceled)
                {
                    OnLoginFailed?.Invoke("Registration failed.");
                    return;
                }
                StartCoroutine(CheckAndCreateProfile(
                    task.Result.User.UserId,
                    "Trader_" + UnityEngine.Random.Range(1000, 9999)));
            });
    }

    public void LoginAnonymously()
    {
        _auth.SignInAnonymouslyAsync()
            .ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted || task.IsCanceled)
                {
                    OnLoginFailed?.Invoke("Guest login failed.");
                    return;
                }
                StartCoroutine(CheckAndCreateProfile(
                    task.Result.User.UserId,
                    "Guest_" + task.Result.User.UserId.Substring(0, 4)));
            });
    }

    // Password Reset
    public void ResetPassword(string email)
    {
        if (string.IsNullOrEmpty(email))
        {
            OnPasswordResetResult?.Invoke("Enter a valid email.");
            return;
        }
        _auth.SendPasswordResetEmailAsync(email)
            .ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted || task.IsCanceled)
                {
                    OnPasswordResetResult?.Invoke("Failed to send reset email.");
                    return;
                }
                OnPasswordResetResult?.Invoke("Password reset email sent. Check inbox.");
            });
    }

    // Logout 
    public void Logout()
    {
        _auth.SignOut();
        OnLoginFailed?.Invoke("User logged out.");
    }

    // Profile and Device Logic
    private System.Collections.IEnumerator CheckAndCreateProfile(string userId, string defaultName)
    {
        var task = _dbReference.Child("users").Child(userId).GetValueAsync();
        yield return new WaitUntil(() => task.IsCompleted);

        if (task.Exception != null)
        {
            OnLoginFailed?.Invoke("Database error.");
            yield break;
        }

        DataSnapshot snapshot = task.Result;
        string currentDeviceId = GetOrCreateLocalDeviceId();

        // New User
        if (!snapshot.Exists)
        {
            UserData newUser = new UserData(defaultName);
            newUser.deviceId = currentDeviceId;

            string json = JsonUtility.ToJson(newUser);
            var setTask = _dbReference.Child("users").Child(userId)
                .SetRawJsonValueAsync(json);

            yield return new WaitUntil(() => setTask.IsCompleted);

            OnLoginSuccess?.Invoke(userId);
            yield break;
        }

        // Existing User and Device Check
        string savedDeviceId = snapshot.Child("deviceId").Exists
            ? snapshot.Child("deviceId").Value.ToString()
            : "";

        if (!string.IsNullOrEmpty(savedDeviceId) && savedDeviceId != currentDeviceId)
        {
            OnDeviceWarning?.Invoke(" Account accessed from another device.");
        }

        // Always Updatae Device ID
        _dbReference.Child("users").Child(userId)
            .Child("deviceId")
            .SetValueAsync(currentDeviceId);

        OnLoginSuccess?.Invoke(userId);
        Debug.Log("Saved Device ID: " + savedDeviceId);
        Debug.Log("Current Device ID: " + currentDeviceId);
    }
    string GetOrCreateLocalDeviceId()
    {
        if (!PlayerPrefs.HasKey("LOCAL_DEVICE_ID"))
        {
            string newId = Guid.NewGuid().ToString();
            PlayerPrefs.SetString("LOCAL_DEVICE_ID", newId);
            PlayerPrefs.Save();
        }

        return PlayerPrefs.GetString("LOCAL_DEVICE_ID");
    }
}