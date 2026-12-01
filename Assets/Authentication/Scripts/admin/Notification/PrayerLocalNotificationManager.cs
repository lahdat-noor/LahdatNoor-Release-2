using System;
using System.Collections;
using UnityEngine;
using Unity.Notifications.Android;

public class PrayerLocalNotificationManager : MonoBehaviour
{
    private const string PrayerChannelId =
        "lahdat_noor_prayer_reminders";

    private const string OwnerKey = "PrayerSettings:notification-owner";
    private static readonly string[] PrayerKeys = { "Fajr", "Dhuhr", "Asr", "Maghrib", "Isha" };
    private static string NotificationKey(string owner, string prayer) =>
        "PrayerSettings:notification:" + owner + ":" + prayer;

    private static string LastDailyRefreshKey =>
        "PrayerSettings:notification-date:" + PrayerSettingsSync.CurrentUser;

    private static string RefreshContext =>
        PrayerTimesManager.Instance != null ? PrayerTimesManager.Instance.PrayerCacheContext() : "";

    public static PrayerLocalNotificationManager Instance;

    public static void CancelLegacyNotifications()
    {
        foreach (string prayer in PrayerKeys)
            CancelNotification("Notification_" + prayer);
        PlayerPrefs.Save();
    }

    public static void PrepareAccountNotifications(string user, bool worshipper)
    {
        CancelLegacyNotifications();

        if (PlayerPrefs.GetString(OwnerKey, "") != user || !worshipper)
            ClearPreviousAccountNotifications();

        if (worshipper) PlayerPrefs.SetString(OwnerKey, user);
        PlayerPrefs.Save();
    }

    public static void ClearPreviousAccountNotifications()
    {
        string owner = PlayerPrefs.GetString(OwnerKey, "");
        foreach (string prayer in PrayerKeys)
        {
            CancelNotification("Notification_" + prayer);
            if (owner.Length > 0) CancelNotification(NotificationKey(owner, prayer));
        }
        PlayerPrefs.DeleteKey(OwnerKey);
        PlayerPrefs.Save();
    }

    private static void CancelNotification(string key)
    {
        if (!PlayerPrefs.HasKey(key)) return;
#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidNotificationCenter.CancelScheduledNotification(PlayerPrefs.GetInt(key));
#endif
        PlayerPrefs.DeleteKey(key);
    }

    private void OnEnable() => PrayerSettingsSync.Changed += OnSettingsChanged;
    private void OnDisable() => PrayerSettingsSync.Changed -= OnSettingsChanged;

    private PrayerSettingsSync.Values scheduledSettings;
    private void OnSettingsChanged()
    {
        if (PrayerSettingsSync.ReminderState == PrayerSettingsSync.State.Loading) return;
        var settings = PrayerSettingsSync.Reminders;
        if (ReferenceEquals(scheduledSettings, settings)) return;
        if (settings?.enabled != true) scheduledSettings = settings;
        ScheduleAllPrayerReminders();
    }

    private bool dailyRefreshInProgress = false;

    public void OnPrayerTimesReady()
    {
        if (PrayerSettingsSync.ReminderState != PrayerSettingsSync.State.Loading &&
            PrayerSettingsSync.Reminders?.enabled == true &&
            (!ReferenceEquals(scheduledSettings, PrayerSettingsSync.Reminders) ||
             PlayerPrefs.GetString(LastDailyRefreshKey, "") != RefreshContext))
            ScheduleAllPrayerReminders();
    }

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
        }
    }

    private void Start()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
    bool initialized =
        AndroidNotificationCenter.Initialize();

    Debug.Log(
        "Prayer Notification Initialize = " +
        initialized
    );
