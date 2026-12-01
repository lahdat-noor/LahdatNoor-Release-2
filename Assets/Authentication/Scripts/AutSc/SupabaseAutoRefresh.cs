
using System;
using System.Collections;
using System.Text;
using UnityEngine;

public class SupabaseAutoRefresh : MonoBehaviour
{
    private static SupabaseAutoRefresh instance;
    private SupabaseConfig config;

    private bool isRefreshing = false;
    private float nextCheck = 0f;

    [Serializable]
    private class JwtPayload
    {
        public long exp;
    }

    public static void Initialize(SupabaseConfig config)
    {
        if (config == null)
        {
            Debug.LogWarning("[AutoRefresh] Config missing");
            return;
        }

        if (instance == null)
        {
            GameObject obj = new GameObject("SupabaseAutoRefresh");
            instance = obj.AddComponent<SupabaseAutoRefresh>();
            DontDestroyOnLoad(obj);
        }

        instance.config = config;
    }

    private void Update()
    {
        if (Time.unscaledTime < nextCheck)
            return;

        nextCheck = Time.unscaledTime + 10f;
        CheckToken();
    }

    private void OnApplicationPause(bool paused)
    {
        if (!paused)
            nextCheck = 0f;
    }

    private void CheckToken()
    {
        if (isRefreshing || config == null)
            return;

        if (PlayerPrefs.GetInt("is_logged_in", 0) != 1)
            return;

        string token = PlayerPrefs.GetString("access_token", "");

        if (string.IsNullOrEmpty(token) ||
            token == "mock_backdoor_token_2026")
            return;

        long expiry = GetTokenExpiry(token);

        // Refresh only when the token is close to expiry.
        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        if (expiry > now + 300)
            return;

        string role = PlayerPrefs.GetString("role", "");

        string refreshKey = role == "Admin"
            ? "admin_refresh_token"
            : "refresh_token";

        if (string.IsNullOrEmpty(
            PlayerPrefs.GetString(refreshKey, "")))
            return;

        StartCoroutine(RefreshSession(refreshKey));
    }

    private IEnumerator RefreshSession(string refreshKey)
    {
        isRefreshing = true;
        bool success = false;

        yield return SupabaseSessionManager.RefreshAccessToken(
            config,
            result => success = result,
            refreshKey
        );

        if (success)
            Debug.Log("[AutoRefresh] Token refreshed");
        else
            Debug.LogWarning("[AutoRefresh] Refresh failed");

        isRefreshing = false;
    }

    private long GetTokenExpiry(string token)
    {
        try
        {
            string[] parts = token.Split('.');

            if (parts.Length < 2)
                return long.MaxValue;

            string payload = parts[1]
                .Replace('-', '+')
                .Replace('_', '/');

            payload = payload.PadRight(
                (payload.Length + 3) / 4 * 4, '=');

            string json = Encoding.UTF8.GetString(
                Convert.FromBase64String(payload));

            JwtPayload data =
                JsonUtility.FromJson<JwtPayload>(json);

            return data != null ? data.exp : long.MaxValue;
        }
        catch (Exception e)
        {
            Debug.LogWarning(
                "[AutoRefresh] Cannot read expiry: " + e.Message);
            return long.MaxValue;
        }
    }
}
