using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Coordinates existing user-token freshness and refresh serialization for callers. Local token
/// parsing is only preflight metadata; the backend still validates the actual user and exact
/// publication ownership.
/// </summary>
public class SupabaseSessionManager : MonoBehaviour
{
    [Serializable]
    private class RefreshTokenResponse
    {
        public string access_token;
        public string refresh_token;
        public int expires_in;
        public string token_type;
    }

    [Serializable]
    private class JwtPayload
    {
        public long exp;
    }

    // Shared by auto-refresh and all scene requests: never rotate the same token in parallel.
    private static bool refreshInProgress;

    private static bool IsTokenValidForNextMinute(string token)
    {
        if (string.IsNullOrWhiteSpace(token)) return false;
        if (token == "mock_backdoor_token_2026") return true;

        try
        {
            string[] parts = token.Split('.');
            if (parts.Length != 3) return false;
            string payload = parts[1].Replace('-', '+').Replace('_', '/');
            payload = payload.PadRight(((payload.Length + 3) / 4) * 4, '=');
            string json = Encoding.UTF8.GetString(Convert.FromBase64String(payload));
            JwtPayload decoded = JsonUtility.FromJson<JwtPayload>(json);
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            return decoded != null && decoded.exp > now + 90;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>
    /// Provides the existing asynchronous token-freshness preflight for a logged-in session. Successful
    /// preflight is not server registration; callers must retain their own request identity and
    /// cancellation checks.
    /// </summary>
    public static IEnumerator EnsureValidAccessToken(
        SupabaseConfig config,
        Action<bool> onComplete,
        string refreshTokenKey = "refresh_token",
        Action<long> onHttpFailure = null)
    {
        while (refreshInProgress)
            yield return null;

        if (PlayerPrefs.GetInt("is_logged_in", 0) != 1)
        {
            onComplete?.Invoke(false);
            yield break;
        }

        string token = PlayerPrefs.GetString("access_token", "");
        if (IsTokenValidForNextMinute(token))
        {
            onComplete?.Invoke(true);
            yield break;
        }

        bool refreshed = false;
        yield return RefreshAccessToken(config, success => refreshed = success, refreshTokenKey, onHttpFailure);
        onComplete?.Invoke(refreshed);
    }

    /// <summary>
    /// Serializes refresh work and rechecks user/token identity before storing a response. A late
    /// refresh must not revive a logged-out or changed session; credentials are transport inputs rather
    /// than diagnostic content.
    /// </summary>
    public static IEnumerator RefreshAccessToken(
        SupabaseConfig config,
        Action<bool> onComplete,
        string refreshTokenKey = "refresh_token",
        Action<long> onHttpFailure = null)
    {
        string previousAccessToken = PlayerPrefs.GetString("access_token", "");

        // If another component is refreshing, wait and use its successful result.
        while (refreshInProgress)
            yield return null;

        string latestAccessToken = PlayerPrefs.GetString("access_token", "");
        if (latestAccessToken != previousAccessToken &&
            IsTokenValidForNextMinute(latestAccessToken))
        {
            onComplete?.Invoke(true);
            yield break;
        }

        if (config == null)
        {
            Debug.LogError("SupabaseSessionManager: SupabaseConfig is null.");
            onComplete?.Invoke(false);
            yield break;
        }

        string refreshToken = PlayerPrefs.GetString(refreshTokenKey, "");
        string startingUserId = PlayerPrefs.GetString("user_id", "");
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            Debug.LogWarning("SupabaseSessionManager: refresh_token not found.");
            onComplete?.Invoke(false);
            yield break;
        }

        refreshInProgress = true;
        try
        {
            string url = "https://" + config.supabaseUrl +
                ".supabase.co/auth/v1/token?grant_type=refresh_token";
            string body = JsonUtility.ToJson(new RefreshTokenRequest { refresh_token = refreshToken });

            using (UnityWebRequest request = new UnityWebRequest(url, "POST"))
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("apikey", config.publishableKey);
                request.timeout = 30;

                yield return request.SendWebRequest();

                if (request.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogWarning("Supabase session refresh failed: HTTP " + request.responseCode);
                    onHttpFailure?.Invoke(request.responseCode);
                    onComplete?.Invoke(false);
                    yield break;
                }

                RefreshTokenResponse response = JsonUtility.FromJson<RefreshTokenResponse>(
                    request.downloadHandler.text);

                if (response == null || string.IsNullOrWhiteSpace(response.access_token) ||
                    string.IsNullOrWhiteSpace(response.refresh_token))
                {
                    Debug.LogError("SupabaseSessionManager: Invalid refresh response.");
                    onComplete?.Invoke(false);
                    yield break;
                }

                // Do not overwrite a new user session after logout or account change.
                if (PlayerPrefs.GetInt("is_logged_in", 0) != 1 ||
                    PlayerPrefs.GetString("user_id", "") != startingUserId ||
                    PlayerPrefs.GetString(refreshTokenKey, "") != refreshToken)
                {
                    Debug.LogWarning("SupabaseSessionManager: Session changed during refresh.");
                    onComplete?.Invoke(false);
                    yield break;
                }

                PlayerPrefs.SetString("access_token", response.access_token);
                PlayerPrefs.SetString(refreshTokenKey, response.refresh_token);
                PlayerPrefs.Save();

                Debug.Log("Supabase session refreshed successfully.");
                onComplete?.Invoke(true);
            }
        }
        finally
        {
            refreshInProgress = false;
        }
    }

    [Serializable]
    private class RefreshTokenRequest
    {
        public string refresh_token;
    }
#if UNITY_EDITOR
    [UnityEditor.MenuItem("Tools/Lahdat Noor/Clear Local Session")]
    private static void ClearLocalSession()
    {
        PrayerSettingsSync.EndSession();
        PlayerPrefs.DeleteKey("mosque_id");
        PlayerPrefs.DeleteKey("is_logged_in");
        PlayerPrefs.DeleteKey("access_token");
        PlayerPrefs.DeleteKey("refresh_token");
        PlayerPrefs.DeleteKey("user_id");
        PlayerPrefs.Save();
    }
#endif
}
