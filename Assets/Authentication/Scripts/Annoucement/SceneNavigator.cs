using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class SceneNavigator : MonoBehaviour
{
    [Header("ImamScene")]
    [SerializeField] private string homeSceneName = "ImamScene";

    private bool navigationInProgress;

    public void GoToHomeScene()
    {
        if (navigationInProgress) return;
        navigationInProgress = true;
        StartCoroutine(GoHomeAfterBroadcastStop());
    }

    /// <summary>Navigates only after verified broadcast shutdown; failed cleanup retains the current scene.</summary>
    private IEnumerator GoHomeAfterBroadcastStop()
    {
        if (!string.IsNullOrEmpty(homeSceneName))
        {
            ImamBroadcastSessionManager broadcast = FindFirstObjectByType<ImamBroadcastSessionManager>();
            if (broadcast != null) yield return broadcast.StopBroadcastAndWait();
            // Keep the original owner credentials available for an unresolved cleanup retry.
            if (broadcast != null && !broadcast.IsBroadcastShutdownComplete)
            {
                navigationInProgress = false;
                yield break;
            }
            // 💡 استخدام شاشة التحميل التابعة لـ GlobalUIManager عند الانتقال بين المشاهد
            if (GlobalUIManager.Instance != null)
            {
                GlobalUIManager.Instance.LoadSceneWithLoading(homeSceneName, "جاري العودة للرئيسية...");
            }
            else
            {
                SceneManager.LoadScene(homeSceneName);
            }
        }
        else
        {
            navigationInProgress = false;
            Debug.LogError("SceneNavigator: اسم السين فارغ! فضلاً اكتبيه في الـ Inspector.");
        }
    }
}