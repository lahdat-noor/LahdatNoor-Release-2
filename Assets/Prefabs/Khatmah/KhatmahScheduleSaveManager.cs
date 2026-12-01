
using System;
using System.Collections.Generic;
using UnityEngine;
using System.Collections;
using System.Text;
using UnityEngine.Networking;
using System.Globalization;
using Newtonsoft.Json.Linq;
// Prepared plan only � no database writes.
public sealed class KhatmahSavePlan
{
    public int khatmahNumber;
    public DateTime ramadanStartDate;
    public int ramadanDayCount;
    public List<KhatmahPreparedRakah> preparedRakahs;
    public KhatmahDistributionConfig config;

    public int taraweehTasleemCount;
    public int qiyamTasleemCount;

    public List<KhatmahAssignedReading> readings;
    public List<KhatmahRakahAssignment> rakahs;
    public List<KhatmahPreparedPrayer> preparedPrayers;

}

[Serializable]
public class KhatmahPreparedPrayer
{
    public DateTime gregorianDate;
    public int ramadanDay;
    public string prayerName;
    public int? tasleemCount;

    public List<KhatmahPreparedRakah> rakahs =
        new List<KhatmahPreparedRakah>();
}


[Serializable]
public class KhatmahSaveBatch
{
    public int khatmahNumber;
    public bool replaceManualRecitations;

    public List<KhatmahSavePrayerEntry> prayers =
        new List<KhatmahSavePrayerEntry>();
    public DateTime ramadanStartDate;
    public int ramadanDayCount;
    public KhatmahDistributionConfig settings;
    public int taraweehTasleemCount;
    public int qiyamTasleemCount;
}



[Serializable]
public class KhatmahSavePrayerEntry
{
    public DateTime gregorianDate;
    public DateTime databaseDayDate; // ������

    public int ramadanDay;
    public int targetHijriMonth;
    public int targetHijriYear;
    public int? targetHijriDay;
    public bool requiresPreviousMonthResolution;
    public string prayerName;
    public string prayerTime;
    public string iqamaTime;
    public int? tasleemCount;

    public List<KhatmahPreparedRakah> rakahs =
        new List<KhatmahPreparedRakah>();
}

[Serializable]
public class KhatmahPreparedRakah
{
    public KhatmahReadingSlot slot;

    public int rakahNumber;
    public int? tasleemNumber;
    public int rakahWithinTasleem;

    public List<KhatmahAyahRange> ranges;
}

public class KhatmahScheduleSaveManager : MonoBehaviour
{

    [Header("Quran Database")]
    [SerializeField]
    private DatabaseManager quranDatabase;

    public bool TryPreparePlan(
        KhatmahCardUI card,
        int ramadanDayCount,
        DateTime ramadanStartDate,
        out KhatmahSavePlan plan,
        out string error)
    {
        return TryPreparePlan(card, ramadanDayCount, ramadanStartDate, out plan, out error, null);
    }

    internal bool TryPreparePlan(
        KhatmahCardUI card,
        int ramadanDayCount,
        DateTime ramadanStartDate,
        out KhatmahSavePlan plan,
        out string error,
        KhatmahQuranDistributionEngine.QuranSnapshot snapshot)
    {
        plan = null;
        error = "";

        // 1. Validate card.
        if (card == null || !card.IsBasicSetupValid())
        {
            error = "������� ������ ��� ������.";
            return false;
        }

        // 2. Quran database must be ready.
        if (quranDatabase == null || !quranDatabase.IsReady)
        {
            error = "����� ������ ������ ��� �����.";
            return false;
        }

        KhatmahDistributionConfig config =
            card.GetDistributionConfig();

        int taraweehRakahs =
            card.TaraweehReadingRakahs;

        int qiyamRakahs =
            card.QiyamReadingRakahs;

        // 3. Validate selected night prayer rakahs.
        if (config.selectedPrayers.Contains("Taraweeh") &&
            (taraweehRakahs < 2 || taraweehRakahs % 2 != 0))
        {
            error = "��� ����� �������� ��� ����.";
            return false;
        }

        if (config.selectedPrayers.Contains("Qiyam") &&
            (qiyamRakahs < 2 || qiyamRakahs % 2 != 0))
        {
            error = "��� ����� ������ ��� ����.";
            return false;
        }

        var rakahCounts = new Dictionary<string, int>
        {
            { "Taraweeh", taraweehRakahs },
            { "Qiyam", qiyamRakahs }
        };

        // 4. Build the real Quran distribution.
        List<KhatmahAssignedReading> readings;

        bool quranSuccess =
            KhatmahQuranDistributionEngine.TryBuildDistribution(
                quranDatabase,
                config,
                ramadanDayCount,
                ramadanStartDate,
                rakahCounts,
                out readings,
                out error,
                snapshot
            );

        if (!quranSuccess ||
            readings == null ||
            readings.Count == 0)
        {
            if (string.IsNullOrEmpty(error))
                error = "���� ����� ����� ������.";

            return false;
        }

        List<KhatmahRakahAssignment> rakahs;

        bool rakahSuccess =
            KhatmahRakahDistributionEngine.TryDistribute(
                readings,
                rakahCounts,
                out rakahs,
                out error
            );

        if (!rakahSuccess ||
            rakahs == null ||
            rakahs.Count == 0)
        {
            if (string.IsNullOrEmpty(error))
                error = "���� ����� ������� ��� �������.";

            return false;
        }
        var preparedRakahs = PrepareRakahs(rakahs);

        if (preparedRakahs == null ||
            preparedRakahs.Count != rakahs.Count)
        {
            error = "���� ����� ������ ������� �����.";
            return false;
        }
        // 6. Prepare a plan in memory.
        plan = new KhatmahSavePlan
        {

            preparedRakahs = preparedRakahs,
            khatmahNumber = card.KhatmahNumber,
            ramadanStartDate = ramadanStartDate,
            ramadanDayCount = ramadanDayCount,
            config = config,

            taraweehTasleemCount = taraweehRakahs / 2,
            qiyamTasleemCount = qiyamRakahs / 2,

            readings = readings,
            rakahs = rakahs

        };

        if (!ValidatePreparedRakahs(plan, out error))
        {
            plan = null;
            return false;
        }

        plan.preparedPrayers = PreparePrayers(plan);

        if (plan.preparedPrayers == null ||
            plan.preparedPrayers.Count == 0)
        {
            error = "���� ����� ����� ������.";
            plan = null;
            return false;
        }
        if (!ValidatePreparedPrayers(plan, out error))
        {
            plan = null;
            return false;
        }

        Debug.Log(
            "[Khatmah Prepared Prayers] Count=" +
            plan.preparedPrayers.Count
        );


        Debug.Log(
            "[Khatmah Save Preparation] READY" +
            " | Khatmah=" + plan.khatmahNumber +
            " | Quran Readings=" + readings.Count +
            " | Rakah Assignments=" + rakahs.Count +
            " | Taraweeh Tasleems=" +
                plan.taraweehTasleemCount +
            " | Qiyam Tasleems=" +
                plan.qiyamTasleemCount
        );

        return true;
    }

