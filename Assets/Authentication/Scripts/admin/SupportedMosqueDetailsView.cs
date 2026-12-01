// نحتاجها لاستخدام IEnumerator والـCoroutine.
using System.Collections;

// نحتاجها لتحويل البيانات إلى bytes قبل إرسالها إلى Supabase.
using System.Text;

// عناصر TextMeshPro.
using TMPro;

// أساسيات Unity وMonoBehaviour وGameObject.
using UnityEngine;

// الاتصال بـSupabase عن طريق UnityWebRequest.
using UnityEngine.Networking;

// نحتاجها لاستخدام Button.
using UnityEngine.UI;
public class SupportedMosqueDetailsView : MonoBehaviour

{

    [Header("Read-Only Detail Input Fields")]
    [SerializeField] private TMP_InputField supportedMosqueNameInput;
    [SerializeField] private TMP_InputField supportedMosqueLocationInput;
    [SerializeField] private TMP_InputField supportedImamNameInput;
    [SerializeField] private TMP_InputField supportedImamEmailInput;

    [Header("Mosque Details")]

    // يعرض اسم المسجد المدعوم.
    [SerializeField] private TMP_Text mosqueNameText;

    // يعرض العنوان الوطني للمسجد.
    [SerializeField] private TMP_Text mosqueLocationLabelText;
    [SerializeField] private TMP_Text mosqueLocationValueText;
    [Header("Imam Details")]

    // يعرض اسم الإمام المرتبط بالمسجد.
    [SerializeField] private TMP_Text imamNameText;

    // يعرض عنوان حقل البريد الإلكتروني.
    [SerializeField] private TMP_Text emailLabelText;

    // يعرض قيمة البريد الإلكتروني.
    [SerializeField] private TMP_Text emailValueText;

    [Header("Remove Success Message")]
    [SerializeField] private GameObject mosqueRemovedToast;

    [Header("Remove Mosque Popup")]

    // نافذة تأكيد حذف المسجد من قائمة الدعم.
    [SerializeField] private GameObject removeMosqueConfirmPopup;

    // النص الذي يعرض اسم المسجد داخل رسالة التأكيد.
    [SerializeField] private TMP_Text removeMosqueMessageText;

    [Header("Remove Mosque Action")]

    // قائمة المساجد المدعومة التي سنحدّثها بعد الحذف.
    [SerializeField]
    private SupportedMosquesListView supportedMosquesListView;

    // مسؤول التنقل والعودة إلى قائمة المساجد.
    [SerializeField] private AdminPanelNavigator navigator;

    // يحتفظ بالمعرّف الحقيقي للمسجد من جدول mosque.
    // نستخدمه لاحقًا في الحذف الحقيقي من Supabase.
    private long currentMosqueId;

    // يحتفظ ببيانات المسجد المعروض حاليًا.
    private string currentMosqueName;
    private string currentMosqueLocation;
    private string currentImamName;
    private string currentImamEmail;

    [Header("Supabase")]

    // إعدادات مشروع Supabase المستخدمة لتنفيذ إزالة المسجد.
    [SerializeField] private SupabaseConfig config;

    [Header("Admin Session")]

    // الخدمة المشتركة المسؤولة عن تجديد جلسة الأدمن عند انتهاء access token.
    [SerializeField]
    private AdminMosqueRequestsService adminSessionService;

    // زر تأكيد الإزالة داخل النافذة.
    [SerializeField] private Button confirmRemoveButton;

    // زر إلغاء الإزالة داخل النافذة.
    [SerializeField] private Button cancelRemoveButton;

    // يمنع إرسال عملية الإزالة أكثر من مرة.
    private bool isRemovingMosque;

    // البيانات التي ترسل إلى دالة Supabase.
    [System.Serializable]
    private class RemoveMosquePayload
    {
        public long p_mosque_id;
    }

    // خصائص تسمح بقراءة بيانات المسجد الحالي عند الحاجة.
    public long CurrentMosqueId =>
        currentMosqueId;

    public string CurrentMosqueName =>
        currentMosqueName;

