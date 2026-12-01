using System;
using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.Networking;

public sealed class PrayerSettingsSync : MonoBehaviour
{
    public enum State { Loading, Loaded, Missing, NetworkFailure, Unauthorized, SessionExpired, Saving, SaveFailed, Unavailable }

    [Serializable]
    public class Values
    {
        public bool enabled;
        public int fajr_minutes;
        public int dhuhr_minutes;
        public int asr_minutes;
        public int maghrib_minutes;
        public int isha_minutes;
        public int Minutes(int index) => index switch
        {
            0 => fajr_minutes, 1 => dhuhr_minutes, 2 => asr_minutes,
            3 => maghrib_minutes, 4 => isha_minutes, _ => 0
        };
    }

    [Serializable] private sealed class ReminderWrite : Values { public string user_id; }
    [Serializable] private sealed class IqamaWrite
    {
        public long mosque_id;
        public int fajr_minutes, dhuhr_minutes, asr_minutes, maghrib_minutes, isha_minutes;
    }
    [Serializable] private sealed class Mosque { public long mosque_id; }
    [Serializable] private sealed class Cache { public Values values; public long saved; public bool exists; }

    private const string ReminderTable = "user_prayer_reminder_settings";
    private const string IqamaTable = "mosque_iqama_offsets";
    private static PrayerSettingsSync instance;
    private static SupabaseConfig config;
    private static string user = "";
    private static string role = "";
    private static long mosque;
    private static int generation;
    private static Values reminders;
    private static Values iqama;
    private static bool iqamaVerified;
    private static long sessionMosque;
    private static bool remindersExist;
    private static bool remindersVerified;
    private static float retryAt;
    public static event Action Changed;
    public static State ReminderState { get; private set; } = State.Unavailable;
    public static State IqamaState { get; private set; } = State.Unavailable;
    public static string CurrentUser => SessionMatches ? user : "";
    public static int SessionGeneration => generation;
    public static long MosqueId => SessionMatches ? mosque : 0;
    public static bool IqamaReady => MosqueId > 0 && iqamaVerified;
    public static bool CanSaveReminders => remindersVerified && Reminders != null && ReminderState != State.Loading && ReminderState != State.Saving;
    public static bool RemindersExist => Reminders != null && remindersExist;
    public static Values Reminders => SessionMatches ? reminders : null;
    public static Values Iqama => MosqueId > 0 ? iqama : null;
    private static bool SessionMatches => user.Length > 0 &&
        PlayerPrefs.GetInt("is_logged_in", 0) == 1 &&
        PlayerPrefs.GetString("user_id", "") == user &&
        PlayerPrefs.GetString("role", "").Trim() == role;
    public static Values DefaultIqama() => new Values
    {
        fajr_minutes = 25, dhuhr_minutes = 20, asr_minutes = 20,
        maghrib_minutes = 10, isha_minutes = 20
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        instance = new GameObject(nameof(PrayerSettingsSync)).AddComponent<PrayerSettingsSync>();
        DontDestroyOnLoad(instance.gameObject);
        PrayerLocalNotificationManager.CancelLegacyNotifications();
        if (PlayerPrefs.GetInt("is_logged_in", 0) != 1)
            PrayerLocalNotificationManager.ClearPreviousAccountNotifications();
    }

    public static void UseConfig(SupabaseConfig value)
    {
        if (value != null) config = value;
    }

    public static void EndSession()
    {
        PrayerLocalNotificationManager.ClearPreviousAccountNotifications();
        generation++;
        user = "";
        role = "";
        mosque = 0;
        sessionMosque = 0;
        reminders = null;
        iqama = null;
        remindersExist = false;
        remindersVerified = false;
        iqamaVerified = false;
        ReminderState = IqamaState = State.Unavailable;
        Changed?.Invoke();
    }

    private void Update()
    {
        if (user.Length > 0 && !SessionMatches) EndSession();
        if (PlayerPrefs.GetInt("is_logged_in", 0) != 1) return;

        if (user.Length == 0)
        {
            string identity = PlayerPrefs.GetString("user_id", "");
            string currentRole = PlayerPrefs.GetString("role", "").Trim();
            if (identity.Length == 0 || (currentRole != "Imam" && currentRole != "Worshipper")) return;
            if (config == null || !config.isActiveAndEnabled)
                config = FindFirstObjectByType<SupabaseConfig>();
            if (config == null) return;

            PrayerLocalNotificationManager.PrepareAccountNotifications(identity, currentRole == "Worshipper");
            user = identity;
            role = currentRole;
            retryAt = 0;
            if (role == "Worshipper")
                reminders = ReadCache(ReminderKey(), out remindersExist);
        }

        if (Time.unscaledTime < retryAt) return;
        State state = role == "Imam" ? IqamaState : ReminderState;
        if (state == State.Loading || state == State.Saving || state == State.Loaded || state == State.Missing) return;
        if (config == null) config = FindFirstObjectByType<SupabaseConfig>();
        if (config == null) return;
        StartCoroutine(Load(generation));
    }