    private List<KhatmahPreparedRakah> PrepareRakahs(
        List<KhatmahRakahAssignment> assignments)
    {
        var prepared = new List<KhatmahPreparedRakah>();

        foreach (var assignment in assignments)
        {
            if (assignment == null || assignment.slot == null ||
                assignment.ranges == null ||
                assignment.ranges.Count == 0)
            {
                return null;
            }

            string prayer = assignment.slot.prayerName;

            bool isNightPrayer =
                prayer == "Taraweeh" || prayer == "Qiyam";

            int number = assignment.rakahNumber;

            prepared.Add(new KhatmahPreparedRakah
            {
                slot = assignment.slot,

                rakahNumber = number,

                tasleemNumber = isNightPrayer
                    ? (int?)((number + 1) / 2)
                    : null,

                rakahWithinTasleem = isNightPrayer
                    ? ((number - 1) % 2) + 1
                    : number,

                ranges = new List<KhatmahAyahRange>(
                    assignment.ranges)
            });
        }

        return prepared;
    }

    private bool ValidatePreparedRakahs(
        KhatmahSavePlan plan,
        out string error)
    {
        error = "";

        if (plan == null ||
            plan.preparedRakahs == null ||
            plan.preparedRakahs.Count == 0)
        {
            error = "�� ���� ����� �����.";
            return false;
        }

        foreach (var rakah in plan.preparedRakahs)
        {
            if (rakah == null || rakah.slot == null)
            {
                error = "���� ���� ��� ���� �� ���.";
                return false;
            }

            bool validRamadanDay =
       rakah.slot.day >= 1 &&
       rakah.slot.day <= plan.ramadanDayCount;

            bool validFirstNight =
                rakah.slot.day == 0 &&
                rakah.slot.isPreRamadanNight &&
                rakah.slot.prayerName == "Taraweeh";

            if (!validRamadanDay && !validFirstNight)
            {
                error =
                    "��� ��� ����� ��� ����: " +
                    rakah.slot.day +
                    " | Prayer=" + rakah.slot.prayerName +
                    " | PreRamadanNight=" + rakah.slot.isPreRamadanNight;

                return false;
            }

            if (rakah.rakahNumber < 1 ||
                rakah.ranges == null ||
                rakah.ranges.Count == 0)
            {
                error = "���� ���� ��� ����� �����.";
                return false;
            }

            string prayer = rakah.slot.prayerName;

            if (prayer == "Taraweeh" || prayer == "Qiyam")
            {
                if (!rakah.tasleemNumber.HasValue ||
                    rakah.tasleemNumber.Value < 1 ||
                    rakah.rakahWithinTasleem < 1 ||
                    rakah.rakahWithinTasleem > 2)
                {
                    error = "����� ��������� ��� ����.";
                    return false;
                }
            }
            else if (rakah.tasleemNumber.HasValue)
            {
                error = "���� ������ ����� ��� ��� ������.";
                return false;
            }
        }

        return true;
    }

