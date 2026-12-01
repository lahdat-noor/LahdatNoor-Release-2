using System;
using System.Collections;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using System.Collections.Generic;
using UnityEngine.UI;

// يمثل سجلًا واحدًا قادمًا من جدول mosque_request في Supabase.
[Serializable]
public class MosqueRequestRecord
{
    public long request_id;
    public string mosque_name;
    public string national_address;
    public float latitude;
    public float longitude;
    public string google_map_url;
    public string status;
    public string rejection_reason;
    public string admin_id;
    public string imam_id;
    public string association_id;

    // بيانات الإمام التي يتم تحميلها من جدول imam.
    public string imam_name;
    public string imam_email;

    // [NEW] البيانات الرسمية التي يتم تحميلها
    // من جدول Ministry_Imams.
    public string ministry_full_name;
    public string ministry_email;
    public string ministry_association_id;
    public string ministry_assigned_mosque;
    public string ministry_national_address;

    // تاريخ ووقت تقديم الطلب القادم من Supabase.
    public string created_at;

    // [NEW] توضح هل تم العثور على سجل رسمي
    // مطابق للرقم الجمعي داخل Ministry_Imams.
    public bool ministry_record_found;

    // [NEW] نتائج مقارنة اسم الإمام وإيميله كل واحد بشكل مستقل.
    public bool imam_name_matched;
    public bool imam_email_matched;

    // [NEW] النتيجة التي ستظهر في صف "بيانات الإمام".
    // تكون true فقط إذا تطابق الاسم والإيميل معًا.
    public bool imam_data_matched;

    // [NEW] نتيجة مقارنة رخصة المسجد.
    public bool mosque_license_matched;

    // [NEW] نتيجة مقارنة العنوان الوطني.
    public bool national_address_matched;

    // [NEW] النتيجة العامة لقسم التحقق.
    // تكون true فقط إذا تطابقت النتائج الثلاث كلها.
    public bool all_data_matched;
}

// يمثل سجلًا واحدًا قادمًا من جدول imam.
[Serializable]
public class ImamRecord
{
    public string user_id;
    public string name;
    public string email;
}

// [NEW] يمثل سجلًا واحدًا قادمًا من جدول Ministry_Imams.
// أسماء الحقول مكتوبة بنفس حالة الأحرف الموجودة في Supabase.
[Serializable]
public class MinistryImamRecord
{
    public long id;
    public string Full_Name;
    public string Email;
    public string Association_ID;
    public string Assigned_Mosque;
    public string National_Address;
}




// يمثل استجابة Supabase عند تجديد جلسة الأدمن.
[Serializable]
public class AdminSessionRefreshResponse
{
    public string access_token;
    public string refresh_token;
    public string token_type;
    public int expires_in;
}

public class AdminMosqueRequestsService : MonoBehaviour
{
    [Header("Supabase")]
    [SerializeField] private SupabaseConfig config;

    // [NEW] العنصر Content الموجود داخل RequestsScrollView.
    // سيتم إنشاء جميع كروت الطلبات الحقيقية بداخله.
    [Header("Requests List UI")]
    [SerializeField] private RectTransform requestsContentParent;

    // [NEW] الكارد المخفي الذي يُستخدم كقالب.
    // الكود ينسخ منه كاردًا لكل طلب يرجع من قاعدة البيانات.
    [SerializeField] private AdminRequestCard requestCardTemplate;

    // [NEW] مرجع التنقل المستخدم عند الضغط على "عرض التفاصيل".
    [Header("Requests Navigation")]
    [SerializeField] private AdminPanelNavigator navigator;

    // [NEW] مرجع صفحة تفاصيل الطلب التي تستقبل الكارد المختار.
    [SerializeField] private AdminRequestDetailsView detailsView;

    // [NEW] يحتفظ فقط بالكروت التي أنشأها هذا السكربت.
    // نستخدمه لتنظيف القائمة قبل إعادة بنائها من قاعدة البيانات.
    private readonly List<AdminRequestCard> generatedRequestCards =
        new List<AdminRequestCard>();

    // تخزين الطلبات الحقيقية بعد اكتمال تحميل
    // بيانات الطلب والإمام ونتائج التحقق.
    public MosqueRequestRecord[] LoadedRequests { get; private set; } =
        new MosqueRequestRecord[0];

    // يُرسل إشعارًا لباقي السكربتات بعد اكتمال تحميل
    // الطلبات وبيانات الأئمة ونتائج التحقق.
    public event Action<MosqueRequestRecord[]> RequestsLoaded;

    // [NEW]
    // سكربت تبويبات الفلترة الموجود على FilterBar.
    // سيتم إرسال الكروت الحقيقية له بعد إنشائها.
    [SerializeField]
    private AdminRequestFilterTabs requestFilterTabs;

