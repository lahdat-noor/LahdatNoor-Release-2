using System;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

public class GPSLocationService : MonoBehaviour
{
    public static GPSLocationService Instance { get; private set; }

    internal static event Action StateChanged;

    public double CurrentLatitude { get; private set; }
    public double CurrentLongitude { get; private set; }
    public bool HasLocationData { get; private set; }
    internal bool HasRequiredPermission { get; private set; }
    internal bool IsLocationEnabled { get; private set; }
    internal bool CanUseLocation => HasRequiredPermission && IsLocationEnabled;

    private const double MaxFixAgeSeconds = 120;
    private bool paused;
    private bool started;
    private bool tracking;
    private float nextCheck;
#if !UNITY_EDITOR
    private float nextStart;
    private double acquisitionStartedAt;
#endif

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        started = true;
        RefreshLocation();

#if UNITY_ANDROID && !UNITY_EDITOR
        if (!HasRequiredPermission)
        {
            var callbacks = new PermissionCallbacks();
            callbacks.PermissionGranted += OnPermissionResult;
            callbacks.PermissionDenied += OnPermissionResult;
            Permission.RequestUserPermissions(
                new[] { Permission.CoarseLocation, Permission.FineLocation }, callbacks);
        }
#endif
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private void OnPermissionResult(string permission)
    {
        if (this != null && !paused) RefreshLocation();
    }
#endif

    private void Update()
    {
        if (!paused && Time.realtimeSinceStartup >= nextCheck)
            RefreshLocation();
    }

    private void OnApplicationFocus(bool focused)
    {
        if (focused && started && !paused) RefreshLocation();
    }

    private void OnApplicationPause(bool isPaused)
    {
        paused = isPaused;
        if (!started) return;

        if (!paused)
        {
#if !UNITY_EDITOR
            nextStart = 0;
#endif
            RefreshLocation();
            return;
        }

        bool hadFix = HasLocationData;
        StopTracking();
        SetFix(false);
        if (hadFix) StateChanged?.Invoke();
    }

    private void RefreshLocation()
    {
        nextCheck = Time.realtimeSinceStartup + 0.5f;
        bool hadPermission = HasRequiredPermission;
        bool wasEnabled = IsLocationEnabled;
        bool hadFix = HasLocationData;
        double previousLatitude = CurrentLatitude;
        double previousLongitude = CurrentLongitude;

#if UNITY_EDITOR
        HasRequiredPermission = true;
        IsLocationEnabled = true;
#else
#if UNITY_ANDROID
        HasRequiredPermission = Permission.HasUserAuthorizedPermission(Permission.FineLocation);
        IsLocationEnabled = IsAndroidLocationEnabled();
#else
        HasRequiredPermission = Input.location.isEnabledByUser;
        IsLocationEnabled = Input.location.isEnabledByUser;
#endif

        if (hadPermission != HasRequiredPermission || wasEnabled != IsLocationEnabled)
            nextStart = 0;

        if (!CanUseLocation)
        {
            StopTracking();
            SetFix(false);
        }
        else
        {
            double now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000d;
            LocationServiceStatus status = Input.location.status;
            if (tracking && (status == LocationServiceStatus.Failed ||
                             (status == LocationServiceStatus.Stopped && now - acquisitionStartedAt >= 2d)))
            {
                StopTracking();
                nextStart = Time.realtimeSinceStartup + 5f;
            }

            if (!tracking && Time.realtimeSinceStartup >= nextStart)
            {
                acquisitionStartedAt = now;
                Input.location.Start(10f, 0f);
                tracking = true;
            }

            SetFix(false);
            if (tracking && Input.location.status == LocationServiceStatus.Running)
            {
                LocationInfo fix = Input.location.lastData;
                // The provider may initially return a cached fix from before acquisition started.
                if (fix.timestamp >= acquisitionStartedAt && now - fix.timestamp <= MaxFixAgeSeconds &&
                    fix.timestamp <= now + 1d &&
                    Math.Abs(fix.latitude) <= 90 && Math.Abs(fix.longitude) <= 180)
                {
                    SetFix(true, fix.latitude, fix.longitude);
                }
            }
        }
#endif

        if (hadPermission != HasRequiredPermission || wasEnabled != IsLocationEnabled ||
            hadFix != HasLocationData || previousLatitude != CurrentLatitude || previousLongitude != CurrentLongitude)
        {
            StateChanged?.Invoke();
        }
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private static bool IsAndroidLocationEnabled()
    {
        using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
        using (var manager = activity.Call<AndroidJavaObject>("getSystemService", "location"))
        using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
        {
            return version.GetStatic<int>("SDK_INT") >= 28
                ? manager.Call<bool>("isLocationEnabled")
                : manager.Call<bool>("isProviderEnabled", "gps") ||
                  manager.Call<bool>("isProviderEnabled", "network");
        }
    }
#endif

    private void SetFix(bool available, double latitude = 0, double longitude = 0)
    {
        HasLocationData = available;
        CurrentLatitude = latitude;
        CurrentLongitude = longitude;
    }

    private void StopTracking()
    {
        if (!tracking) return;
        Input.location.Stop();
        tracking = false;
    }

    private void OnDestroy()
    {
        if (Instance != this) return;
        StopTracking();
        Instance = null;
    }
}
