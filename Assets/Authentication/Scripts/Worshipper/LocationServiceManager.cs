using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LocationServiceManager : MonoBehaviour
{
    public static LocationServiceManager Instance;

    [Header("UI Elements")]
    [SerializeField] private GameObject gpsWarningBanner; // الشريط الأحمر (location)
    [SerializeField] private TMP_Text gpsWarningText;     // النص داخل الشريط
    [SerializeField] private Button bannerButton;         // زر الشريط

    internal const double FallbackLatitude = 24.7136;
    internal const double FallbackLongitude = 46.6753;

    [Header("Default Fallback Coordinates")]
    [SerializeField] private double defaultLatitude = FallbackLatitude;
    [SerializeField] private double defaultLongitude = FallbackLongitude;

    internal double DefaultLatitude => defaultLatitude;
    internal double DefaultLongitude => defaultLongitude;
    public double CurrentLatitude => GPSLocationService.Instance != null ? GPSLocationService.Instance.CurrentLatitude : 0;
    public double CurrentLongitude => GPSLocationService.Instance != null ? GPSLocationService.Instance.CurrentLongitude : 0;
    public bool IsGpsActive => GPSLocationService.Instance != null && GPSLocationService.Instance.HasLocationData;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void OnEnable()
    {
        GPSLocationService.StateChanged += RefreshBanner;
        RefreshBanner();
    }

    private void OnDisable()
    {
        GPSLocationService.StateChanged -= RefreshBanner;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        SetupBannerUI();
        RefreshBanner();
    }

    private void SetupBannerUI()
    {
        if (gpsWarningBanner != null)
        {
            if (bannerButton == null)
            {
                bannerButton = gpsWarningBanner.GetComponent<Button>();
                if (bannerButton == null) bannerButton = gpsWarningBanner.AddComponent<Button>();
            }

            bannerButton.onClick.RemoveAllListeners();
            bannerButton.onClick.AddListener(OpenLocationSettings);
        }

        if (gpsWarningText != null)
        {
            gpsWarningText.color = Color.white;
            string message = "لعرض النتائج والمساجد القريبة بدقة، يرجى تفعيل الموقع ❮";

            if (gpsWarningText.GetType().Name.Contains("RTL"))
            {
                gpsWarningText.text = message;
            }
            else
            {
                gpsWarningText.text = ArabicSupport.Fix(message, false, false);
            }
        }
    }

    private void RefreshBanner()
    {
        if (gpsWarningBanner != null)
        {
            var gps = GPSLocationService.Instance;
            gpsWarningBanner.SetActive(gps == null || !gps.CanUseLocation);
        }
    }

    public void OpenLocationSettings()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            var gps = GPSLocationService.Instance;
            bool needsPermission = gps == null || !gps.HasRequiredPermission;
            string action = needsPermission
                ? "android.settings.APPLICATION_DETAILS_SETTINGS"
                : "android.settings.LOCATION_SOURCE_SETTINGS";

            using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var intent = new AndroidJavaObject("android.content.Intent", action))
            {
                if (needsPermission)
                {
                    using (var uriClass = new AndroidJavaClass("android.net.Uri"))
                    using (var uri = uriClass.CallStatic<AndroidJavaObject>("parse", "package:" + Application.identifier))
                    using (var configuredIntent = intent.Call<AndroidJavaObject>("setData", uri))
                    {
                        activity.Call("startActivity", configuredIntent);
                    }
                }
                else
                {
                    activity.Call("startActivity", intent);
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogError("[LocationService] Could not open settings: " + ex.Message);
        }
#elif UNITY_IOS && !UNITY_EDITOR
        Application.OpenURL("app-settings:");
#else
        Debug.Log("[LocationService] Location settings are available on the device.");
#endif
    }
}