    private List<KhatmahPreparedPrayer> PreparePrayers(
        KhatmahSavePlan plan)
    {
        var prayers = new List<KhatmahPreparedPrayer>();

        foreach (KhatmahPreparedRakah rakah in plan.preparedRakahs)
        {
            if (rakah == null || rakah.slot == null)
                return null;

            KhatmahReadingSlot slot = rakah.slot;

            // ���� ����� ��� ������ ������ �� ��� ����.
            KhatmahPreparedPrayer prayer = prayers.Find(p =>
                p.gregorianDate.Date == slot.gregorianDate.Date &&
                p.prayerName == slot.prayerName &&
                p.ramadanDay == slot.day
            );

            if (prayer == null)
            {
                bool isTaraweeh = slot.prayerName == "Taraweeh";
                bool isQiyam = slot.prayerName == "Qiyam";

                prayer = new KhatmahPreparedPrayer
                {
                    gregorianDate = slot.gregorianDate.Date,
                    ramadanDay = slot.day,
                    prayerName = slot.prayerName,
                    tasleemCount = isTaraweeh
                        ? (int?)plan.taraweehTasleemCount
                        : isQiyam
                            ? (int?)plan.qiyamTasleemCount
                            : null
                };

                prayers.Add(prayer);
            }

            prayer.rakahs.Add(rakah);
        }

        return prayers;
    }

    private bool ValidatePreparedPrayers(
        KhatmahSavePlan plan,
        out string error)
    {
        error = "";

        if (plan == null ||
            plan.preparedPrayers == null ||
            plan.preparedPrayers.Count == 0)
        {
            error = "�� ���� ����� �����.";
            return false;
        }

        int totalRakahs = 0;
        var uniquePrayers = new HashSet<string>();

        foreach (var prayer in plan.preparedPrayers)
        {
            if (prayer == null || prayer.rakahs == null)
            {
                error = "���� ���� ��� ������ �����.";
                return false;
            }

            string key = prayer.gregorianDate.ToString("yyyy-MM-dd")
                + "|" + prayer.prayerName;

            if (!uniquePrayers.Add(key))
            {
                error = "���� ���� ����� �� ����� ����.";
                return false;
            }

            bool isNight = prayer.prayerName == "Taraweeh" ||
                           prayer.prayerName == "Qiyam";

            int expectedReadingRakahs = isNight
                ? (prayer.tasleemCount ?? 0) * 2
                : 2;

            if (prayer.rakahs.Count != expectedReadingRakahs)
            {
                error = "��� ����� ������� ��� ����� �� "
                    + prayer.prayerName + " ��� "
                    + prayer.ramadanDay;
                return false;
            }

            for (int i = 0; i < prayer.rakahs.Count; i++)
            {
                var rakah = prayer.rakahs[i];

                if (rakah == null ||
                    rakah.rakahNumber != i + 1 ||
                    rakah.ranges == null ||
                    rakah.ranges.Count == 0)
                {
                    error = "����� ������� �� �������� ��� ����.";
                    return false;
                }

                if (isNight)
                {
                    int expectedTasleem = (i / 2) + 1;
                    int expectedWithinTasleem = (i % 2) + 1;

                    if (rakah.tasleemNumber != expectedTasleem ||
                        rakah.rakahWithinTasleem !=
                            expectedWithinTasleem)
                    {
                        error = "����� ��������� ��� ������.";
                        return false;
                    }
                }
            }

            totalRakahs += prayer.rakahs.Count;
        }

        if (totalRakahs != plan.preparedRakahs.Count)
        {
            error = "��� ������� ������� ��� �����.";
            return false;
        }

        Debug.Log(
            "[Khatmah Final Validation] PASS" +
            " | Prayers=" + plan.preparedPrayers.Count +
            " | Reading Rakahs=" + totalRakahs
        );

        return true;
    }

    private string BuildCheckPrayersJson(KhatmahSaveBatch batch)
    {
        var prayers = new List<object>();

        foreach (var prayer in batch.prayers)
        {
            prayers.Add(new
            {
                gregorianDate = prayer.gregorianDate.ToString("yyyy-MM-dd"),
                prayerName = prayer.prayerName
            });
        }

        return Newtonsoft.Json.JsonConvert.SerializeObject(prayers);
    }