    // يمنع إرسال أكثر من طلب تجديد جلسة في الوقت نفسه.
    private bool isRefreshingSession;

    // تحفظ نتيجة آخر محاولة تجديد؛ حتى تنتظر الطلبات الأخرى
    // نفس محاولة التجديد بدل استخدام refresh token مرتين.
    private bool lastRefreshSucceeded;

    private void Awake()
    {
        // إذا كان SupabaseConfig موجودًا على نفس الـGameObject،
        // يتم ربطه تلقائيًا.
        if (config == null)
        {
            config = GetComponent<SupabaseConfig>();
        }
    }

    private void Start()
    {
    }

    // [NEW] تعيد تحميل كل الطلبات الموجودة حاليًا في قاعدة البيانات.
    // أي طلب جديد تمت إضافته إلى mosque_request سيظهر عند استدعاء هذه الدالة.
    public void ReloadRequests()
    {
        StartCoroutine(LoadMosqueRequests());
    }

    private IEnumerator LoadMosqueRequests(bool allowRefreshRetry = true)
    {
        if (config == null)
        {
            Debug.LogError(
                "AdminMosqueRequestsService: SupabaseConfig is missing."
            );

            yield break;
        }

        if (string.IsNullOrWhiteSpace(config.supabaseUrl) ||
            string.IsNullOrWhiteSpace(config.publishableKey))
        {
            Debug.LogError(
                "AdminMosqueRequestsService: Supabase URL or key is empty."
            );

            yield break;
        }
        // إعلام صفحة الطلبات بأن البيانات الحقيقية
        // أصبحت جاهزة لإنشاء الكروت.
        RequestsLoaded?.Invoke(LoadedRequests);

        string accessToken =
            PlayerPrefs.GetString("access_token", "");

        if (string.IsNullOrWhiteSpace(accessToken))
        {
            Debug.LogError(
                "AdminMosqueRequestsService: No saved access token. " +
                "Log in through AuthScene first."
            );

            yield break;
        }

        // [NEW] إظهار شاشة التحميل أثناء جلب الطلبات
        // وبيانات الأئمة والتحقق من بيانات الوزارة.
        if (GlobalUIManager.Instance != null)
        {
            GlobalUIManager.Instance.ShowLoading(
                "جاري تحميل طلبات دعم المساجد..."
            );
        }

        // رابط جلب طلبات المساجد مع تاريخ إنشاء الطلب.
        // يتم ترتيب الطلبات حسب رقم الطلب تصاعديًا.
        string requestUrl =
            "https://" + config.supabaseUrl +
            ".supabase.co/rest/v1/mosque_request" +
            "?select=request_id,mosque_name,national_address,status," +
            "rejection_reason,admin_id,imam_id,association_id,created_at," +
             "latitude,longitude,google_map_url" +
            "&order=request_id.asc";

        using (UnityWebRequest request =
               UnityWebRequest.Get(requestUrl))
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
                "Accept",
                "application/json"
            );

            Debug.Log(
                "AdminMosqueRequestsService: Loading requests..."
            );

            yield return request.SendWebRequest();

            // إذا انتهت صلاحية Access Token، نجدد الجلسة ثم
            // نعيد تحميل الطلبات مرة واحدة بالتوكن الجديد.
            if (request.responseCode == 401 &&
                allowRefreshRetry)
            {
                bool refreshSucceeded = false;

                yield return StartCoroutine(
                    RefreshAdminSession(
                        success => refreshSucceeded = success
                    )
                );

                if (refreshSucceeded)
                {
                    yield return StartCoroutine(
                        LoadMosqueRequests(false)
                    );
                }
                else if (GlobalUIManager.Instance != null)
                {
                    GlobalUIManager.Instance.HideLoading();
                }

                yield break;
            }

            if (request.result !=
                UnityWebRequest.Result.Success)
            {
                Debug.LogError(
                    "Failed to load mosque requests.\n" +
                    "HTTP: " + request.responseCode + "\n" +
                    "Error: " + request.error + "\n" +
                    "Response: " +
                    request.downloadHandler.text
                );

                if (GlobalUIManager.Instance != null)
                {
                    GlobalUIManager.Instance.HideLoading();
                }

                yield break;
            }

            string json =
                request.downloadHandler.text;

            Debug.Log(
                "Mosque requests loaded successfully:\n" +
                json
            );

