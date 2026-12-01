
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

[Serializable]
public class KhatmahPrayerTimeInfo
{
    public DateTime date;
    public string prayerName;
    public string prayerTime;
    public string iqamaTime;
}

public class KhatmahPrayerTimesProvider : MonoBehaviour
{
    public IEnumerator LoadFardTimesCoroutine(
        List<KhatmahSaveRow> rows,
        Action<bool, List<KhatmahPrayerTimeInfo>, string> onComplete)
    {
        List<KhatmahPrayerTimeInfo> result =
            new List<KhatmahPrayerTimeInfo>();

        if (rows == null || rows.Count == 0)
        {
            onComplete?.Invoke(
                false, result, "·«  ÊÃœ »Ì«‰«  Œ „…");
            yield break;
        }

        PrayerTimesManager manager =
            PrayerTimesManager.Instance;

        if (manager == null)
        {
            onComplete?.Invoke(
                false, result, "„œÌ— „Ê«ﬁÌ  «·’·«… €Ì— „ Ê›—");
            yield break;
        }

        // Load each Gregorian date once.
        HashSet<DateTime> dates = new HashSet<DateTime>();

        foreach (KhatmahSaveRow row in rows)
        {
            if (row == null ||
                row.gregorianDate == DateTime.MinValue)
            {
                onComplete?.Invoke(
                    false, result, "ÌÊÃœ  «—ÌŒ €Ì— ’«·Õ");
                yield break;
            }

            if (IsFard(row.prayerName))
                dates.Add(row.gregorianDate.Date);
        }

        foreach (DateTime date in dates)
        {
            bool completed = false;
            bool succeeded = false;

            PrayerTimesManager.PrayerTimesForDate times = null;

            manager.GetPrayerTimesForDate(
                date,
                (success, loadedTimes) =>
                {
                    succeeded = success && loadedTimes != null;
                    times = loadedTimes;
                    completed = true;
                }
            );

            float deadline = Time.realtimeSinceStartup + 20f;

            while (!completed &&
                   Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            if (!completed || !succeeded)
            {
                onComplete?.Invoke(
                    false,
                    result,
                    " ⁄–—  Õ„Ì· „Ê«ﬁÌ  " +
                    date.ToString("yyyy-MM-dd")
                );
                yield break;
            }

            foreach (string prayer in new[]
            {
                "Fajr", "Dhuhr", "Asr", "Maghrib", "Isha"
            })
            {
                DateTime time;

                switch (prayer)
                {
                    case "Fajr": time = times.fajr; break;
                    case "Dhuhr": time = times.dhuhr; break;
                    case "Asr": time = times.asr; break;
                    case "Maghrib": time = times.maghrib; break;
                    default: time = times.isha; break;
                }

                result.Add(new KhatmahPrayerTimeInfo
                {
                    date = date,
                    prayerName = prayer,
                    prayerTime = time.ToString(
                        "HH:mm:ss",
                        CultureInfo.InvariantCulture),

                    // Iqama will be retained from existing
                    // prayer records or resolved separately.
                    iqamaTime = null
                });
            }
        }

        Debug.Log(
            "[Khatmah] Fard prayer times loaded: " +
            result.Count);

        onComplete?.Invoke(true, result, "");
    }

    private static bool IsFard(string prayer)
    {
        return prayer == "Fajr" ||
               prayer == "Dhuhr" ||
               prayer == "Asr" ||
               prayer == "Maghrib" ||
               prayer == "Isha";
    }
}