    public bool TryBuildSaveBatch(
        KhatmahSavePlan plan,
        out KhatmahSaveBatch batch,
        out string error)
    {
        batch = null;
        error = "";

        if (plan == null ||
            plan.preparedPrayers == null ||
            plan.preparedPrayers.Count == 0)
        {
            error = "�� ���� ��� ����� �����.";
            return false;
        }

        var result = new KhatmahSaveBatch
        {
            settings = plan.config,
            taraweehTasleemCount = plan.taraweehTasleemCount,
            qiyamTasleemCount = plan.qiyamTasleemCount,
            khatmahNumber = plan.khatmahNumber,
            replaceManualRecitations = false,
            ramadanStartDate = plan.ramadanStartDate.Date,
            ramadanDayCount = plan.ramadanDayCount
        };
        // ������ ������� �� ����� ����� ������ ����� �������
        // ����� ������ ������� ��� ����� �����.
        UmAlQuraCalendar hijriCalendar = new UmAlQuraCalendar();

        int ramadanHijriYear;

        try
        {
            ramadanHijriYear = hijriCalendar.GetYear(
                plan.ramadanStartDate.Date.AddDays(10)
            );
        }
        catch (ArgumentOutOfRangeException)
        {
            error = "���� ����� ����� ������� ������.";
            return false;
        }

        foreach (var prayer in plan.preparedPrayers)
        {
            if (prayer == null ||
                prayer.rakahs == null ||
                prayer.rakahs.Count == 0)
            {
                error = "���� ���� ��� ������.";
                return false;
            }

            if (prayer.gregorianDate == DateTime.MinValue)
            {
                error = "����� ���� ������� ��� ����.";
                return false;
            }

            // ����� ��� ������� ������ ���� ����
            // ���� �����ɡ ��� ��� ���� ����� ������.

            bool isFirstNight =
                prayer.ramadanDay == 0 &&
                prayer.prayerName == "Taraweeh" &&
                prayer.rakahs.Count > 0 &&
                prayer.rakahs[0].slot != null &&
                prayer.rakahs[0].slot.isPreRamadanNight;

            DateTime expectedDate = isFirstNight
                ? plan.ramadanStartDate.Date.AddDays(-1)
                : plan.ramadanStartDate.Date.AddDays(
                    prayer.ramadanDay - 1
                );

            if ((!isFirstNight &&
                 (prayer.ramadanDay < 1 ||
                  prayer.ramadanDay > plan.ramadanDayCount)) ||
                prayer.gregorianDate.Date != expectedDate)
            {
                error = "����� ������ ��� ����� ���� �����: " +
                        prayer.prayerName;
                return false;
            }

            int targetMonth = 9;
            int targetDay = prayer.ramadanDay;

            if (isFirstNight)
            {
                DateTime firstNightDate =
                    prayer.gregorianDate.Date;

                targetMonth =
                    hijriCalendar.GetMonth(firstNightDate);

                targetDay =
                    hijriCalendar.GetDayOfMonth(firstNightDate);

                // ��� �� ����� ����� �������� �� ���� ������.
                if (targetMonth != 8 ||
                    targetDay < 29 ||
                    targetDay > 30 ||
                    hijriCalendar.GetYear(firstNightDate) != ramadanHijriYear)
                {
                    error =
                        "����� ������ ������ �� ����� ��� ����� �� ����� ������.";
                    return false;
                }
            }

     
            if (isFirstNight)
            {
                DateTime firstNightDate = prayer.gregorianDate.Date;

                targetMonth = hijriCalendar.GetMonth(firstNightDate);
                targetDay = hijriCalendar.GetDayOfMonth(firstNightDate);

                if (targetMonth != 8 ||
                    targetDay < 29 ||
                    targetDay > 30 ||
                    hijriCalendar.GetYear(firstNightDate) != ramadanHijriYear)
                {
                    error =
                        "����� ������ ������ �� ����� ��� ����� �� ����� ������.";
                    return false;
                }
            }

            var entry = new KhatmahSavePrayerEntry
            {
                gregorianDate = prayer.gregorianDate.Date,
                databaseDayDate = prayer.gregorianDate.Date,

                ramadanDay = prayer.ramadanDay,
                prayerName = prayer.prayerName,
                prayerTime = null,
                iqamaTime = null,
                tasleemCount = prayer.tasleemCount,

                targetHijriYear = ramadanHijriYear,
                targetHijriMonth = targetMonth,
                targetHijriDay = targetDay,
                requiresPreviousMonthResolution = false,

                rakahs = new List<KhatmahPreparedRakah>(
                    prayer.rakahs
                )
            };
            result.prayers.Add(entry);
        }

        // Match the DB key used by khatmah_commit: (Hijri day, prayer).
        // Especially important for the Taraweeh night before Ramadan.
        var databaseKeys = new HashSet<string>();
        foreach (var entry in result.prayers)
        {
            string key =
                entry.targetHijriYear + "|" +
                entry.targetHijriMonth + "|" +
                entry.targetHijriDay + "|" +
                entry.prayerName; if (!databaseKeys.Add(key))
            {
                error = "����� �� ����� ������: ������ " + entry.prayerName +
                        " ����� �� ��� ����� " + entry.targetHijriDay +
                        ". �� ���� ��� ����� ��� ����� ����� ������.";
                return false;
            }
        }

        batch = result;

        Debug.Log(
            "[Khatmah Save Batch] READY" +
            " | Khatmah=" + batch.khatmahNumber +
            " | Prayers=" + batch.prayers.Count
        );

        return true;
    }

