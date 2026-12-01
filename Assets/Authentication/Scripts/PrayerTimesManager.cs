/*
public double latitude = 26.3592;   // Buraydah / Qassim
    public double longitude = 43.9818;  // Buraydah / Qassim
    public int method = 4;              // Umm Al-Qura method

*/
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;


/// <summary>
/// Supplies the application prayer-time schedule and existing eligibility helpers. Time selection
/// drives UI/start decisions; it is separate from immutable backend prayer structure, ownership and
/// recognized movement history.
/// </summary>
public class PrayerTimesManager : MonoBehaviour
{
    public static PrayerTimesManager Instance;

    [Header("Location Settings")]

    // Riyadh coordinates are used temporarily.
    // Later, these values should come from the mosque data in Supabase.
    public double latitude = 24.7136;
    public double longitude = 46.6753;

    // Umm Al-Qura calculation method.
    public int method = 4;

    [Header("Loaded Prayer Times")]
    public DateTime fajrTime;
    public DateTime dhuhrTime;
    public DateTime asrTime;
    public DateTime maghribTime;
    public DateTime ishaTime;

    private string loadedPrayerContext;
    public bool timesLoaded
    {
        get => loadedPrayerContext != null && loadedPrayerContext == PrayerCacheContext();
        private set => loadedPrayerContext = value ? PrayerCacheContext() : null;
    }

    internal string PrayerCacheContext()
    {
        var invariant = System.Globalization.CultureInfo.InvariantCulture;
        return FormattableString.Invariant($"{DateTime.Now:yyyy-MM-dd}|{latitude.ToString("R", invariant)}|{longitude.ToString("R", invariant)}|{method}");
    }
    private bool mobileTestTimesSaved;
    private DateTime savedTestFajr;
    private DateTime savedTestDhuhr;
    private DateTime savedTestAsr;
    private DateTime savedTestMaghrib;
    private DateTime savedTestIsha;

    [Header("Automatic Broadcast Settings")]

    // Allows the automatic broadcast to start during a short grace period
    // after the calculated Iqama time.
    [SerializeField] private int automaticStartGraceMinutes = 5;

