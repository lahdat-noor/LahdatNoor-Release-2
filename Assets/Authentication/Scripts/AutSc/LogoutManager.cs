using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

/// <summary>
/// Coordinates the existing logout UI with bounded active-broadcast shutdown before clearing
/// session state. Publication teardown must retain its authenticated identity until the stop
/// sequence has been verified. Failed attempts retain the session and allow logout to be retried.
/// </summary>
public class LogoutManager : MonoBehaviour
{
    private bool logoutInProgress;

    public void Logout()
    {
        if (logoutInProgress) return;
        logoutInProgress = true;
        StartCoroutine(LogoutAfterBroadcastStop());
    }

    /// <summary>
    /// Waits for the broadcast manager stop boundary before continuing logout/session cleanup. The wait
    /// is bounded; unconfirmed shutdown cancels logout without clearing credentials. Final Worshipper
    /// delivery is not acknowledged by this boundary.
    /// </summary>
    private IEnumerator LogoutAfterBroadcastStop()
    {
        Debug.Log("Logout clicked");

        ImamBroadcastSessionManager broadcast = FindFirstObjectByType<ImamBroadcastSessionManager>();
        if (broadcast != null) yield return broadcast.StopBroadcastAndWait();
        // Keep the original owner credentials available for an unresolved cleanup retry.
        if (broadcast != null && !broadcast.IsBroadcastShutdownComplete)
        {
            logoutInProgress = false;
            yield break;
        }

        PrayerSettingsSync.EndSession();
        PlayerPrefs.DeleteKey("mosque_id");
        PlayerPrefs.SetInt("just_logged_out", 1);
        PlayerPrefs.SetInt("is_logged_in", 0);
        PlayerPrefs.DeleteKey("access_token");
        PlayerPrefs.DeleteKey("role");
        PlayerPrefs.DeleteKey("user_id");
        PlayerPrefs.DeleteKey("full_name");
        PlayerPrefs.DeleteKey("gender");
        PlayerPrefs.DeleteKey("year_of_birth");
        PlayerPrefs.DeleteKey("email");
        PlayerPrefs.Save();

        SceneManager.LoadScene("AuthScene");
    }
}