    public IEnumerator CheckSaveBatchCoroutine(
        KhatmahSaveBatch batch,
        long mosqueId,
        string supabaseUrl,
        string publishableKey)
    {
        if (batch == null ||
            batch.prayers == null ||
            batch.prayers.Count == 0 ||
            mosqueId <= 0)
        {
            Debug.LogError("[Khatmah Check] Invalid batch or mosque.");
            yield break;
        }

        string token = PlayerPrefs.GetString("access_token", "");

        if (string.IsNullOrWhiteSpace(token))
        {
            Debug.LogError("[Khatmah Check] Access token missing.");
            yield break;
        }

        string prayersJson = BuildCheckPrayersJson(batch);

        string body = Newtonsoft.Json.JsonConvert.SerializeObject(
            new
            {
                p_mosque_id = mosqueId,
                p_prayers = JArray.Parse(prayersJson)
            }
        );

        string url = "https://" + supabaseUrl +
            ".supabase.co/rest/v1/rpc/khatmah_check_save";

        using (UnityWebRequest request =
            new UnityWebRequest(url, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(
                Encoding.UTF8.GetBytes(body)
            );

            request.downloadHandler = new DownloadHandlerBuffer();

            request.SetRequestHeader(
                "Content-Type", "application/json"
            );

            request.SetRequestHeader(
                "apikey", publishableKey
            );

            request.SetRequestHeader(
                "Authorization", "Bearer " + token
            );

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError(
                    "[Khatmah Check] FAILED" +
                    " | HTTP=" + request.responseCode +
                    " | Response=" + request.downloadHandler.text
                );

                yield break;
            }

            JObject response;

            try
            {
                response = JObject.Parse(
                    request.downloadHandler.text
                );
            }
            catch (System.Exception ex)
            {
                Debug.LogError(
                    "[Khatmah Check] Invalid response: " + ex.Message
                );
                yield break;
            }

            int checkedCount = (int?)response["checked"] ?? 0;

            Debug.Log(
                "[Khatmah Check] SUCCESS | Checked=" + checkedCount
            );

            JArray results = response["results"] as JArray;

            if (results == null)
            {
                Debug.LogError("[Khatmah Check] Results missing.");
                yield break;
            }

            foreach (JToken result in results)
            {
                Debug.Log(
                    "[Khatmah Check] " +
                    result["date"] + " | " +
                    result["prayerName"] + " | " +
                    result["status"]
                );
            }
        }
    }


    private IEnumerator FillFardPrayerTimesCoroutine(
        KhatmahSaveBatch batch,
        Action<bool> onFinished)
    {
        PrayerTimesManager manager = PrayerTimesManager.Instance;

        if (manager == null || batch == null || batch.prayers == null)
        {
            Debug.LogError("[Khatmah Times] Missing manager or batch.");
            onFinished?.Invoke(false);
            yield break;
        }

        int settingsSession = PrayerSettingsSync.SessionGeneration;
        long settingsMosque = PrayerSettingsSync.MosqueId;
        var offsets = PrayerSettingsSync.IqamaReady ? PrayerSettingsSync.Iqama : null;
        var cachedDates =
            new Dictionary<DateTime, PrayerTimesManager.PrayerTimesForDate>();

        foreach (var prayer in batch.prayers)
        {
            if (prayer == null)
            {
                onFinished?.Invoke(false);
                yield break;
            }

            bool isFard =
                prayer.prayerName == "Fajr" ||
                prayer.prayerName == "Dhuhr" ||
                prayer.prayerName == "Asr" ||
                prayer.prayerName == "Maghrib" ||
                prayer.prayerName == "Isha";
            if (prayer.prayerName == "Qiyam")
            {
                prayer.prayerTime = "01:00:00";
                continue;
            }

            if (!isFard && prayer.prayerName != "Taraweeh")
            {
                Debug.LogError(
                    "[Khatmah Times] Unknown prayer: " +
                    prayer.prayerName
                );

                onFinished?.Invoke(false);
                yield break;
            }

            DateTime date = prayer.gregorianDate.Date;

            if (!cachedDates.TryGetValue(date, out var times))
            {
                bool completed = false;
                bool loaded = false;
                PrayerTimesManager.PrayerTimesForDate result = null;

                manager.GetPrayerTimesForDate(
                    date,
                    (success, response) =>
                    {
                        loaded = success;
                        result = response;
                        completed = true;
                    }
                );

                yield return new WaitUntil(() => completed);

                if (!loaded || result == null)
                {
                    Debug.LogError(
                        "[Khatmah Times] Failed: " +
                        date.ToString("yyyy-MM-dd")
                    );

                    onFinished?.Invoke(false);
                    yield break;
                }

                times = result;
                cachedDates.Add(date, times);
            }

            DateTime adhan;

            switch (prayer.prayerName)
            {
                case "Fajr": adhan = times.fajr; break;
                case "Dhuhr": adhan = times.dhuhr; break;
                case "Asr": adhan = times.asr; break;
                case "Maghrib": adhan = times.maghrib; break;
                case "Isha":
                    adhan = times.isha;
                    break;

                case "Taraweeh":
                    if (offsets == null || !PrayerSettingsSync.IqamaReady ||
                        settingsSession != PrayerSettingsSync.SessionGeneration ||
                        settingsMosque != PrayerSettingsSync.MosqueId)
                    {
                        onFinished?.Invoke(false);
                        yield break;
                    }
                    int ishaDelay = offsets.isha_minutes;

                    adhan = times.isha.AddMinutes(ishaDelay + 20);
                    break;

                default:
                    onFinished?.Invoke(false);
                    yield break;
            }

            prayer.prayerTime = adhan.ToString(
                "HH:mm:ss",
                System.Globalization.CultureInfo.InvariantCulture
            );

            Debug.Log(
                "[Khatmah Times] " +
                date.ToString("yyyy-MM-dd") +
                " | " + prayer.prayerName +
                " | " + prayer.prayerTime
            );
        }

        onFinished?.Invoke(true);
    }