#endif

        RegisterNotificationChannels();

        StartCoroutine(
            ScheduleWhenPrayerTimesAreReady()
        );

        StartCoroutine(
            DailyRefreshChecker()
        );
        

    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus)
        {
            CheckForNewDayAndRefresh();
        }
    }

    // =========================================================
    // Notification Channel
    // =========================================================

    private void RegisterNotificationChannels()
    {
        var prayerChannel =
            new AndroidNotificationChannel()
            {
                Id = PrayerChannelId,
                Name = "Prayer Reminders",
                Importance = Importance.High,
                Description =
                    "Reminders before prayer times"
            };

        AndroidNotificationCenter
            .RegisterNotificationChannel(
                prayerChannel
            );

#if UNITY_ANDROID && !UNITY_EDITOR
        var channel =
            AndroidNotificationCenter
                .GetNotificationChannel(
                    PrayerChannelId
                );

        Debug.Log(
            "Prayer Channel | ID = " +
            channel.Id +
            " | Name = " +
            channel.Name +
            " | Enabled = " +
            channel.Enabled +
            " | Importance = " +
            channel.Importance
        );
#endif
    }

    // =========================================================
    // Schedule All Prayer Reminders
    // =========================================================

    public void ScheduleAllPrayerReminders()
    {
        if (PrayerSettingsSync.ReminderState == PrayerSettingsSync.State.Loading) return;
        // إذا السويتش العام OFF، لا نجدول أي تنبيه
        if (
            PrayerSettingsSync.Reminders?.enabled != true
        )
        {
            CancelAllPrayerReminders();

            Debug.Log(
                "Prayer reminders are OFF. Scheduling skipped."
            );

            return;
        }

        if (
            PrayerTimesManager.Instance == null ||
            !PrayerTimesManager.Instance.timesLoaded
        )
        {
            Debug.LogWarning(
                "Cannot schedule prayer reminders because prayer times are not loaded yet."
            );

            return;
        }

        scheduledSettings = PrayerSettingsSync.Reminders;
        MarkPrayerTimesRefreshedToday();

        // إلغاء الجدولة القديمة أولاً
        CancelAllPrayerReminders();

        var tm =
            PrayerTimesManager.Instance;

        SchedulePrayerReminder(
            "Fajr",
            "الفجر",
            tm.fajrTime
        );

        SchedulePrayerReminder(
            "Dhuhr",
            "الظهر",
            tm.dhuhrTime
        );

        SchedulePrayerReminder(
            "Asr",
            "العصر",
            tm.asrTime
        );

        SchedulePrayerReminder(
            "Maghrib",
            "المغرب",
            tm.maghribTime
        );

        SchedulePrayerReminder(
            "Isha",
            "العشاء",
            tm.ishaTime
        );

        Debug.Log(
            "Prayer reminders scheduled successfully."
        );
    }

    // =========================================================
    // Schedule One Prayer
    // =========================================================

    private void SchedulePrayerReminder(
        string prayerKey,
        string prayerName,
        DateTime prayerTime
    )
    {
        // إذا المستخدم ما ضغط Save، ما نفترض قيمة من عندنا
        int reminderMinutes =
            (PrayerSettingsSync.Reminders?.Minutes(Array.IndexOf(PrayerKeys, prayerKey)) ?? 0);

        if (reminderMinutes <= 0)
        {
            Debug.Log(
                prayerKey +
                " reminder is disabled."
            );

            return;
        }

        DateTime fireTime =
            prayerTime.AddMinutes(
                -reminderMinutes
            );

        Debug.Log(
            "Scheduling " +
            prayerName +
            " | Reminder = " +
            reminderMinutes +
            " | PrayerTime = " +
            prayerTime +
            " | FireTime = " +
            fireTime +
            " | Now = " +
            DateTime.Now
        );

        // إذا وقت التنبيه فات، ما نجدوله
        if (fireTime <= DateTime.Now)
        {
            Debug.LogWarning(
                prayerName +
                " notification skipped because its time already passed."
            );

            return;
        }

        var notification =
            new AndroidNotification
            {
                Title = "تذكير بالصلاة",

                Text =
                    "صلاة " +
                    prayerName +
                    " بعد " +
                    reminderMinutes +
                    " دقائق",

                FireTime = fireTime
            };

        int notificationId =
            AndroidNotificationCenter
                .SendNotification(
                    notification,
                    PrayerChannelId
                );

        PlayerPrefs.SetInt(
            NotificationKey(PrayerSettingsSync.CurrentUser, prayerKey),
            notificationId
        );

        PlayerPrefs.Save();

        Debug.Log(
            "Notification scheduled | " +
            prayerName +
            " | ID = " +
            notificationId
        );
    }

    // =========================================================
    // Cancel All Prayer Reminders
    // =========================================================

    public void CancelAllPrayerReminders()
    {
        CancelPrayerReminder("Fajr");
        CancelPrayerReminder("Dhuhr");
        CancelPrayerReminder("Asr");
        CancelPrayerReminder("Maghrib");
        CancelPrayerReminder("Isha");

        Debug.Log(
            "Previous prayer notifications cancelled."
        );
    }

    private void CancelPrayerReminder(
        string prayerKey
    )
    {
        string owner = PrayerSettingsSync.CurrentUser;
        if (owner.Length == 0) return;
        CancelNotification(NotificationKey(owner, prayerKey));
        PlayerPrefs.Save();
    }

    // =========================================================
    // Automatic Daily Refresh
    // =========================================================

    private IEnumerator DailyRefreshChecker()
    {
        // نعطي PrayerTimesManager وقت يشتغل
        yield return new WaitForSeconds(3f);

        while (true)
        {
            CheckForNewDayAndRefresh();

            // نفحص كل دقيقة هل تغير اليوم
            yield return new WaitForSeconds(60f);
        }
    }

    private void CheckForNewDayAndRefresh()
    {
        if (dailyRefreshInProgress || PrayerSettingsSync.Reminders == null)
        {
            return;
        }

        string today = RefreshContext;

        string lastRefreshDate =
            PlayerPrefs.GetString(
                LastDailyRefreshKey,
                ""
            );

        // تم تحديث أوقات هذا اليوم مسبقاً
        if (today.Length > 0 && lastRefreshDate == today)
        {
            return;
        }

        if (
            PrayerTimesManager.Instance == null
        )
        {
            Debug.LogWarning(
                "Daily refresh waiting for PrayerTimesManager."
            );

            return;
        }

        int session = PrayerSettingsSync.SessionGeneration;
        dailyRefreshInProgress = true;

        Debug.Log(
            "New day detected. Refreshing prayer times..."
        );

        PrayerTimesManager.Instance
            .RefreshPrayerTimes(
                success =>
                {
                    dailyRefreshInProgress = false;
                    if (session != PrayerSettingsSync.SessionGeneration) return;

                    if (!success)
                    {
                        Debug.LogWarning(
                            "Automatic daily prayer refresh failed."
                        );

                        return;
                    }

                    MarkPrayerTimesRefreshedToday();
                }
            );
    }

    // =========================================================
    // Mark Today As Refreshed
    // =========================================================

    public void MarkPrayerTimesRefreshedToday()
    {
        if (PrayerSettingsSync.CurrentUser.Length == 0 || RefreshContext.Length == 0) return;
        string today = RefreshContext;

        PlayerPrefs.SetString(
            LastDailyRefreshKey,
            today
        );

        PlayerPrefs.Save();

        Debug.Log(
            "Prayer times marked as refreshed for: " +
            today
        );
    }
   
    private IEnumerator ScheduleWhenPrayerTimesAreReady()
    {
        float timeout = 15f;

        while (
            (
                PrayerTimesManager.Instance == null ||
                !PrayerTimesManager.Instance.timesLoaded
            )
            &&
            timeout > 0f
        )
        {
            yield return new WaitForSeconds(0.5f);
            timeout -= 0.5f;
        }

        if (
            PrayerTimesManager.Instance == null ||
            !PrayerTimesManager.Instance.timesLoaded
        )
        {
            Debug.LogWarning(
                "Prayer times were not ready. Startup notification scheduling skipped."
            );

            yield break;
        }

        if (
            PrayerSettingsSync.Reminders?.enabled == true
        )
        {
            Debug.Log(
                "Prayer times are ready. Scheduling saved prayer reminders..."
            );

            ScheduleAllPrayerReminders();
        }
        else
        {
            Debug.Log(
                "Prayer reminders are OFF. Startup scheduling skipped."
            );
        }
    }
  
}