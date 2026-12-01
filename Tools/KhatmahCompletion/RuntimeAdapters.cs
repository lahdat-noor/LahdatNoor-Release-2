using System;
using System.Collections.Generic;
using System.Reflection;
using Mono.Data.Sqlite;

namespace UnityEngine
{
    public class MonoBehaviour
    {
        protected object StartCoroutine(System.Collections.IEnumerator routine) => throw new NotSupportedException();
        protected T GetComponent<T>() where T : class => null;
    }
    public class ContextMenu : Attribute { public ContextMenu(string label) {} }
    public static class Application { public static string persistentDataPath, streamingAssetsPath; }
    public class SerializeField : Attribute {}
    public class Header : Attribute { public Header(string title) {} }
    public class WaitUntil { public WaitUntil(Func<bool> predicate) {} }
    public static class Debug
    {
        public static void Log(object message) {}
        public static void LogWarning(object message) => Console.Error.WriteLine(message);
        public static void LogError(object message) => Console.Error.WriteLine(message);
    }
    public static class PlayerPrefs
    {
        public static string GetString(string key, string fallback) => fallback;
        public static int GetInt(string key, int fallback) => fallback;
    }
    public struct Vector2Int
    {
        public int x, y;
        public Vector2Int(int x, int y) { this.x = x; this.y = y; }
    }
    public static class Mathf
    {
        public static int Clamp(int value, int min, int max) => Math.Min(Math.Max(value, min), max);
        public static int Max(int x, int y) => Math.Max(x, y);
        public static float Max(float x, float y) => Math.Max(x, y);
        public static int Min(int x, int y) => Math.Min(x, y);
        public static float Abs(float x) => Math.Abs(x);
        public static int CeilToInt(float x) => (int)Math.Ceiling(x);
    }
}

namespace UnityEngine.Networking
{
    public class UnityWebRequest : IDisposable
    {
        public enum Result { Success }
        public UnityWebRequest(string url, string method) {}
        public UploadHandlerRaw uploadHandler;
        public DownloadHandlerBuffer downloadHandler;
        public Result result;
        public long responseCode;
        public void SetRequestHeader(string key, string value) {}
        public object SendWebRequest() => throw new NotSupportedException();
        public void Dispose() {}
    }
    public class UploadHandlerRaw { public UploadHandlerRaw(byte[] body) {} }
    public class DownloadHandlerBuffer { public string text; }
}

public class PrayerTimesManager
{
    public static PrayerTimesManager Instance => throw new NotSupportedException();
    public class PrayerTimesForDate { public DateTime fajr, dhuhr, asr, maghrib, isha; }
    public void GetPrayerTimesForDate(DateTime date, Action<bool, PrayerTimesForDate> callback) =>
        throw new NotSupportedException();
}

public static class RamadanEvaluationClock
{
    public static bool IsEnabled => false;
    public static bool IsAuthorizedAccount => false;
    public static bool AnnouncementConfirmed => false;
    public static DateTime RamadanStart => throw new NotSupportedException();
}

