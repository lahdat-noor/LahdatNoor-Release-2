using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Text;
using UnityEngine.Networking;

public class AdminRequestDetailsView : MonoBehaviour
{
    [Header("Mosque Details")]
    [SerializeField] private TMP_Text mosqueNameText;
    [SerializeField] private TMP_Text mosqueLocationText;
    // يعرض قيمة العنوان الوطني الإنجليزية بشكل مستقل
    // حتى لا يختلط اتجاهها مع النص العربي.
    [SerializeField]
    private TMP_Text nationalAddressValueText;
    // يعرض رقم رخصة المسجد القادم من association_id.
    [SerializeField] private TMP_Text mosqueLicenseNumberText;
    // يعرض قيمة رقم رخصة المسجد بشكل مستقل؛
    // حتى لا يختلط اتجاهها الإنجليزي مع النص العربي.
    [SerializeField]
    private TMP_Text mosqueLicenseNumberValueText;

    [Header("Imam Details")]
    [SerializeField] private TMP_Text imamNameText;
    [SerializeField] private TMP_Text emailLabelText;
    [SerializeField] private TMP_Text emailValueText;
    [SerializeField] private TMP_Text phoneLabelText;
    [SerializeField] private TMP_Text phoneValueText;

    [Header("Read-Only Detail Input Fields")]
    [SerializeField] private TMP_InputField mosqueNameInput;
    [SerializeField] private TMP_InputField nationalAddressInput;
    [SerializeField] private TMP_InputField mosqueLicenseInput;
    [SerializeField] private TMP_InputField imamNameInput;
    [SerializeField] private TMP_InputField imamEmailInput;

    [Header("Request Details")]
    [SerializeField] private TMP_Text requestDateText;
    [SerializeField] private TMP_Text requestStatusText;

    [Header("Location Verification Links")]
    [SerializeField] private Button openNationalAddressButton;
    [SerializeField] private Button openGoogleMapsButton;
    [SerializeField] private TMP_Text locationCheckMessageText;
    [SerializeField] private Color locationMessageNormalColor = Color.black;
    [SerializeField] private Color locationMessageErrorColor = new Color32(201, 75, 75, 255);

    [Header("Manual Location Comparison")]
    [SerializeField] private Toggle locationMatchedToggle;
    [SerializeField] private Toggle locationMismatchedToggle;
    [SerializeField] private TMP_Text locationVerificationFeedbackText;
    private string savedLocationVerificationStatus = "Pending";
    private bool locationVerificationSaving;
    private long locationVerificationRequestId;
    private int locationVerificationOperationVersion;
    private bool locationVerificationLoadPending;

    [System.Serializable]
    private class LocationVerificationPayload
    {
        public long p_request_id;
        public string p_status;
    }

    [System.Serializable]
    private class LocationVerificationRow
    {
        public string location_verification_status;
    }

    private void Awake()
    {
        if (locationMatchedToggle != null)
            locationMatchedToggle.onValueChanged.AddListener(OnMatchedToggleChanged);
        if (locationMismatchedToggle != null)
            locationMismatchedToggle.onValueChanged.AddListener(OnMismatchedToggleChanged);
    }

    // DisplayRequest can be called before the details panel becomes active.
    // Defer the Supabase load until Unity can run coroutines on this component.
    private void OnEnable()
    {
        TryStartLocationVerificationLoad();
    }

    private void TryStartLocationVerificationLoad()
    {
        if (!locationVerificationLoadPending || !isActiveAndEnabled ||
            currentRequestRecord == null) return;

        locationVerificationLoadPending = false;
        StartCoroutine(LoadLocationVerification(locationVerificationRequestId, locationVerificationOperationVersion));
    }

    private void OnDestroy()
    {
        if (locationMatchedToggle != null)
            locationMatchedToggle.onValueChanged.RemoveListener(OnMatchedToggleChanged);
        if (locationMismatchedToggle != null)
            locationMismatchedToggle.onValueChanged.RemoveListener(OnMismatchedToggleChanged);
    }

    private void OnMatchedToggleChanged(bool selected)
    {
        if (selected) ChooseLocationVerification("Matched");
    }

    private void OnMismatchedToggleChanged(bool selected)
    {
        if (selected) ChooseLocationVerification("Mismatched");
    }

    private void SetLocationToggles(string status)
    {
        if (locationMatchedToggle != null)
            locationMatchedToggle.SetIsOnWithoutNotify(status == "Matched");
        if (locationMismatchedToggle != null)
            locationMismatchedToggle.SetIsOnWithoutNotify(status == "Mismatched");
    }

    // Reapply after the UI hierarchy/ToggleGroup has updated for this frame.
    private IEnumerator RestoreLocationTogglesNextFrame(long requestId, int version)
    {
        yield return null;
        if (currentRequestRecord == null || currentRequestRecord.request_id != requestId ||
            version != locationVerificationOperationVersion) yield break;
        SetLocationToggles(savedLocationVerificationStatus);
    }

    private void SetLocationVerificationFeedback(string message, bool error = false)
    {
        if (locationVerificationFeedbackText == null) return;
        if (locationVerificationFeedbackText is RTLTMPro.RTLTextMeshPro rtl)
            rtl.text = message;
        else
            locationVerificationFeedbackText.text = ArabicSupport.Fix(message, false, false);
        locationVerificationFeedbackText.color = error ? locationMessageErrorColor : locationMessageNormalColor;
    }

    private bool CanApproveCurrentRequest()
    {
        return currentRequestCard != null && currentRequestRecord != null &&
            currentRequestCard.Status == AdminRequestCard.RequestStatus.Pending &&
            currentRequestRecord.all_data_matched &&
            savedLocationVerificationStatus == "Matched" &&
            !locationVerificationSaving &&
            locationVerificationRequestId == currentRequestRecord.request_id;
    }

    private void ChooseLocationVerification(string status)
    {
        if (currentRequestRecord == null || currentRequestCard == null ||
            currentRequestCard.Status != AdminRequestCard.RequestStatus.Pending ||
            !AreBothLocationMapsAvailable() ||
            locationVerificationSaving || locationVerificationRequestId != currentRequestRecord.request_id)
        {
            SetLocationToggles(savedLocationVerificationStatus);
            return;
        }
        if (status == savedLocationVerificationStatus)
        {
            SetLocationToggles(status);
            return;
        }
        if (config == null)
        {
            SetLocationToggles(savedLocationVerificationStatus);
            SetLocationVerificationFeedback("تعذر حفظ نتيجة المقارنة: إعدادات الاتصال غير متوفرة.", true);
            return;
        }
        // Invalidate any earlier GET so it cannot overwrite the new selection.
        locationVerificationOperationVersion++;
        locationVerificationSaving = true;
        SetLocationToggles(status);
        SetLocationVerificationFeedback("جارٍ حفظ نتيجة مقارنة الموقعين...");
        UpdateRequestActions();
        StartCoroutine(SaveLocationVerification(status, currentRequestRecord.request_id, locationVerificationOperationVersion));
    }