    public string CurrentMosqueLocation =>
        currentMosqueLocation;

    public string CurrentImamName =>
        currentImamName;

    public string CurrentImamEmail =>
        currentImamEmail;

    // الدالة الجديدة المستخدمة عند فتح التفاصيل
    // من قائمة المساجد المدعومة.
    // تستقبل mosque_id الحقيقي مع بقية البيانات.
    public void DisplayMosque(
        long mosqueId,
        string mosqueName,
        string mosqueLocation,
        string imamName,
        string imamEmail)
    {
        // حفظ رقم المسجد الحقيقي.
        currentMosqueId = mosqueId;

        // حفظ بيانات المسجد المعروض حاليًا.
        currentMosqueName =
            mosqueName ?? "";

        currentMosqueLocation =
            mosqueLocation ?? "";

        currentImamName =
            imamName ?? "";

        currentImamEmail =
            imamEmail ?? "";

        UpdateDisplayedMosqueData();
    }

    // نحافظ على الدالة القديمة حتى لا ينكسر
    // استدعاء AdminRequestDetailsView الحالي.
    // القيمة صفر تعني أن التفاصيل لم تُفتح من قائمة
    // المساجد التي تحتوي على mosque_id الحقيقي.
    public void DisplayMosque(
        string mosqueName,
        string mosqueLocation,
        string imamName,
        string imamEmail)
    {
        // لا نضع رقمًا وهميًا لمسجد حقيقي.
        currentMosqueId = 0;

        currentMosqueName =
            mosqueName ?? "";

        currentMosqueLocation =
            mosqueLocation ?? "";

        currentImamName =
            imamName ?? "";

        currentImamEmail =
            imamEmail ?? "";

        UpdateDisplayedMosqueData();
    }

    // يعرض بيانات المسجد المحفوظة داخل عناصر الواجهة.

    private void UpdateDisplayedMosqueData()
    {
        // العناوين القديمة تبقى ظاهرة
        if (mosqueNameText != null)
            mosqueNameText.text =
                ArabicSupport.Fix("اسم المسجد:");

        if (mosqueLocationLabelText != null)
            mosqueLocationLabelText.text =
                ArabicSupport.Fix("العنوان الوطني:");

        if (imamNameText != null)
            imamNameText.text =
                ArabicSupport.Fix("اسم الإمام:");

        if (emailLabelText != null)
            emailLabelText.text =
                ArabicSupport.Fix("البريد الإلكتروني:");

        // تعبئة الحقول الجديدة بالبيانات
        SetReadOnlyValue(
            supportedMosqueNameInput,
            ArabicSupport.Fix(currentMosqueName ?? "")
        );

        SetReadOnlyValue(
            supportedMosqueLocationInput,
            currentMosqueLocation ?? ""
        );

        SetReadOnlyValue(
            supportedImamNameInput,
            ArabicSupport.Fix(currentImamName ?? "")
        );

        SetReadOnlyValue(
            supportedImamEmailInput,
            currentImamEmail ?? ""
        );

        // إخفاء القيم القديمة عند ربط الحقول الجديدة
        if (mosqueLocationValueText != null)
        {
            mosqueLocationValueText.gameObject.SetActive(
                supportedMosqueLocationInput == null
            );

            if (supportedMosqueLocationInput == null)
                mosqueLocationValueText.text =
                    currentMosqueLocation ?? "";
        }

        if (emailValueText != null)
        {
            emailValueText.gameObject.SetActive(
                supportedImamEmailInput == null
            );

            if (supportedImamEmailInput == null)
                emailValueText.text =
                    currentImamEmail ?? "";
        }

        // إغلاق نافذة الإزالة عند فتح مسجد جديد
        if (removeMosqueConfirmPopup != null)
        {
            removeMosqueConfirmPopup.SetActive(false);
        }
    }


    private static void SetReadOnlyValue(
        TMP_InputField field,
        string value)
    {
        if (field == null) return;

        field.readOnly = true;
        field.SetTextWithoutNotify(value ?? "");
        field.ForceLabelUpdate();
    }


