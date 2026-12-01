using System;
using System.Collections;
using UnityEngine;

public class PrayerReminderManager : MonoBehaviour
{
    public static PrayerReminderManager Instance;

    // These are public so the UI scripts can read them every frame
    public string NextPrayerName { get; private set; } = "";
    public string CountdownText { get; private set; } = "";
    public string BannerText { get; private set; } = "";

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        StartCoroutine(CountdownLoop());
    }

    IEnumerator CountdownLoop()
    {
        while (true)
        {
            if (PrayerTimesManager.Instance != null && PrayerTimesManager.Instance.timesLoaded)
            {
                var next = PrayerTimesManager.Instance.GetNextPrayer();
                TimeSpan remaining = next.time - DateTime.Now;

                NextPrayerName = next.name;
                CountdownText = FormatCountdown(remaining);
                BannerText = "صلاة " + NextPrayerName + " " + FormatBanner(remaining);
            }

            yield return new WaitForSeconds(1f);
        }
    }

    // Used by HomePrayerTimesCardUI, format: "باقي 9 دقائق"
    string FormatCountdown(TimeSpan remaining)
    {
        if (remaining.TotalSeconds <= 0)
            return "حان الوقت";

        if (remaining.TotalMinutes >= 1)
            return "باقي " + Mathf.CeilToInt((float)remaining.TotalMinutes) + " دقيقة";

        return "باقي " + Mathf.CeilToInt((float)remaining.TotalSeconds) + " ثانية";
    }

    // Used by PrayerCountdownBannerUI, format: "بعد 9 دقائق"
    string FormatBanner(TimeSpan remaining)
    {
        if (remaining.TotalSeconds <= 0)
            return "الآن";

        if (remaining.TotalMinutes >= 1)
            return "بعد " + Mathf.CeilToInt((float)remaining.TotalMinutes) + " دقيقة";

        return "بعد " + Mathf.CeilToInt((float)remaining.TotalSeconds) + " ثانية";
    }
}