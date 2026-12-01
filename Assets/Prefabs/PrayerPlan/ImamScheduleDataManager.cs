using System;
using System.Collections;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using Newtonsoft.Json;

/// <summary>
/// Owns Scheduling data and produces a separate immutable broadcast-context wrapper. Plan
/// provenance and selected-date readiness are not authentication or evidence of spoken Quran;
/// broadcast readers are isolated from the visible UI selection.
/// </summary>
public class ImamScheduleDataManager : MonoBehaviour
{
    [Header("Supabase")]
    [SerializeField] private SupabaseConfig config;

    [System.Serializable]
    private class ScheduleDayDateRecord
    {
        public string date;
    }

    [System.Serializable]
    public class PrayerRecord
    {
        public long schedule_id;
        public int day_id;
        public int prayer_id;

        public string prayer_type;
        public string prayer_time;
        public string iqama_time;

        public int completion_percentage;
        public int? tasleem_count;
        public bool auto_broadcast;
    }
    [System.Serializable]
    public class IslamicCalendarRecord
    {
        public string event_name;
        public string gregorian_date;
        public bool confirmed;
        public string source;
    }



    [System.Serializable]
    public class RakahRecord
    {
        public long schedule_id;
        public int day_id;
        public int prayer_id;
        public int rakah_id;
        public int rakah_number;

        public int tasleem_number;
        public string rakah_section;
    }

    [System.Serializable]
    public class RecitationRecord
    {
        public long schedule_id;
        public int day_id;
        public int prayer_id;
        public int rakah_id;
        public int recitation_id;

        public int start_ayah;
        public int end_ayah;
        public int surah_id;

        public string chain_id;
        public int chain_order;
        [Newtonsoft.Json.JsonProperty(NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore)]
        public string khatmah_chain_part;

        [Newtonsoft.Json.JsonIgnore]
        public string KhatmahOwner => ContinuousReadingRules.GetKhatmahOwnerChain(chain_id);

        [Newtonsoft.Json.JsonIgnore]
        public string Membership =>
            ContinuousReadingRules.GetMembership(chain_id, chain_order, khatmah_chain_part);
    }

    private sealed class WholeNumberConverter : JsonConverter
    {
        public override bool CanWrite => false;

        public override bool CanConvert(Type type) => type == typeof(int);