    // تفتح نافذة تأكيد حذف المسجد.
    public void OpenRemoveMosquePopup()
    {
        if (string.IsNullOrWhiteSpace(
                currentMosqueName
            ))
        {
            Debug.LogWarning(
                "SupportedMosqueDetailsView: " +
                "No mosque is currently selected."
            );

            return;
        }

        if (removeMosqueMessageText != null)
        {

            string message =
                ArabicSupport.Fix("هل أنت متأكد من حذف المسجد التالي؟")
                + "\n"
                + ArabicSupport.Fix(currentMosqueName);


            removeMosqueMessageText.text = message;
        }

        if (removeMosqueConfirmPopup != null)
        {
            removeMosqueConfirmPopup.SetActive(
                true
            );
        }
    }

    // تغلق نافذة الحذف بدون تنفيذ أي تعديل.
    // تغلق نافذة الإزالة بدون تعديل قاعدة البيانات.
    public void CloseRemoveMosquePopup()
    {
        // لا نغلق النافذة أثناء تنفيذ العملية.
        if (isRemovingMosque)
        {
            return;
        }

        if (removeMosqueConfirmPopup != null)
        {
            removeMosqueConfirmPopup.SetActive(false);
        }
    }

    // تؤكد حذف المسجد من القائمة المحلية حاليًا.
    // سنربط هذه الدالة بـSupabase في الخطوة التالية.
    // تبدأ عملية إزالة المسجد الحقيقية من الدعم.
    public void ConfirmRemoveMosque()
    {
        Debug.Log(
            "ConfirmRemoveMosque clicked. Mosque ID: " +
            currentMosqueId
        );

        // منع إرسال العملية مرتين.
        if (isRemovingMosque)
        {
            return;
        }

        // منع التنفيذ بدون رقم مسجد حقيقي.
        if (currentMosqueId <= 0)
        {
            Debug.LogError(
                "SupportedMosqueDetailsView: " +
                "Cannot remove mosque without a valid mosque_id."
            );

            return;
        }

        // بدء استدعاء دالة Supabase.
        StartCoroutine(
            RemoveMosqueFromSupabase()
        );
    }