            if (string.IsNullOrWhiteSpace(json) ||
                json.Trim() == "[]")
            {
                LoadedRequests =
                    new MosqueRequestRecord[0];

                Debug.Log(
                    "AdminMosqueRequestsService: " +
                    "No mosque requests were found."
                );
                // إعلام الواجهة أيضًا عند عدم وجود طلبات،
                // حتى تستطيع عرض الحالة الفارغة.
                RequestsLoaded?.Invoke(LoadedRequests);

                // [NEW] تنظيف الكروت القديمة لأن قاعدة البيانات
                // لم تُرجع أي طلبات لعرضها حاليًا.
                BuildRequestCards();

                if (GlobalUIManager.Instance != null)
                {
                    GlobalUIManager.Instance.HideLoading();
                }

                yield break;
            }

            MosqueRequestRecord[] parsedRequests =
                JsonHelper.FromJson<MosqueRequestRecord>(
                    json
                );

            if (parsedRequests == null)
            {
                LoadedRequests =
                    new MosqueRequestRecord[0];

                Debug.LogError(
                    "AdminMosqueRequestsService: " +
                    "Failed to parse mosque requests JSON."
                );

                if (GlobalUIManager.Instance != null)
                {
                    GlobalUIManager.Instance.HideLoading();
                }

                yield break;
            }

            LoadedRequests = parsedRequests;

            Debug.Log(
                "AdminMosqueRequestsService: Parsed " +
                LoadedRequests.Length +
                " mosque requests successfully."
            );

            // تحميل بيانات الإمام المرتبط بكل طلب.
            yield return StartCoroutine(
                LoadImamDataForAllRequests()
            );

            // [NEW] بعد تحميل بيانات الأئمة،
            // نحمل سجل الوزارة ونحسب نتيجة التحقق لكل طلب.
            yield return StartCoroutine(
                LoadMinistryDataForAllRequests()
            );

            // [NEW] طباعة النتيجة النهائية بعد اكتمال
            // الطلب والإمام والتحقق من سجل الوزارة.
            foreach (MosqueRequestRecord mosqueRequest
                     in LoadedRequests)
            {
                if (mosqueRequest == null)
                {
                    continue;
                }

                Debug.Log(
                    "Verification Result" +
                    " | Request ID: " +
                    mosqueRequest.request_id +
                    " | Mosque: " +
                    mosqueRequest.mosque_name +
                    " | Imam Data: " +
                    GetMatchText(
                        mosqueRequest.imam_data_matched
                    ) +
                    " | Mosque license: " +
                    GetMatchText(
    mosqueRequest.mosque_license_matched
)
                    +
                    " | National Address: " +
                    GetMatchText(
                        mosqueRequest.national_address_matched
                    ) +
                    " | Overall: " +
                    GetOverallMatchText(
                        mosqueRequest.all_data_matched
                    )
                );
            }

            Debug.Log(
                "AdminMosqueRequestsService: " +
                "All real request data and verification " +
                "results are ready."
            );

            // [NEW] إنشاء كارد تلقائي لكل طلب رجع من قاعدة البيانات.
            // العدد غير ثابت؛ أي عدد موجود في mosque_request سيظهر هنا.
            BuildRequestCards();

