
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

[Serializable]
public class KhatmahConflictInfo
{
    public DateTime date;
    public string prayerName;
    public long scheduleId;
    public int dayId;
}

[Serializable]
public class KhatmahPreflightResult
{
    public bool success;
    public string error;
    public int checkedPrayers;
    public int missingDays;

    public List<KhatmahConflictInfo> conflicts =
        new List<KhatmahConflictInfo>();

    public bool RequiresConfirmation
    {
        get { return conflicts.Count > 0; }
    }
}

public class KhatmahSupabasePreflight : MonoBehaviour
{
    [SerializeField] private SupabaseConfig config;

    [Serializable]
    private class ScheduleRow
    {
        public long schedule_id;
    }

    [Serializable]
    private class DayRow
    {
        public long schedule_id;
        public int day_id;
        public string date;
    }

    private string baseUrl;
    private string token;

    private bool requestSucceeded;
    private string responseText;
    private string requestError;

    public IEnumerator CheckCoroutine(
        List<KhatmahSaveRow> rows,
        Action<KhatmahPreflightResult> onComplete)
    {
        KhatmahPreflightResult report =
            new KhatmahPreflightResult();

        if (config == null)
            config = FindFirstObjectByType<SupabaseConfig>();

        token = PlayerPrefs.GetString("access_token", "");
        string mosqueId = PlayerPrefs.GetString("mosque_id", "");

        if (config == null ||
            string.IsNullOrWhiteSpace(token) ||
            !long.TryParse(mosqueId, out long mosqueNumber))
        {
            report.error = "»Ì«‰«  «·« ’«· √Ê «·„”Ãœ €Ì— Ã«Â“…";
            onComplete?.Invoke(report);
            yield break;
        }

        if (rows == null || rows.Count == 0)
        {
            report.error = "·«  ÊÃœ ﬁ—«¡«  ··›Õ’";
            onComplete?.Invoke(report);
            yield break;
        }

        baseUrl = "https://" + config.supabaseUrl +
                  ".supabase.co/rest/v1/";

        // All schedules belonging to the current mosque.
        yield return StartCoroutine(Get(
            "schedule?mosque_id=eq." + mosqueNumber +
            "&select=schedule_id",
            true
        ));

        if (!requestSucceeded)
        {
            report.error = requestError;
            onComplete?.Invoke(report);
            yield break;
        }

        ScheduleRow[] schedules =
            JsonHelper.FromJson<ScheduleRow>(responseText);

        HashSet<long> allowedScheduleIds =
            new HashSet<long>();

        if (schedules != null)
        {
            foreach (var schedule in schedules)
                allowedScheduleIds.Add(schedule.schedule_id);
        }

        // Check each date + prayer once.
        HashSet<string> visited =
            new HashSet<string>();

        foreach (KhatmahSaveRow row in rows)
        {
            if (row == null ||
                row.gregorianDate == DateTime.MinValue ||
                GetPrayerId(row.prayerName) == 0)
            {
                report.error = " ÊÃœ ’·«… √Ê  «—ÌŒ €Ì— ’«·Õ";
                onComplete?.Invoke(report);
                yield break;
            }

            string date = row.gregorianDate.ToString("yyyy-MM-dd");
            string key = date + "|" + row.prayerName;

            if (!visited.Add(key))
                continue;

            report.checkedPrayers++;

            // Find actual day records by Gregorian date.
            yield return StartCoroutine(Get(
                "day?date=eq." + date +
                "&select=schedule_id,day_id,date",
                true
            ));

            if (!requestSucceeded)
            {
                report.error = requestError;
                onComplete?.Invoke(report);
                yield break;
            }

            DayRow[] days =
                JsonHelper.FromJson<DayRow>(responseText);

            DayRow matchingDay = null;
            int matchCount = 0;

            if (days != null)
            {
                foreach (DayRow day in days)
                {
                    if (!allowedScheduleIds.Contains(
                            day.schedule_id))
                        continue;

                    matchingDay = day;
                    matchCount++;
                }
            }

            if (matchCount > 1)
            {
                report.error =
                    "ÌÊÃœ √ﬂÀ— „‰ ”Ã· ··ÌÊ„ " + date;
                onComplete?.Invoke(report);
                yield break;
            }

            if (matchingDay == null)
            {
                report.missingDays++;
                continue;
            }

            int prayerId = GetPrayerId(row.prayerName);

            string filter =
                "?schedule_id=eq." + matchingDay.schedule_id +
                "&day_id=eq." + matchingDay.day_id +
                "&prayer_id=eq." + prayerId;

            // A saved Rakah may indicate an existing plan.
            yield return StartCoroutine(Get(
                "Rak'a" + filter + "&select=rakah_id&limit=1",
                true
            ));

            if (!requestSucceeded)
            {
                report.error = requestError;
                onComplete?.Invoke(report);
                yield break;
            }

            bool hasRakahs = HasRows(responseText);

            // Also check readings independently.
            yield return StartCoroutine(Get(
                "recitation" + filter +
                "&select=recitation_id&limit=1",
                true
            ));

            if (!requestSucceeded)
            {
                report.error = requestError;
                onComplete?.Invoke(report);
                yield break;
            }

            bool hasReadings = HasRows(responseText);

            if (hasRakahs || hasReadings)
            {
                report.conflicts.Add(
                    new KhatmahConflictInfo
                    {
                        date = row.gregorianDate.Date,
                        prayerName = row.prayerName,
                        scheduleId = matchingDay.schedule_id,
                        dayId = matchingDay.day_id
                    }
                );
            }
        }

        report.success = true;

        Debug.Log(
            "[Khatmah Preflight] Checked = " +
            report.checkedPrayers +
            " | Conflicts = " + report.conflicts.Count +
            " | Missing days = " + report.missingDays
        );

        onComplete?.Invoke(report);
    }

    private IEnumerator Get(string path, bool unused)
    {
        requestSucceeded = false;
        responseText = "";
        requestError = "";

        using (UnityWebRequest request =
               UnityWebRequest.Get(baseUrl + path))
        {
            request.SetRequestHeader(
                "apikey", config.publishableKey);

            request.SetRequestHeader(
                "Authorization", "Bearer " + token);

            yield return request.SendWebRequest();

            if (request.result !=
                UnityWebRequest.Result.Success)
            {
                requestError =
                    " ⁄–— ›Õ’ Supabase: HTTP " +
                    request.responseCode;

                Debug.LogError(
                    "[Khatmah Preflight] " +
                    requestError + "\n" +
                    request.downloadHandler.text
                );

                yield break;
            }

            responseText = request.downloadHandler.text;
            requestSucceeded = true;
        }
    }

    private static bool HasRows(string json)
    {
        string value = (json ?? "").Trim();
        return value.StartsWith("[") &&
               value.EndsWith("]") &&
               value != "[]";
    }

    private static int GetPrayerId(string prayer)
    {
        switch (prayer)
        {
            case "Fajr": return 1;
            case "Dhuhr": return 2;
            case "Asr": return 3;
            case "Maghrib": return 4;
            case "Isha": return 5;
            case "Taraweeh": return 6;
            case "Qiyam": return 7;
            default: return 0;
        }
    }
}