    // تستدعي دالة admin_remove_supported_mosque في Supabase.
    // الدالة لا تحذف السجل، بل تغيّر حالته إلى Removed.
    private IEnumerator RemoveMosqueFromSupabase(
        bool allowRefreshRetry = true)
    {
        // التأكد أن إعدادات Supabase مربوطة.
        if (config == null)
        {
            Debug.LogError(
                "SupportedMosqueDetailsView: " +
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

        if (string.IsNullOrWhiteSpace(accessToken))
        {
            Debug.LogError(
                "SupportedMosqueDetailsView: " +
                "No access token was found."
            );

            yield break;
        }

        // منع الضغط المتكرر.
        isRemovingMosque = true;

        if (confirmRemoveButton != null)
        {
            confirmRemoveButton.interactable = false;
        }

        if (cancelRemoveButton != null)
        {
            cancelRemoveButton.interactable = false;
        }

        // تجهيز رقم المسجد لإرساله إلى Supabase.
        RemoveMosquePayload payload =
            new RemoveMosquePayload
            {
                p_mosque_id = currentMosqueId
            };

        string jsonBody =
            JsonUtility.ToJson(payload);

        // رابط دالة الإزالة التي أنشأناها في Supabase.
        string rpcUrl =
            "https://" +
            config.supabaseUrl +
            ".supabase.co/rest/v1/rpc/" +
            "admin_remove_supported_mosque";

        Debug.Log(
            "Calling remove mosque RPC. Mosque ID: " +
            currentMosqueId
        );

        using (UnityWebRequest request =
               new UnityWebRequest(
                   rpcUrl,
                   UnityWebRequest.kHttpVerbPOST
               ))
        {
            // إرسال رقم المسجد بصيغة JSON.
            request.uploadHandler =
                new UploadHandlerRaw(
                    Encoding.UTF8.GetBytes(
                        jsonBody
                    )
                );

            // استقبال استجابة Supabase.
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

            request.SetRequestHeader(
                "Content-Type",
                "application/json"
            );

            request.SetRequestHeader(
                "Accept",
                "application/json"
            );

            yield return request.SendWebRequest();

            // إذا انتهت جلسة الأدمن، نجددها ثم نعيد عملية الإزالة مرة واحدة فقط.
            if (request.responseCode == 401 &&
                allowRefreshRetry)
            {
                // تعريف المتغير هنا حتى يبقى متاحًا داخل كامل كتلة معالجة 401.
                bool refreshSucceeded = false;

                if (adminSessionService == null)
                {
                    Debug.LogError(
                        "SupportedMosqueDetailsView: " +
                        "AdminMosqueRequestsService is not connected."
                    );
                }
                else
                {
                    yield return StartCoroutine(
                        adminSessionService.RefreshAdminSession(
                            success => refreshSucceeded = success
                        )
                    );

                    if (refreshSucceeded)
                    {
                        // إعادة قراءة access token الجديد تتم داخل المحاولة الثانية.
                        yield return StartCoroutine(
                            RemoveMosqueFromSupabase(false)
                        );
                    }
                    else
                    {
                        Debug.LogError(
                            "SupportedMosqueDetailsView: " +
                            "Failed to refresh the admin session."
                        );
                    }
                }

                // عند فشل التجديد نعيد الأزرار لحالتها حتى يستطيع الأدمن المحاولة أو الإلغاء.
                if (!refreshSucceeded)
                {
                    isRemovingMosque = false;

                    if (confirmRemoveButton != null)
                    {
                        confirmRemoveButton.interactable = true;
                    }

                    if (cancelRemoveButton != null)
                    {
                        cancelRemoveButton.interactable = true;
                    }
                }

                yield break;
            }

            if (request.result ==
                UnityWebRequest.Result.Success)
            {
                Debug.Log(
                    "Supported mosque removed successfully.\n" +
                    "Response: " +
                    request.downloadHandler.text
                );

                // إغلاق نافذة التأكيد.
                if (removeMosqueConfirmPopup != null)
                {
                    removeMosqueConfirmPopup.SetActive(false);
                }

                // الرجوع إلى قائمة المساجد.
                if (navigator != null)
                {
                    navigator.ShowSupportedMosquesPanel();
                }
                // إظهار رسالة النجاح بعد الرجوع للقائمة.
                if (supportedMosquesListView != null)
                {
                    supportedMosquesListView.ShowRemoveSuccess();
                }
                // الانتظار حتى تتفعل صفحة القائمة.
                yield return null;

                // إعادة تحميل المساجد النشطة من Supabase.
                if (supportedMosquesListView != null)
                {
                    supportedMosquesListView
                        .ReloadFromSupabase();
                }

                // تنظيف بيانات المسجد السابق.
                currentMosqueId = 0;
                currentMosqueName = "";
                currentMosqueLocation = "";
                currentImamName = "";
                currentImamEmail = "";
            }
            else
            {
                // عدم تغيير الواجهة إذا فشلت العملية.
                Debug.LogError(
                    "Failed to remove supported mosque.\n" +
                    "HTTP: " +
                    request.responseCode + "\n" +
                    "Error: " +
                    request.error + "\n" +
                    "Response: " +
                    request.downloadHandler.text
                );
            }
        }

        // السماح بمحاولة جديدة.
        isRemovingMosque = false;

        if (confirmRemoveButton != null)
        {
            confirmRemoveButton.interactable = true;
        }

        if (cancelRemoveButton != null)
        {
            cancelRemoveButton.interactable = true;
        }
    }
    private IEnumerator ShowMosqueRemovedToast()
    {
        if (mosqueRemovedToast == null)
            yield break;

        mosqueRemovedToast.SetActive(true);

        yield return new WaitForSeconds(3f);

        if (mosqueRemovedToast != null)
            mosqueRemovedToast.SetActive(false);
    }
}