            if (GlobalUIManager.Instance != null)
            {
                GlobalUIManager.Instance.HideLoading();
            }
        }
    }

    // تمر على جميع الطلبات وتحمل بيانات الإمام لكل طلب.
    private IEnumerator LoadImamDataForAllRequests()
    {
        if (LoadedRequests == null ||
            LoadedRequests.Length == 0)
        {
            yield break;
        }

        foreach (MosqueRequestRecord mosqueRequest
                 in LoadedRequests)
        {
            if (mosqueRequest == null)
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(
                    mosqueRequest.imam_id
                ))
            {
                Debug.LogWarning(
                    "Request " +
                    mosqueRequest.request_id +
                    " does not have an imam_id."
                );

                continue;
            }

            yield return StartCoroutine(
                LoadImamDataForRequest(mosqueRequest)
            );
        }

        Debug.Log(
            "AdminMosqueRequestsService: " +
            "Finished loading imam data for all requests."
        );
    }

    // تجلب اسم وإيميل الإمام من جدول imam.
    private IEnumerator LoadImamDataForRequest(
        MosqueRequestRecord mosqueRequest,
        bool allowRefreshRetry = true)
    {
        // قراءة أحدث Access Token؛ قد يكون تغيّر بعد تجديد الجلسة.
        string accessToken =
            PlayerPrefs.GetString("access_token", "");

        if (string.IsNullOrWhiteSpace(accessToken))
        {
            Debug.LogError(
                "AdminMosqueRequestsService: No access token " +
                "was found while loading imam data."
            );

            yield break;
        }

        string escapedImamId =
            UnityWebRequest.EscapeURL(
                mosqueRequest.imam_id
            );

        string imamUrl =
            "https://" + config.supabaseUrl +
            ".supabase.co/rest/v1/imam" +
            "?user_id=eq." + escapedImamId +
            "&select=user_id,name,email";

        using (UnityWebRequest imamRequest =
               UnityWebRequest.Get(imamUrl))
        {
            imamRequest.SetRequestHeader(
                "apikey",
                config.publishableKey
            );

            imamRequest.SetRequestHeader(
                "Authorization",
                "Bearer " + accessToken
            );

            imamRequest.SetRequestHeader(
                "Accept",
                "application/json"
            );

            yield return imamRequest.SendWebRequest();

            // إعادة محاولة طلب الإمام مرة واحدة بعد تجديد الجلسة.
            if (imamRequest.responseCode == 401 &&
                allowRefreshRetry)
            {
                bool refreshSucceeded = false;

                yield return StartCoroutine(
                    RefreshAdminSession(
                        success => refreshSucceeded = success
                    )
                );

                if (refreshSucceeded)
                {
                    yield return StartCoroutine(
                        LoadImamDataForRequest(
                            mosqueRequest,
                            false
                        )
                    );
                }

                yield break;
            }

            if (imamRequest.result !=
                UnityWebRequest.Result.Success)
            {
                Debug.LogError(
                    "Failed to load imam data for request " +
                    mosqueRequest.request_id + ".\n" +
                    "HTTP: " +
                    imamRequest.responseCode + "\n" +
                    "Error: " +
                    imamRequest.error + "\n" +
                    "Response: " +
                    imamRequest.downloadHandler.text
                );

                yield break;
            }

            string imamJson =
                imamRequest.downloadHandler.text;

            if (string.IsNullOrWhiteSpace(imamJson) ||
                imamJson.Trim() == "[]")
            {
                mosqueRequest.imam_name = "";
                mosqueRequest.imam_email = "";

                Debug.LogWarning(
                    "No imam record was found for request " +
                    mosqueRequest.request_id +
                    " using imam_id: " +
                    mosqueRequest.imam_id
                );

                yield break;
            }

            ImamRecord[] imams =
                JsonHelper.FromJson<ImamRecord>(
                    imamJson
                );

            if (imams == null ||
                imams.Length == 0 ||
                imams[0] == null)
            {
                mosqueRequest.imam_name = "";
                mosqueRequest.imam_email = "";

                Debug.LogError(
                    "Failed to parse imam data for request " +
                    mosqueRequest.request_id + "."
                );

                yield break;
            }

            ImamRecord imam = imams[0];

            mosqueRequest.imam_name =
                imam.name ?? "";

            mosqueRequest.imam_email =
                imam.email ?? "";

            Debug.Log(
                "Loaded imam for request " +
                mosqueRequest.request_id +
                ": " +
                mosqueRequest.imam_name +
                " | " +
                mosqueRequest.imam_email
            );
        }
    }

    // [NEW] تمر على جميع الطلبات وتحاول جلب
    // السجل الرسمي الخاص بكل association_id.
    private IEnumerator LoadMinistryDataForAllRequests()
    {
        if (LoadedRequests == null ||
            LoadedRequests.Length == 0)
        {
            yield break;
        }

        foreach (MosqueRequestRecord mosqueRequest
                 in LoadedRequests)
        {
            if (mosqueRequest == null)
            {
                continue;
            }

            // [NEW] إذا لم يوجد رقم جمعي في الطلب،
            // نعتبر أن التحقق فشل بالكامل.
            if (string.IsNullOrWhiteSpace(
                    mosqueRequest.association_id
                ))
            {
                SetVerificationAsNotMatched(
                    mosqueRequest
                );

                Debug.LogWarning(
                    "Request " +
                    mosqueRequest.request_id +
                    " does not have an association_id."
                );

                continue;
            }

            yield return StartCoroutine(
                LoadMinistryDataForRequest(mosqueRequest)
            );
        }

        Debug.Log(
            "AdminMosqueRequestsService: " +
            "Finished loading Ministry_Imams data " +
            "and calculating verification results."
        );
    }

    // [NEW] تجلب السجل الرسمي من Ministry_Imams
    // باستخدام association_id الخاص بالطلب.
    private IEnumerator LoadMinistryDataForRequest(
        MosqueRequestRecord mosqueRequest,
        bool allowRefreshRetry = true)
    {
        // قراءة أحدث Access Token؛ قد يكون تغيّر بعد تجديد الجلسة.
        string accessToken =
            PlayerPrefs.GetString("access_token", "");

        if (string.IsNullOrWhiteSpace(accessToken))
        {
            Debug.LogError(
                "AdminMosqueRequestsService: No access token " +
                "was found while loading ministry data."
            );

            yield break;
        }

        string escapedAssociationId =
            UnityWebRequest.EscapeURL(
                mosqueRequest.association_id
            );

        string ministryUrl =
            "https://" + config.supabaseUrl +
            ".supabase.co/rest/v1/Ministry_Imams" +
            "?Association_ID=eq." +
            escapedAssociationId +
            "&select=id,Full_Name,Email,Association_ID," +
            "Assigned_Mosque,National_Address" +
            "&limit=1";

        using (UnityWebRequest ministryRequest =
               UnityWebRequest.Get(ministryUrl))
        {
            ministryRequest.SetRequestHeader(
                "apikey",
                config.publishableKey
            );

            ministryRequest.SetRequestHeader(
                "Authorization",
                "Bearer " + accessToken
            );

            ministryRequest.SetRequestHeader(
                "Accept",
                "application/json"
            );

            yield return ministryRequest.SendWebRequest();

            // إعادة محاولة طلب الوزارة مرة واحدة بعد تجديد الجلسة.
            if (ministryRequest.responseCode == 401 &&
                allowRefreshRetry)
            {
                bool refreshSucceeded = false;

                yield return StartCoroutine(
                    RefreshAdminSession(
                        success => refreshSucceeded = success
                    )
                );

                if (refreshSucceeded)
                {
                    yield return StartCoroutine(
                        LoadMinistryDataForRequest(
                            mosqueRequest,
                            false
                        )
                    );
                }
                else
                {
                    SetVerificationAsNotMatched(
                        mosqueRequest
                    );
                }

                yield break;
            }

            if (ministryRequest.result !=
                UnityWebRequest.Result.Success)
            {
                SetVerificationAsNotMatched(
                    mosqueRequest
                );

                Debug.LogError(
                    "Failed to load Ministry_Imams data " +
                    "for request " +
                    mosqueRequest.request_id + ".\n" +
                    "HTTP: " +
                    ministryRequest.responseCode + "\n" +
                    "Error: " +
                    ministryRequest.error + "\n" +
                    "Response: " +
                    ministryRequest.downloadHandler.text
                );

                yield break;
            }

            string ministryJson =
                ministryRequest.downloadHandler.text;

            // [NEW] إذا لم نجد الرقم الجمعي في جدول الوزارة،
            // تكون جميع نتائج التحقق غير متطابقة.
            if (string.IsNullOrWhiteSpace(
                    ministryJson
                ) ||
                ministryJson.Trim() == "[]")
            {
                SetVerificationAsNotMatched(
                    mosqueRequest
                );

                Debug.LogWarning(
                    "No Ministry_Imams record was found " +
                    "for request " +
                    mosqueRequest.request_id +
                    " using Association_ID: " +
                    mosqueRequest.association_id
                );

                yield break;
            }

            MinistryImamRecord[] ministryRecords =
                JsonHelper.FromJson<MinistryImamRecord>(
                    ministryJson
                );

            if (ministryRecords == null ||
                ministryRecords.Length == 0 ||
                ministryRecords[0] == null)
            {
                SetVerificationAsNotMatched(
                    mosqueRequest
                );

                Debug.LogError(
                    "Failed to parse Ministry_Imams data " +
                    "for request " +
                    mosqueRequest.request_id + "."
                );

                yield break;
            }

            MinistryImamRecord ministryRecord =
                ministryRecords[0];

            // [NEW] حفظ بيانات سجل الوزارة داخل الطلب،
            // حتى نستخدمها لاحقًا في صفحة التفاصيل.
            mosqueRequest.ministry_record_found = true;

            mosqueRequest.ministry_full_name =
                ministryRecord.Full_Name ?? "";

            mosqueRequest.ministry_email =
                ministryRecord.Email ?? "";

            mosqueRequest.ministry_association_id =
                ministryRecord.Association_ID ?? "";

            mosqueRequest.ministry_assigned_mosque =
                ministryRecord.Assigned_Mosque ?? "";

            mosqueRequest.ministry_national_address =
                ministryRecord.National_Address ?? "";

            // [NEW] مقارنة اسم الإمام في جدول imam
            // مع الاسم الرسمي في Ministry_Imams.
            mosqueRequest.imam_name_matched =
                AreValuesMatched(
                    mosqueRequest.imam_name,
                    mosqueRequest.ministry_full_name
                );

            // [NEW] مقارنة إيميل الإمام في جدول imam
            // مع الإيميل الرسمي في Ministry_Imams.
            mosqueRequest.imam_email_matched =
                AreValuesMatched(
                    mosqueRequest.imam_email,
                    mosqueRequest.ministry_email
                );

            // [NEW] بيانات الإمام تعتبر مطابقة فقط
            // إذا تطابق الاسم والإيميل معًا.
            mosqueRequest.imam_data_matched =
                mosqueRequest.imam_name_matched &&
                mosqueRequest.imam_email_matched;

            // [NEW] مقارنة رخصة المسجد الموجود في الطلب
            // مع المسجد المعيّن رسميًا للإمام.
            mosqueRequest.mosque_license_matched =
    AreValuesMatched(
        mosqueRequest.association_id,
        mosqueRequest.ministry_association_id
    );

            // [NEW] مقارنة العنوان الوطني في الطلب
            // مع العنوان الوطني في سجل الوزارة.
            mosqueRequest.national_address_matched =
                AreValuesMatched(
                    mosqueRequest.national_address,
                    mosqueRequest.ministry_national_address
                );

            // [NEW] النتيجة العامة تكون متطابقة فقط
            // إذا كانت النتائج الثلاث كلها متطابقة.
            mosqueRequest.all_data_matched =
     mosqueRequest.imam_data_matched &&
     mosqueRequest.mosque_license_matched &&
     mosqueRequest.national_address_matched;

            Debug.Log(
                "Ministry verification loaded for request " +
                mosqueRequest.request_id +
                " | Imam Data: " +
                GetMatchText(
                    mosqueRequest.imam_data_matched
                ) +
                " | Mosque License: " +
GetMatchText(
    mosqueRequest.mosque_license_matched
) +
                " | National Address: " +
                GetMatchText(
                    mosqueRequest.national_address_matched
                ) +
                " | Overall: " +
                GetOverallMatchText(
                    mosqueRequest.all_data_matched
                )
            );
        }
    }

    // يجدد جلسة الأدمن باستخدام refresh token المحفوظ.
    // عند النجاح يحفظ Access Token وRefresh Token الجديدين.
    public IEnumerator RefreshAdminSession(
        Action<bool> onCompleted)
    {
        // إذا كانت محاولة تجديد أخرى تعمل حاليًا، ننتظرها
        // بدل إرسال refresh token نفسه أكثر من مرة.
        if (isRefreshingSession)
        {
            while (isRefreshingSession)
            {
                yield return null;
            }

            onCompleted?.Invoke(
                lastRefreshSucceeded
            );

            yield break;
        }

        isRefreshingSession = true;
        lastRefreshSucceeded = false;

        if (config == null ||
            string.IsNullOrWhiteSpace(config.supabaseUrl) ||
            string.IsNullOrWhiteSpace(config.publishableKey))
        {
            Debug.LogError(
                "AdminMosqueRequestsService: Cannot refresh " +
                "the session because SupabaseConfig is missing."
            );

            isRefreshingSession = false;
            onCompleted?.Invoke(false);
            yield break;
        }

        string refreshToken =
            PlayerPrefs.GetString(
                "admin_refresh_token",
                ""
            );

        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            Debug.LogError(
                "AdminMosqueRequestsService: No admin refresh token " +
                "was found. The admin must log in again."
            );

            isRefreshingSession = false;
            onCompleted?.Invoke(false);
            yield break;
        }

        string refreshUrl =
            "https://" +
            config.supabaseUrl +
            ".supabase.co/auth/v1/token" +
            "?grant_type=refresh_token";

        string jsonBody =
            JsonUtility.ToJson(
                new RefreshTokenPayload
                {
                    refresh_token = refreshToken
                }
            );

        using (UnityWebRequest refreshRequest =
               new UnityWebRequest(
                   refreshUrl,
                   UnityWebRequest.kHttpVerbPOST
               ))
        {
            refreshRequest.uploadHandler =
                new UploadHandlerRaw(
                    Encoding.UTF8.GetBytes(
                        jsonBody
                    )
                );

            refreshRequest.downloadHandler =
                new DownloadHandlerBuffer();

            refreshRequest.SetRequestHeader(
                "apikey",
                config.publishableKey
            );

            refreshRequest.SetRequestHeader(
                "Content-Type",
                "application/json"
            );

            refreshRequest.SetRequestHeader(
                "Accept",
                "application/json"
            );

            Debug.Log(
                "AdminMosqueRequestsService: " +
                "Refreshing admin session..."
            );

            yield return refreshRequest.SendWebRequest();

            if (refreshRequest.result ==
                UnityWebRequest.Result.Success)
            {
                AdminSessionRefreshResponse response =
                    JsonUtility.FromJson<
                        AdminSessionRefreshResponse
                    >(
                        refreshRequest.downloadHandler.text
                    );

                if (response != null &&
                    !string.IsNullOrWhiteSpace(
                        response.access_token
                    ) &&
                    !string.IsNullOrWhiteSpace(
                        response.refresh_token
                    ))
                {
                    // Supabase يدور refresh token، لذلك يجب
                    // حفظ التوكنين الجديدين بعد كل تجديد ناجح.
                    PlayerPrefs.SetString(
                        "access_token",
                        response.access_token
                    );

                    PlayerPrefs.SetString(
                        "admin_refresh_token",
                        response.refresh_token
                    );

                    PlayerPrefs.Save();

                    lastRefreshSucceeded = true;

                    Debug.Log(
                        "AdminMosqueRequestsService: " +
                        "Admin session refreshed successfully."
                    );
                }
                else
                {
                    Debug.LogError(
                        "AdminMosqueRequestsService: " +
                        "Refresh response did not contain valid tokens."
                    );
                }
            }
            else
            {
                Debug.LogError(
                    "Failed to refresh admin session.\n" +
                    "HTTP: " +
                    refreshRequest.responseCode + "\n" +
                    "Error: " +
                    refreshRequest.error + "\n" +
                    "Response: " +
                    refreshRequest.downloadHandler.text
                );
            }
        }

        isRefreshingSession = false;
        onCompleted?.Invoke(lastRefreshSucceeded);
    }

    // البيانات المرسلة إلى endpoint تجديد الجلسة.
    [Serializable]
    private class RefreshTokenPayload
    {
        public string refresh_token;
    }

    // [NEW] تستخدم عندما لا يوجد سجل وزارة
    // أو عند حدوث خطأ في تحميل بيانات التحقق.
    private void SetVerificationAsNotMatched(
        MosqueRequestRecord mosqueRequest)
    {
        if (mosqueRequest == null)
        {
            return;
        }

        mosqueRequest.ministry_record_found = false;

        mosqueRequest.ministry_full_name = "";
        mosqueRequest.ministry_email = "";
        mosqueRequest.ministry_association_id = "";
        mosqueRequest.ministry_assigned_mosque = "";
        mosqueRequest.ministry_national_address = "";

        mosqueRequest.imam_name_matched = false;
        mosqueRequest.imam_email_matched = false;
        mosqueRequest.imam_data_matched = false;
        mosqueRequest.mosque_license_matched = false;
        mosqueRequest.national_address_matched = false;
        mosqueRequest.all_data_matched = false;
    }

    // [NEW] تقارن قيمتين بعد تنظيفهما من المسافات
    // والاختلاف البسيط في حالة الأحرف والتشكيل العربي.
    private bool AreValuesMatched(
        string firstValue,
        string secondValue)
    {
        string normalizedFirstValue =
            NormalizeForComparison(firstValue);

        string normalizedSecondValue =
            NormalizeForComparison(secondValue);

        // [NEW] القيمة الفارغة لا تعتبر مطابقة،
        // حتى لو كانت القيمتان فارغتين.
        if (string.IsNullOrWhiteSpace(
                normalizedFirstValue
            ) ||
            string.IsNullOrWhiteSpace(
                normalizedSecondValue
            ))
        {
            return false;
        }

        return string.Equals(
            normalizedFirstValue,
            normalizedSecondValue,
            StringComparison.Ordinal
        );
    }

    // [NEW] تنظف النص قبل المقارنة:
    // تزيل التشكيل والتطويل والمسافات الزائدة،
    // وتوحد بعض أشكال الحروف العربية.
    private string NormalizeForComparison(
        string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "";
        }

        string decomposedValue =
            value.Trim().Normalize(
                NormalizationForm.FormD
            );

        StringBuilder builder =
            new StringBuilder();

        foreach (char currentCharacter
                 in decomposedValue)
        {
            UnicodeCategory category =
                CharUnicodeInfo.GetUnicodeCategory(
                    currentCharacter
                );

            // [NEW] تجاهل التشكيل مثل الفتحة والضمة.
            if (category ==
                UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            // [NEW] تجاهل علامة التطويل العربية.
            if (currentCharacter == 'ـ')
            {
                continue;
            }

            char normalizedCharacter =
                currentCharacter;

            // [NEW] توحيد أشكال الألف المختلفة.
            if (currentCharacter == 'أ' ||
                currentCharacter == 'إ' ||
                currentCharacter == 'آ')
            {
                normalizedCharacter = 'ا';
            }
            // [NEW] توحيد الألف المقصورة مع الياء.
            else if (currentCharacter == 'ى')
            {
                normalizedCharacter = 'ي';
            }

            builder.Append(
                normalizedCharacter
            );
        }

        string cleanedValue =
            builder
                .ToString()
                .Normalize(
                    NormalizationForm.FormC
                )
                .ToLowerInvariant();

        // [NEW] إزالة المسافات والأسطر الزائدة
        // وتحويلها إلى مسافة واحدة فقط.
        string[] words =
            cleanedValue.Split(
                new[] { ' ', '\t', '\r', '\n' },
                StringSplitOptions.RemoveEmptyEntries
            );

        return string.Join(" ", words);
    }

    // [NEW] يحول نتيجة السطر إلى النص
    // الذي سيظهر لاحقًا في واجهة التفاصيل.
    private string GetMatchText(bool isMatched)
    {
        return isMatched
            ? "مطابق"
            : "غير مطابق";
    }

    // [NEW] يحول النتيجة العامة إلى النص
    // المستخدم في الشارة أعلى قسم التحقق.
    private string GetOverallMatchText(
        bool allDataMatched)
    {
        return allDataMatched
            ? "متطابق"
            : "غير متطابق";
    }

    // [NEW] ينظف القائمة القديمة ثم ينشئ كاردًا
    // لكل طلب موجود حاليًا داخل LoadedRequests.
    // ينظف القائمة القديمة ثم ينشئ كاردًا
    // لكل طلب موجود حاليًا داخل LoadedRequests.
    private void BuildRequestCards()
    {
        ClearGeneratedRequestCards();

        if (requestsContentParent == null ||
            requestCardTemplate == null)
        {
            Debug.LogError(
                "AdminMosqueRequestsService: " +
                "Requests Content Parent or Card Template is missing."
            );

            return;
        }

        if (LoadedRequests == null ||
            LoadedRequests.Length == 0)
        {
            Debug.Log(
                "AdminMosqueRequestsService: " +
                "No request cards to create."
            );

            // [NEW]
            // إرسال قائمة فارغة للفلتر عند عدم وجود طلبات،
            // حتى لا يحتفظ بمراجع الكروت القديمة.
            if (requestFilterTabs != null)
            {
                requestFilterTabs.SetRequestCards(
                    new AdminRequestCard[0]
                );
            }

            return;
        }

        foreach (MosqueRequestRecord requestRecord
                 in LoadedRequests)
        {
            if (requestRecord == null)
            {
                continue;
            }

            CreateRequestCard(requestRecord);
        }

        // [NEW]
        // إرسال جميع الكروت التي تم إنشاؤها من قاعدة البيانات
        // إلى سكربت الفلترة، حتى تعمل التبويبات عليها.
        if (requestFilterTabs != null)
        {
            requestFilterTabs.SetRequestCards(
                generatedRequestCards.ToArray()
            );
        }

        // إجبار Unity على تحديث ترتيب وحجم الـContent
        // بعد إضافة الكروت الجديدة.
        Canvas.ForceUpdateCanvases();

        LayoutRebuilder.ForceRebuildLayoutImmediate(
            requestsContentParent
        );

        Debug.Log(
            "AdminMosqueRequestsService: Created " +
            generatedRequestCards.Count +
            " request cards from database."
        );
    }

    // [NEW] ينشئ كاردًا واحدًا من القالب
    // ويربطه بسجل طلب واحد من قاعدة البيانات.
    private void CreateRequestCard(
        MosqueRequestRecord requestRecord)
    {
        // [NEW] إنشاء نسخة من RequestCardTemplate
        // ووضعها داخل Content الخاص بالـScroll View.
        AdminRequestCard newCard =
            Instantiate(
                requestCardTemplate,
                requestsContentParent
            );

        // [NEW] تسمية الكارد برقم الطلب لتسهيل معرفته في Hierarchy.
        newCard.gameObject.name =
            "RequestCard_" +
            requestRecord.request_id;

        // [NEW] تمرير بيانات الطلب الحقيقية ومراجع التنقل
        // إلى الكارد الذي تم إنشاؤه.
        newCard.InitializeFromSupabase(
            requestRecord,
            navigator,
            detailsView
        );

        // [NEW] القالب نفسه غير مفعّل،
        // لذلك نفعّل النسخة الجديدة فقط بعد تعبئتها.
        newCard.gameObject.SetActive(true);

        // [NEW] حفظ الكارد ضمن قائمة الكروت المنشأة
        // حتى نستطيع تنظيفه عند إعادة التحميل.
        generatedRequestCards.Add(newCard);
    }

    // [NEW] يحذف فقط الكروت التي أنشأها هذا السكربت.
    // لا يحذف RequestCardTemplate ولا أي عنصر يدوي آخر.
    private void ClearGeneratedRequestCards()
    {
        foreach (AdminRequestCard generatedCard
                 in generatedRequestCards)
        {
            if (generatedCard != null)
            {
                Destroy(generatedCard.gameObject);
            }
        }

        generatedRequestCards.Clear();
    }

}