    public IEnumerator PrepareBatchTimesCoroutine(
        KhatmahSaveBatch batch,
        Action<bool> onFinished)
    {
        if (batch == null ||
            batch.prayers == null ||
            batch.prayers.Count == 0)
        {
            Debug.LogError("[Khatmah Times] Invalid batch.");
            onFinished?.Invoke(false);
            yield break;
        }

        bool completed = false;
        bool succeeded = false;

        yield return StartCoroutine(
            FillFardPrayerTimesCoroutine(
                batch,
                success =>
                {
                    succeeded = success;
                    completed = true;
                }
            )
        );

        if (!completed || !succeeded)
        {
            Debug.LogError("[Khatmah Times] Preparation failed.");
            onFinished?.Invoke(false);
            yield break;
        }


        string nightTimeError;

        if (!ValidateNightPrayerTimes(batch, out nightTimeError))
        {
            Debug.LogError(
                "[Khatmah Times] " + nightTimeError
            );

            onFinished?.Invoke(false);
            yield break;
        }

        Debug.Log(
            "[Khatmah Times] READY | Fard times prepared" +
            " | Night times validated"
        );

        onFinished?.Invoke(true);

    }

    private bool ValidateNightPrayerTimes(
        KhatmahSaveBatch batch,
        out string error)
    {
        error = "";

        if (batch == null || batch.prayers == null)
        {
            error = "������ ������ ��� �����.";
            return false;
        }

        foreach (var prayer in batch.prayers)
        {
            if (prayer == null)
            {
                error = "���� ���� ��� �����.";
                return false;
            }

            bool isNight =
                prayer.prayerName == "Taraweeh" ||
                prayer.prayerName == "Qiyam";

            if (!isNight)
                continue;

            // ���� �� ���� ����� ������ ���.
            // ��� ����� ������� ��� ������ ������� �����ǡ
            // �� ���� ����� ������� ��� ���� ���� �����.
            if (string.IsNullOrWhiteSpace(prayer.prayerTime))
                continue;

            DateTime parsed;

            if (!DateTime.TryParseExact(
                prayer.prayerTime,
                "HH:mm:ss",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None,
                out parsed))
            {
                error = "��� ��� ���� ����� " +
                        prayer.prayerName;
                return false;
            }
        }

        return true;
    }

    private string BuildSavePayloadJson(
        KhatmahSaveBatch batch)
    {
        if (batch == null || batch.prayers == null)
            return null;

        var prayers = new List<object>();

        foreach (var prayer in batch.prayers)
        {
            var rakahs = new List<object>();

            foreach (var rakah in prayer.rakahs)
            {
                var ranges = new List<object>();

                foreach (var range in rakah.ranges)
                {
                    ranges.Add(new
                    {
                        surahNumber = range.surahNumber,
                        startAyah = range.startAyah,
                        endAyah = range.endAyah
                    });
                }

                rakahs.Add(new
                {
                    rakahNumber = rakah.rakahNumber,
                    tasleemNumber = rakah.tasleemNumber,
                    rakahWithinTasleem = rakah.rakahWithinTasleem,
                    ranges = ranges
                });
            }

            prayers.Add(new
            {
                gregorianDate =
                    prayer.gregorianDate.ToString("yyyy-MM-dd"),
                databaseDayDate =
    prayer.databaseDayDate.ToString("yyyy-MM-dd"),
                ramadanDay = prayer.ramadanDay,
                hijriYear = prayer.targetHijriYear,
                hijriMonth = prayer.targetHijriMonth,
                hijriDay = prayer.targetHijriDay,
                requiresPreviousMonthResolution =
                    prayer.requiresPreviousMonthResolution,
                prayerName = prayer.prayerName,
                prayerTime = prayer.prayerTime,
                iqamaTime = prayer.iqamaTime,
                tasleemCount = prayer.tasleemCount,
                rakahs = rakahs
            });
        }


        return Newtonsoft.Json.JsonConvert.SerializeObject(
            new
            {
                settings = new
                {
                    distribution = batch.settings,
                    usesAutomaticCompletion = false,
                    taraweehTasleemCount = batch.taraweehTasleemCount,
                    qiyamTasleemCount = batch.qiyamTasleemCount
                },
                khatmahNumber = batch.khatmahNumber,
                ramadanStartDate =
                    batch.ramadanStartDate.ToString("yyyy-MM-dd"),
                ramadanDayCount = batch.ramadanDayCount,
                prayers = prayers
            }
        );

    }