    // These keys must match the keys used
    // inside ImamAutoBroadcastToggleUI.


    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        StartCoroutine(PrayerTimesAutoUpdateLoop());
    }

    /// <summary>
    /// Loads fresh prayer times when the application starts
    /// and refreshes them every hour.
    /// </summary>
    private IEnumerator PrayerTimesAutoUpdateLoop()
    {
        while (true)
        {
            yield return StartCoroutine(
                GetPrayerTimes(null)
            );

            // Refresh every hour in case the application
            // remains open when the date changes.
            yield return new WaitForSeconds(3600f);
        }
    }

    /// <summary>
    /// Requests today's prayer times from the AlAdhan API.
    /// If the request fails, today's locally saved values are used.
    /// </summary>
    private IEnumerator GetPrayerTimes(
        Action<bool> onFinished)
    {
        string cacheContext = PrayerCacheContext();
        string date =
            DateTime.Now.ToString("dd-MM-yyyy");

        string url =
            "https://api.aladhan.com/v1/timings/"
            + date
            + "?latitude="
            + latitude.ToString(
                System.Globalization.CultureInfo.InvariantCulture
            )
            + "&longitude="
            + longitude.ToString(
                System.Globalization.CultureInfo.InvariantCulture
            )
            + "&method="
            + method;

        UnityWebRequest request =
            UnityWebRequest.Get(url);

        yield return request.SendWebRequest();

        if (cacheContext != PrayerCacheContext())
        {
            timesLoaded = false;
            onFinished?.Invoke(false);
            yield break;
        }

        if (request.result !=
            UnityWebRequest.Result.Success)
        {
            Debug.LogError(
                "Prayer Times API Error: "
                + request.error
            );

            // Use today's cached prayer times when available.
            if (LoadSavedPrayerTimes())
            {
                timesLoaded = true;
                PrayerLocalNotificationManager.Instance?.OnPrayerTimesReady();

                Debug.Log(
                    "Loaded saved prayer times for today."
                );
            }
            else
            {
                timesLoaded = false;

                Debug.LogWarning(
                    "No valid saved prayer times were found for today."
                );
            }

            // False means that the online refresh failed.
            onFinished?.Invoke(false);

            yield break;
        }

        PrayerApiResponse response =
            JsonUtility.FromJson<PrayerApiResponse>(
                request.downloadHandler.text
            );

        if (response == null ||
            response.data == null ||
            response.data.timings == null)
        {
            timesLoaded = false;

            Debug.LogError(
                "Prayer Times API returned an invalid response."
            );

            onFinished?.Invoke(false);
            yield break;
        }

        string today =
            DateTime.Now.ToString("yyyy-MM-dd");

        fajrTime =
            ParseTime(today, response.data.timings.Fajr);

        dhuhrTime =
            ParseTime(today, response.data.timings.Dhuhr);

        asrTime =
            ParseTime(today, response.data.timings.Asr);

        maghribTime =
            ParseTime(today, response.data.timings.Maghrib);

        ishaTime =
            ParseTime(today, response.data.timings.Isha);

        SavePrayerTimes(response.data.timings, cacheContext);

        timesLoaded = true;
        PrayerLocalNotificationManager.Instance?.OnPrayerTimesReady();

        Debug.Log(
            "Prayer times loaded successfully."
        );

        // Re-schedule local notifications after loading
        // the latest prayer times.
        // ScheduleLocalPrayerNotifications();

        // True means that fresh prayer times were loaded.
        onFinished?.Invoke(true);
    }

    /// <summary>
    /// Allows another script to manually refresh prayer times.
    /// </summary>
    public void RefreshPrayerTimes(
        Action<bool> onFinished)
    {
        StartCoroutine(
            GetPrayerTimes(onFinished)
        );
    }

    /// <summary>
    /// Converts a prayer time string from the API
    /// into a DateTime value for today.
    /// </summary>
    private DateTime ParseTime(
        string date,
        string time)
    {
        string cleanTime =
            time.Split(' ')[0];

        return DateTime.Parse(
            date + " " + cleanTime
        );
    }

    /// <summary>
    /// Saves today's prayer times locally
    /// as a fallback when the API is unavailable.
    /// </summary>
    private void SavePrayerTimes(
        PrayerTimings timings, string cacheContext)
    {
        string today =
            DateTime.Now.ToString("yyyy-MM-dd");

        PlayerPrefs.SetString("PrayerTimesContext", cacheContext);
        PlayerPrefs.SetString(
            "PrayerTimesDate",
            today
        );

        PlayerPrefs.SetString(
            "Fajr",
            timings.Fajr
        );

        PlayerPrefs.SetString(
            "Dhuhr",
            timings.Dhuhr
        );

        PlayerPrefs.SetString(
            "Asr",
            timings.Asr
        );

        PlayerPrefs.SetString(
            "Maghrib",
            timings.Maghrib
        );

        PlayerPrefs.SetString(
            "Isha",
            timings.Isha
        );

        PlayerPrefs.Save();

        Debug.Log(
            "Prayer times saved for: " + today
        );
    }

    /// <summary>
    /// Loads locally saved prayer times only when
    /// they belong to the current date.
    /// </summary>
    private bool LoadSavedPrayerTimes()
    {
        string today =
            DateTime.Now.ToString("yyyy-MM-dd");

        string savedDate =
            PlayerPrefs.GetString(
                "PrayerTimesDate",
                ""
            );

        if (savedDate != today || PlayerPrefs.GetString("PrayerTimesContext", "") != PrayerCacheContext())
        {
            return false;
        }

        string savedFajr =
            PlayerPrefs.GetString("Fajr", "");

        string savedDhuhr =
            PlayerPrefs.GetString("Dhuhr", "");

        string savedAsr =
            PlayerPrefs.GetString("Asr", "");

        string savedMaghrib =
            PlayerPrefs.GetString("Maghrib", "");

        string savedIsha =
            PlayerPrefs.GetString("Isha", "");

        if (string.IsNullOrWhiteSpace(savedFajr) ||
            string.IsNullOrWhiteSpace(savedDhuhr) ||
            string.IsNullOrWhiteSpace(savedAsr) ||
            string.IsNullOrWhiteSpace(savedMaghrib) ||
            string.IsNullOrWhiteSpace(savedIsha))
        {
            return false;
        }

        fajrTime =
            ParseTime(today, savedFajr);

        dhuhrTime =
            ParseTime(today, savedDhuhr);

        asrTime =
            ParseTime(today, savedAsr);

        maghribTime =
            ParseTime(today, savedMaghrib);

        ishaTime =
            ParseTime(today, savedIsha);

        return true;
    }

    /// <summary>
    /// Returns true when the current time is within
    /// fifteen minutes before any scheduled prayer.
    /// </summary>
    public bool IsWithin15MinutesBeforePrayer()
    {
        if (!timesLoaded)
        {
            return false;
        }

        DateTime now = DateTime.Now;

        return
            IsBeforePrayer(now, fajrTime) ||
            IsBeforePrayer(now, dhuhrTime) ||
            IsBeforePrayer(now, asrTime) ||
            IsBeforePrayer(now, maghribTime) ||
            IsBeforePrayer(now, ishaTime);
    }

    private bool IsBeforePrayer(
        DateTime now,
        DateTime prayerTime)
    {
        return
            now >= prayerTime.AddMinutes(-15) &&
            now < prayerTime;
    }

    /// <summary>
    /// Returns true when the current time is inside
    /// the allowed manual broadcast period.
    ///
    /// This is separate from the automatic broadcast schedule.
    /// </summary>
    public bool IsPrayerTimeNow()
    {
        if (!timesLoaded)
        {
            return false;
        }

        DateTime now = DateTime.Now;

        return
            IsDuringPrayer(now, fajrTime, 60) ||
            IsDuringPrayer(now, dhuhrTime, 60) ||
            IsDuringPrayer(now, asrTime, 60) ||
            IsDuringPrayer(now, maghribTime, 60) ||
            IsDuringPrayer(now, ishaTime, 120);
    }

    private bool IsDuringPrayer(
        DateTime now,
        DateTime prayerTime,
        int allowedMinutes)
    {
        return
            now >= prayerTime &&
            now <= prayerTime.AddMinutes(
                allowedMinutes
            );
    }

    /// <summary>
    /// Returns the name and time of the next prayer.
    /// If today's prayers have passed, tomorrow's Fajr is returned.
    /// </summary>
    public (string name, DateTime time)
        GetNextPrayer()
    {
        DateTime now = DateTime.Now;

        var prayers =
            new (string name, DateTime time)[]
            {
                ("الفجر", fajrTime),
                ("الظهر", dhuhrTime),
                ("العصر", asrTime),
                ("المغرب", maghribTime),
                ("العشاء", ishaTime)
            };

        foreach (var prayer in prayers)
        {
            if (prayer.time > now)
            {
                return prayer;
            }
        }

        return (
            "الفجر",
            fajrTime.AddDays(1)
        );
    }

    /// <summary>
    /// Detects the currently valid scheduled prayer
    /// for a manual broadcast.
    ///
    /// The prayer name is determined by the system
    /// and cannot be manually selected by the Imam.
    /// </summary>
    /// <remarks>
    /// Returns the current eligible named prayer using the existing time policy. The selected identity
    /// is a scheduling input, not proof that a broadcast or prayer has started.
    /// </remarks>
    public bool TryGetCurrentPrayer(
        out string prayerName,
        out DateTime prayerTime)
    {
        prayerName = "";
        prayerTime = default;

        if (!timesLoaded)
        {
            Debug.LogWarning(
                "Cannot detect the current prayer because prayer times are not loaded."
            );

            return false;
        }

        DateTime now = DateTime.Now;

        if (IsDuringPrayer(
            now,
            fajrTime,
            60))
        {
            prayerName = "الفجر";
            prayerTime = fajrTime;
            return true;
        }

        if (IsDuringPrayer(
            now,
            dhuhrTime,
            60))
        {
            prayerName = "الظهر";
            prayerTime = dhuhrTime;
            return true;
        }

        if (IsDuringPrayer(
            now,
            asrTime,
            60))
        {
            prayerName = "العصر";
            prayerTime = asrTime;
            return true;
        }

        if (IsDuringPrayer(
            now,
            maghribTime,
            60))
        {
            prayerName = "المغرب";
            prayerTime = maghribTime;
            return true;
        }

        if (IsDuringPrayer(
            now,
            ishaTime,
            120))
        {
            prayerName = "العشاء";
            prayerTime = ishaTime;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Returns the saved Iqama delay for a prayer.
    ///
    /// If the Imam has not saved a mosque-specific value,
    /// the default delay is returned.
    /// </summary>
    /// 
    public int GetIshaIqamaDelayMinutes()
    {
        return GetIqamaDelayMinutes("العشاء");
    }



    internal int GetIqamaDelayMinutes(string prayerName)
    {
        var values = PrayerSettingsSync.Iqama;
        return prayerName switch
        {
            "الفجر" => values?.fajr_minutes ?? 0,
            "الظهر" => values?.dhuhr_minutes ?? 0,
            "العصر" => values?.asr_minutes ?? 0,
            "المغرب" => values?.maghrib_minutes ?? 0,
            "العشاء" => values?.isha_minutes ?? 0,
            _ => 0
        };
    }

    /// <summary>
    /// Detects whether the current time is inside
    /// the automatic broadcast window for a prayer.
    ///
    /// Automatic start time:
    /// Adhan time + saved Iqama delay.
    /// </summary>
    /// <remarks>
    /// Selects an automatic-start opportunity from existing timing/settings. Repeated handling and
    /// microphone waiting remain the broadcast manager responsibility; no audio or prayer transition is
    /// synthesized here.
    /// </remarks>
    internal bool TryGetAutomaticStartTime(string prayerName, out DateTime start)
    {
        start = default;
        if (!timesLoaded || !PrayerSettingsSync.IqamaReady) return false;
        DateTime adhan = prayerName switch
        {
            "الفجر" => fajrTime, "الظهر" => dhuhrTime, "العصر" => asrTime,
            "المغرب" => maghribTime, "العشاء" => ishaTime, _ => default
        };
        if (adhan == default) return false;
        start = adhan.AddMinutes(GetIqamaDelayMinutes(prayerName));
        return true;
    }

    public bool TryGetPrayerForAutomaticStart(
        out string prayerName,
        out DateTime automaticStartTime)
    {
        prayerName = "";
        automaticStartTime = default;

        if (!timesLoaded || !PrayerSettingsSync.IqamaReady)
        {
            Debug.LogWarning(
                "Cannot detect automatic broadcast time because prayer times are not loaded."
            );

            return false;
        }

        DateTime now = DateTime.Now;

        if (TryMatchAutomaticPrayer(
            now,
            "الفجر",
            fajrTime,
            out automaticStartTime))
        {
            prayerName = "الفجر";
            return true;
        }

        if (TryMatchAutomaticPrayer(
            now,
            "الظهر",
            dhuhrTime,
            out automaticStartTime))
        {
            prayerName = "الظهر";
            return true;
        }

        if (TryMatchAutomaticPrayer(
            now,
            "العصر",
            asrTime,
            out automaticStartTime))
        {
            prayerName = "العصر";
            return true;
        }

        if (TryMatchAutomaticPrayer(
            now,
            "المغرب",
            maghribTime,
            out automaticStartTime))
        {
            prayerName = "المغرب";
            return true;
        }

        if (TryMatchAutomaticPrayer(
            now,
            "العشاء",
            ishaTime,
            out automaticStartTime))
        {
            prayerName = "العشاء";
            return true;
        }

        return false;
    }

    /// <summary>
    /// Calculates one prayer's automatic broadcast time
    /// and checks whether the current time is inside
    /// the allowed grace window.
    /// </summary>
    private bool TryMatchAutomaticPrayer(
        DateTime now,
        string prayerName,
        DateTime adhanTime,
        out DateTime automaticStartTime)
    {
        int iqamaDelayMinutes =
            GetIqamaDelayMinutes(prayerName);

        automaticStartTime =
            adhanTime.AddMinutes(
                iqamaDelayMinutes
            );

        return
            now >= automaticStartTime &&
            now < automaticStartTime.AddMinutes(
                automaticStartGraceMinutes
            );
    }

    /// <summary>
    /// Returns the prayer schedule that should currently be displayed
    /// in the Imam broadcast card.
    ///
    /// If the current time is inside a prayer period, the current prayer
    /// is returned even if its automatic broadcast time has already passed.
    ///
    /// Otherwise, the next upcoming automatic broadcast is returned.
    /// </summary>
    /// <remarks>
    /// Provides the relevant automatic-broadcast timing context for existing callers. A
    /// countdown/readiness view must not be treated as authenticated publication registration.
    /// </remarks>
    public bool TryGetRelevantAutomaticBroadcast(
        out string prayerName,
        out DateTime adhanTime,
        out DateTime automaticStartTime)
    {
        prayerName = "";
        adhanTime = default;
        automaticStartTime = default;

        if (!timesLoaded || !PrayerSettingsSync.IqamaReady)
        {
            return false;
        }

        // Keep displaying the current prayer throughout
        // its allowed prayer period.
        if (TryGetCurrentPrayer(
            out prayerName,
            out adhanTime))
        {
            automaticStartTime =
                adhanTime.AddMinutes(
                    GetIqamaDelayMinutes(prayerName)
                );

            return true;
        }

        DateTime now = DateTime.Now;

        var prayers =
            new (string name, DateTime time)[]
            {
            ("الفجر", fajrTime),
            ("الظهر", dhuhrTime),
            ("العصر", asrTime),
            ("المغرب", maghribTime),
            ("العشاء", ishaTime)
            };

        foreach (var prayer in prayers)
        {
            DateTime calculatedAutomaticStart =
                prayer.time.AddMinutes(
                    GetIqamaDelayMinutes(prayer.name)
                );

            if (calculatedAutomaticStart > now)
            {
                prayerName = prayer.name;
                adhanTime = prayer.time;
                automaticStartTime =
                    calculatedAutomaticStart;

                return true;
            }
        }

        // After today's Isha schedule, tomorrow's Fajr is next.
        prayerName = "الفجر";
        adhanTime = fajrTime.AddDays(1);

        automaticStartTime =
            adhanTime.AddMinutes(
                GetIqamaDelayMinutes(prayerName)
            );

        return true;
    }

    /// <summary>
    /// Re-schedules the local prayer notifications
    /// after prayer times are loaded.
    /// </summary>
    private void ScheduleLocalPrayerNotifications()
    {
        PrayerLocalNotificationManager notificationManager =
            FindObjectOfType<PrayerLocalNotificationManager>();

        if (notificationManager != null)
        {
            notificationManager
                .ScheduleAllPrayerReminders();
        }
    }


    /// <summary>
    /// Moves the other prayers outside the current test window so
    /// Asr is always the only relevant prayer during countdown tests.
    /// </summary>
    private void PrepareAsrOnlyTestSchedule(
        DateTime testAsrTime)
    {
        DateTime now = DateTime.Now;

        fajrTime = now.AddHours(-8);
        dhuhrTime = now.AddHours(-4);
        asrTime = testAsrTime;
        maghribTime = now.AddHours(4);
        ishaTime = now.AddHours(6);

        timesLoaded = true;
    }

    /// <summary>
    /// Test helper that makes the calculated Asr automatic start time
    /// equal to the current time.
    ///
    /// It uses the saved Asr Iqama delay, so the real calculation
    /// is tested without waiting for the actual prayer time.
    /// </summary>
    /// <summary>
    /// Test helper that sets Asr Adhan to one minute from now.
    ///
    /// The real saved Asr Iqama delay is still used,
    /// so the full flow can be tested:
    /// before Adhan -> Adhan -> Iqama -> Auto Broadcast.
    /// </summary>
    [ContextMenu("TEST - Set Asr Adhan In 1 Minute")]
    private void SetAsrAdhanInOneMinuteForTesting()
    {
        int asrIqamaDelayMinutes =
            GetIqamaDelayMinutes("العصر");

        // Make Asr Adhan happen one minute from now.
        asrTime =
            DateTime.Now.AddMinutes(1);

        timesLoaded = true;

        DateTime iqamaTime =
            asrTime.AddMinutes(
                asrIqamaDelayMinutes
            );

        Debug.Log(
            "TEST: Asr Adhan = "
            + asrTime.ToString("HH:mm:ss")
            + " | Saved Iqama delay = "
            + asrIqamaDelayMinutes
            + " minutes"
            + " | Iqama / Auto Start = "
            + iqamaTime.ToString("HH:mm:ss")
        );
    }

    /// <summary>
    /// Test helper that places the Asr automatic broadcast
    /// two minutes in the future.
    ///
    /// This tests the real formula:
    /// automatic start = prayer time + saved Iqama delay.
    /// </summary>
    [UnityEngine.ContextMenu("TEST - Set Asr Automatic Start In 2 Minutes")]
    private void SetAsrAutomaticStartInTwoMinutesForTesting()
    {
        int asrIqamaDelayMinutes =
            GetIqamaDelayMinutes("العصر");

        DateTime targetAutomaticStart =
            DateTime.Now.AddMinutes(2);

        DateTime testAsrTime =
            targetAutomaticStart.AddMinutes(
                -asrIqamaDelayMinutes
            );

        PrepareAsrOnlyTestSchedule(
            testAsrTime
        );

        Debug.Log(
            "TEST: Asr automatic broadcast will start at "
            + targetAutomaticStart.ToString("HH:mm:ss")
            + ". The broadcast card should show a countdown near 0:02."
        );
    }

    /// <summary>
    /// Test helper that places the Asr prayer time
    /// two minutes in the future.
    /// Used while automatic broadcasting is disabled.
    /// </summary>
    [UnityEngine.ContextMenu("TEST - Set Asr Prayer In 2 Minutes")]
    private void SetAsrPrayerInTwoMinutesForTesting()
    {
        DateTime targetAsrTime =
            DateTime.Now.AddMinutes(2);

        PrepareAsrOnlyTestSchedule(
            targetAsrTime
        );

        Debug.Log(
            "TEST: Asr prayer time will begin at "
            + asrTime.ToString("HH:mm:ss")
            + ". The broadcast card should show a normal prayer countdown near 0:02."
        );
    }

    /// <summary>
    /// Reloads the real prayer times after using a test helper.
    /// </summary>
    [UnityEngine.ContextMenu("TEST - Reload Real Prayer Times")]
    private void ReloadRealPrayerTimesForTesting()
    {
        StartCoroutine(
            GetPrayerTimes(
                success =>
                {
                    Debug.Log(
                        success
                            ? "TEST RESET: Real prayer times were loaded successfully."
                            : "TEST RESET: Online refresh failed; today's cached values were used when available."
                    );
                }
            )
        );
    }
    [Serializable]
    public class PrayerTimesForDate
    {
        public DateTime fajr;
        public DateTime dhuhr;
        public DateTime asr;
        public DateTime maghrib;
        public DateTime isha;
    }
    public void GetPrayerTimesForDate(
    DateTime targetDate,
    Action<bool, PrayerTimesForDate> onFinished
)
    {
        StartCoroutine(
            GetPrayerTimesForDateCoroutine(
                targetDate,
                onFinished
            )
        );
    }
    private IEnumerator GetPrayerTimesForDateCoroutine(
    DateTime targetDate,
    Action<bool, PrayerTimesForDate> onFinished
)
    {
        string apiDate =
            targetDate.ToString("dd-MM-yyyy");

        string url =
            "https://api.aladhan.com/v1/timings/" +
            apiDate +
            "?latitude=" +
            latitude.ToString(
                System.Globalization.CultureInfo.InvariantCulture
            ) +
            "&longitude=" +
            longitude.ToString(
                System.Globalization.CultureInfo.InvariantCulture
            ) +
            "&method=" +
            method;

        using (UnityWebRequest request =
               UnityWebRequest.Get(url))
        {
            yield return request.SendWebRequest();

            if (request.result !=
                UnityWebRequest.Result.Success)
            {
                Debug.LogError(
                    "[PrayerTimes] Failed to load date: " +
                    targetDate.ToString("yyyy-MM-dd") +
                    "\n" +
                    request.error
                );

                onFinished?.Invoke(
                    false,
                    null
                );

                yield break;
            }

            PrayerApiResponse response =
                JsonUtility.FromJson<PrayerApiResponse>(
                    request.downloadHandler.text
                );

            if (response == null ||
                response.data == null ||
                response.data.timings == null)
            {
                Debug.LogError(
                    "[PrayerTimes] Invalid response for date: " +
                    targetDate.ToString("yyyy-MM-dd")
                );

                onFinished?.Invoke(
                    false,
                    null
                );

                yield break;
            }

            string dateText =
                targetDate.ToString("yyyy-MM-dd");

            PrayerTimesForDate result =
                new PrayerTimesForDate();

            result.fajr =
                ParseTime(
                    dateText,
                    response.data.timings.Fajr
                );

            result.dhuhr =
                ParseTime(
                    dateText,
                    response.data.timings.Dhuhr
                );

            result.asr =
                ParseTime(
                    dateText,
                    response.data.timings.Asr
                );

            result.maghrib =
                ParseTime(
                    dateText,
                    response.data.timings.Maghrib
                );

            result.isha =
                ParseTime(
                    dateText,
                    response.data.timings.Isha
                );

            Debug.Log(
                "[PrayerTimes] Loaded schedule date = " +
                targetDate.ToString("yyyy-MM-dd")
            );

            onFinished?.Invoke(
                true,
                result
            );
        }
    }
    private bool PrepareMobilePrayerTest()
    {
        if (!Application.isPlaying)
            return false;

        if (!RamadanEvaluationClock.IsAuthorizedAccount)
        {
            Debug.LogWarning(
                "[Prayer Test] استخدمي حساب الاختبار المرتبط بالمسجد ٢٩."
            );
            return false;
        }

        if (RamadanEvaluationClock.IsEnabled)
        {
            Debug.LogWarning(
                "[Prayer Test] أوقفي اختبار رمضان قبل اختبار الأذان والإقامة."
            );
            return false;
        }

        if (!timesLoaded)
        {
            Debug.LogWarning(
                "[Prayer Test] انتظري تحميل مواقيت الصلاة."
            );
            return false;
        }

        // نحفظ المواقيت الأصلية مرة واحدة قبل أول اختبار.
        if (!mobileTestTimesSaved)
        {
            savedTestFajr = fajrTime;
            savedTestDhuhr = dhuhrTime;
            savedTestAsr = asrTime;
            savedTestMaghrib = maghribTime;
            savedTestIsha = ishaTime;

            mobileTestTimesSaved = true;
        }

        return true;
    }
    [SerializeField] private TMPro.TMP_InputField testTimeInput;

    public int TestTimeRevision { get; private set; }

    public void GoToLastTenNights()
    {
        if (!RamadanEvaluationClock.IsEnabled)
            return;

        RamadanEvaluationClock.SetDay(21);
        TestTimeRevision++;
    }

    public void ApplyTestTime()
    {
        if (!Application.isPlaying ||
            !RamadanEvaluationClock.IsAuthorizedAccount ||
            testTimeInput == null)
            return;

        if (!TimeSpan.TryParseExact(
            testTimeInput.text.Trim(), @"hh\:mm",
            System.Globalization.CultureInfo.InvariantCulture, out TimeSpan time))
        {
            Debug.LogWarning("اكتبي الوقت بصيغة HH:mm، مثل 23:18.");
            return;
        }

        RamadanEvaluationClock.SetTestTime(time);
        TestTimeRevision++;
    }
    public void TestMobileAdhan()
    {
        if (!PrepareMobilePrayerTest())
            return;

        DateTime targetAdhan = DateTime.Now.AddSeconds(2);

        PrepareAsrOnlyTestSchedule(targetAdhan);

        Debug.Log(
            "[Prayer Test] أذان العصر بعد ثانيتين." +
            " | Adhan = " + asrTime.ToString("HH:mm:ss")
        );
    }

    public void TestMobileBeforeIqama()
    {
        if (!PrepareMobilePrayerTest())
            return;

        int delayMinutes = GetIqamaDelayMinutes("العصر");

        if (delayMinutes <= 0)
        {
            Debug.LogWarning(
                "[Prayer Test] مدة إقامة العصر يجب أن تكون أكبر من صفر."
            );
            return;
        }

        DateTime targetIqama = DateTime.Now.AddSeconds(20);

        DateTime testAdhan =
            targetIqama.AddMinutes(-delayMinutes);

        PrepareAsrOnlyTestSchedule(testAdhan);

        Debug.Log(
            "[Prayer Test] إقامة العصر بعد ٢٠ ثانية." +
            " | Iqama = " + targetIqama.ToString("HH:mm:ss")
        );
    }

    public void StopMobilePrayerTest()
    {

        RamadanEvaluationClock.End();
        TestTimeRevision++;
        if (!mobileTestTimesSaved)
            return;

        fajrTime = savedTestFajr;
        dhuhrTime = savedTestDhuhr;
        asrTime = savedTestAsr;
        maghribTime = savedTestMaghrib;
        ishaTime = savedTestIsha;

        mobileTestTimesSaved = false;

        Debug.Log(
            "[Prayer Test] تمت استعادة المواقيت السابقة للاختبار."
        );
    }
}

[Serializable]
public class PrayerApiResponse
{
    public PrayerData data;
}

[Serializable]
public class PrayerData
{
    public PrayerTimings timings;
}

[Serializable]
public class PrayerTimings
{
    public string Fajr;
    public string Dhuhr;
    public string Asr;
    public string Maghrib;
    public string Isha;
}