    private static string ReminderKey() => "PrayerSettings:reminders:" + user;
    private static string IqamaKey() => "PrayerSettings:iqama:" + user + ":" + mosque;
    public static string AutoKey(string key) => "PrayerSettings:auto:" + CurrentUser + ":" + MosqueId + ":" + key;
    private static bool IsCurrent(int requestGeneration) => generation == requestGeneration && SessionMatches;

    private static Values ReadCache(string key, out bool exists)
    {
        exists = false;
        string json = PlayerPrefs.GetString(key, "");
        if (json.Length == 0) return null;
        try
        {
            Cache cache = JsonUtility.FromJson<Cache>(json);
            long age = DateTime.UtcNow.Ticks - cache.saved;
            if (age < 0 || age > TimeSpan.FromDays(7).Ticks) return null;
            exists = cache.exists;
            return cache.values;
        }
        catch (Exception error) when (error is ArgumentException || error is NullReferenceException)
        {
            return null;
        }
    }

    private static void WriteCache(string key, Values values, bool exists)
    {
        PlayerPrefs.SetString(key, JsonUtility.ToJson(new Cache { values = values, exists = exists, saved = DateTime.UtcNow.Ticks }));
        PlayerPrefs.Save();
    }

    private static IEnumerator Request(string path, string body, int requestGeneration, Action<State, string> complete)
    {
        SupabaseConfig requestConfig = config;
        if (requestConfig == null)
        {
            complete(State.Unavailable, null);
            yield break;
        }
        string project = requestConfig.supabaseUrl.Trim().TrimEnd('/');
        string root = project.StartsWith("https://", StringComparison.Ordinal)
            ? project : "https://" + project + ".supabase.co";
        string apiKey = requestConfig.publishableKey;
        for (int attempt = 0; attempt < 2; attempt++)
        {
            bool valid = false;
            long refreshFailure = -1;
            if (attempt == 0)
                yield return SupabaseSessionManager.EnsureValidAccessToken(requestConfig, ok => valid = ok,
                    onHttpFailure: status => refreshFailure = status);
            else
                yield return SupabaseSessionManager.RefreshAccessToken(requestConfig, ok => valid = ok,
                    onHttpFailure: status => refreshFailure = status);
            if (!IsCurrent(requestGeneration)) yield break;
            if (!valid)
            {
                complete(refreshFailure == 0 || refreshFailure >= 500 ? State.NetworkFailure : State.SessionExpired, null);
                yield break;
            }

            using UnityWebRequest request = new UnityWebRequest(root + "/rest/v1/" + path, body == null ? "GET" : "POST");
            request.timeout = 15;
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("apikey", apiKey);
            request.SetRequestHeader("Authorization", "Bearer " + PlayerPrefs.GetString("access_token", ""));
            if (body != null)
            {
                request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(body));
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("Prefer", "resolution=merge-duplicates,return=representation");
            }
            yield return request.SendWebRequest();
            if (!IsCurrent(requestGeneration)) yield break;
            if (request.responseCode == 401 && attempt == 0) continue;
            State result = request.result == UnityWebRequest.Result.Success ? State.Loaded
                : request.responseCode == 401 ? State.SessionExpired
                : request.responseCode == 403 ? State.Unauthorized
                : request.responseCode == 0 || request.responseCode >= 500 ? State.NetworkFailure
                : State.Unavailable;
            if (result != State.Loaded)
                Debug.LogWarning($"[PrayerSettings] {request.method} {path.Split('?')[0]}: HTTP {request.responseCode} ({result}).");
            complete(result, request.downloadHandler.text);
            yield break;
        }
    }

    private static T[] Parse<T>(string json)
    {
        if (string.IsNullOrWhiteSpace(json) || !json.TrimStart().StartsWith("[")) return null;
        try { return JsonHelper.FromJson<T>(json); }
        catch (ArgumentException) { return null; }
    }

    private IEnumerator Load(int requestGeneration)
    {
        bool imam = role == "Imam";
        if (imam) IqamaState = State.Loading;
        else ReminderState = State.Loading;
        Changed?.Invoke();

        if (imam)
        {
            State lookup = State.Unavailable;
            Mosque[] matches = null;
            yield return Request("mosque?select=mosque_id&status=eq.Active&limit=2&imam_id=eq." + UnityWebRequest.EscapeURL(user),
                null, requestGeneration, (result, json) => { lookup = result; matches = Parse<Mosque>(json); });
            if (!IsCurrent(requestGeneration)) yield break;
            if (lookup != State.Loaded || matches == null || matches.Length != 1 || matches[0].mosque_id <= 0 ||
                (sessionMosque != 0 && sessionMosque != matches[0].mosque_id))
            {
                mosque = 0;
                PlayerPrefs.DeleteKey("mosque_id");
                PlayerPrefs.Save();
                iqama = null;
                iqamaVerified = false;
                IqamaState = lookup == State.Loaded ? State.Unavailable : lookup;
                retryAt = Time.unscaledTime + 15;
                Changed?.Invoke();
                yield break;
            }

            long resolved = matches[0].mosque_id;
            if (mosque != resolved)
            {
                iqama = null;
                iqamaVerified = false;
            }
            mosque = resolved;
            sessionMosque = resolved;
            PlayerPrefs.SetString("mosque_id", mosque.ToString(CultureInfo.InvariantCulture));
            PlayerPrefs.Save();
            iqama ??= ReadCache(IqamaKey(), out _);
        }

        string path = imam ? IqamaTable + "?mosque_id=eq." + mosque.ToString(CultureInfo.InvariantCulture)
            : ReminderTable + "?user_id=eq." + UnityWebRequest.EscapeURL(user);
        yield return Request(path, null, requestGeneration, (result, json) =>
        {
            if (result == State.Loaded)
            {
                Values[] rows = Parse<Values>(json);
                if (rows == null || rows.Length > 1) result = State.Unavailable;
                else if (rows.Length == 0)
                {
                    result = State.Missing;
                    if (imam) iqama = DefaultIqama();
                    else { reminders = new Values(); remindersExist = false; }
                }
                else if (imam) iqama = rows[0];
                else { reminders = rows[0]; remindersExist = true; }

                if (result == State.Loaded || result == State.Missing)
                    WriteCache(imam ? IqamaKey() : ReminderKey(), imam ? iqama : reminders, result == State.Loaded);
            }

            if (imam)
            {
                IqamaState = result;
                iqamaVerified = result == State.Loaded || result == State.Missing;
            }
            else
            {
                ReminderState = result;
                remindersVerified = result == State.Loaded || result == State.Missing;
                if (result == State.Unauthorized || result == State.SessionExpired) reminders = null;
            }
            retryAt = Time.unscaledTime + 15;
            Changed?.Invoke();
        });
    }

    public static void SaveReminders(Values values, Action<bool> complete) => Save(false, values, complete);
    public static void SaveIqama(Values values, Action<bool> complete) => Save(true, values, complete);

    private static void Save(bool imam, Values values, Action<bool> complete)
    {
        if (instance == null || config == null || !SessionMatches ||
            (imam ? !IqamaReady || IqamaState == State.Saving : !CanSaveReminders))
        {
            complete(false);
            return;
        }
        instance.StartCoroutine(instance.SaveRoutine(imam, values, generation, complete));
    }

    private IEnumerator SaveRoutine(bool imam, Values values, int requestGeneration, Action<bool> complete)
    {
        string body;
        string path;
        if (imam)
        {
            IqamaState = State.Saving;
            body = JsonUtility.ToJson(new IqamaWrite
            {
                mosque_id = mosque, fajr_minutes = values.fajr_minutes, dhuhr_minutes = values.dhuhr_minutes,
                asr_minutes = values.asr_minutes, maghrib_minutes = values.maghrib_minutes, isha_minutes = values.isha_minutes
            });
            path = IqamaTable + "?on_conflict=mosque_id";
        }
        else
        {
            ReminderState = State.Saving;
            var row = JsonUtility.FromJson<ReminderWrite>(JsonUtility.ToJson(values));
            row.user_id = user;
            body = JsonUtility.ToJson(row);
            path = ReminderTable + "?on_conflict=user_id";
        }

        yield return Request(path, body, requestGeneration, (result, json) =>
        {
            Values[] rows = result == State.Loaded ? Parse<Values>(json) : null;
            bool saved = rows != null && rows.Length == 1;
            State state = saved ? State.Loaded :
                (result == State.Unauthorized || result == State.SessionExpired ? result : State.SaveFailed);
            if (imam)
            {
                IqamaState = state;
                if (saved) iqama = rows[0];
                if (state == State.Unauthorized || state == State.SessionExpired)
                {
                    iqama = null;
                    iqamaVerified = false;
                }
            }
            else
            {
                ReminderState = state;
                if (saved) { reminders = rows[0]; remindersExist = true; }
                if (state == State.Unauthorized || state == State.SessionExpired)
                {
                    reminders = null;
                    remindersVerified = false;
                }
            }
            if (saved) WriteCache(imam ? IqamaKey() : ReminderKey(), rows[0], true);
            retryAt = Time.unscaledTime + 15;
            Changed?.Invoke();
            complete(saved);
        });
    }
}