        public override object ReadJson(JsonReader reader, Type objectType, object existingValue,
            JsonSerializer serializer)
        {
            if ((reader.TokenType == JsonToken.Integer || reader.TokenType == JsonToken.Float ||
                 reader.TokenType == JsonToken.String) &&
                decimal.TryParse(Convert.ToString(reader.Value, CultureInfo.InvariantCulture),
                    NumberStyles.Float, CultureInfo.InvariantCulture, out decimal value) &&
                value == decimal.Truncate(value) && value >= int.MinValue && value <= int.MaxValue)
                return (int)value;

            throw new JsonSerializationException($"Expected a whole number at '{reader.Path}'.");
        }

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer) =>
            throw new NotSupportedException();
    }

    private static readonly JsonSerializerSettings PlanReadSettings = new JsonSerializerSettings
    {
        FloatParseHandling = FloatParseHandling.Decimal,
        NullValueHandling = NullValueHandling.Ignore,
        Converters = { new WholeNumberConverter() }
    };

    private static T[] ReadPlanRows<T>(string json)
    {
        try
        {
            return JsonConvert.DeserializeObject<T[]>(json, PlanReadSettings);
        }
        catch (JsonException exception)
        {
            Debug.LogError($"[ScheduleDB] Invalid {typeof(T).Name} response: {exception.Message}");
            return null;
        }
    }



    [System.Serializable]
    private class ScheduleRecord
    {
        public long schedule_id;
        public string title;
        public string imam_id;
        public long mosque_id;
        public int year;
        public int month;
    }


    [System.Serializable]
    private class ScheduleCreateResponse
    {
        public long schedule_id;
        public string title;
        public string imam_id;
        public long mosque_id;
        public int year;
        public int month;
    }
    public long CurrentScheduleId { get; private set; }
    public decimal CurrentDayId { get; private set; }

    private int dateLoadVersion = 0;

    public bool IsSelectedDateReady { get; private set; }
    public DateTime ResolvedScheduleDate { get; private set; }
    public string ScheduleLoadFailure { get; private set; }
    public string PlanRequestFailure { get; private set; }
    private int activeScheduleLoadVersion = -1;
    private long scheduleRequestStatus;

    public bool IsScheduleReadyFor(DateTime date) =>
        IsSelectedDateReady && CurrentScheduleId > 0 && CurrentDayId > 0 &&
        ResolvedScheduleDate.Date == date.Date;

    public bool IsScheduleLoadInProgress => activeScheduleLoadVersion == dateLoadVersion;

    public DateTime SelectedGregorianDate { get; private set; }
    public int SelectedHijriYear { get; private set; }
    public int SelectedHijriMonth { get; private set; }
    public int SelectedHijriDay { get; private set; }

    public bool HasSelectedDate { get; private set; }
    public bool LastOperationSucceeded { get; private set; }
    public PrayerRecord LoadedPrayer { get; private set; }

    public DateTime? ConfirmedRamadanStartDate
    {
        get;
        private set;
    }

    public bool RamadanStartConfirmed
    {
        get;
        private set;
    }
    public DateTime? ConfirmedShawwalStartDate
    {
        get;
        private set;
    }

    public bool ShawwalStartConfirmed
    {
        get;
        private set;
    }


    public PrayerRecord[] LoadedDayPrayers { get; private set; }
    public PrayerRecord[] LoadedMonthPrayers { get; private set; }
    public RakahRecord[] LoadedRakahs { get; private set; }
    public RecitationRecord[] LoadedRecitations { get; private set; }

    private int prayerStatusesLoadVersion = 0;
    private void Start()
    {
        StartCoroutine(InitializeScheduleWhenReady());
    }

    private void Awake()
    {
        if (config == null)
        {
            config = FindFirstObjectByType<SupabaseConfig>();

            if (config != null)
            {
                Debug.Log(
                    "[ScheduleDB] Config recovered in Awake from: " +
                    config.gameObject.name
                );
            }
        }
    }

    private IEnumerator InitializeScheduleWhenReady()
    {
        // Wait until authentication and mosque approval
        // have provided the required session values.
        while (true)
        {
            string userId =
                PlayerPrefs.GetString("user_id", "");

            string mosqueId =
                PlayerPrefs.GetString("mosque_id", "");

            string accessToken =
                PlayerPrefs.GetString("access_token", "");

            if (!string.IsNullOrWhiteSpace(userId) &&
                !string.IsNullOrWhiteSpace(mosqueId) &&
                !string.IsNullOrWhiteSpace(accessToken))
            {
                break;
            }

            yield return new WaitForSeconds(0.5f);
        }


        if (config == null)
        {
            // Wait briefly for the active SupabaseConfig
            // to become available after scene initialization.
            float timeout = Time.time + 10f;

            while (config == null && Time.time < timeout)
            {
                config = FindFirstObjectByType<SupabaseConfig>();
                yield return null;
            }

            if (config == null)
            {
                Debug.LogError(
                    "[ScheduleDB] No SupabaseConfig found after waiting."
                );
                yield break;
            }

            Debug.Log(
                "[ScheduleDB] Config recovered from: " +
                config.gameObject.name
            );
        }


        Debug.Log("[ScheduleDB] Session ready. Initializing schedule...");

        yield return StartCoroutine(
            LoadOrCreateCurrentMonthScheduleCoroutine()
        );

        if (CurrentScheduleId > 0 && CurrentDayId > 0)
        {
            Debug.Log(
                "[ScheduleDB] Schedule and Day initialized successfully."
            );
        }
        else
        {
            Debug.LogError(
                "[ScheduleDB] Initialization failed. " +
                "ScheduleId = " + CurrentScheduleId +
                " | DayId = " + CurrentDayId
            );
        }

        StartCoroutine(LoadRamadanConfirmationCoroutine());
        StartCoroutine(LoadShawwalConfirmationCoroutine());
    }


    [ContextMenu("DEBUG - Check Schedule Session")]
    private void DebugCheckScheduleSession()
    {
        Debug.Log(
            "[ScheduleDB CURRENT SESSION] " +
            "User = " +
            (!string.IsNullOrWhiteSpace(PlayerPrefs.GetString("user_id", "")) ? "FOUND" : "MISSING") +
            " | Mosque = " +
            (!string.IsNullOrWhiteSpace(PlayerPrefs.GetString("mosque_id", "")) ? "FOUND" : "MISSING") +
            " | Token = " +
            (!string.IsNullOrWhiteSpace(PlayerPrefs.GetString("access_token", "")) ? "FOUND" : "MISSING") +
            " | ScheduleId = " + CurrentScheduleId +
            " | DayId = " + CurrentDayId
        );
    }

    public void LoadOrCreateCurrentMonthSchedule()
    {
        Debug.Log("[ScheduleDB] LoadOrCreateCurrentMonthSchedule START");

        StartCoroutine(
            LoadOrCreateCurrentMonthScheduleCoroutine()
        );
    }

    private string GetHierarchyPath(Transform target)
    {
        string path = target.name;

        while (target.parent != null)
        {
            target = target.parent;
            path = target.name + "/" + path;
        }

        return path;
    }

    private IEnumerator LoadOrCreateCurrentMonthScheduleCoroutine()
    {
        int version = dateLoadVersion;
        if (activeScheduleLoadVersion == version)
        {
            while (activeScheduleLoadVersion == version && version == dateLoadVersion)
                yield return null;
            yield break;
        }

        if (IsScheduleReadyFor(HasSelectedDate ? SelectedGregorianDate : RamadanEvaluationClock.Today))
            yield break;

        activeScheduleLoadVersion = version;
        ScheduleLoadFailure = null;
        scheduleRequestStatus = 0;
        try
        {
            if (config == null)
                config = FindFirstObjectByType<SupabaseConfig>();
            if (config == null)
            {
                ScheduleLoadFailure = "إعداد الاتصال بقاعدة البيانات غير متاح";
                yield break;
            }

            string owner = PlayerPrefs.GetString("user_id", "");
            if (!Guid.TryParse(owner, out _))
            {
                ScheduleLoadFailure = "تحميل جدول Supabase يحتاج تسجيل الدخول بحساب إمام فعلي";
                yield break;
            }

            bool valid = false;
            yield return SupabaseSessionManager.EnsureValidAccessToken(config, ok => valid = ok);
            if (version != dateLoadVersion)
                yield break;
            if (!valid || owner != PlayerPrefs.GetString("user_id", ""))
            {
                ScheduleLoadFailure = "تعذّر تجهيز جلسة الدخول. سجّل الدخول مجددًا إذا استمرت المشكلة";
                yield break;
            }

            yield return LoadScheduleForDate();
            if (version != dateLoadVersion)
                yield break;
            if (scheduleRequestStatus == 401)
            {
                bool refreshed = false;
                yield return SupabaseSessionManager.RefreshAccessToken(config, ok => refreshed = ok);
                if (version != dateLoadVersion)
                    yield break;
                if (refreshed && owner == PlayerPrefs.GetString("user_id", ""))
                {
                    ScheduleLoadFailure = null;
                    scheduleRequestStatus = 0;
                    yield return LoadScheduleForDate();
                }
            }

            if (version == dateLoadVersion && !IsSelectedDateReady && string.IsNullOrEmpty(ScheduleLoadFailure))
                ScheduleLoadFailure = "تعذّر تحميل الجدول أو اليوم المحدد";
        }
        finally
        {
            if (activeScheduleLoadVersion == version)
                activeScheduleLoadVersion = -1;
        }
    }

    private IEnumerator LoadScheduleForDate()
    {

        int myVersion = dateLoadVersion;

        if (config == null)
        {
            config = FindFirstObjectByType<SupabaseConfig>();

            if (config == null)
            {
                Debug.LogError(
                    "[ScheduleDB] No active SupabaseConfig found."
                );
                yield break;
            }

            Debug.Log(
                "[ScheduleDB] SupabaseConfig recovered from: " +
                config.gameObject.name
            );
        }



        string imamId =
            PlayerPrefs.GetString("user_id", "");

        string mosqueIdText =
            PlayerPrefs.GetString("mosque_id", "");

        string accessToken =
            PlayerPrefs.GetString("access_token", "");

        if (string.IsNullOrWhiteSpace(imamId) ||
            string.IsNullOrWhiteSpace(mosqueIdText) ||
            string.IsNullOrWhiteSpace(accessToken))
        {
            Debug.LogError(
                "ImamScheduleDataManager: Missing user_id, mosque_id or access_token."
            );
            yield break;
        }

        if (!long.TryParse(mosqueIdText, out long mosqueId))
        {
            Debug.LogError(
                "ImamScheduleDataManager: mosque_id is not a valid number."
            );
            yield break;
        }

        int year = HasSelectedDate
     ? SelectedHijriYear
     : RamadanEvaluationClock.GetYear(RamadanEvaluationClock.Now);

        int month = HasSelectedDate
            ? SelectedHijriMonth
            : RamadanEvaluationClock.GetMonth(RamadanEvaluationClock.Now);

        string baseUrl =
            "https://" +
            config.supabaseUrl +
            ".supabase.co/rest/v1/schedule";

        string getUrl =
            baseUrl +
            "?mosque_id=eq." + mosqueId +
            "&year=eq." + year +
            "&month=eq." + month +
            "&select=*";

        using (UnityWebRequest getRequest =
               UnityWebRequest.Get(getUrl))
        {
            getRequest.SetRequestHeader(
                "apikey",
                config.publishableKey
            );

            getRequest.SetRequestHeader(
                "Authorization",
                "Bearer " + accessToken
            );

            getRequest.SetRequestHeader(
                "Content-Type",
                "application/json"
            );

            yield return getRequest.SendWebRequest();

            if (myVersion != dateLoadVersion)
                yield break;

            if (getRequest.result !=
                UnityWebRequest.Result.Success)
            {
                scheduleRequestStatus = getRequest.responseCode;
                ScheduleLoadFailure = "تعذّر تحميل الجدول (HTTP " + scheduleRequestStatus + ")";
                Debug.LogError(
                    "Failed to load schedule.\n" +
                    "HTTP: " +
                    getRequest.responseCode + "\n" +
                    "Response: " +
                    getRequest.downloadHandler.text
                );

                yield break;
            }

            string json =
                getRequest.downloadHandler.text;



            Debug.Log(
                "[ScheduleDB GET DEBUG] " +
                "HTTP = " + getRequest.responseCode +
                " | Response = " + json
            );

            ScheduleRecord[] schedules =
                JsonHelper.FromJson<ScheduleRecord>(
                    json
                );

            Debug.Log(
                "[ScheduleDB PARSE DEBUG] " +
                "Count = " + (schedules == null ? "NULL" : schedules.Length.ToString()) +
                " | First ID = " +
                (schedules != null && schedules.Length > 0
                    ? schedules[0].schedule_id.ToString()
                    : "NONE")
            );


            if (schedules != null &&
                schedules.Length > 0)
            {
                Debug.Log(
                    "Existing schedule found. ID = " +
                    schedules[0].schedule_id
                );
                CurrentScheduleId = schedules[0].schedule_id;
                yield return StartCoroutine(
    LoadOrCreateTodayCoroutine()
);
                yield break;
            }
        }

        string title =
            year + "-" + month.ToString("00");

        string body =
            "{"
            + "\"title\":\"" + title + "\","
            + "\"imam_id\":\"" + imamId + "\","
            + "\"mosque_id\":" + mosqueId + ","
            + "\"year\":" + year + ","
            + "\"month\":" + month
            + "}";

        using (UnityWebRequest postRequest =
               new UnityWebRequest(
                   baseUrl,
                   "POST"
               ))
        {
            byte[] raw =
                Encoding.UTF8.GetBytes(body);

            postRequest.uploadHandler =
                new UploadHandlerRaw(raw);

            postRequest.downloadHandler =
                new DownloadHandlerBuffer();

            postRequest.SetRequestHeader(
                "Content-Type",
                "application/json"
            );

            postRequest.SetRequestHeader(
                "apikey",
                config.publishableKey
            );

            postRequest.SetRequestHeader(
                "Authorization",
                "Bearer " + accessToken
            );

            postRequest.SetRequestHeader(
                "Prefer",
                "return=representation"
            );

            yield return postRequest.SendWebRequest();

            if (myVersion != dateLoadVersion)
                yield break;

            if (postRequest.result !=
                UnityWebRequest.Result.Success)
            {
                scheduleRequestStatus = postRequest.responseCode;
                ScheduleLoadFailure = "تعذّر إنشاء الجدول (HTTP " + scheduleRequestStatus + ")";
                Debug.LogError(
                    "Failed to create schedule.\n" +
                    "HTTP: " +
                    postRequest.responseCode + "\n" +
                    "Response: " +
                    postRequest.downloadHandler.text
                );

                yield break;
            }

            ScheduleCreateResponse[] createdSchedules =
                JsonHelper.FromJson<ScheduleCreateResponse>(
                    postRequest.downloadHandler.text
                );

            if (createdSchedules != null &&
                createdSchedules.Length > 0)
            {
                Debug.Log(
                    "New schedule created. ID = " +
                    createdSchedules[0].schedule_id
                );
                CurrentScheduleId =
    createdSchedules[0].schedule_id;
                yield return StartCoroutine(
    LoadOrCreateTodayCoroutine()
);
            }
        }
    }
    public void LoadOrCreateToday()
    {
        StartCoroutine(
            LoadOrCreateTodayCoroutine()
        );
    }
    private IEnumerator LoadOrCreateTodayCoroutine()
    {

        int myVersion = dateLoadVersion;

        if (CurrentScheduleId <= 0)
        {
            Debug.LogError(
                "ImamScheduleDataManager: CurrentScheduleId is not ready."
            );
            yield break;
        }

        if (config == null)
        {
            Debug.LogError(
                "ImamScheduleDataManager: SupabaseConfig is not assigned."
            );
            yield break;
        }

        string accessToken =
            PlayerPrefs.GetString("access_token", "");

        if (string.IsNullOrWhiteSpace(accessToken))
        {
            Debug.LogError(
                "ImamScheduleDataManager: access_token is missing."
            );
            yield break;
        }

        DateTime selectedDate = HasSelectedDate
      ? SelectedGregorianDate
      : RamadanEvaluationClock.Today;

        int dayId = HasSelectedDate
            ? SelectedHijriDay
            : RamadanEvaluationClock.GetDayOfMonth(selectedDate);

        string dateText = selectedDate.ToString(
      "yyyy-MM-dd",
      CultureInfo.InvariantCulture
  );

        string baseUrl =
            "https://" +
            config.supabaseUrl +
            ".supabase.co/rest/v1/day";

        string getUrl =
            baseUrl +
            "?schedule_id=eq." + CurrentScheduleId +
            "&day_id=eq." + dayId +
            "&select=*";

        using (UnityWebRequest getRequest =
               UnityWebRequest.Get(getUrl))
        {
            getRequest.SetRequestHeader(
                "apikey",
                config.publishableKey
            );

            getRequest.SetRequestHeader(
                "Authorization",
                "Bearer " + accessToken
            );

            getRequest.SetRequestHeader(
                "Content-Type",
                "application/json"
            );

            yield return getRequest.SendWebRequest();
            if (myVersion != dateLoadVersion)
                yield break;

            if (getRequest.result !=
                UnityWebRequest.Result.Success)
            {
                scheduleRequestStatus = getRequest.responseCode;
                ScheduleLoadFailure = "تعذّر تحميل اليوم (HTTP " + scheduleRequestStatus + ")";
                Debug.LogError(
                    "Failed to load day.\n" +
                    "HTTP: " +
                    getRequest.responseCode + "\n" +
                    "Response: " +
                    getRequest.downloadHandler.text
                );

                yield break;
            }

            if (!string.IsNullOrWhiteSpace(
                    getRequest.downloadHandler.text
                ) &&
                getRequest.downloadHandler.text != "[]")
            {
                ScheduleDayDateRecord[] savedDays =
        JsonHelper.FromJson<ScheduleDayDateRecord>(
            getRequest.downloadHandler.text
        );

                DateTime savedDate;

                bool dateMatches =
                    savedDays != null &&
                    savedDays.Length == 1 &&
                    savedDays[0] != null &&
                    DateTime.TryParseExact(
                        savedDays[0].date,
                        "yyyy-MM-dd",
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None,
                        out savedDate
                    ) &&
                    savedDate.Date == selectedDate.Date;

                if (!dateMatches)
                {
                    CurrentDayId = 0;
                    IsSelectedDateReady = false;
                    ScheduleLoadFailure = "تاريخ اليوم المحفوظ لا يطابق التاريخ المعروض";

                    Debug.LogError(
                        "[ScheduleDB] ���� ��� �����: ������� ������� " +
                        "�� ����� ������� �������. �� ��� ����� ��������."
                    );

                    yield break;
                }

                CurrentDayId = dayId;
                ResolvedScheduleDate = selectedDate.Date;
                IsSelectedDateReady = true;

                Debug.Log(
                    "Existing day found. Day ID = " +
                    CurrentDayId
                );

                yield break;
            }
        }

        string body =
            "{"
            + "\"schedule_id\":" + CurrentScheduleId + ","
            + "\"day_id\":" + dayId + ","
            + "\"date\":\"" + dateText + "\""
            + "}";

        using (UnityWebRequest postRequest =
               new UnityWebRequest(
                   baseUrl,
                   "POST"
               ))
        {
            byte[] raw =
                Encoding.UTF8.GetBytes(body);

            postRequest.uploadHandler =
                new UploadHandlerRaw(raw);

            postRequest.downloadHandler =
                new DownloadHandlerBuffer();

            postRequest.SetRequestHeader(
                "Content-Type",
                "application/json"
            );

            postRequest.SetRequestHeader(
                "apikey",
                config.publishableKey
            );

            postRequest.SetRequestHeader(
                "Authorization",
                "Bearer " + accessToken
            );

            postRequest.SetRequestHeader(
                "Prefer",
                "return=representation"
            );

            yield return postRequest.SendWebRequest();
            if (myVersion != dateLoadVersion)
                yield break;
            if (postRequest.result !=
                UnityWebRequest.Result.Success)
            {
                scheduleRequestStatus = postRequest.responseCode;
                ScheduleLoadFailure = "تعذّر إنشاء اليوم (HTTP " + scheduleRequestStatus + ")";
                Debug.LogError(
                    "Failed to create day.\n" +
                    "HTTP: " +
                    postRequest.responseCode + "\n" +
                    "Response: " +
                    postRequest.downloadHandler.text
                );

                yield break;
            }

            CurrentDayId = dayId;
            ResolvedScheduleDate = selectedDate.Date;
            IsSelectedDateReady = true;
            Debug.Log(
                "New day created. Day ID = " +
                CurrentDayId
            );
        }
    }



    private int GetPrayerId(string prayerName)
    {
        switch (prayerName)
        {
            case "Fajr":
                return 1;

            case "Dhuhr":
                return 2;

            case "Asr":
                return 3;

            case "Maghrib":
                return 4;

            case "Isha":
                return 5;

            case "Taraweeh":
                return 6;

            case "Qiyam":
                return 7;

            default:
                return 0;
        }
    }
    public void SavePrayer(
    string prayerName,
    string prayerTime,
    string iqamaTime,
    int completionPercentage,
    int? tasleemCount,
    bool autoBroadcast)
    {
        StartCoroutine(
            SavePrayerCoroutine(
                prayerName,
                prayerTime,
                iqamaTime,
                completionPercentage,
                tasleemCount,
                autoBroadcast
            )
        );
    }
    public IEnumerator SavePrayerCoroutine(
     string prayerName,
    string prayerTime,
    string iqamaTime,
    int completionPercentage,
    int? tasleemCount,
    bool autoBroadcast)
    {
        LastOperationSucceeded = false;
        if (CurrentScheduleId <= 0 ||
            CurrentDayId <= 0)
        {
            Debug.LogError(
                "Schedule or Day is not ready."
            );

            yield break;
        }

        int prayerId =
            GetPrayerId(prayerName);

        if (prayerId == 0)
        {
            Debug.LogError(
                "Unknown prayer: " + prayerName
            );

            yield break;
        }

        string accessToken =
            PlayerPrefs.GetString(
                "access_token",
                ""
            );

        if (string.IsNullOrWhiteSpace(accessToken))
        {
            Debug.LogError(
                "Access token is missing."
            );

            yield break;
        }

        string iqamaJson =
            string.IsNullOrWhiteSpace(iqamaTime)
                ? "null"
                : "\"" + iqamaTime + "\"";

        string tasleemJson =
            tasleemCount.HasValue
                ? tasleemCount.Value.ToString()
                : "null";

        string body =
            "{"
            + "\"schedule_id\":" + CurrentScheduleId + ","
            + "\"day_id\":" + CurrentDayId + ","
            + "\"prayer_id\":" + prayerId + ","
            + "\"prayer_type\":\"" + prayerName + "\","
            + "\"prayer_time\":\"" + prayerTime + "\","
            + "\"iqama_time\":" + iqamaJson + ","
            + "\"completion_percentage\":" + completionPercentage + ","
            + "\"tasleem_count\":" + tasleemJson + ","
            + "\"auto_broadcast\":" +
            autoBroadcast.ToString().ToLower()
            + "}";

        string url =
            "https://" +
            config.supabaseUrl +
            ".supabase.co/rest/v1/prayer" +
            "?on_conflict=schedule_id,day_id,prayer_id";

        using (UnityWebRequest request =
               new UnityWebRequest(url, "POST"))
        {
            byte[] raw =
                Encoding.UTF8.GetBytes(body);

            request.uploadHandler =
                new UploadHandlerRaw(raw);

            request.downloadHandler =
                new DownloadHandlerBuffer();

            request.SetRequestHeader(
                "Content-Type",
                "application/json"
            );

            request.SetRequestHeader(
                "apikey",
                config.publishableKey
            );

            request.SetRequestHeader(
                "Authorization",
                "Bearer " + accessToken
            );

            request.SetRequestHeader(
                "Prefer",
                "resolution=merge-duplicates,return=representation"
            );

            yield return request.SendWebRequest();

            if (request.result !=
                UnityWebRequest.Result.Success)
            {
                Debug.LogError(
                    "Failed to save prayer.\n" +
                    "HTTP: " +
                    request.responseCode + "\n" +
                    "Response: " +
                    request.downloadHandler.text
                );

                yield break;
            }
            LastOperationSucceeded = true;
            Debug.Log(
                "Prayer saved successfully: " +
                prayerName
            );
        }
    }

    public void SaveRecitation(
        string prayerName,
        int rakahId,
        int recitationId,
        int surahId,
        int? startAyah,
        int? endAyah,
        string chainId,
        int? chainOrder)
    {
        StartCoroutine(
            SaveRecitationCoroutine(
                prayerName,
                rakahId,
                recitationId,
                surahId,
                startAyah,
                endAyah,
                chainId,
                chainOrder
            )
        );
    }
    public void SaveRakah(
     string prayerName,
     int rakahId,
     int rakahNumber,
     int? tasleemNumber,
     string rakahSection)
    {
        StartCoroutine(
            SaveRakahCoroutine(
                prayerName,
                rakahId,
                rakahNumber,
                tasleemNumber,
                rakahSection
            )
        );
    }

    public void MarkLastOperationSuccessful()
    {
        LastOperationSucceeded = true;
    }
    public void MarkLastOperationFailed()
    {
        LastOperationSucceeded = false;
    }
    public IEnumerator SaveRakahCoroutine(
        string prayerName,
    int rakahId,
    int rakahNumber,
    int? tasleemNumber,
    string rakahSection)
    {
        LastOperationSucceeded = false;
        if (CurrentScheduleId <= 0 ||
            CurrentDayId <= 0)
        {
            Debug.LogError(
                "Schedule or Day is not ready."
            );

            yield break;
        }

        int prayerId =
            GetPrayerId(prayerName);

        if (prayerId == 0)
        {
            Debug.LogError(
                "Unknown prayer: " + prayerName
            );

            yield break;
        }

        Debug.Log(
    "[ScheduleDB] Saving Rakah...\n" +
    "Prayer = " + prayerName + "\n" +
    "ScheduleId = " + CurrentScheduleId + "\n" +
    "DayId = " + CurrentDayId + "\n" +
    "PrayerId = " + prayerId + "\n" +
    "RakahId = " + rakahId + "\n" +
    "RakahNumber = " + rakahNumber + "\n" +
    "Section = " + rakahSection + "\n" +
    "Tasleem = " +
    (tasleemNumber.HasValue
        ? tasleemNumber.Value.ToString()
        : "NULL")
);

        string accessToken =
            PlayerPrefs.GetString(
                "access_token",
                ""
            );

        if (string.IsNullOrWhiteSpace(accessToken))
        {
            Debug.LogError(
                "Access token is missing."
            );

            yield break;
        }

        string tasleemJson =
            tasleemNumber.HasValue
                ? tasleemNumber.Value.ToString()
                : "null";

        string body =
            "{"
            + "\"schedule_id\":" + CurrentScheduleId + ","
            + "\"day_id\":" + CurrentDayId + ","
            + "\"prayer_id\":" + prayerId + ","
            + "\"rakah_id\":" + rakahId + ","
            + "\"rakah_number\":" + rakahNumber + ","
            + "\"tasleem_number\":" + tasleemJson + ","
            + "\"rakah_section\":\"" + rakahSection + "\""
            + "}";

        string url =
            "https://" +
            config.supabaseUrl +
            ".supabase.co/rest/v1/Rak'a" +
            "?on_conflict=schedule_id,day_id,prayer_id,rakah_id";

        using (UnityWebRequest request =
               new UnityWebRequest(url, "POST"))
        {
            byte[] raw =
                Encoding.UTF8.GetBytes(body);

            request.uploadHandler =
                new UploadHandlerRaw(raw);

            request.downloadHandler =
                new DownloadHandlerBuffer();

            request.SetRequestHeader(
                "Content-Type",
                "application/json"
            );

            request.SetRequestHeader(
                "apikey",
                config.publishableKey
            );

            request.SetRequestHeader(
                "Authorization",
                "Bearer " + accessToken
            );

            request.SetRequestHeader(
                "Prefer",
                "resolution=merge-duplicates,return=representation"
            );

            yield return request.SendWebRequest();

            if (request.result !=
                UnityWebRequest.Result.Success)
            {
                Debug.LogError(
                    "Failed to save rakah.\n" +
                    "HTTP: " +
                    request.responseCode + "\n" +
                    "Response: " +
                    request.downloadHandler.text
                );

                yield break;
            }
            LastOperationSucceeded = true;
            Debug.Log(
                "Rakah saved successfully. " +
                "Prayer = " + prayerName +
                ", Rakah = " + rakahNumber +
                ", Section = " + rakahSection
            );
        }
    }
    public IEnumerator SaveRecitationCoroutine(
        string prayerName,
        int rakahId,
        int recitationId,
        int surahId,
        int? startAyah,
        int? endAyah,
        string chainId,
        int? chainOrder)
    {
        LastOperationSucceeded = false;
        if (CurrentScheduleId <= 0 ||
            CurrentDayId <= 0)
        {
            Debug.LogError(
                "[ScheduleDB] Cannot save Recitation: " +
                "Schedule or Day is not ready."
            );

            yield break;
        }

        int prayerId =
            GetPrayerId(prayerName);

        if (prayerId == 0)
        {
            Debug.LogError(
                "[ScheduleDB] Unknown prayer: " +
                prayerName
            );

            yield break;
        }

        string accessToken =
            PlayerPrefs.GetString(
                "access_token",
                ""
            );

        if (string.IsNullOrWhiteSpace(accessToken))
        {
            Debug.LogError(
                "[ScheduleDB] Cannot save Recitation: " +
                "access_token is missing."
            );

            yield break;
        }

        Debug.Log(
            "[ScheduleDB] Saving Recitation...\n" +
            "Prayer = " + prayerName + "\n" +
            "ScheduleId = " + CurrentScheduleId + "\n" +
            "DayId = " + CurrentDayId + "\n" +
            "PrayerId = " + prayerId + "\n" +
            "RakahId = " + rakahId + "\n" +
            "RecitationId = " + recitationId + "\n" +
            "SurahId = " + surahId + "\n" +
            "StartAyah = " +
            (startAyah.HasValue
                ? startAyah.Value.ToString()
                : "NULL") + "\n" +
            "EndAyah = " +
            (endAyah.HasValue
                ? endAyah.Value.ToString()
                : "NULL")
        );

        string startAyahJson =
            startAyah.HasValue
                ? startAyah.Value.ToString()
                : "null";

        string endAyahJson =
            endAyah.HasValue
                ? endAyah.Value.ToString()
                : "null";

        string chainIdJson =
    string.IsNullOrWhiteSpace(chainId)
        ? "null"
        : "\"" + chainId + "\"";

        string chainOrderJson =
            chainOrder.HasValue
                ? chainOrder.Value.ToString()
                : "null";

        string body =
            "{"
            + "\"schedule_id\":" + CurrentScheduleId + ","
            + "\"day_id\":" + CurrentDayId + ","
            + "\"prayer_id\":" + prayerId + ","
            + "\"rakah_id\":" + rakahId + ","
            + "\"recitation_id\":" + recitationId + ","
         + "\"surah_id\":" + surahId + ","
+ "\"start_ayah\":" + startAyahJson + ","
+ "\"end_ayah\":" + endAyahJson + ","
+ "\"chain_id\":" + chainIdJson + ","
+ "\"chain_order\":" + chainOrderJson
+ "}";

        string url =
            "https://" +
            config.supabaseUrl +
            ".supabase.co/rest/v1/recitation" +
            "?on_conflict=" +
            "schedule_id,day_id,prayer_id,rakah_id,recitation_id";

        using (UnityWebRequest request =
               new UnityWebRequest(url, "POST"))
        {
            byte[] raw =
                Encoding.UTF8.GetBytes(body);

            request.uploadHandler =
                new UploadHandlerRaw(raw);

            request.downloadHandler =
                new DownloadHandlerBuffer();

            request.SetRequestHeader(
                "Content-Type",
                "application/json"
            );

            request.SetRequestHeader(
                "apikey",
                config.publishableKey
            );

            request.SetRequestHeader(
                "Authorization",
                "Bearer " + accessToken
            );

            request.SetRequestHeader(
                "Prefer",
                "resolution=merge-duplicates,return=representation"
            );

            Debug.Log(
                "[ScheduleDB] POST Recitation\n" +
                "URL = " + url + "\n" +
                "BODY = " + body
            );

            yield return request.SendWebRequest();

            if (request.result !=
                UnityWebRequest.Result.Success)
            {
                Debug.LogError(
                    "[ScheduleDB] Failed to save Recitation.\n" +
                    "Prayer = " + prayerName + "\n" +
                    "RakahId = " + rakahId + "\n" +
                    "RecitationId = " + recitationId + "\n" +
                    "HTTP = " + request.responseCode + "\n" +
                    "Error = " + request.error + "\n" +
                    "Response = " +
                    request.downloadHandler.text
                );

                yield break;
            }
            LastOperationSucceeded = true;

            Debug.Log(
                "[ScheduleDB] Recitation saved successfully.\n" +
                "Prayer = " + prayerName + "\n" +
                "RakahId = " + rakahId + "\n" +
                "RecitationId = " + recitationId
            );
        }
    }
    public IEnumerator DeleteRakahsForPrayerCoroutine(
    string prayerName)
    {
        LastOperationSucceeded = false;

        if (CurrentScheduleId <= 0 ||
            CurrentDayId <= 0)
        {
            Debug.LogError(
                "[ScheduleDB] Cannot clear old Rakahs: " +
                "Schedule or Day is not ready."
            );

            yield break;
        }

        int prayerId =
            GetPrayerId(prayerName);

        if (prayerId == 0)
        {
            Debug.LogError(
                "[ScheduleDB] Cannot clear old Rakahs. " +
                "Unknown prayer: " + prayerName
            );

            yield break;
        }

        string accessToken =
            PlayerPrefs.GetString(
                "access_token",
                ""
            );

        if (string.IsNullOrWhiteSpace(accessToken))
        {
            Debug.LogError(
                "[ScheduleDB] Cannot clear old Rakahs: " +
                "access_token is missing."
            );

            yield break;
        }

        string url =
            "https://" +
            config.supabaseUrl +
            ".supabase.co/rest/v1/Rak'a" +
            "?schedule_id=eq." + CurrentScheduleId +
            "&day_id=eq." + CurrentDayId +
            "&prayer_id=eq." + prayerId;

        Debug.Log(
            "[ScheduleDB] Clearing old Rakahs...\n" +
            "Prayer = " + prayerName + "\n" +
            "ScheduleId = " + CurrentScheduleId + "\n" +
            "DayId = " + CurrentDayId + "\n" +
            "PrayerId = " + prayerId
        );

        using (UnityWebRequest request =
               UnityWebRequest.Delete(url))
        {
            request.downloadHandler =
                new DownloadHandlerBuffer();

            request.SetRequestHeader(
                "apikey",
                config.publishableKey
            );

            request.SetRequestHeader(
                "Authorization",
                "Bearer " + accessToken
            );

            yield return request.SendWebRequest();

            if (request.result !=
                UnityWebRequest.Result.Success)
            {
                Debug.LogError(
                    "[ScheduleDB] Failed to clear old Rakahs.\n" +
                    "Prayer = " + prayerName + "\n" +
                    "HTTP = " + request.responseCode + "\n" +
                    "Error = " + request.error + "\n" +
                    "Response = " +
                    request.downloadHandler.text
                );

                yield break;
            }

            LastOperationSucceeded = true;

            Debug.Log(
                "[ScheduleDB] Old Rakahs cleared successfully.\n" +
                "Prayer = " + prayerName
            );
        }
    }
    public void LoadPrayerPlan(string prayerName)
    {
        StartCoroutine(
            LoadPrayerPlanCoroutine(prayerName)
        );
    }
    public IEnumerator LoadPrayerPlanCoroutine(
    string prayerName)
    {
        LastOperationSucceeded = false;
        PlanRequestFailure = null;

        LoadedPrayer = null;
        LoadedRakahs = null;
        LoadedRecitations = null;

        long requestedScheduleId = CurrentScheduleId;
        decimal requestedDayId = CurrentDayId;
        if (requestedScheduleId <= 0 ||
            requestedDayId <= 0)
        {
            Debug.LogError(
                "[ScheduleDB] Cannot load prayer plan: " +
                "Schedule or Day is not ready."
            );

            yield break;
        }

        int prayerId =
            GetPrayerId(prayerName);

        if (prayerId == 0)
        {
            Debug.LogError(
                "[ScheduleDB] Cannot load prayer plan. " +
                "Unknown prayer: " + prayerName
            );

            yield break;
        }

        string accessToken =
            PlayerPrefs.GetString(
                "access_token",
                ""
            );

        if (string.IsNullOrWhiteSpace(accessToken))
        {
            Debug.LogError(
                "[ScheduleDB] Cannot load prayer plan: " +
                "access_token is missing."
            );

            yield break;
        }

        string baseUrl =
            "https://" +
            config.supabaseUrl +
            ".supabase.co/rest/v1/";

        Debug.Log(
            "[ScheduleDB] Loading prayer plan...\n" +
            "Prayer = " + prayerName + "\n" +
            "ScheduleId = " + requestedScheduleId + "\n" +
            "DayId = " + requestedDayId + "\n" +
            "PrayerId = " + prayerId
        );

        // -------------------------
        // 1) Load Prayer
        // -------------------------

        string prayerUrl =
            baseUrl +
            "prayer" +
            "?schedule_id=eq." + requestedScheduleId +
            "&day_id=eq." + requestedDayId +
            "&prayer_id=eq." + prayerId +
            "&select=*";

        using (UnityWebRequest request =
               UnityWebRequest.Get(prayerUrl))
        {
            request.SetRequestHeader(
                "apikey",
                config.publishableKey
            );

            request.SetRequestHeader(
                "Authorization",
                "Bearer " + accessToken
            );

            yield return request.SendWebRequest();

            if (request.result !=
                UnityWebRequest.Result.Success)
            {
                PlanRequestFailure = "تعذّر تحميل الصلاة (HTTP " + request.responseCode + ")";
                Debug.LogError(
                    "[ScheduleDB] Failed to load Prayer.\n" +
                    "HTTP = " + request.responseCode + "\n" +
                    "Error = " + request.error + "\n" +
                    "Response = " +
                    request.downloadHandler.text
                );

                yield break;
            }

            var prayers = ReadPlanRows<PrayerRecord>(request.downloadHandler.text);
            if (prayers == null)
                yield break;

            if (prayers.Length == 0)
            {
                Debug.Log(
                    "[ScheduleDB] No saved plan found.\n" +
                    "Prayer = " + prayerName
                );

                LastOperationSucceeded = true;
                yield break;
            }

            LoadedPrayer = prayers[0];
        }

        // -------------------------
        // 2) Load Rakahs
        // -------------------------

        string rakahUrl =
            baseUrl +
            "Rak'a" +
            "?schedule_id=eq." + requestedScheduleId +
            "&day_id=eq." + requestedDayId +
            "&prayer_id=eq." + prayerId +
            "&select=*" +
            "&order=rakah_id.asc";

        using (UnityWebRequest request =
               UnityWebRequest.Get(rakahUrl))
        {
            request.SetRequestHeader(
                "apikey",
                config.publishableKey
            );

            request.SetRequestHeader(
                "Authorization",
                "Bearer " + accessToken
            );

            yield return request.SendWebRequest();

            if (request.result !=
                UnityWebRequest.Result.Success)
            {
                PlanRequestFailure = "تعذّر تحميل الركعات (HTTP " + request.responseCode + ")";
                Debug.LogError(
                    "[ScheduleDB] Failed to load Rakahs.\n" +
                    "HTTP = " + request.responseCode + "\n" +
                    "Error = " + request.error + "\n" +
                    "Response = " +
                    request.downloadHandler.text
                );

                yield break;
            }

            LoadedRakahs = ReadPlanRows<RakahRecord>(request.downloadHandler.text);
            if (LoadedRakahs == null)
                yield break;
        }

        // -------------------------
        // 3) Load Recitations
        // -------------------------

        string recitationUrl =
            baseUrl +
            "recitation" +
            "?schedule_id=eq." + requestedScheduleId +
            "&day_id=eq." + requestedDayId +
            "&prayer_id=eq." + prayerId +
            "&select=*" +
            "&order=rakah_id.asc,recitation_id.asc";

        using (UnityWebRequest request =
               UnityWebRequest.Get(recitationUrl))
        {
            request.SetRequestHeader(
                "apikey",
                config.publishableKey
            );

            request.SetRequestHeader(
                "Authorization",
                "Bearer " + accessToken
            );

            yield return request.SendWebRequest();

            if (request.result !=
                UnityWebRequest.Result.Success)
            {
                PlanRequestFailure = "تعذّر تحميل القراءات (HTTP " + request.responseCode + ")";
                Debug.LogError(
                    "[ScheduleDB] Failed to load Recitations.\n" +
                    "HTTP = " + request.responseCode + "\n" +
                    "Error = " + request.error + "\n" +
                    "Response = " +
                    request.downloadHandler.text
                );

                yield break;
            }

            LoadedRecitations = ReadPlanRows<RecitationRecord>(request.downloadHandler.text);
            if (LoadedRecitations == null)
                yield break;


            Debug.Log(
                "[RECITATION LOAD DEBUG] Raw JSON = " +
                request.downloadHandler.text
            );

            if (LoadedRecitations != null)
            {
                foreach (var reading in LoadedRecitations)
                {
                    Debug.Log(
                        "[RECITATION LOAD DEBUG] " +
                        "RakahId = " + reading.rakah_id +
                        " | SurahId = " + reading.surah_id +
                        " | Start = " + reading.start_ayah +
                        " | End = " + reading.end_ayah
                    );
                }
            }

        }

        LastOperationSucceeded = true;

        Debug.Log(
            "[ScheduleDB] Prayer plan loaded successfully.\n" +
            "Prayer = " + prayerName + "\n" +
            "Rakahs = " +
            (LoadedRakahs != null
                ? LoadedRakahs.Length.ToString()
                : "0") + "\n" +
            "Recitations = " +
            (LoadedRecitations != null
                ? LoadedRecitations.Length.ToString()
                : "0")
        );
    }

    public IEnumerator LoadDayPrayerStatusesCoroutine()
    {

        int myStatusVersion = ++prayerStatusesLoadVersion;
        long requestedScheduleId = CurrentScheduleId;
        decimal requestedDayId = CurrentDayId;
        int myDateVersion = dateLoadVersion;

        LoadedDayPrayers = null;

        if (CurrentScheduleId <= 0 ||
            CurrentDayId <= 0)
        {
            Debug.Log(
                "[ScheduleDB] Prayer statuses not loaded: " +
                "Schedule or Day is not ready."
            );

            yield break;
        }

        if (config == null)
        {
            Debug.LogError(
                "[ScheduleDB] SupabaseConfig is not assigned."
            );

            yield break;
        }

        string accessToken =
            PlayerPrefs.GetString(
                "access_token",
                ""
            );

        if (string.IsNullOrWhiteSpace(accessToken))
        {
            Debug.LogError(
                "[ScheduleDB] Cannot load prayer statuses: " +
                "access_token is missing."
            );

            yield break;
        }

        string url =
            "https://" +
            config.supabaseUrl +
            ".supabase.co/rest/v1/prayer" +
            "?schedule_id=eq." + CurrentScheduleId +
            "&day_id=eq." + CurrentDayId +
            "&select=*" +
            "&order=prayer_id.asc";

        using (UnityWebRequest request =
               UnityWebRequest.Get(url))
        {
            request.SetRequestHeader(
                "apikey",
                config.publishableKey
            );

            request.SetRequestHeader(
                "Authorization",
                "Bearer " + accessToken
            );

            yield return request.SendWebRequest();

            if (myStatusVersion != prayerStatusesLoadVersion ||
                myDateVersion != dateLoadVersion ||
                requestedScheduleId != CurrentScheduleId ||
                requestedDayId != CurrentDayId)
            {
                yield break;
            }


            if (request.result !=
                UnityWebRequest.Result.Success)
            {
                Debug.LogError(
                    "[ScheduleDB] Failed to load prayer statuses.\n" +
                    "HTTP = " + request.responseCode + "\n" +
                    "Response = " +
                    request.downloadHandler.text
                );

                yield break;
            }

            LoadedDayPrayers =
                ReadPlanRows<PrayerRecord>(
                    request.downloadHandler.text
                );

            if (LoadedDayPrayers == null)
                LoadedDayPrayers =
                    new PrayerRecord[0];

            Debug.Log(
                "[ScheduleDB] Day prayer statuses loaded. Count = " +
                LoadedDayPrayers.Length
            );
        }
    }

    public void SetSelectedDate(
    DateTime gregorianDate,
    int hijriYear,
    int hijriMonth,
    int hijriDay
)
    {
        SelectScheduleDate(gregorianDate, hijriYear, hijriMonth, hijriDay, refreshCalendar: true);
    }

    private void SelectScheduleDate(DateTime gregorianDate, int hijriYear, int hijriMonth, int hijriDay,
        bool refreshCalendar)
    {
        SelectedGregorianDate = gregorianDate.Date;
        SelectedHijriYear = hijriYear;
        SelectedHijriMonth = hijriMonth;
        SelectedHijriDay = hijriDay;

        HasSelectedDate = true;

        // Invalidate the previous date's database IDs.
        CurrentScheduleId = 0;
        CurrentDayId = 0;

        // Clear previously loaded prayer statuses.
        LoadedDayPrayers = null;

        dateLoadVersion++;
        IsSelectedDateReady = false;
        ScheduleLoadFailure = null;

        Debug.Log(
            "[ScheduleDB] Selected Date Received\n" +
            "Hijri = " +
            hijriDay + "/" +
            hijriMonth + "/" +
            hijriYear + "\n" +
            "Gregorian = " +
            SelectedGregorianDate.ToString("yyyy-MM-dd")
        );
        Debug.Log("[ScheduleDB] Calling LoadOrCreateCurrentMonthSchedule...");

        var managers = FindObjectsByType<ImamScheduleDataManager>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        foreach (var manager in managers)
        {
            Debug.Log(
                "[MANAGER CHECK] " +
                "ID = " + manager.GetInstanceID() +
                " | Object = " + manager.gameObject.name +
                " | Config = " +
                (manager.config != null ? "ASSIGNED" : "NULL"),
                manager.gameObject
            );
        }

        LoadOrCreateCurrentMonthSchedule();

        if (refreshCalendar)
        {
            StartCoroutine(LoadRamadanConfirmationCoroutine());
            StartCoroutine(LoadShawwalConfirmationCoroutine());
        }

    }


    public IEnumerator LoadMonthPrayerStatusesForMonthCoroutine(
     int hijriYear,
     int hijriMonth
 )
    {
        LoadedMonthPrayers = null;

        if (config == null)
        {
            Debug.LogError(
                "[ScheduleDB] SupabaseConfig is not assigned."
            );
            yield break;
        }

        string mosqueIdText =
            PlayerPrefs.GetString("mosque_id", "");

        string accessToken =
            PlayerPrefs.GetString("access_token", "");

        if (string.IsNullOrWhiteSpace(mosqueIdText) ||
            string.IsNullOrWhiteSpace(accessToken))
        {
            Debug.Log(
                "[ScheduleDB] Month statuses unavailable: " +
                "mosque_id/access_token missing."
            );

            LoadedMonthPrayers =
                new PrayerRecord[0];

            yield break;
        }

        if (!long.TryParse(mosqueIdText, out long mosqueId))
        {
            LoadedMonthPrayers =
                new PrayerRecord[0];

            yield break;
        }

        string scheduleUrl =
            "https://" +
            config.supabaseUrl +
            ".supabase.co/rest/v1/schedule" +
            "?mosque_id=eq." + mosqueId +
            "&year=eq." + hijriYear +
            "&month=eq." + hijriMonth +
            "&select=schedule_id";

        long scheduleId = 0;

        using (UnityWebRequest request =
               UnityWebRequest.Get(scheduleUrl))
        {
            request.SetRequestHeader(
                "apikey",
                config.publishableKey
            );

            request.SetRequestHeader(
                "Authorization",
                "Bearer " + accessToken
            );

            yield return request.SendWebRequest();


            if (request.result !=
                UnityWebRequest.Result.Success)
            {
                Debug.LogError(
                    "[ScheduleDB] Failed to load month schedule.\n" +
                    request.downloadHandler.text
                );

                LoadedMonthPrayers =
                    new PrayerRecord[0];

                yield break;
            }

            ScheduleCreateResponse[] schedules =
                JsonHelper.FromJson<ScheduleCreateResponse>(
                    request.downloadHandler.text
                );

            if (schedules == null ||
                schedules.Length == 0)
            {
                // No schedule yet = no plans = no dots.
                LoadedMonthPrayers =
                    new PrayerRecord[0];

                yield break;
            }

            scheduleId =
                schedules[0].schedule_id;
        }

        string prayerUrl =
            "https://" +
            config.supabaseUrl +
            ".supabase.co/rest/v1/prayer" +
            "?schedule_id=eq." + scheduleId +
            "&select=*" +
            "&order=day_id.asc,prayer_id.asc";

        using (UnityWebRequest request =
               UnityWebRequest.Get(prayerUrl))
        {
            request.SetRequestHeader(
                "apikey",
                config.publishableKey
            );

            request.SetRequestHeader(
                "Authorization",
                "Bearer " + accessToken
            );

            yield return request.SendWebRequest();

            if (request.result !=
                UnityWebRequest.Result.Success)
            {
                Debug.LogError(
                    "[ScheduleDB] Failed to load month statuses.\n" +
                    request.downloadHandler.text
                );

                yield break;
            }

            LoadedMonthPrayers =
                ReadPlanRows<PrayerRecord>(
                    request.downloadHandler.text
                );

            if (LoadedMonthPrayers == null)
            {
                LoadedMonthPrayers =
                    new PrayerRecord[0];
            }
        }
    }

    public IEnumerator LoadNightPrayerTimesForDateCoroutine(
    DateTime scheduleDate,
    Action<PrayerRecord, PrayerRecord> onLoaded)
    {
        var key = GetScheduleDayKey(scheduleDate, ConfirmedRamadanStartDate, ConfirmedShawwalStartDate);

        yield return LoadMonthPrayerStatusesForMonthCoroutine(key.year, key.month);

        PrayerRecord taraweeh = null;
        PrayerRecord qiyam = null;

        if (LoadedMonthPrayers != null)
        {
            foreach (PrayerRecord prayer in LoadedMonthPrayers)
            {
                if (prayer == null || prayer.day_id != key.day)
                    continue;

                if (prayer.prayer_id == 6)
                    taraweeh = prayer;
                else if (prayer.prayer_id == 7)
                    qiyam = prayer;
            }
        }

        // First Taraweeh belongs to the Shaaban evening. Also accept a
        // Ramadan day-zero plan when no prayer was saved under Shaaban.
        DateTime? ramadanStart = RamadanEvaluationClock.IsEnabled
            ? (RamadanEvaluationClock.AnnouncementConfirmed
                ? RamadanEvaluationClock.RamadanStart : (DateTime?)null)
            : null;
        if (taraweeh == null && ramadanStart.HasValue &&
            scheduleDate.Date == ramadanStart.Value.Date.AddDays(-1))
        {
            yield return LoadMonthPrayerStatusesForMonthCoroutine(
                RamadanEvaluationClock.GetYear(ramadanStart.Value),
                RamadanEvaluationClock.GetMonth(ramadanStart.Value));

            taraweeh = System.Array.Find(LoadedMonthPrayers ?? new PrayerRecord[0],
                prayer => prayer != null && prayer.day_id == 0 && prayer.prayer_id == 6);
        }

        onLoaded?.Invoke(taraweeh, qiyam);
    }

    internal static int GetRamadanGridDayCount(int year, DateTime start, DateTime? shawwal)
    {
        int? confirmedDays = (shawwal?.Date - start.Date)?.Days;
        return confirmedDays == 29 || confirmedDays == 30
            ? confirmedDays.Value
            : new UmAlQuraCalendar().GetDaysInMonth(year, 9);
    }

    internal static (int year, int month, int day) GetScheduleDayKey(
        DateTime date, DateTime? ramadanStart, DateTime? shawwalStart)
    {
        int year = RamadanEvaluationClock.GetYear(date);
        if (!RamadanEvaluationClock.IsEnabled && ramadanStart.HasValue &&
            new UmAlQuraCalendar().GetYear(ramadanStart.Value) == year)
        {
            int offset = (date.Date - ramadanStart.Value.Date).Days;
            if (offset >= 0 && offset < GetRamadanGridDayCount(year, ramadanStart.Value, shawwalStart))
                return (year, 9, offset + 1);
        }

        return (year, RamadanEvaluationClock.GetMonth(date), RamadanEvaluationClock.GetDayOfMonth(date));
    }

    internal IEnumerator ReadBroadcastCalendar(DateTime date, Action<bool> completed)
    {
        ConfirmedRamadanStartDate = null;
        ConfirmedShawwalStartDate = null;
        int month = RamadanEvaluationClock.GetMonth(date);
        if (RamadanEvaluationClock.IsEnabled || month < 8 || month > 10)
        {
            completed(true);
            yield break;
        }

        string token = PlayerPrefs.GetString("access_token", "");
        string url = "https://" + config.supabaseUrl + ".supabase.co/rest/v1/official_islamic_calendar" +
            "?hijri_year=eq." + RamadanEvaluationClock.GetYear(date) +
            "&event_name=in.(ramadan_start,shawwal_start)&confirmed=eq.true&select=event_name,gregorian_date";
        using (var request = UnityWebRequest.Get(url))
        {
            request.timeout = 15;
            request.SetRequestHeader("apikey", config.publishableKey);
            request.SetRequestHeader("Authorization", "Bearer " + token);
            yield return request.SendWebRequest();
            var records = request.result == UnityWebRequest.Result.Success
                ? JsonHelper.FromJson<IslamicCalendarRecord>(request.downloadHandler.text)
                : null;
            if (records == null)
            {
                completed(false);
                yield break;
            }

            foreach (var record in records)
            {
                if (record == null || !DateTime.TryParseExact(record.gregorian_date, "yyyy-MM-dd",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime boundary))
                {
                    completed(false);
                    yield break;
                }
                if (record.event_name == "ramadan_start") ConfirmedRamadanStartDate = boundary;
                if (record.event_name == "shawwal_start") ConfirmedShawwalStartDate = boundary;
            }
            completed(true);
        }
    }

    internal IEnumerator ResolveBroadcastSchedule(DateTime date, string prayerName,
        PrayerRecord candidate, Action<bool> completed)
    {
        bool sessionReady = false;
        yield return SupabaseSessionManager.EnsureValidAccessToken(config, ok => sessionReady = ok);
        if (!sessionReady)
        {
            completed(false);
            yield break;
        }

        int prayerId = GetPrayerId(prayerName);
        if (candidate != null && candidate.prayer_id == prayerId && prayerId > 0 &&
            candidate.schedule_id > 0 && candidate.day_id > 0)
        {
            DateTime? storedDate = null;
            yield return ReadContinuousDestinationDate(candidate.schedule_id, candidate.day_id,
                value => storedDate = value, scopeToCurrentImam: true);
            if (storedDate == date.Date)
            {
                HasSelectedDate = true;
                SelectedGregorianDate = ResolvedScheduleDate = date.Date;
                CurrentScheduleId = candidate.schedule_id;
                CurrentDayId = candidate.day_id;
                IsSelectedDateReady = true;
                completed(true);
                yield break;
            }
        }

        bool calendarReady = false;
        yield return ReadBroadcastCalendar(date, ok => calendarReady = ok);
        if (calendarReady)
        {
            var key = GetScheduleDayKey(date, ConfirmedRamadanStartDate, ConfirmedShawwalStartDate);
            SelectScheduleDate(date, key.year, key.month, key.day, refreshCalendar: false);
        }
        completed(calendarReady);
    }

    public IEnumerator LoadRamadanConfirmationCoroutine()
    {
        RamadanStartConfirmed = false;
        ConfirmedRamadanStartDate = null;

        if (config == null)
        {
            Debug.LogError(
                "[Ramadan] SupabaseConfig is not assigned."
            );

            yield break;
        }

        string accessToken =
            PlayerPrefs.GetString(
                "access_token",
                ""
            );

        if (string.IsNullOrWhiteSpace(accessToken))
        {
            Debug.LogError(
                "[Ramadan] access_token is missing."
            );

            yield break;
        }

        int targetHijriYear = HasSelectedDate
     ? SelectedHijriYear :
    RamadanEvaluationClock.GetYear(RamadanEvaluationClock.Now);
        Debug.Log("[Ramadan] Requested Hijri Year = " + targetHijriYear);

        string url =
            "https://" +
            config.supabaseUrl +
            ".supabase.co/rest/v1/" +
            "official_islamic_calendar" +
            "?event_name=eq.ramadan_start" +
            "&hijri_year=eq." + targetHijriYear +
            "&select=*";

        using (UnityWebRequest request =
               UnityWebRequest.Get(url))
        {
            request.SetRequestHeader(
                "apikey",
                config.publishableKey
            );

            request.SetRequestHeader(
                "Authorization",
                "Bearer " + accessToken
            );

            request.SetRequestHeader(
                "Content-Type",
                "application/json"
            );

            yield return request.SendWebRequest();

            if (request.result !=
                UnityWebRequest.Result.Success)
            {
                Debug.LogError(
                    "[Ramadan] Failed to load confirmation.\n" +
                    "HTTP = " +
                    request.responseCode + "\n" +
                    "Response = " +
                    request.downloadHandler.text
                );

                yield break;
            }

            IslamicCalendarRecord[] records =
                JsonHelper.FromJson<IslamicCalendarRecord>(
                    request.downloadHandler.text
                );

            if (records == null ||
                records.Length == 0)
            {
                Debug.Log(
                    "[Ramadan] No confirmation record found."
                );

                yield break;
            }

            IslamicCalendarRecord record =
                records[0];


            DateTime parsedDate = DateTime.MinValue;

            bool hasValidOfficialDate =
                record.confirmed &&
                !string.IsNullOrWhiteSpace(record.gregorian_date) &&
                DateTime.TryParseExact(
                    record.gregorian_date,
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out parsedDate
                );

            RamadanStartConfirmed = hasValidOfficialDate;

            ConfirmedRamadanStartDate =
                hasValidOfficialDate
                    ? parsedDate.Date
                    : (DateTime?)null;


            Debug.Log(
                "[Ramadan] Confirmation loaded.\n" +
                "Confirmed = " +
                RamadanStartConfirmed + "\n" +
                "Date = " +
                (
                    ConfirmedRamadanStartDate.HasValue
                        ? ConfirmedRamadanStartDate.Value
                            .ToString("yyyy-MM-dd")
                        : "NULL"
                )
            );
        }
    }
    // =========================================================
    // Load official Shawwal start confirmation
    // =========================================================
    //
    // Reads the "shawwal_start" record from
    // official_islamic_calendar in Supabase.
    //
    // The Edge Function updates this record automatically
    // after an official Saudi Supreme Court / SPA decision.
    //
    // This method only READS the result in Unity.
    // =========================================================

    public IEnumerator LoadShawwalConfirmationCoroutine()
    {
        // Reset previous state before loading fresh data.
        ShawwalStartConfirmed = false;
        ConfirmedShawwalStartDate = null;


        // Supabase configuration must exist.
        if (config == null)
        {
            Debug.LogError(
                "[Shawwal] SupabaseConfig is not assigned."
            );

            yield break;
        }


        // Get the logged-in user's Supabase access token.
        string accessToken =
            PlayerPrefs.GetString(
                "access_token",
                ""
            );


        // We cannot call the REST endpoint without authentication.
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            Debug.LogError(
                "[Shawwal] access_token is missing."
            );

            yield break;
        }


        // Read only the official "shawwal_start" record.

        int targetHijriYear = HasSelectedDate
            ? SelectedHijriYear
            : RamadanEvaluationClock.GetYear(RamadanEvaluationClock.Now);
        Debug.Log("[OfficialCalendar] Requested Hijri Year = " + targetHijriYear);

        string url =
            "https://" +
            config.supabaseUrl +
            ".supabase.co/rest/v1/" +
            "official_islamic_calendar" +
            "?event_name=eq.shawwal_start" +
            "&hijri_year=eq." + targetHijriYear +
            "&select=*";



        using (UnityWebRequest request =
               UnityWebRequest.Get(url))
        {
            // Public Supabase API key.
            request.SetRequestHeader(
                "apikey",
                config.publishableKey
            );


            // Logged-in user's JWT.
            request.SetRequestHeader(
                "Authorization",
                "Bearer " + accessToken
            );


            request.SetRequestHeader(
                "Content-Type",
                "application/json"
            );


            // Send the request to Supabase.
            yield return request.SendWebRequest();


            // Stop if Supabase returned an error.
            if (request.result !=
                UnityWebRequest.Result.Success)
            {
                Debug.LogError(
                    "[Shawwal] Failed to load confirmation.\n" +
                    "HTTP = " +
                    request.responseCode + "\n" +
                    "Response = " +
                    request.downloadHandler.text
                );

                yield break;
            }


            // Convert the returned JSON array
            // into IslamicCalendarRecord objects.
            IslamicCalendarRecord[] records =
                JsonHelper.FromJson<IslamicCalendarRecord>(
                    request.downloadHandler.text
                );


            // No Shawwal confirmation row exists.
            if (records == null ||
                records.Length == 0)
            {
                Debug.Log(
                    "[Shawwal] No confirmation record found."
                );

                yield break;
            }


            // We expect one row for "shawwal_start".
            IslamicCalendarRecord record =
                records[0];


            // Store the official confirmation flag.

            DateTime parsedDate = DateTime.MinValue;

            bool hasValidOfficialDate =
                record.confirmed &&
                !string.IsNullOrWhiteSpace(record.gregorian_date) &&
                DateTime.TryParseExact(
                    record.gregorian_date,
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out parsedDate
                );

            ShawwalStartConfirmed = hasValidOfficialDate;

            ConfirmedShawwalStartDate =
                hasValidOfficialDate
                    ? parsedDate.Date
                    : (DateTime?)null;



            // Debug output for verification.
            Debug.Log(
                "[Shawwal] Confirmation loaded.\n" +
                "Confirmed = " +
                ShawwalStartConfirmed + "\n" +
                "Date = " +
                (
                    ConfirmedShawwalStartDate.HasValue
                        ? ConfirmedShawwalStartDate.Value
                            .ToString("yyyy-MM-dd")
                        : "NULL"
                )
            );
        }
    }

    public int GetCurrentPrayerId(string prayerName) => GetPrayerId(prayerName);

    public string GetContinuousPrayerName(int prayerId)
    {
        string[] names = { "Fajr", "Dhuhr", "Asr", "Maghrib", "Isha", "Taraweeh", "Qiyam" };
        return Array.Find(names, name => GetPrayerId(name) == prayerId);
    }

    public IEnumerator ReadKhatmahPrayerProtection(string prayerName, Action<bool> completed)
    {
        string token = PlayerPrefs.GetString("access_token", "");
        if (config == null || string.IsNullOrWhiteSpace(token))
        {
            completed(false);
            yield break;
        }

        var payload = new Newtonsoft.Json.Linq.JObject
        {
            ["p_schedule_id"] = CurrentScheduleId,
            ["p_day_id"] = CurrentDayId,
            ["p_prayer_id"] = GetPrayerId(prayerName)
        };
        string url = "https://" + config.supabaseUrl +
            ".supabase.co/rest/v1/rpc/khatmah_has_linked_rakahs";
        using (var request = new UnityWebRequest(url, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(payload.ToString()));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("apikey", config.publishableKey);
            request.SetRequestHeader("Authorization", "Bearer " + token);
            yield return request.SendWebRequest();
            completed(request.result == UnityWebRequest.Result.Success &&
                bool.TryParse(request.downloadHandler.text, out bool value) && value);
        }
    }

    public IEnumerator ReadContinuousDestinationDate(long scheduleId, int dayId, Action<DateTime?> completed,
        bool scopeToCurrentImam = false)
    {
        string token = PlayerPrefs.GetString("access_token", "");
        if (config == null || string.IsNullOrWhiteSpace(token))
        {
            completed(null);
            yield break;
        }

        string url = "https://" + config.supabaseUrl + ".supabase.co/rest/v1/day" +
            "?schedule_id=eq." + scheduleId + "&day_id=eq." + dayId;
        url += scopeToCurrentImam
            ? "&select=date,schedule!inner(mosque_id,imam_id)" +
              "&schedule.mosque_id=eq." + UnityWebRequest.EscapeURL(PlayerPrefs.GetString("mosque_id", "")) +
              "&schedule.imam_id=eq." + UnityWebRequest.EscapeURL(PlayerPrefs.GetString("user_id", ""))
            : "&select=date";
        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.timeout = 15;
            request.SetRequestHeader("apikey", config.publishableKey);
            request.SetRequestHeader("Authorization", "Bearer " + token);
            yield return request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success)
            {
                completed(null);
                yield break;
            }

            var rows = JsonHelper.FromJson<ScheduleDayDateRecord>(request.downloadHandler.text);
            completed(rows != null && rows.Length == 1 && DateTime.TryParseExact(
                rows[0].date, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out DateTime date) ? date.Date : (DateTime?)null);
        }
    }

    public IEnumerator ReadContinuousChain(
        string chainId, Action<RecitationRecord[]> completed)
    {
        string token = PlayerPrefs.GetString("access_token", "");
        if (config == null || CurrentScheduleId <= 0 || string.IsNullOrWhiteSpace(token))
        {
            completed(null);
            yield break;
        }

        string owner = ContinuousReadingRules.GetKhatmahOwnerChain(chainId);
        var payload = owner == null
            ? new Newtonsoft.Json.Linq.JObject { ["p_chain_id"] = chainId }
            : new Newtonsoft.Json.Linq.JObject { ["p_khatmah_id"] = owner.Substring("khatmah:".Length) };
        string endpoint = "https://" + config.supabaseUrl + ".supabase.co/rest/v1/rpc/" +
            (owner == null ? "read_manual_continuous_chain" : "read_khatmah_continuous_chain");
        const int pageSize = 250;
        var records = new System.Collections.Generic.List<RecitationRecord>();
        while (true)
        {
            using (var request = new UnityWebRequest(endpoint + "?limit=" + pageSize + "&offset=" + records.Count, "POST"))
            {
                request.timeout = 15;
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(payload.ToString()));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("apikey", config.publishableKey);
                request.SetRequestHeader("Authorization", "Bearer " + token);
                yield return request.SendWebRequest();
                var page = request.result == UnityWebRequest.Result.Success
                    ? ReadPlanRows<RecitationRecord>(request.downloadHandler.text) : null;
                if (page == null)
                {
                    completed(null);
                    yield break;
                }

                records.AddRange(page);
                if (page.Length < pageSize)
                    break;
            }
        }

        if (owner != null)
            records.RemoveAll(row => row == null || row.Membership != chainId);
        completed(records.ToArray());
    }


    public IEnumerator SaveContinuousPrayerPlan(
        string json, bool useVersionedManualSave = false, bool khatmahChanges = false,
        bool hasIndependentAdditions = false, bool clearPrayerReadings = false)
    {
        LastOperationSucceeded = false;
        PlanRequestFailure = null;
        long schedule = CurrentScheduleId;
        decimal day = CurrentDayId;
        var date = ResolvedScheduleDate;
        bool valid = false;
        yield return SupabaseSessionManager.EnsureValidAccessToken(config, ok => valid = ok);
        if (!valid || config == null || !IsScheduleReadyFor(date) ||
            schedule != CurrentScheduleId || day != CurrentDayId)
        {
            Debug.LogError($"[PrayerPlan] Save stopped before RPC | sessionReady={valid} | " +
                $"configReady={config != null} | scheduleReady={IsScheduleReadyFor(date)} | " +
                $"expected schedule/day={schedule}/{day} | current={CurrentScheduleId}/{CurrentDayId} | date={date:yyyy-MM-dd}");
            PlanRequestFailure = "تعذّر تجهيز جلسة الحفظ أو تغيّر اليوم المحدد";
            yield break;
        }

        string token = PlayerPrefs.GetString("access_token", "");
        string endpoint = clearPrayerReadings ? "clear_open_prayer_readings" : (khatmahChanges
                ? (hasIndependentAdditions ? "khatmah_patch_loaded_readings_v2" : "khatmah_patch_loaded_readings")
                : useVersionedManualSave
                ? "save_continuous_prayer_plan_v2"
                : "save_continuous_prayer_plan");
        string url = "https://" + config.supabaseUrl + ".supabase.co/rest/v1/rpc/" + endpoint;
        using (var request = new UnityWebRequest(url, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("apikey", config.publishableKey);
            request.SetRequestHeader("Authorization", "Bearer " + token);
            yield return request.SendWebRequest();
            LastOperationSucceeded = request.result == UnityWebRequest.Result.Success;
            if (!LastOperationSucceeded)
            {
                string code = "";
                string message = request.error;
                try
                {
                    var error = Newtonsoft.Json.Linq.JObject.Parse(request.downloadHandler.text);
                    code = (string)error["code"] ?? "";
                    message = (string)error["message"] ?? message;
                }
                catch (Newtonsoft.Json.JsonException)
                {
                    // A transport failure need not include a PostgREST response.
                }

                Debug.LogError($"[PrayerPlan] POST rpc/{endpoint} | HTTP {request.responseCode} | {code} {message}\n" +
                    $"PostgREST response: {request.downloadHandler?.text}");
                PlanRequestFailure = code == "PGRST202"
                    ? "دالة حفظ الخطة غير متاحة على قاعدة البيانات (PGRST202)"
                    : request.responseCode == 401
                        ? "جلسة الحفظ غير صالحة (HTTP 401). أعد المحاولة أو سجّل الدخول مجددًا"
                        : $"تعذّر حفظ الخطة (HTTP {request.responseCode}{(code.Length > 0 ? "، " + code : "")})";
            }
        }
    }

    public IEnumerator UpdateKhatmahReadingsCoroutine(
        string khatmahId,
        string prayerName,
        string readingsJson)
    {
        LastOperationSucceeded = false;

        if (config == null ||
            CurrentScheduleId <= 0 ||
            CurrentDayId <= 0)
        {
            Debug.LogError(
                "[Khatmah] Schedule or config not ready.");
            yield break;
        }

        int prayerId = GetPrayerId(prayerName);

        if (prayerId == 0 ||
            !Guid.TryParse(khatmahId, out Guid parsedId))
        {
            Debug.LogError(
                "[Khatmah] Invalid prayer or khatmah ID.");
            yield break;
        }

        string accessToken =
            PlayerPrefs.GetString("access_token", "");

        if (string.IsNullOrWhiteSpace(accessToken))
        {
            Debug.LogError("[Khatmah] Missing access token.");
            yield break;
        }

        Newtonsoft.Json.Linq.JArray readings;

        try
        {
            readings = Newtonsoft.Json.Linq.JArray.Parse(
                readingsJson);
        }
        catch (Exception ex)
        {
            Debug.LogError(
                "[Khatmah] Invalid readings JSON: " +
                ex.Message);
            yield break;
        }

        var payload = new Newtonsoft.Json.Linq.JObject
        {
            ["p_khatmah_id"] = parsedId.ToString(),
            ["p_schedule_id"] = CurrentScheduleId,
            ["p_day_id"] = CurrentDayId,
            ["p_prayer_id"] = prayerId,
            ["p_readings"] = readings
        };

        string url =
            "https://" +
            config.supabaseUrl +
            ".supabase.co/rest/v1/rpc/" +
            "khatmah_update_readings";

        using (UnityWebRequest request =
               new UnityWebRequest(url, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(
                Encoding.UTF8.GetBytes(
                    payload.ToString(
                        Newtonsoft.Json.Formatting.None)));

            request.downloadHandler =
                new DownloadHandlerBuffer();

            request.SetRequestHeader(
                "Content-Type", "application/json");

            request.SetRequestHeader(
                "apikey", config.publishableKey);

            request.SetRequestHeader(
                "Authorization", "Bearer " + accessToken);

            yield return request.SendWebRequest();

            if (request.result !=
                UnityWebRequest.Result.Success)
            {
                Debug.LogError(
                    "[Khatmah] Update failed. HTTP " +
                    request.responseCode + "\n" +
                    request.downloadHandler.text);
                yield break;
            }

            LastOperationSucceeded = true;

            Debug.Log(
                "[Khatmah] Readings updated successfully.");
        }
    }

    // Broadcast-only read wrapper: produces one JSON package for the model server.
    // It does not send the package or make any model decision.
    private bool broadcastContextLoading;

    /// <summary>
    /// Returns one validated wrapper for the requested ready date and named prayer through the
    /// completion callback. Captured schedule/day/date provenance and serialized-load ownership prevent
    /// mixed selections. Successful absence, failed reads and partial structure are distinct outcomes;
    /// this method does not send context to the recognition server.
    /// </summary>
    public IEnumerator LoadBroadcastPrayerContextCoroutine(
        DateTime expectedGregorianDate,
        string prayerName,
        Action<bool, string, string> onFinished)
    {
        if (broadcastContextLoading)
        {
            onFinished?.Invoke(false, null, "Another broadcast context load is already running.");
            yield break;
        }

        if (!HasSelectedDate || !IsSelectedDateReady ||
            SelectedGregorianDate.Date != expectedGregorianDate.Date ||
            CurrentScheduleId <= 0 || CurrentDayId <= 0)
        {
            onFinished?.Invoke(false, null,
                "Schedule date is not ready/mismatched. Select the session date and wait for the schedule first.");
            yield break;
        }

        int requestedPrayerId = GetPrayerId(prayerName);
        if (requestedPrayerId == 0)
        {
            onFinished?.Invoke(false, null, "Invalid prayer name.");
            yield break;
        }

        long requestedScheduleId = CurrentScheduleId;
        decimal requestedDayId = CurrentDayId;
        DateTime requestedDate = SelectedGregorianDate.Date;
        broadcastContextLoading = true;
        try
        {
            // Fresh read. Do not reuse a plan viewed previously in PrayerPlanUI.
            yield return StartCoroutine(LoadPrayerPlanCoroutine(prayerName));

            if (!IsSelectedDateReady || !HasSelectedDate ||
                requestedScheduleId != CurrentScheduleId ||
                requestedDayId != CurrentDayId ||
                requestedDate != SelectedGregorianDate.Date)
            {
                onFinished?.Invoke(false, null, "Schedule context changed while loading.");
                yield break;
            }

            if (!LastOperationSucceeded)
            {
                onFinished?.Invoke(false, null, "Failed to load the prayer plan from Supabase.");
                yield break;
            }

            // No plan is a valid outcome: server must use its normal fallback search.
            if (LoadedPrayer == null)
            {
                var absent = new Newtonsoft.Json.Linq.JObject
                {
                    ["schemaVersion"] = 1,
                    ["hasPrayer"] = false,
                    ["hasPlan"] = false,
                    ["prayerName"] = prayerName,
                    ["gregorianDate"] = requestedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    ["scheduleId"] = requestedScheduleId,
                    ["dayId"] = requestedDayId,
                    ["prayerId"] = requestedPrayerId,
                    ["rakahs"] = new Newtonsoft.Json.Linq.JArray()
                };
                onFinished?.Invoke(true, absent.ToString(Newtonsoft.Json.Formatting.None), null);
                yield break;
            }

            if (LoadedPrayer.schedule_id != requestedScheduleId ||
                LoadedPrayer.prayer_id != requestedPrayerId ||
                LoadedPrayer.day_id != (int)requestedDayId)
            {
                onFinished?.Invoke(false, null, "Loaded prayer identity mismatch.");
                yield break;
            }

            var outputRakahs = new Newtonsoft.Json.Linq.JArray();
            var rakahs = LoadedRakahs == null ? new RakahRecord[0] : (RakahRecord[])LoadedRakahs.Clone();
            var recitations = LoadedRecitations == null ? new RecitationRecord[0] : (RecitationRecord[])LoadedRecitations.Clone();
            Array.Sort(rakahs, (a, b) => a == null ? (b == null ? 0 : 1) :
                b == null ? -1 : a.rakah_id.CompareTo(b.rakah_id));
            Array.Sort(recitations, (a, b) => {
                if (a == null) return b == null ? 0 : 1;
                if (b == null) return -1;
                int compare = a.rakah_id.CompareTo(b.rakah_id);
                return compare != 0 ? compare : a.recitation_id.CompareTo(b.recitation_id);
            });
            int mainRakahCount = 0;
            bool hasPlannedRecitations = false;

            foreach (var r in rakahs)
            {
                if (r == null) continue;
                if (r.rakah_section == "main") mainRakahCount++;
                var readings = new Newtonsoft.Json.Linq.JArray();
                foreach (var c in recitations)
                {
                    if (c == null || c.rakah_id != r.rakah_id) continue;
                    if (c.surah_id < 1 || c.surah_id > 114 ||
                        c.start_ayah < 1 || c.end_ayah < c.start_ayah)
                    {
                        onFinished?.Invoke(false, null, "Invalid saved recitation range.");
                        yield break;
                    }
                    hasPlannedRecitations = true;
                    readings.Add(new Newtonsoft.Json.Linq.JObject
                    {
                        ["recitationId"] = c.recitation_id,
                        ["surahId"] = c.surah_id,
                        ["startAyah"] = c.start_ayah,
                        ["endAyah"] = c.end_ayah,
                        ["chainId"] = string.IsNullOrWhiteSpace(c.chain_id)
                            ? Newtonsoft.Json.Linq.JValue.CreateNull()
                            : new Newtonsoft.Json.Linq.JValue(c.chain_id),
                        ["chainOrder"] = c.chain_order > 0
                            ? new Newtonsoft.Json.Linq.JValue(c.chain_order)
                            : Newtonsoft.Json.Linq.JValue.CreateNull()
                    });
                }
                outputRakahs.Add(new Newtonsoft.Json.Linq.JObject
                {
                    ["rakahId"] = r.rakah_id,
                    ["rakahNumber"] = r.rakah_number,
                    ["tasleemNumber"] = r.tasleem_number > 0
                        ? new Newtonsoft.Json.Linq.JValue(r.tasleem_number)
                        : Newtonsoft.Json.Linq.JValue.CreateNull(),
                    ["section"] = r.rakah_section,
                    ["recitations"] = readings
                });
            }

            var payload = new Newtonsoft.Json.Linq.JObject
            {
                ["schemaVersion"] = 1,
                ["hasPrayer"] = true,
                ["hasPlan"] = hasPlannedRecitations,
                ["prayerName"] = prayerName,
                ["gregorianDate"] = requestedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                ["scheduleId"] = requestedScheduleId,
                ["dayId"] = requestedDayId,
                ["prayerId"] = requestedPrayerId,
                ["prayerTime"] = LoadedPrayer.prayer_time,
                ["iqamaTime"] = LoadedPrayer.iqama_time,
                ["tasleemCount"] = LoadedPrayer.tasleem_count.HasValue
                    ? new Newtonsoft.Json.Linq.JValue(LoadedPrayer.tasleem_count.Value)
                    : Newtonsoft.Json.Linq.JValue.CreateNull(),
                ["mainRakahCount"] = mainRakahCount,
                ["totalRakahCount"] = outputRakahs.Count,
                ["rakahs"] = outputRakahs
            };
            onFinished?.Invoke(true, payload.ToString(Newtonsoft.Json.Formatting.None), null);
        }
        finally
        {
            broadcastContextLoading = false;
        }
    }

    // Dedicated Broadcast reader: the Scheduling UI keeps its selected date and loaded fields.
    // Disabled Start prevents automatic initialization; caller explicitly selects the session date.
    /// <summary>
    /// Creates a caller-owned reader with automatic Start initialization disabled. The broadcast caller
    /// explicitly selects the owning date and later destroys the temporary reader, preserving the
    /// Scheduling UI selection and loaded fields.
    /// </summary>
    public ImamScheduleDataManager CreateBroadcastContextReader()
    {
        if (config == null) return null;
        var owner = new GameObject("BroadcastPrayerContextReader");
        owner.SetActive(false);
        var reader = owner.AddComponent<ImamScheduleDataManager>();
        reader.enabled = false;
        reader.config = config;
        owner.SetActive(true);
        return reader;
    }

}
