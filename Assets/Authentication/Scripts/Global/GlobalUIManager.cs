using UnityEngine;
using RTLTMPro;
using UnityEngine.SceneManagement;

public class GlobalUIManager : MonoBehaviour
{
    public static GlobalUIManager Instance;

    [Header("Panels")]
    public GameObject loadingPanel;
    public GameObject noInternetPanel;

    [Header("UI Elements")]
    public RectTransform mosqueImage;
    public RTLTextMeshPro loadingText;
    public RTLTextMeshPro noInternetText;

    [Header("Pulse Animation")]
    public float pulseSpeed = 2f;
    public float pulseAmount = 0.08f;

    private Vector3 originalScale;
    private bool isLoading = false;
    private MonoBehaviour loadingOwner;
    private int warningVersion;

    public void AcquireLoading(MonoBehaviour owner)
    {
        loadingOwner = owner;
    }

    public bool TryAcquireIdleLoading(MonoBehaviour owner)
    {
        if (isLoading || !ReferenceEquals(loadingOwner, null))
            return false;

        AcquireLoading(owner);
        return true;
    }

    public void ReleaseLoading(MonoBehaviour owner)
    {
        if (!ReferenceEquals(loadingOwner, owner))
            return;

        loadingOwner = null;
        HideLoading();
    }
    private bool isInternetLost = false; // متغير لتتبع حالة الإنترنت

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Start()
    {
        if (mosqueImage != null)
        {
            originalScale = mosqueImage.localScale;

            if (originalScale == Vector3.zero)
                originalScale = Vector3.one;

            mosqueImage.localScale = originalScale;
        }

        HideLoading();
        HideNoInternet();
    }

    private void Update()
    {
        AnimateMosqueImage();
        CheckInternetConnection();
    }

  private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
{
    StartCoroutine(HideLoadingNextFrame());
}


    private System.Collections.IEnumerator HideLoadingNextFrame()
    {
        yield return null;

        // Do not hide loading while the Prayer Plan is
        // still waiting for Supabase data.
        PrayerPlanUI plan = FindFirstObjectByType<PrayerPlanUI>();

        if (plan != null && plan.isActiveAndEnabled)
            yield break;
        if (!ReferenceEquals(loadingOwner, null))
            yield break;
        HideLoading();
    }


    void AnimateMosqueImage()
    {
        if (!isLoading || mosqueImage == null)
            return;

        float scale = 1f +
            Mathf.Sin(Time.unscaledTime * pulseSpeed) * pulseAmount;

        mosqueImage.localScale = originalScale * scale;
    }

    void CheckInternetConnection()
    {
        // فحص حالة الاتصال
        bool currentlyNoInternet = Application.internetReachability == NetworkReachability.NotReachable;

        if (currentlyNoInternet)
        {
            // إذا انقطع النت الآن "ولم نكن" قد سجلنا انقطاعه سابقاً
            if (!isInternetLost)
            {
                isInternetLost = true; // سجلنا الانقطاع
                HideLoading();
                ShowNoInternet("لا يوجد اتصال بالإنترنت");
            }
        }
        else
        {
            // إذا عاد النت الآن "وكنا" قد سجلنا أنه مقطوع سابقاً
            if (isInternetLost)
            {
                isInternetLost = false; // سجلنا العودة
                HideNoInternet();
            }
        }
    }

    public void ShowLoading(string message = "يرجى الانتظار قليلاً...")
    {
        isLoading = true;
        Debug.Log(
    $"[Loading] Panel: {loadingPanel?.activeInHierarchy}, " +
    $"Mosque: {mosqueImage?.gameObject.activeInHierarchy}, " +
    $"Scale: {mosqueImage?.localScale}"
);
        if (loadingPanel != null)
        {
            loadingPanel.SetActive(true);
            loadingPanel.transform.SetAsLastSibling();
        }

        if (mosqueImage != null)
        {
            mosqueImage.gameObject.SetActive(true);
            mosqueImage.localScale = originalScale;
        }
        if (loadingText != null)
        {
            loadingText.gameObject.SetActive(true);
            loadingText.text = message;
        }

        Canvas.ForceUpdateCanvases();
    }

    public void HideLoading()
    {
        if (!ReferenceEquals(loadingOwner, null))
            return;

        isLoading = false;

        if (loadingPanel != null)
            loadingPanel.SetActive(false);

        if (mosqueImage != null)
            mosqueImage.localScale = originalScale;
    }

    public void ShowNoInternet(string message = "لا يوجد اتصال بالإنترنت")
    {
        warningVersion++;
        Debug.Log("NO INTERNET PANEL SHOULD SHOW");
        // --- إضافة: السطر المسؤول عن إظهار النص على النظارة ---

        if (noInternetPanel != null)
        {
            noInternetPanel.SetActive(true);
            noInternetPanel.transform.SetAsLastSibling();
        }
        else
        {
            Debug.LogError("noInternetPanel is NOT assigned");
        }

        if (noInternetText != null)
        {
            noInternetText.gameObject.SetActive(true);
            noInternetText.text = message;
        }
        else
        {
            Debug.LogError("noInternetText is NOT assigned");
        }
    }

    public void HideNoInternet()
    {
        warningVersion++;
        // --- إضافة: مسح التنبيه من النظارة عند عودة الإنترنت ---
        if (noInternetPanel != null)

            noInternetPanel.SetActive(false);
    }

    /// <summary>
    /// Reuses the existing warning panel for a bounded operation failure. It must uncover the current
    /// controls for retry, without dismissing a newer warning or an actual Internet-loss notification.
    /// </summary>
    public void ShowTransientWarning(string message)
    {
        ShowNoInternet(message);
        StartCoroutine(HideTransientWarning(warningVersion));
    }

    private System.Collections.IEnumerator HideTransientWarning(int version)
    {
        yield return new WaitForSecondsRealtime(6f);
        if (version == warningVersion && !isInternetLost) HideNoInternet();
    }
    public void LoadSceneWithLoading(string sceneName, string message )
{   if(message == null)
      message = "جاري تحميل الصفحة...";

       ShowLoading(message);
    SceneManager.LoadScene(sceneName);
}
}