public partial class KhatmahCardUI
{
    public KhatmahDistributionConfig Config;
    public int KhatmahNumber => Config.khatmahNumber;
    public int DisplayNumber => KhatmahNumber;
    public int TaraweehReadingRakahs { get; set; }
    public int QiyamReadingRakahs { get; set; }
    public bool IsApproved { get; set; }
    public bool WantsFirstTaraweeh => Config.includeFirstTaraweeh && Config.startDay == 1 && IsPrayerSelected("Taraweeh");
    public bool UsesAutomaticCompletion { get; set; }
    public int MonthDays { get; set; }
    private int maxRamadanDay => MonthDays;
    private int startDay { get => Config.startDay; set => Config.startDay = value; }
    private int endDay { get => Config.endDay; set => Config.endDay = value; }
    public void ApplyDraftPeriodForTest() => NormalizeDraftDays();
    private int StartSurahNumber => Config.startSurahNumber;
    private int StartAyahNumber => Config.startAyahNumber;
    private bool LightFardReadingEnabled => Config.lightFardReadingEnabled;
    private bool distributionIsValid, hasDistributionValidation;
    private string distributionValidationMessage;
    private readonly FeedbackLabel prayerFeedbackText = new FeedbackLabel();
    private readonly FeedbackLabel dayFeedbackText = new FeedbackLabel();
    private readonly object prayerFeedbackObject = null, dayFeedbackObject = null;
    private readonly Border validationBorder = new Border();
    private readonly int validBorderColor = 1, invalidBorderColor = 2, pendingBorderColor = 3;
    public string PrayerMessage => prayerFeedbackText.Text;
    public bool Rejected => hasDistributionValidation && !distributionIsValid;
    private sealed class FeedbackLabel { public string Text; }
    private sealed class Border { public bool enabled; public int effectColor; }
    private static void SetFeedback(object row, FeedbackLabel label, string message) => label.Text = message;
    private void RefreshLightFardPagesVisibility() {}
    private int GetLightFardPages() => Config.lightFardPages;
    public bool HasAnySelectedPrayer() => Config.selectedPrayers.Count > 0;
    private bool HasAnyFardPrayerSelected() => Config.selectedPrayers.Exists(p => p != "Taraweeh" && p != "Qiyam");
    public bool IsPrayerSelected(string prayer) => Config.selectedPrayers.Contains(prayer);
    internal void ApplyFirstTaraweehSetting(KhatmahDistributionConfig config) =>
        config.includeFirstTaraweeh = Config.includeFirstTaraweeh;

    public KhatmahDistributionConfig GetDistributionConfig() => new KhatmahDistributionConfig
    {
        khatmahNumber = Config.khatmahNumber,
        startDay = Config.startDay,
        endDay = Config.endDay,
        startSurahNumber = Config.startSurahNumber,
        startAyahNumber = Config.startAyahNumber,
        includeFirstTaraweeh = Config.includeFirstTaraweeh,
        allowNight30 = Config.allowNight30,
        startSurahName = Config.startSurahName,
        lightFardReadingEnabled = Config.lightFardReadingEnabled,
        lightFardPages = Config.lightFardPages,
        selectedPrayers = new List<string>(Config.selectedPrayers)
    };
}

#if ACTUAL_DB
public class QuranSearchIndex { public void InitializeAfterDatabaseReady() {} }
#else
// Identical ordered query to DatabaseManager.GetAllAyahs, loaded once for the matrix.
public sealed class DatabaseManager
{
    public sealed class QuranAyahRecord
    {
        public int surah, ayah, page;
        public string plainText;
    }

    private readonly List<QuranAyahRecord> ayahs = new List<QuranAyahRecord>();
    private readonly int[] surahCounts = new int[115];
    public bool IsReady => ayahs.Count > 0;
    public List<QuranAyahRecord> GetAllAyahs() => ayahs;
    public int GetAyahCount(int surah) => surahCounts[surah];

    public DatabaseManager(string path)
    {
        var connectionString = new SqliteConnectionStringBuilder { DataSource = path, ReadOnly = true };
        using (var connection = new SqliteConnection(connectionString.ToString()))
        {
            connection.Open();
            using (var command = connection.CreateCommand())
            {
                command.CommandText = "SELECT sora, aya_no, aya_text, aya_text_tashkil, page FROM quran ORDER BY sora, aya_no";
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var ayah = new QuranAyahRecord
                        {
                            surah = Convert.ToInt32(reader["sora"]),
                            ayah = Convert.ToInt32(reader["aya_no"]),
                            plainText = reader["aya_text"].ToString(),
                            page = Convert.ToInt32(reader["page"])
                        };
                        ayahs.Add(ayah);
                        surahCounts[ayah.surah]++;
                    }
                }
            }
        }
    }
}
#endif

internal static class QuranDatabaseFixture
{
    public static DatabaseManager Open(string path)
    {
#if ACTUAL_DB
        var database = new DatabaseManager();
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
        typeof(DatabaseManager).GetField("dbConnection", flags).SetValue(database,
            new SqliteConnectionStringBuilder { DataSource = path, ReadOnly = true }.ToString());
        typeof(DatabaseManager).GetField("isReady", flags).SetValue(database, true);
        return database;
#else
        return new DatabaseManager(path);
#endif
    }
}