    private bool ValidateBatchForCommit(
        KhatmahSaveBatch batch,
        out string error)
    {
        error = "";

        if (batch == null ||
            batch.prayers == null ||
            batch.prayers.Count == 0)
        {
            error = "�� ���� ����� ����� �����.";
            return false;
        }

        var uniquePrayers = new HashSet<string>();

        foreach (var prayer in batch.prayers)
        {
            if (prayer == null)
            {
                error = "���� ���� ��� �����.";
                return false;
            }

            string key =
                prayer.gregorianDate.ToString("yyyy-MM-dd") +
                "|" + prayer.prayerName;

            if (!uniquePrayers.Add(key))
            {
                error = "���� ���� �����: " + key;
                return false;
            }

            if (prayer.targetHijriYear <= 0 ||
                prayer.targetHijriMonth < 1 ||
                prayer.targetHijriMonth > 12)
            {
                error = "������� ������ ��� �����.";
                return false;
            }

            // The first pre-Ramadan night still requires
            // official date resolution before commit.
            if (prayer.requiresPreviousMonthResolution ||
                !prayer.targetHijriDay.HasValue)
            {
                error = "���� ����� ����� ������ ����� ����� ������.";
                return false;
            }

            if (prayer.targetHijriDay.Value < 1 ||
                prayer.targetHijriDay.Value > 30)
            {
                error = "��� ����� ������ ��� ����.";
                return false;
            }

            if (prayer.rakahs == null ||
                prayer.rakahs.Count == 0)
            {
                error = "����� ���� ������� ��� ������.";
                return false;
            }

            foreach (var rakah in prayer.rakahs)
            {
                if (rakah == null ||
                    rakah.ranges == null ||
                    rakah.ranges.Count == 0)
                {
                    error = "���� ���� ���� ����� �����.";
                    return false;
                }
            }
        }

        Debug.Log(
            "[Khatmah Commit Validation] READY | Prayers=" +
            batch.prayers.Count
        );

        return true;
    }

    private bool TryResolveFirstRamadanNight(
        KhatmahSaveBatch batch,
        DateTime confirmedRamadanStart,
        int confirmedShabanLastDay,
        out string error)
    {
        error = "";

        if (batch == null || batch.prayers == null ||
            confirmedShabanLastDay < 29 ||
            confirmedShabanLastDay > 30)
        {
            error = "������ ����� ����� �� ����� ����� ��� ������.";
            return false;
        }

        foreach (var prayer in batch.prayers)
        {
            if (!prayer.requiresPreviousMonthResolution)
                continue;

            if (prayer.prayerName != "Taraweeh" ||
                prayer.ramadanDay != 0 ||
                prayer.gregorianDate.Date !=
                    confirmedRamadanStart.Date.AddDays(-1))
            {
                error = "����� ������ ������ ������ ��� ����.";
                return false;
            }

            prayer.targetHijriMonth = 8;
            prayer.targetHijriDay = confirmedShabanLastDay;
            prayer.requiresPreviousMonthResolution = false;
        }

        return true;
    }

    // =========================================================================
    // Supabase integration. Write calls are deliberately disabled until the
    // production RPCs have passed a transactional test on isolated test data.
    // =========================================================================
    [Header("Khatmah RPC Safety")]
    [SerializeField] private bool enableKhatmahWrites = false;
    private bool khatmahRpcBusy;

    private string BuildRpcUrl(string projectReference, string route)
    {
        if (string.IsNullOrWhiteSpace(projectReference)) return null;
        string host = projectReference.Trim().TrimEnd('/');
        if (!host.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            host = "https://" + host + ".supabase.co";
        return host + "/rest/v1/" + route;
    }

    private UnityWebRequest MakeAuthenticatedRequest(
        string url, string method, string apiKey, string body = null)
    {
        var request = new UnityWebRequest(url, method);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("apikey", apiKey);
        request.SetRequestHeader("Authorization",
            "Bearer " + PlayerPrefs.GetString("access_token", ""));
        request.SetRequestHeader("Accept", "application/json");
        if (body != null)
        {
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
            request.SetRequestHeader("Content-Type", "application/json");
        }
        return request;
    }

    public IEnumerator CommitBatchCoroutine(
        KhatmahSaveBatch batch, long mosqueId, string supabaseUrl,
        string publishableKey, Action<bool, string, string> onFinished)
    {
        if (!enableKhatmahWrites)
        {
            onFinished?.Invoke(false, null,
                "��� ������ ���� ��� ������ ������ Supabase �����.");
            yield break;
        }
        if (khatmahRpcBusy)
        {
            onFinished?.Invoke(false, null, "���� ����� ���� ��� �������.");
            yield break;
        }
        string error = "";
        if (mosqueId <= 0 || !ValidateBatchForCommit(batch, out error))
        {
            onFinished?.Invoke(false, null,
                mosqueId <= 0 ? "��� ������ ��� ����." : error);
            yield break;
        }
        if (string.IsNullOrWhiteSpace(PlayerPrefs.GetString("access_token", "")) ||
            string.IsNullOrWhiteSpace(publishableKey))
        {
            onFinished?.Invoke(false, null, "���� ������ ��� �����.");
            yield break;
        }

        string payload = BuildSavePayloadJson(batch);
        string body = Newtonsoft.Json.JsonConvert.SerializeObject(new
        {
            p_mosque_id = mosqueId,
            p_payload = JObject.Parse(payload)
        });
        bool isTest = RamadanEvaluationClock.IsEnabled;

        if (isTest &&
            (!IsEditorKhatmahTestAllowed(mosqueId) ||
             batch.ramadanStartDate.Date !=
                 RamadanEvaluationClock.RamadanStart.Date))
        {
            onFinished?.Invoke(
                false,
                null,
                "���� �����: ������� ������ �� ����� ��� ������ �����."
            );

            yield break;
        }

        string url = BuildRpcUrl(
            supabaseUrl,
            isTest
                ? "rpc/khatmah_commit_test"
                : "rpc/khatmah_commit"
        ); if (url == null)
        {
            onFinished?.Invoke(false, null, "���� Supabase ��� ����.");
            yield break;
        }
        khatmahRpcBusy = true;
        using (var request = MakeAuthenticatedRequest(url, "POST", publishableKey, body))
        {
            yield return request.SendWebRequest();
            string responseText = request.downloadHandler.text;
            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("[Khatmah Commit] HTTP=" + request.responseCode +
                               " | " + responseText);
                onFinished?.Invoke(false, null, responseText);
            }
            else
            {
                try
                {
                    JObject response = JObject.Parse(responseText);
                    bool success = (bool?)response["success"] == true;
                    string id = (string)response["khatmahId"];
                    onFinished?.Invoke(success, id,
                        success ? "�� ����� ������ �����." : responseText);
                }
                catch (Exception ex)
                {
                    onFinished?.Invoke(false, null, "������� ��� �����: " + ex.Message);
                }
            }
        }
        khatmahRpcBusy = false;
    }