    private IEnumerator LoadLocationVerification(long requestId, int version, bool retry = true)
    {
        if (config == null) { SetLocationVerificationFeedback("إعدادات الاتصال غير متوفرة.", true); yield break; }
        string token = PlayerPrefs.GetString("access_token", "");
        if (string.IsNullOrWhiteSpace(token)) { SetLocationVerificationFeedback("يرجى تسجيل الدخول مجددًا.", true); yield break; }
        string url = "https://" + config.supabaseUrl + ".supabase.co/rest/v1/mosque_request?request_id=eq." + requestId + "&select=location_verification_status";
        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.SetRequestHeader("apikey", config.publishableKey);
            request.SetRequestHeader("Authorization", "Bearer " + token);
            yield return request.SendWebRequest();
            if (version != locationVerificationOperationVersion || currentRequestRecord == null || currentRequestRecord.request_id != requestId) yield break;
            if (request.responseCode == 401 && retry && adminSessionService != null)
            {
                bool refreshed = false;
                yield return StartCoroutine(adminSessionService.RefreshAdminSession(ok => refreshed = ok));
                if (refreshed) yield return StartCoroutine(LoadLocationVerification(requestId, version, false));
                else SetLocationVerificationFeedback("انتهت الجلسة. يرجى تسجيل الدخول مجددًا.", true);
                yield break;
            }
            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Location verification load failed: " + request.responseCode + " " + request.downloadHandler.text);
                SetLocationVerificationFeedback("تعذر تحميل نتيجة المقارنة. حاول فتح الطلب مجددًا.", true);
                yield break;
            }
            string response = request.downloadHandler.text;
            LocationVerificationRow[] rows = JsonHelperLocation.FromJson<LocationVerificationRow>(response);
            if (rows == null || rows.Length == 0)
            {
                SetLocationVerificationFeedback("تعذر قراءة حالة المقارنة لهذا الطلب.", true);
                yield break;
            }
            string status = rows[0].location_verification_status;
            savedLocationVerificationStatus = status == "Matched" || status == "Mismatched" ? status : "Pending";
            SetLocationToggles(savedLocationVerificationStatus);
            StartCoroutine(RestoreLocationTogglesNextFrame(requestId, version));
            SetLocationVerificationFeedback(savedLocationVerificationStatus == "Pending" ? "لم يتم تأكيد مقارنة الموقعين بعد." :
                savedLocationVerificationStatus == "Matched" ? "تم تأكيد تطابق الموقعين." : "الموقعان غير متطابقين؛ يمكن تعديل النتيجة بعد إعادة التحقق.");
            UpdateRequestActions();
        }
    }

    private IEnumerator SaveLocationVerification(string status, long requestId, int version, bool retry = true)
    {
        string token = PlayerPrefs.GetString("access_token", "");
        if (string.IsNullOrWhiteSpace(token))
        {
            FinishLocationSave(false, status, requestId, version);
            yield break;
        }
        string url = "https://" + config.supabaseUrl + ".supabase.co/rest/v1/rpc/admin_set_mosque_location_verification";
        var payload = new LocationVerificationPayload { p_request_id = requestId, p_status = status };
        using (UnityWebRequest request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
        {
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload)));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("apikey", config.publishableKey);
            request.SetRequestHeader("Authorization", "Bearer " + token);
            request.SetRequestHeader("Content-Type", "application/json");
            yield return request.SendWebRequest();
            if (version != locationVerificationOperationVersion || currentRequestRecord == null || currentRequestRecord.request_id != requestId) yield break;
            if (request.responseCode == 401 && retry && adminSessionService != null)
            {
                bool refreshed = false;
                yield return StartCoroutine(adminSessionService.RefreshAdminSession(ok => refreshed = ok));
                if (refreshed) yield return StartCoroutine(SaveLocationVerification(status, requestId, version, false));
                else FinishLocationSave(false, status, requestId, version);
                yield break;
            }
            bool success = request.result == UnityWebRequest.Result.Success;
            if (!success) Debug.LogError("Location verification save failed: " + request.responseCode + " " + request.downloadHandler.text);
            FinishLocationSave(success, status, requestId, version);
        }
    }

    private void FinishLocationSave(bool success, string status, long requestId, int version)
    {
        if (version != locationVerificationOperationVersion || currentRequestRecord == null || currentRequestRecord.request_id != requestId) return;
        locationVerificationSaving = false;
        if (success) savedLocationVerificationStatus = status;
        SetLocationToggles(savedLocationVerificationStatus);
        StartCoroutine(RestoreLocationTogglesNextFrame(requestId, version));
        SetLocationVerificationFeedback(success ? (status == "Matched" ? "تم حفظ تطابق الموقعين." : "تم حفظ عدم تطابق الموقعين.") : "فشل حفظ المقارنة. لم تتغير النتيجة المحفوظة.", !success);
        UpdateRequestActions();
    }

    // Unity JsonUtility cannot parse a top-level JSON array directly.
    private static class JsonHelperLocation
    {
        [System.Serializable] private class Wrapper<T> { public T[] items; }
        public static T[] FromJson<T>(string json)
        {
            try { return JsonUtility.FromJson<Wrapper<T>>("{\"items\":" + json + "}").items; }
            catch (System.Exception ex) { Debug.LogError("Location verification JSON error: " + ex.Message); return null; }
        }
    }

    [Header("Request Actions")]
    [SerializeField] private GameObject approveButton;
    [SerializeField] private GameObject rejectButton;
    // تظهر هذه الرسالة عندما يكون الطلب قيد المراجعة
    // ولكن لا يمكن الموافقة عليه بسبب عدم تطابق البيانات.
    [SerializeField]
    private TMP_Text approveBlockedMessageText;

    [Header("Approve Confirmation Popup")]

    // نافذة تأكيد الموافقة التي تظهر قبل إرسال القرار إلى Supabase.
    [SerializeField] private GameObject approveConfirmPopup;

    // زر التأكيد الموجود داخل نافذة الموافقة.
    [SerializeField] private Button confirmApproveButton;

    // زر إلغاء الموافقة وإغلاق النافذة.
    [SerializeField] private Button cancelApproveButton;

    // إعدادات Supabase المستخدمة لاستدعاء دالة الموافقة.
    [SerializeField] private SupabaseConfig config;

    [Header("Admin Session")]

    // الخدمة المشتركة المسؤولة عن تجديد جلسة الأدمن عند انتهاء التوكن.
    [SerializeField]
    private AdminMosqueRequestsService adminSessionService;

    // يمنع إرسال طلب الموافقة أكثر من مرة أثناء انتظار استجابة Supabase.
    private bool isApprovingRequest = false;


    [Header("Approved State")]
    [SerializeField] private GameObject approvedStatePanel;

    [Header("Rejected State")]

    // تظهر عندما تكون حالة الطلب مرفوضة.
    [SerializeField] private GameObject rejectedStatePanel;

    // يعرض سبب الرفض المحفوظ في قاعدة البيانات.
    [SerializeField] private TMP_Text rejectedReasonText;

    [Header("Verification Panel")]

    // لوحة نتيجة التحقق كاملة.
    [SerializeField] private GameObject verificationPanel;
    // صورة خلفية مربع التحقق الكبير.
    // يتغير لونها إلى أخضر فاتح أو أحمر فاتح حسب النتيجة العامة.
    [SerializeField] private Image verificationPanelBackground;

    // إطار مربع التحقق الكبير.
    // يتغير إلى أخضر أو أحمر حسب النتيجة العامة.
    [SerializeField] private Outline verificationPanelOutline;

    [Header("Overall Verification Groups")]
    // مجموعة شكل النتيجة العامة عندما تكون البيانات متطابقة.
    [SerializeField] private GameObject matchedOverallGroup;

    // مجموعة شكل النتيجة العامة عندما تكون البيانات غير متطابقة.
    [SerializeField] private GameObject notMatchedOverallGroup;

    [Header("Imam Verification Groups")]
    // مجموعة حالة بيانات الإمام عندما تكون مطابقة.
    [SerializeField] private GameObject imamMatchedGroup;

    // مجموعة حالة بيانات الإمام عندما تكون غير مطابقة.
    [SerializeField] private GameObject imamNotMatchedGroup;

    [Header("Mosque Verification Groups")]
    // مجموعة حالة اسم المسجد عندما يكون مطابقًا.
    [SerializeField] private GameObject mosqueMatchedGroup;

    // مجموعة حالة اسم المسجد عندما يكون غير مطابق.
    [SerializeField] private GameObject mosqueNotMatchedGroup;

    [Header("National Address Verification Groups")]
    // مجموعة حالة العنوان الوطني عندما يكون مطابقًا.
    [SerializeField] private GameObject nationalAddressMatchedGroup;

    // مجموعة حالة العنوان الوطني عندما يكون غير مطابق.
    [SerializeField] private GameObject nationalAddressNotMatchedGroup;
    // خلفية شارة النتيجة العامة.
    [SerializeField] private Image overallVerificationBadge;

    // نص النتيجة العامة: متطابق أو غير متطابق.
    [SerializeField] private TMP_Text overallVerificationStatusText;

    // أيقونة النتيجة العامة.
    [SerializeField] private Image overallVerificationIcon;

    // وصف نتيجة التحقق.
    [SerializeField] private TMP_Text verificationDescriptionText;

    [Header("Imam Verification")]

    // نص وأيقونة نتيجة التحقق من بيانات الإمام.
    [SerializeField] private TMP_Text imamVerificationStatusText;
    [SerializeField] private Image imamVerificationStatusIcon;

    [Header("Mosque Verification")]

    // نص وأيقونة نتيجة التحقق من اسم المسجد.
    [SerializeField] private TMP_Text mosqueVerificationStatusText;
    [SerializeField] private Image mosqueVerificationStatusIcon;

    [Header("National Address Verification")]

    // نص وأيقونة نتيجة التحقق من العنوان الوطني.
    [SerializeField] private TMP_Text nationalAddressVerificationStatusText;
    [SerializeField] private Image nationalAddressVerificationStatusIcon;

    [Header("Verification Icons")]

    // أيقونة الصح التي تظهر عند التطابق.
    [SerializeField] private Sprite matchedIconSprite;

    // أيقونة الخطأ التي تظهر عند عدم التطابق.
    [SerializeField] private Sprite notMatchedIconSprite;

    [SerializeField] private float notMatchedIconOffsetX = 18f;

    // يحفظ مكان الأيقونة الأصلي المستخدم في حالة "متطابق".
    private Vector2 overallVerificationIconOriginalPosition;


    [Header("Verification Colors")]

    // لون النص والأيقونة عند التطابق.
    [SerializeField]
    private Color matchedColor =
        new Color32(20, 157, 54, 255);

    // لون النص والأيقونة عند عدم التطابق.
    [SerializeField]
    private Color notMatchedColor =
        new Color32(201, 75, 75, 255);

    // لون خلفية الشارة عند التطابق.
    [SerializeField]
    private Color matchedBadgeColor =
        new Color32(229, 247, 232, 255);

    // لون خلفية الشارة عند عدم التطابق.
    [SerializeField]
    private Color notMatchedBadgeColor =
        new Color32(248, 220, 220, 255);

    // لون خلفية مربع التحقق الكبير عند تطابق جميع البيانات.
    [SerializeField]
    private Color matchedPanelColor =
        new Color32(243, 251, 244, 255);

    // لون خلفية مربع التحقق الكبير عند وجود بيانات غير متطابقة.
    [SerializeField]
    private Color notMatchedPanelColor =
        new Color32(255, 244, 244, 255);

    // لون إطار مربع التحقق الكبير عند التطابق.
    [SerializeField]
    private Color matchedPanelOutlineColor =
        new Color32(20, 157, 54, 255);

    // لون إطار مربع التحقق الكبير عند عدم التطابق.
    [SerializeField]
    private Color notMatchedPanelOutlineColor =
        new Color32(201, 75, 75, 255);


    [Header("Supported Mosque Navigation")]
    [SerializeField] private AdminPanelNavigator navigator;
    [SerializeField]
    private SupportedMosqueDetailsView supportedMosqueDetailsView;

    // يحتفظ بالكارد الذي فتح صفحة التفاصيل.
    private AdminRequestCard currentRequestCard;

    // يحتفظ بسجل الطلب الحقيقي القادم من Supabase.
    private MosqueRequestRecord currentRequestRecord;

    public AdminRequestCard CurrentRequestCard =>
        currentRequestCard;

    // نحتاج هذا السجل لاحقًا عند تنفيذ الموافقة والرفض.
    public MosqueRequestRecord CurrentRequestRecord =>
        currentRequestRecord;
    // يمثل البيانات التي سترسل إلى دالة الرفض في Supabase.
    // أسماء الحقول يجب أن تطابق باراميترات دالة SQL.
    [System.Serializable]
    private class RejectMosqueRequestPayload
    {
        public long p_request_id;
        public string p_rejection_reason;
    }
    // يمثل البيانات التي سترسل إلى دالة الموافقة في Supabase.
    // اسم p_request_id يجب أن يطابق اسم باراميتر دالة SQL.
    [System.Serializable]
    private class ApproveMosqueRequestPayload
    {
        public long p_request_id;
    }

    [Header("Reject Reason Popup")]

    // نافذة إدخال سبب رفض طلب دعم المسجد.
    [SerializeField] private GameObject rejectReasonPopup;

    // حقل كتابة سبب الرفض.
    // يقبل مكوّن RTLTMPro Input Field لأنه مبني على TMP Input Field.
    [SerializeField] private TMP_InputField rejectionReasonInput;

    // زر تأكيد الرفض الموجود داخل النافذة.
    [SerializeField] private Button confirmRejectButton;

    // زر إلغاء الرفض وإغلاق النافذة.
    [SerializeField] private Button cancelRejectButton;

    // يمنع إرسال عملية الرفض أكثر من مرة أثناء انتظار Supabase.
    private bool isRejectingRequest = false;
    public void DisplayRequest(
        AdminRequestCard requestCard)
    {
        if (requestCard == null)
        {
            Debug.LogError(
                "AdminRequestDetailsView: " +
                "Cannot display a null request card."
            );

            return;
        }

        currentRequestCard = requestCard;

        // الحصول على سجل الطلب الحقيقي المرتبط بالكارد.
        currentRequestRecord =
            requestCard.RequestRecord;
        if (currentRequestRecord == null)
        {
            Debug.LogError("AdminRequestDetailsView: RequestRecord is missing.");
            return;
        }
        Debug.Log(
    "DETAILS CHECK | Request: " +
    currentRequestRecord.request_id +
    " | Imam: " + currentRequestRecord.imam_data_matched +
    " | License: " + currentRequestRecord.mosque_license_matched +
    " | Address: " + currentRequestRecord.national_address_matched +
    " | Overall: " + currentRequestRecord.all_data_matched
);

        if (currentRequestRecord == null)
        {
            Debug.LogError(
                "AdminRequestDetailsView: " +
                "The selected card does not contain " +
                "a MosqueRequestRecord."
            );

            return;
        }

        locationVerificationOperationVersion++;
        locationVerificationRequestId = currentRequestRecord.request_id;
        savedLocationVerificationStatus = "Pending";
        locationVerificationSaving = false;
        SetLocationToggles("Pending");
        SetLocationVerificationFeedback("جارٍ تحميل نتيجة مقارنة الموقعين...");
        locationVerificationLoadPending = true;
        TryStartLocationVerificationLoad();

        // Show the Arabic labels separately from their read-only values.
        // Keep the original TMP_Text references for backward compatibility.
        if (mosqueNameText != null)
            mosqueNameText.text = ArabicSupport.Fix(
                mosqueNameInput != null ? "اسم المسجد:" : "اسم المسجد: " + currentRequestRecord.mosque_name);

        if (mosqueLocationText != null)
            mosqueLocationText.text = ArabicSupport.Fix("العنوان الوطني:");

        if (mosqueLicenseNumberText != null)
            mosqueLicenseNumberText.text = ArabicSupport.Fix("رقم رخصة المسجد:");

        if (imamNameText != null)
            imamNameText.text = ArabicSupport.Fix(
                imamNameInput != null ? "اسم الإمام:" : "اسم الإمام: " + currentRequestRecord.imam_name);

        if (emailLabelText != null)
            emailLabelText.text = ArabicSupport.Fix("البريد الإلكتروني:");

        // The new fields display data; they never write back to Supabase.
        SetReadOnlyValue(mosqueNameInput, ArabicSupport.Fix(currentRequestRecord.mosque_name ?? ""));
        SetReadOnlyValue(nationalAddressInput, currentRequestRecord.national_address ?? "");
        SetReadOnlyValue(mosqueLicenseInput, currentRequestRecord.association_id ?? "");
        SetReadOnlyValue(imamNameInput, ArabicSupport.Fix(currentRequestRecord.imam_name ?? ""));
        SetReadOnlyValue(imamEmailInput, currentRequestRecord.imam_email ?? "");

        // Hide only legacy value texts when the replacement Input Field is assigned.
        // Keep the original name/label texts visible as field titles.
        if (nationalAddressValueText != null)
        {
            nationalAddressValueText.gameObject.SetActive(nationalAddressInput == null);
            if (nationalAddressInput == null)
                nationalAddressValueText.text = currentRequestRecord.national_address ?? "";
        }

        if (mosqueLicenseNumberValueText != null)
        {
            mosqueLicenseNumberValueText.gameObject.SetActive(mosqueLicenseInput == null);
            if (mosqueLicenseInput == null)
                mosqueLicenseNumberValueText.text = currentRequestRecord.association_id ?? "";
        }

        if (emailValueText != null)
        {
            emailValueText.gameObject.SetActive(imamEmailInput == null);
            if (imamEmailInput == null)
                emailValueText.text = currentRequestRecord.imam_email ?? "";
        }

        // جدول imam لا يحتوي على رقم جوال حاليًا،
        // لذلك نخفي عنوان وقيمة رقم الجوال.
        if (phoneLabelText != null)
        {
            phoneLabelText.gameObject.SetActive(
                false
            );
        }

        if (phoneValueText != null)
        {
            phoneValueText.gameObject.SetActive(
                false
            );
        }

        // عرض تاريخ تقديم الطلب.
        if (requestDateText != null)
        {
            requestDateText.text =
                ArabicSupport.Fix(
                    "تاريخ تقديم الطلب: " +
                    requestCard.RequestDate
                );
        }

        // عرض حالة الطلب الحالية.
        if (requestStatusText != null)
        {
            requestStatusText.text =
                ArabicSupport.Fix(
                    "الحالة: " +
                    requestCard.GetStatusArabicText()
                );
        }

        // عرض نتائج التحقق الخاصة بنفس الطلب.
        UpdateVerificationUI();

        UpdateLocationCheckUI();

        // تحديث الأزرار ولوحات القبول والرفض حسب الحالة.
        UpdateRequestActions();
    }

    // Called whenever a request is displayed. Read-only prevents editing,
    // while Interactable may remain enabled so the user can select/copy text.
    private static void SetReadOnlyValue(TMP_InputField field, string value)
    {
        if (field == null) return;
        field.readOnly = true;
        field.SetTextWithoutNotify(value ?? "");
        field.ForceLabelUpdate();
    }

    private void UpdateLocationCheckUI()
    {
        bool addressMatched = currentRequestRecord != null &&
                              currentRequestRecord.national_address_matched;
        bool hasAddress = currentRequestRecord != null &&
                          !string.IsNullOrWhiteSpace(currentRequestRecord.national_address);
        bool hasCoordinates = currentRequestRecord != null &&
                              currentRequestRecord.latitude >= -90f &&
                              currentRequestRecord.latitude <= 90f &&
                              currentRequestRecord.longitude >= -180f &&
                              currentRequestRecord.longitude <= 180f &&
                              (currentRequestRecord.latitude != 0f ||
                               currentRequestRecord.longitude != 0f);

        if (openNationalAddressButton != null)
            openNationalAddressButton.interactable = addressMatched && hasAddress;
        if (openGoogleMapsButton != null)
            openGoogleMapsButton.interactable = addressMatched && hasCoordinates;

        if (locationCheckMessageText == null) return;

        string message;
        bool error;
        if (!addressMatched)
        {
            message = "العنوان الوطني غير مطابق للسجلات المعتمدة؛ لا يمكن التحقق من الموقع.";
            error = true;
        }
        else if (!hasCoordinates)
        {
            message = "لم يتم تحديد موقع صالح للمسجد على الخريطة.";
            error = true;
        }
        else
        {
            message = "يرجى مقارنة العنوان الوطني بموقع المسجد على الخريطة والتأكد من تطابقهما قبل الموافقة.";
            error = false;
        }
        if (locationCheckMessageText is RTLTMPro.RTLTextMeshPro rtlText)
        {
            rtlText.text = message;
        }
        else
        {
            locationCheckMessageText.text = ArabicSupport.Fix(message, false, false);
        }
        locationCheckMessageText.color = error ? locationMessageErrorColor : locationMessageNormalColor;
    }

    public void OpenNationalAddressMap()
    {
        if (currentRequestRecord == null || !currentRequestRecord.national_address_matched ||
            string.IsNullOrWhiteSpace(currentRequestRecord.national_address)) return;

        string code = UnityWebRequest.EscapeURL(currentRequestRecord.national_address.Trim());
        Application.OpenURL("https://maps.splonline.com.sa/?search=" + code + "&component=" + code);
    }

    public void OpenMosqueGoogleMap()
    {
        if (currentRequestRecord == null || !currentRequestRecord.national_address_matched) return;

        float lat = currentRequestRecord.latitude;
        float lon = currentRequestRecord.longitude;
        if (lat < -90f || lat > 90f || lon < -180f || lon > 180f ||
            (lat == 0f && lon == 0f)) return;

        string location = lat.ToString("R", System.Globalization.CultureInfo.InvariantCulture) +
                          "," + lon.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
        Application.OpenURL("https://www.google.com/maps/search/?api=1&query=" +
                            UnityWebRequest.EscapeURL(location));
    }

    // يعرض نتيجة التحقق لكل عنصر والنتيجة العامة.
    // يعرض مجموعة التطابق أو عدم التطابق لكل جزء
    // بدون تغيير أماكن النصوص أو أحجام الأيقونات برمجيًا.
    private void UpdateVerificationUI()
    {
        if (currentRequestRecord == null)
        {
            return;
        }

        if (verificationPanel != null)
        {
            verificationPanel.SetActive(true);
        }

        // عرض شكل نتيجة بيانات الإمام.
        SetVerificationGroups(
            imamMatchedGroup,
            imamNotMatchedGroup,
            currentRequestRecord.imam_data_matched
        );

        // عرض شكل نتيجة اسم المسجد.
        SetVerificationGroups(
            mosqueMatchedGroup,
            mosqueNotMatchedGroup,
    currentRequestRecord.mosque_license_matched
        );

        // عرض شكل نتيجة العنوان الوطني.
        SetVerificationGroups(
            nationalAddressMatchedGroup,
            nationalAddressNotMatchedGroup,
            currentRequestRecord.national_address_matched
        );

        // النتيجة العامة تكون متطابقة فقط
        // عندما تكون النتائج الثلاث كلها متطابقة.
        bool isOverallMatched =
            currentRequestRecord.all_data_matched;

        // عرض مجموعة النتيجة العامة المناسبة.
        SetVerificationGroups(
            matchedOverallGroup,
            notMatchedOverallGroup,
            isOverallMatched
        );

        // تغيير لون خلفية الشارة فقط،
        // بدون تغيير حجم أو مكان المحتوى داخلها.
        if (overallVerificationBadge != null)
        {
            overallVerificationBadge.color =
                isOverallMatched
                    ? matchedBadgeColor
                    : notMatchedBadgeColor;
        }

        // تغيير لون خلفية مربع التحقق الكبير حسب النتيجة العامة.
        if (verificationPanelBackground != null)
        {
            verificationPanelBackground.color =
                isOverallMatched
                    ? matchedPanelColor
                    : notMatchedPanelColor;
        }

        // تغيير لون إطار مربع التحقق الكبير حسب النتيجة العامة.
        if (verificationPanelOutline != null)
        {
            verificationPanelOutline.effectColor =
                isOverallMatched
                    ? matchedPanelOutlineColor
                    : notMatchedPanelOutlineColor;
        }

        // تغيير وصف نتيجة التحقق حسب النتيجة العامة.
        if (verificationDescriptionText != null)
        {
            verificationDescriptionText.text =
                ArabicSupport.Fix(
                    isOverallMatched
                        ? "تم التحقق من البيانات وفق السجلات المعتمدة."
                        : "يوجد اختلاف بين بيانات الطلب والسجلات المعتمدة."
                );

            verificationDescriptionText.color =
                isOverallMatched
                    ? matchedColor
                    : notMatchedColor;
        }
    }

    // يظهر مجموعة واحدة فقط حسب نتيجة التحقق.
    // عند التطابق تظهر Matched Group.
    // وعند عدم التطابق تظهر Not Matched Group.
    private void SetVerificationGroups(
        GameObject matchedGroup,
        GameObject notMatchedGroup,
        bool isMatched)
    {
        if (matchedGroup != null)
        {
            matchedGroup.SetActive(isMatched);
        }

        if (notMatchedGroup != null)
        {
            notMatchedGroup.SetActive(!isMatched);
        }
    }


    // يحدّث صفًا واحدًا من صفوف التحقق،
    // ويعرض مطابق أو غير مطابق مع الأيقونة المناسبة.
    private void UpdateVerificationRow(
        TMP_Text statusText,
        Image statusIcon,
        bool isMatched)
    {
        if (statusText != null)
        {
            statusText.text =
                ArabicSupport.Fix(
                    isMatched
                        ? "مطابق"
                        : "غير مطابق"
                );

            statusText.color =
                isMatched
                    ? matchedColor
                    : notMatchedColor;
        }

        if (statusIcon != null)
        {
            // اختيار أيقونة الصح أو الخطأ حسب نتيجة هذا الصف.
            statusIcon.sprite =
                isMatched
                    ? matchedIconSprite
                    : notMatchedIconSprite;

            // عدم تلوين السبرايت برمجيًا؛ حتى يظهر الأخضر أو الأحمر الأصلي بدون تغميق.
            statusIcon.color =
                Color.white;
        }

    }

    // تفتح نافذة تأكيد الموافقة.
    // لا تعدّل قاعدة البيانات في هذه المرحلة.
    public void OpenApproveConfirmPopup()
    {
        // لا يمكن فتح نافذة الموافقة بدون طلب محدد.
        if (currentRequestCard == null ||
            currentRequestRecord == null)
        {
            Debug.LogError(
                "AdminRequestDetailsView: No request is selected."
            );

            return;
        }

        // السماح بالموافقة فقط على الطلب قيد المراجعة.
        if (currentRequestCard.Status !=
            AdminRequestCard.RequestStatus.Pending)
        {
            Debug.LogWarning(
                "AdminRequestDetailsView: " +
                "Only pending requests can be approved."
            );

            return;
        }

        // منع فتح نافذة الموافقة إذا كان أحد
        // عناصر التحقق غير متطابق.
        if (!CanApproveCurrentRequest())
        {
            Debug.LogWarning(
                "AdminRequestDetailsView: " +
                "Cannot approve this request because " +
                "the verification result is not matched."
            );

            return;
        }


        if (approveConfirmPopup != null)
        {
            approveConfirmPopup.SetActive(true);
        }
    }

    // تغلق نافذة تأكيد الموافقة بدون تنفيذ أي تعديل.
    public void CloseApproveConfirmPopup()
    {
        // منع إغلاق النافذة أثناء إرسال عملية الموافقة.
        if (isApprovingRequest)
        {
            return;
        }

        if (approveConfirmPopup != null)
        {
            approveConfirmPopup.SetActive(false);
        }
    }

    // تُستدعى عند الضغط على زر تأكيد الموافقة.
    // تتحقق من الطلب ثم تبدأ استدعاء Supabase.
    public void ConfirmApproveRequest()
    {
        // منع تشغيل الموافقة مرة ثانية أثناء انتظار الطلب الحالي.
        if (isApprovingRequest)
        {
            return;
        }

        // التأكد أن هناك طلبًا حقيقيًا محددًا.
        if (currentRequestCard == null ||
            currentRequestRecord == null)
        {
            Debug.LogError(
                "AdminRequestDetailsView: " +
                "No mosque request is selected."
            );

            return;
        }

        // السماح بالموافقة فقط إذا كان الطلب قيد المراجعة.
        if (currentRequestCard.Status !=
            AdminRequestCard.RequestStatus.Pending)
        {
            Debug.LogWarning(
                "AdminRequestDetailsView: " +
                "This request has already been processed."
            );

            return;
        }
        // حماية إضافية قبل إرسال الطلب إلى Supabase.
        // لا تتم الموافقة إذا كانت نتيجة التحقق العامة غير متطابقة.
        if (!CanApproveCurrentRequest())
        {
            Debug.LogWarning(
                "AdminRequestDetailsView: " +
                "Approval was blocked because " +
                "the request data is not fully matched."
            );

            return;
        }

        // بدء إرسال الموافقة إلى Supabase.
        StartCoroutine(
            ApproveCurrentMosqueRequest()
        );


    }
    // تستدعي دالة admin_approve_mosque_request في Supabase.
    // دالة قاعدة البيانات تضيف المسجد وتحدث حالة الطلب
    // داخل عملية واحدة آمنة.
    private IEnumerator ApproveCurrentMosqueRequest(
        bool allowRefreshRetry = true)
    {
        // التأكد أن إعدادات Supabase مربوطة.
        if (config == null)
        {
            Debug.LogError(
                "AdminRequestDetailsView: " +
                "SupabaseConfig is not connected."
            );

            yield break;
        }

        // قراءة جلسة تسجيل دخول الأدمن الحقيقية.
        string accessToken =
            PlayerPrefs.GetString(
                "access_token",
                ""
            );

        // منع التنفيذ بدون JWT حقيقي.
        if (string.IsNullOrWhiteSpace(
                accessToken
            ))
        {
            Debug.LogError(
                "AdminRequestDetailsView: " +
                "No access token was found."
            );

            yield break;
        }

        // منع الضغط المتكرر أثناء إرسال الطلب.
        isApprovingRequest = true;

        // تعطيل زر التأكيد أثناء انتظار Supabase.
        if (confirmApproveButton != null)
        {
            confirmApproveButton.interactable =
                false;
        }

        // تعطيل زر الإلغاء أثناء تنفيذ العملية.
        if (cancelApproveButton != null)
        {
            cancelApproveButton.interactable =
                false;
        }

        // تجهيز رقم الطلب الذي سترسله Unity إلى الدالة.
        ApproveMosqueRequestPayload payload =
            new ApproveMosqueRequestPayload
            {
                p_request_id =
                    currentRequestRecord.request_id
            };

        // تحويل البيانات إلى JSON.
        string jsonBody =
            JsonUtility.ToJson(payload);

        // رابط استدعاء دالة الموافقة في Supabase.
        string rpcUrl =
            "https://" +
            config.supabaseUrl +
            ".supabase.co/rest/v1/rpc/" +
            "admin_approve_mosque_request";

        using (UnityWebRequest request =
               new UnityWebRequest(
                   rpcUrl,
                   UnityWebRequest.kHttpVerbPOST
               ))
        {
            // إرسال JSON داخل جسم الطلب.
            request.uploadHandler =
                new UploadHandlerRaw(
                    Encoding.UTF8.GetBytes(
                        jsonBody
                    )
                );

            // استقبال استجابة الدالة من Supabase.
            request.downloadHandler =
                new DownloadHandlerBuffer();

            // مفتاح مشروع Supabase العام.
            request.SetRequestHeader(
                "apikey",
                config.publishableKey
            );

            // جلسة الأدمن المسجل حاليًا.
            request.SetRequestHeader(
                "Authorization",
                "Bearer " + accessToken
            );

            // تحديد أن البيانات المرسلة JSON.
            request.SetRequestHeader(
                "Content-Type",
                "application/json"
            );

            request.SetRequestHeader(
                "Accept",
                "application/json"
            );

            Debug.Log(
                "AdminRequestDetailsView: " +
                "Approving mosque request " +
                currentRequestRecord.request_id +
                "..."
            );

            // انتظار نتيجة Supabase.
            yield return request.SendWebRequest();

            // عند انتهاء access token نجدد الجلسة ونعيد الموافقة مرة واحدة فقط.
            if (request.responseCode == 401 &&
                allowRefreshRetry)
            {
                bool refreshSucceeded = false;

                if (adminSessionService != null)
                {
                    yield return StartCoroutine(
                        adminSessionService.RefreshAdminSession(
                            success => refreshSucceeded = success
                        )
                    );
                }
                else
                {
                    Debug.LogError(
                        "AdminRequestDetailsView: " +
                        "AdminMosqueRequestsService is not connected."
                    );
                }

                if (refreshSucceeded)
                {
                    // المحاولة الثانية تقرأ access token الجديد من PlayerPrefs.
                    yield return StartCoroutine(
                        ApproveCurrentMosqueRequest(false)
                    );
                }
                else
                {
                    Debug.LogError(
                        "AdminRequestDetailsView: " +
                        "Failed to refresh the session while approving."
                    );
                }

                // إذا فشل التجديد نعيد أزرار الموافقة لحالتها الطبيعية.
                if (!refreshSucceeded)
                {
                    isApprovingRequest = false;

                    if (confirmApproveButton != null)
                    {
                        confirmApproveButton.interactable = true;
                    }

                    if (cancelApproveButton != null)
                    {
                        cancelApproveButton.interactable = true;
                    }
                }

                // إذا فشل التجديد نعيد أزرار الرفض لحالتها الطبيعية.
                if (!refreshSucceeded)
                {
                    isRejectingRequest = false;

                    if (confirmRejectButton != null)
                    {
                        confirmRejectButton.interactable = true;
                    }

                    if (cancelRejectButton != null)
                    {
                        cancelRejectButton.interactable = true;
                    }
                }

                yield break;
            }

            if (request.result ==
                UnityWebRequest.Result.Success)
            {
                Debug.Log(
                    "Mosque request approved successfully.\n" +
                    "Response: " +
                    request.downloadHandler.text
                );

                // تحديث السجل المحلي بعد نجاح قاعدة البيانات.
                currentRequestRecord.status =
                    "Approved";

                currentRequestRecord
                    .rejection_reason = null;

                // تحديث حالة الكارد إلى مقبول.
                currentRequestCard.SetStatus(
                    AdminRequestCard
                        .RequestStatus.Approved
                );

                // إغلاق نافذة تأكيد الموافقة.
                if (approveConfirmPopup != null)
                {
                    approveConfirmPopup.SetActive(
                        false
                    );
                }

                // إعادة تعبئة الصفحة لتحديث الحالة،
                // وإخفاء الزرين وإظهار ApprovedStatePanel.
                DisplayRequest(
                    currentRequestCard
                );
            }
            else
            {
                // لا نغير الواجهة محليًا إذا فشلت العملية.
                Debug.LogError(
                    "Failed to approve mosque request.\n" +
                    "HTTP: " +
                    request.responseCode + "\n" +
                    "Error: " +
                    request.error + "\n" +
                    "Response: " +
                    request.downloadHandler.text
                );
            }
        }

        // السماح بمحاولة جديدة بعد اكتمال الطلب.
        isApprovingRequest = false;

        // إعادة تفعيل زر التأكيد.
        if (confirmApproveButton != null)
        {
            confirmApproveButton.interactable =
                true;
        }

        // إعادة تفعيل زر الإلغاء.
        if (cancelApproveButton != null)
        {
            cancelApproveButton.interactable =
                true;
        }
    }

    // تفتح نافذة كتابة سبب الرفض.
    // لا تغيّر أي شيء داخل قاعدة البيانات.
    public void OpenRejectReasonPopup()
    {
        // التأكد أن هناك طلبًا حقيقيًا محددًا.
        if (currentRequestCard == null ||
            currentRequestRecord == null)
        {
            Debug.LogError(
                "AdminRequestDetailsView: No request is selected."
            );

            return;
        }

        // السماح بالرفض فقط للطلب الذي ما زال قيد المراجعة.
        if (currentRequestCard.Status !=
            AdminRequestCard.RequestStatus.Pending)
        {
            Debug.LogWarning(
                "AdminRequestDetailsView: " +
                "Only pending requests can be rejected."
            );

            return;
        }

        // تنظيف السبب القديم عند فتح النافذة لطلب جديد.
        if (rejectionReasonInput != null)
        {
            rejectionReasonInput.text = "";
        }

        if (rejectReasonPopup != null)
        {
            rejectReasonPopup.SetActive(true);
        }
    }

    // تغلق نافذة الرفض بدون تعديل الطلب.
    public void CloseRejectReasonPopup()
    {
        // منع إغلاق النافذة أثناء تنفيذ عملية الرفض.
        if (isRejectingRequest)
        {
            return;
        }

        if (rejectReasonPopup != null)
        {
            rejectReasonPopup.SetActive(false);
        }
    }
    // تُستدعى عند الضغط على زر تأكيد الرفض.
    // تتحقق من سبب الرفض ثم تبدأ إرسال العملية إلى Supabase.
    public void ConfirmRejectRequest()
    {
        // منع تنفيذ عملية الرفض مرتين أثناء انتظار الاستجابة.
        if (isRejectingRequest)
        {
            return;
        }

        // التأكد من وجود طلب حقيقي محدد حاليًا.
        if (currentRequestCard == null ||
            currentRequestRecord == null)
        {
            Debug.LogError(
                "AdminRequestDetailsView: " +
                "No mosque request is selected."
            );

            return;
        }

        // السماح برفض الطلب فقط عندما يكون قيد المراجعة.
        if (currentRequestCard.Status !=
            AdminRequestCard.RequestStatus.Pending)
        {
            Debug.LogWarning(
                "AdminRequestDetailsView: " +
                "This request has already been processed."
            );

            return;
        }

        // قراءة سبب الرفض وإزالة المسافات
        // الموجودة في بدايته ونهايته.
        string rejectionReason =
            rejectionReasonInput != null
                ? rejectionReasonInput.text.Trim()
                : "";

        // منع إرسال الرفض بدون كتابة سبب.
        if (string.IsNullOrWhiteSpace(
                rejectionReason
            ))
        {
            Debug.LogWarning(
                "AdminRequestDetailsView: " +
                "Rejection reason is required."
            );

            return;
        }

        // منع تجاوز الحد الأقصى الموجود
        // في عمود rejection_reason داخل قاعدة البيانات.
        if (rejectionReason.Length > 255)
        {
            Debug.LogWarning(
                "AdminRequestDetailsView: " +
                "Rejection reason must not exceed 255 characters."
            );

            return;
        }

        // بدء استدعاء دالة الرفض الموجودة في Supabase.
        StartCoroutine(
            RejectCurrentMosqueRequest(
                rejectionReason
            )
        );
    }


    // تستدعي دالة admin_reject_mosque_request في Supabase.
    // الدالة تحدّث حالة الطلب وتحفظ السبب وadmin_id.
    // لا تضيف أي مسجد إلى جدول mosque.
    private IEnumerator RejectCurrentMosqueRequest(
        string rejectionReason,
        bool allowRefreshRetry = true)
    {
        // التأكد أن إعدادات Supabase مربوطة.
        if (config == null)
        {
            Debug.LogError(
                "AdminRequestDetailsView: " +
                "SupabaseConfig is not connected."
            );

            yield break;
        }

        // قراءة جلسة الأدمن الحقيقية.
        string accessToken =
            PlayerPrefs.GetString(
                "access_token",
                ""
            );

        // منع التنفيذ بدون جلسة تسجيل دخول.
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            Debug.LogError(
                "AdminRequestDetailsView: " +
                "No access token was found."
            );

            yield break;
        }

        // منع الضغط المتكرر أثناء انتظار الاستجابة.
        isRejectingRequest = true;

        // تعطيل زر التأكيد مؤقتًا.
        if (confirmRejectButton != null)
        {
            confirmRejectButton.interactable = false;
        }

        // تعطيل زر الإلغاء أثناء تنفيذ العملية.
        if (cancelRejectButton != null)
        {
            cancelRejectButton.interactable = false;
        }

        // تجهيز رقم الطلب وسبب الرفض لإرسالهما إلى Supabase.
        RejectMosqueRequestPayload payload =
            new RejectMosqueRequestPayload
            {
                p_request_id =
                    currentRequestRecord.request_id,

                p_rejection_reason =
                    rejectionReason
            };

        // تحويل البيانات إلى JSON.
        string jsonBody =
            JsonUtility.ToJson(payload);

        // رابط استدعاء دالة الرفض داخل Supabase.
        string rpcUrl =
            "https://" +
            config.supabaseUrl +
            ".supabase.co/rest/v1/rpc/" +
            "admin_reject_mosque_request";

        using (UnityWebRequest request =
               new UnityWebRequest(
                   rpcUrl,
                   UnityWebRequest.kHttpVerbPOST
               ))
        {
            // إرسال بيانات JSON داخل جسم الطلب.
            request.uploadHandler =
                new UploadHandlerRaw(
                    Encoding.UTF8.GetBytes(
                        jsonBody
                    )
                );

            // استقبال استجابة Supabase.
            request.downloadHandler =
                new DownloadHandlerBuffer();

            // مفتاح المشروع العام.
            request.SetRequestHeader(
                "apikey",
                config.publishableKey
            );

            // جلسة الأدمن المسجل حاليًا.
            request.SetRequestHeader(
                "Authorization",
                "Bearer " + accessToken
            );

            request.SetRequestHeader(
                "Content-Type",
                "application/json"
            );

            request.SetRequestHeader(
                "Accept",
                "application/json"
            );

            Debug.Log(
                "AdminRequestDetailsView: Rejecting request " +
                currentRequestRecord.request_id +
                "..."
            );

            // انتظار نتيجة عملية الرفض.
            yield return request.SendWebRequest();

            // عند انتهاء access token نجدد الجلسة ونعيد الرفض بنفس السبب مرة واحدة.
            if (request.responseCode == 401 &&
                allowRefreshRetry)
            {
                bool refreshSucceeded = false;

                if (adminSessionService != null)
                {
                    yield return StartCoroutine(
                        adminSessionService.RefreshAdminSession(
                            success => refreshSucceeded = success
                        )
                    );
                }
                else
                {
                    Debug.LogError(
                        "AdminRequestDetailsView: " +
                        "AdminMosqueRequestsService is not connected."
                    );
                }

                if (refreshSucceeded)
                {
                    yield return StartCoroutine(
                        RejectCurrentMosqueRequest(
                            rejectionReason,
                            false
                        )
                    );
                }
                else
                {
                    Debug.LogError(
                        "AdminRequestDetailsView: " +
                        "Failed to refresh the session while rejecting."
                    );
                }

                if (!refreshSucceeded)
                {
                    isRejectingRequest = false;
                    if (confirmRejectButton != null) confirmRejectButton.interactable = true;
                    if (cancelRejectButton != null) cancelRejectButton.interactable = true;
                }
                yield break;
            }

            if (request.result ==
                UnityWebRequest.Result.Success)
            {
                Debug.Log(
                    "Mosque request rejected successfully.\n" +
                    "Response: " +
                    request.downloadHandler.text
                );

                // تحديث سجل الطلب المحلي بعد نجاح الداتابيس.
                currentRequestRecord.status =
                    "Rejected";

                currentRequestRecord.rejection_reason =
                    rejectionReason;

                // تحويل حالة الكارد إلى مرفوض.
                currentRequestCard.SetStatus(
                    AdminRequestCard
                        .RequestStatus.Rejected
                );

                // إغلاق نافذة كتابة السبب.
                if (rejectReasonPopup != null)
                {
                    rejectReasonPopup.SetActive(false);
                }

                // إعادة عرض الصفحة لتحديث الحالة،
                // وإخفاء الزرين وإظهار لوحة الرفض والسبب.
                DisplayRequest(
                    currentRequestCard
                );
            }
            else
            {
                // إبقاء النافذة مفتوحة وعدم تغيير الواجهة عند الفشل.
                Debug.LogError(
                    "Failed to reject mosque request.\n" +
                    "HTTP: " +
                    request.responseCode + "\n" +
                    "Error: " +
                    request.error + "\n" +
                    "Response: " +
                    request.downloadHandler.text
                );
            }
        }

        // السماح بمحاولة أخرى بعد اكتمال الاتصال.
        isRejectingRequest = false;

        // إعادة تفعيل زر التأكيد.
        if (confirmRejectButton != null)
        {
            confirmRejectButton.interactable = true;
        }

        // إعادة تفعيل زر الإلغاء.
        if (cancelRejectButton != null)
        {
            cancelRejectButton.interactable = true;
        }
    }


    // Same availability rules as the original SPL and Google Maps buttons.
    private bool AreBothLocationMapsAvailable()
    {
        return currentRequestRecord != null &&
            currentRequestRecord.national_address_matched &&
            !string.IsNullOrWhiteSpace(currentRequestRecord.national_address) &&
            currentRequestRecord.latitude >= -90f &&
            currentRequestRecord.latitude <= 90f &&
            currentRequestRecord.longitude >= -180f &&
            currentRequestRecord.longitude <= 180f &&
            (currentRequestRecord.latitude != 0f || currentRequestRecord.longitude != 0f);
    }

    // يحدد أي أزرار أو لوحات تظهر حسب حالة الطلب.
    private void UpdateRequestActions()
    {
        if (currentRequestCard == null)
        {
            return;
        }

        bool isPending =
            currentRequestCard.Status ==
            AdminRequestCard.RequestStatus.Pending;

        bool isApproved =
            currentRequestCard.Status ==
            AdminRequestCard.RequestStatus.Approved;

        bool isRejected =
            currentRequestCard.Status ==
            AdminRequestCard.RequestStatus.Rejected;

        // يسمح بالموافقة فقط إذا كان الطلب قيد المراجعة
        // وكانت جميع نتائج التحقق الثلاث متطابقة.
        bool canApprove =
            isPending &&
            currentRequestRecord != null &&
            CanApproveCurrentRequest();

        if (approveButton != null)
        {
            // يظهر زر الموافقة فقط عندما يكون الطلب قيد المراجعة.
            approveButton.SetActive(isPending);

            Button approveButtonComponent =
                approveButton.GetComponent<Button>();

            if (approveButtonComponent != null)
            {
                // يكون الزر قابلًا للضغط فقط إذا كانت
                // جميع بيانات التحقق متطابقة.
                approveButtonComponent.interactable =
                    canApprove;
            }
        }

        // إظهار سبب تعطيل زر الموافقة بوضوح؛
        // حتى لا يعتقد الأدمن أن الزر معلق أو لا يعمل.
        if (approveBlockedMessageText != null)
        {
            bool shouldShowBlockedMessage =
                isPending && !canApprove;

            approveBlockedMessageText.gameObject.SetActive(
                shouldShowBlockedMessage
            );

            if (shouldShowBlockedMessage)
            {
                approveBlockedMessageText.text =
                    ArabicSupport.Fix(
                        currentRequestRecord == null || !currentRequestRecord.all_data_matched
                            ? "لا يمكن الموافقة لوجود بيانات غير متطابقة."
                            : locationVerificationSaving
                                ? "يرجى انتظار حفظ نتيجة مقارنة الموقعين."
                                : "لا يمكن الموافقة قبل تأكيد تطابق الموقعين وحفظ النتيجة."
                    );
            }
        }

        // Location comparison is possible only when BOTH map links are available.
        // Imam/license verification is independent from manual map comparison.
        bool bothMapsAvailable = AreBothLocationMapsAvailable();
        bool allowLocationChoice = isPending && bothMapsAvailable && !locationVerificationSaving;
        if (locationMatchedToggle != null) locationMatchedToggle.interactable = allowLocationChoice;
        if (locationMismatchedToggle != null) locationMismatchedToggle.interactable = allowLocationChoice;

        if (rejectButton != null)
        {
            rejectButton.SetActive(isPending);
        }

        // لوحة القبول تظهر فقط للطلب المقبول.
        if (approvedStatePanel != null)
        {
            approvedStatePanel.SetActive(
                isApproved
            );
        }

        // لوحة الرفض تظهر فقط للطلب المرفوض.
        if (rejectedStatePanel != null)
        {
            rejectedStatePanel.SetActive(
                isRejected
            );
        }

        // عرض سبب الرفض المحفوظ في قاعدة البيانات.
        if (rejectedReasonText != null)
        {
            string rejectionReason =
                currentRequestRecord != null
                    ? currentRequestRecord
                        .rejection_reason
                    : "";

            if (string.IsNullOrWhiteSpace(
                    rejectionReason
                ))
            {
                rejectionReason =
                    "لم يتم تسجيل سبب للرفض.";
            }

            // عرض عنوان سبب الرفض في سطر مستقل.
            // ثم تنسيق السبب على عدة أسطر بالترتيب الصحيح.
            rejectedReasonText.text =
                ArabicSupport.Fix("سبب الرفض:") +
                "\n" +
                FormatArabicParagraph(
                    rejectionReason,
                    8
                );
        }
    }


    [System.Serializable]
    private class ActiveMosqueIdRecord
    {
        public long mosque_id;
    }

    [System.Serializable]
    private class ActiveMosqueIdResponse
    {
        public ActiveMosqueIdRecord[] items;
    }

    public void OpenSupportedMosqueDetails()
    {
        if (currentRequestCard == null ||
            currentRequestRecord == null ||
            currentRequestCard.Status !=
            AdminRequestCard.RequestStatus.Approved)
        {
            return;
        }

        StartCoroutine(OpenSupportedMosqueDetailsCoroutine());
    }

    private IEnumerator OpenSupportedMosqueDetailsCoroutine(
        bool allowRefreshRetry = true)
    {
        if (config == null || supportedMosqueDetailsView == null)
        {
            Debug.LogError("Mosque details configuration is missing.");
            yield break;
        }

        MosqueRequestRecord selectedRecord = currentRequestRecord;
        AdminRequestCard selectedCard = currentRequestCard;

        if (string.IsNullOrWhiteSpace(selectedRecord.imam_id) ||
            string.IsNullOrWhiteSpace(selectedRecord.association_id))
        {
            Debug.LogError("Imam ID or association ID is missing.");
            yield break;
        }

        string token = PlayerPrefs.GetString("access_token", "");

        if (string.IsNullOrWhiteSpace(token))
        {
            Debug.LogError("Admin access token is missing.");
            yield break;
        }

        string url =
            "https://" + config.supabaseUrl +
            ".supabase.co/rest/v1/mosque" +
            "?select=mosque_id" +
            "&imam_id=eq." +
            UnityWebRequest.EscapeURL(selectedRecord.imam_id) +
            "&association_id=eq." +
            UnityWebRequest.EscapeURL(selectedRecord.association_id) +
            "&status=eq.Active" +
            "&limit=2";

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.SetRequestHeader("apikey", config.publishableKey);
            request.SetRequestHeader("Authorization", "Bearer " + token);
            request.SetRequestHeader("Accept", "application/json");

            yield return request.SendWebRequest();

            if (request.responseCode == 401 && allowRefreshRetry)
            {
                bool refreshed = false;

                if (adminSessionService != null)
                {
                    yield return StartCoroutine(
                        adminSessionService.RefreshAdminSession(
                            success => refreshed = success
                        )
                    );
                }

                if (refreshed)
                {
                    yield return StartCoroutine(
                        OpenSupportedMosqueDetailsCoroutine(false)
                    );
                }
                else
                {
                    Debug.LogError("Failed to refresh admin session.");
                }

                yield break;
            }

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError(
                    "Failed to find approved mosque. HTTP: " +
                    request.responseCode + "\n" +
                    request.downloadHandler.text
                );
                yield break;
            }

            string json = "{\"items\":" +
                          request.downloadHandler.text + "}";

            ActiveMosqueIdResponse response =
                JsonUtility.FromJson<ActiveMosqueIdResponse>(json);


            if (response == null ||
                response.items == null ||
                response.items.Length != 1 ||
                response.items[0].mosque_id <= 0)
            {
                Debug.LogWarning(
                    "No unique active mosque found. Opening request details."
                );

                if (currentRequestRecord != selectedRecord ||
                    currentRequestCard != selectedCard)
                {
                    yield break;
                }

                supportedMosqueDetailsView.DisplayMosque(
                    selectedCard.MosqueName,
                    selectedCard.MosqueLocation,
                    selectedCard.ImamName,
                    selectedCard.ImamEmail
                );

                if (navigator != null)
                {
                    navigator.ShowSupportedMosqueDetailsPanel();
                }

                yield break;
            }


            // لا نفتح تفاصيل طلب آخر لو تغيّر الاختيار أثناء التحميل.
            if (currentRequestRecord != selectedRecord ||
                currentRequestCard != selectedCard)
            {
                yield break;
            }

            long mosqueId = response.items[0].mosque_id;

            Debug.Log("Found real mosque_id: " + mosqueId);

            supportedMosqueDetailsView.DisplayMosque(
                mosqueId,
                selectedCard.MosqueName,
                selectedCard.MosqueLocation,
                selectedCard.ImamName,
                selectedCard.ImamEmail
            );

            if (navigator != null)
            {
                navigator.ShowSupportedMosqueDetailsPanel();
            }
        }
    }

    // يقسم النص العربي الطويل إلى أسطر قبل تطبيق ArabicSupport.
    // هذا يمنع ظهور بداية سبب الرفض في السطر السفلي
    // وتكملة الجملة في السطر العلوي.
    private string FormatArabicParagraph(
        string text,
        int wordsPerLine)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return "";
        }

        // تقسيم السبب إلى كلمات منفصلة.
        string[] words =
            text.Split(
                new[] { ' ' },
                System.StringSplitOptions.RemoveEmptyEntries
            );

        System.Text.StringBuilder result =
            new System.Text.StringBuilder();

        for (int index = 0;
             index < words.Length;
             index += wordsPerLine)
        {
            // حساب عدد الكلمات التي ستدخل في هذا السطر.
            int currentLineWordCount =
                Mathf.Min(
                    wordsPerLine,
                    words.Length - index
                );

            // تكوين السطر قبل إصلاح العربية.
            string currentLine =
                string.Join(
                    " ",
                    words,
                    index,
                    currentLineWordCount
                );

            // إصلاح كل سطر بشكل مستقل حتى يبقى ترتيب الأسطر صحيحًا.
            result.Append(
                ArabicSupport.Fix(currentLine)
            );

            // إضافة سطر جديد ما عدا بعد آخر سطر.
            if (index + currentLineWordCount <
                words.Length)
            {
                result.Append("\n");
            }
        }

        return result.ToString();
    }

}