    public IEnumerator DeleteKhatmahCoroutine(
        string khatmahId, string supabaseUrl, string publishableKey,
        Action<bool, string> onFinished)
    {
        if (!enableKhatmahWrites)
        {
            onFinished?.Invoke(false, "��� ������ ���� ��� ������ ��������� ������.");
            yield break;
        }
        Guid parsed;
        if (!Guid.TryParse(khatmahId, out parsed))
        {
            onFinished?.Invoke(false, "����� ������ ��� ����.");
            yield break;
        }
        if (khatmahRpcBusy)
        {
            onFinished?.Invoke(false, "���� ����� ���� ��� �������.");
            yield break;
        }
        string url = BuildRpcUrl(supabaseUrl, "rpc/khatmah_delete_scoped");
        if (url == null || string.IsNullOrWhiteSpace(publishableKey) ||
            string.IsNullOrWhiteSpace(PlayerPrefs.GetString("access_token", "")))
        {
            onFinished?.Invoke(false, "������� ������� ��� ������.");
            yield break;
        }
        string body = Newtonsoft.Json.JsonConvert.SerializeObject(new
        {
            p_khatmah_id = khatmahId
        });
        khatmahRpcBusy = true;
        using (var request = MakeAuthenticatedRequest(url, "POST", publishableKey, body))
        {
            yield return request.SendWebRequest();
            string responseText = request.downloadHandler.text;
            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("[Khatmah Delete] HTTP=" + request.responseCode +
                               " | " + responseText);
                onFinished?.Invoke(false, responseText);
            }
            else
            {
                try
                {
                    JObject response = JObject.Parse(responseText);
                    bool success = (bool?)response["success"] == true;
                    onFinished?.Invoke(success,
                        success ? "�� ��� ������ �������� ����� �������." : responseText);
                }
                catch (Exception ex)
                {
                    onFinished?.Invoke(false, "������� ��� �����: " + ex.Message);
                }
            }
        }
        khatmahRpcBusy = false;
    }

    // Read-only query for approved khatmah cards after reopening the app.
    // This needs SELECT permissions/RLS or an authorized read RPC on Supabase.
    public IEnumerator LoadActiveKhatmahCoroutine(
        long mosqueId, string supabaseUrl, string publishableKey,
        Action<bool, JArray, string> onFinished)
    {
        if (mosqueId <= 0 ||
            string.IsNullOrWhiteSpace(PlayerPrefs.GetString("access_token", "")))
        {
            onFinished?.Invoke(false, null, "��� ������ �� ���� ������ ��� ����.");
            yield break;
        }
        string route = "khatmah_plan?select=khatmah_id,khatmah_number,ramadan_start_date," +
                       "ramadan_day_count,settings,status" +
                       "&mosque_id=eq." + mosqueId + "&status=eq.active" +
                       "&order=khatmah_number.asc";
        string url = BuildRpcUrl(supabaseUrl, route);
        if (url == null)
        {
            onFinished?.Invoke(false, null, "���� Supabase ��� ����.");
            yield break;
        }
        using (var request = MakeAuthenticatedRequest(url, "GET", publishableKey))
        {
            yield return request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success)
            {
                onFinished?.Invoke(false, null,
                    "HTTP " + request.responseCode + ": " + request.downloadHandler.text);
            }
            else
            {
                try
                {
                    JArray rows = JArray.Parse(request.downloadHandler.text);
                    onFinished?.Invoke(true, rows, null);
                }
                catch (Exception ex)
                {
                    onFinished?.Invoke(false, null, ex.Message);
                }
            }
        }
    }
    public bool IsEditorKhatmahTestAllowed(long mosqueId)
    {
        return enableKhatmahWrites &&
               mosqueId == 29 &&
               RamadanEvaluationClock.IsAuthorizedAccount &&
               RamadanEvaluationClock.IsEnabled &&
               RamadanEvaluationClock.AnnouncementConfirmed;
    }
    public bool IsKhatmahOperationBusy => khatmahRpcBusy;
}
