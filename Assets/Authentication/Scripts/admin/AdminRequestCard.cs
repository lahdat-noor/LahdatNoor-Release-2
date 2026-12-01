using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AdminRequestCard : MonoBehaviour
{
    public enum RequestStatus
    {
        Pending,
        Approved,
        Rejected
    }

    [Header("Request Data")]
    [SerializeField] private string mosqueName;
    [SerializeField] private string imamName;
    [SerializeField] private string imamEmail;
    [SerializeField] private string imamPhone;
    [SerializeField] private string mosqueLocation;
    [SerializeField] private string requestDate;

    [Header("Card UI")]

    // نص اسم المسجد الموجود داخل كارد الطلب.
    [SerializeField] private TMP_Text mosqueNameText;

    // نص اسم الإمام الموجود داخل كارد الطلب.
    [SerializeField] private TMP_Text imamNameText;

    // نص تاريخ تقديم الطلب الموجود داخل الكارد.
    [SerializeField] private TMP_Text requestDateText;

    [Header("Status")]
    [SerializeField] private RequestStatus status;
    [SerializeField] private Image statusBadge;
    [SerializeField] private TMP_Text statusText;



    [Header("Navigation")]
    [SerializeField] private AdminPanelNavigator navigator;
    [SerializeField] private AdminRequestDetailsView detailsView;

    // يحتفظ بسجل الطلب الحقيقي كاملًا.
    // تستخدمه صفحة التفاصيل ونتائج التحقق.
    public MosqueRequestRecord RequestRecord { get; private set; }

    public string MosqueName => mosqueName;
    public string ImamName => imamName;
    public string ImamEmail => imamEmail;
    public string ImamPhone => imamPhone;
    public string MosqueLocation => mosqueLocation;
    public string RequestDate => requestDate;
    public RequestStatus Status => status;

    private void Start()
    {
        // تحديث نصوص الكارد عند تشغيل النسخة المنشأة.
        UpdateCardUI();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        // تحديث شكل شارة الحالة داخل Unity Editor.
        // لا يتم وضع بيانات تجريبية داخل الكارد.
        if (statusBadge != null &&
            statusText != null)
        {
            UpdateStatusUI();
        }
    }
#endif

    // تستقبل سجل طلب حقيقي من Supabase،
    // ثم تحفظ بياناته وتعرضها داخل الكارد.
    public void InitializeFromSupabase(
        MosqueRequestRecord record,
        AdminPanelNavigator panelNavigator,
        AdminRequestDetailsView requestDetailsView)
    {
        if (record == null)
        {
            Debug.LogError(
                "AdminRequestCard: Cannot initialize card because " +
                "MosqueRequestRecord is null."
            );

            return;
        }

        // حفظ سجل الطلب الحقيقي كاملًا.
        RequestRecord = record;

        // حفظ مراجع التنقل وصفحة التفاصيل.
        navigator = panelNavigator;
        detailsView = requestDetailsView;

        // تعبئة بيانات الكارد من جدول mosque_request
        // ومن بيانات الإمام التي تم تحميلها.
        mosqueName = record.mosque_name ?? "";
        imamName = record.imam_name ?? "";
        imamEmail = record.imam_email ?? "";

        // جدول الإمام لا يحتوي حاليًا على رقم جوال.
        imamPhone = "";

        // حفظ العنوان الوطني لاستخدامه داخل صفحة التفاصيل فقط.
        // العنوان لا يظهر داخل كارد قائمة الطلبات.
        mosqueLocation = record.national_address ?? "";

        // تحويل created_at إلى تاريخ عربي مناسب للكارد.
        requestDate = FormatRequestDate(
            record.created_at
        );

        // تحويل حالة Supabase إلى الحالة المستخدمة داخل Unity.
        status = ConvertSupabaseStatus(
            record.status
        );

        // عرض البيانات داخل الكارد.
        UpdateCardUI();
    }

    // تحديث جميع النصوص الظاهرة داخل كارد الطلب.
    private void UpdateCardUI()
    {
        if (mosqueNameText != null)
        {
            mosqueNameText.text =
                ArabicSupport.Fix(
                    mosqueName
                );
        }

        if (imamNameText != null)
        {
            // إضافة كلمة "الإمام:" قبل الاسم الحقيقي.
            imamNameText.text =
                ArabicSupport.Fix(
                    "الإمام: " + imamName
                );
        }

        if (requestDateText != null)
        {
            requestDateText.text =
                ArabicSupport.Fix(
                    requestDate
                );
        }

        UpdateStatusUI();
    }

    // فتح تفاصيل الطلب الذي يمثل هذا الكارد.
    public void OpenDetails()
    {
        if (detailsView != null)
        {
            detailsView.DisplayRequest(this);
        }

        if (navigator != null)
        {
            navigator.ShowRequestDetailsPanel();
        }
    }

    // تحديث حالة الكارد محليًا داخل Unity.
    public void SetStatus(
        RequestStatus newStatus)
    {
        status = newStatus;

        // تحديث الحالة داخل سجل الطلب الموجود في الذاكرة.
        // هذا السطر لا يرسل تعديلًا إلى Supabase.
        if (RequestRecord != null)
        {
            RequestRecord.status =
                ConvertStatusToSupabaseText(
                    newStatus
                );
        }

        UpdateStatusUI();
    }

    public string GetStatusArabicText()
    {
        switch (status)
        {
            case RequestStatus.Pending:
                return "قيد المراجعة";

            case RequestStatus.Approved:
                return "مقبول";

            case RequestStatus.Rejected:
                return "مرفوض";

            default:
                return "";
        }
    }

    // تحديث نص ولون شارة حالة الطلب.
    private void UpdateStatusUI()
    {
        if (statusBadge == null ||
            statusText == null)
        {
            return;
        }

        switch (status)
        {
            case RequestStatus.Pending:
                statusText.text =
                    ArabicSupport.Fix(
                        "قيد المراجعة"
                    );

                statusBadge.color =
                    new Color32(
                        246,
                        230,
                        190,
                        255
                    );

                statusText.color =
                    new Color32(
                        215,
                        154,
                        43,
                        255
                    );
                break;

            case RequestStatus.Approved:
                statusText.text =
                    ArabicSupport.Fix(
                        "مقبول"
                    );

                statusBadge.color =
                    new Color32(
                        221,
                        243,
                        223,
                        255
                    );

                statusText.color =
                    new Color32(
                        74,
                        155,
                        87,
                        255
                    );
                break;

            case RequestStatus.Rejected:
                statusText.text =
                    ArabicSupport.Fix(
                        "مرفوض"
                    );

                statusBadge.color =
                    new Color32(
                        248,
                        220,
                        220,
                        255
                    );

                statusText.color =
                    new Color32(
                        201,
                        75,
                        75,
                        255
                    );
                break;
        }
    }

    // تحويل حالة الطلب القادمة من Supabase
    // إلى الحالة المستخدمة داخل Unity.
    private RequestStatus ConvertSupabaseStatus(
        string supabaseStatus)
    {
        if (string.Equals(
                supabaseStatus,
                "Approved",
                StringComparison.OrdinalIgnoreCase))
        {
            return RequestStatus.Approved;
        }

        if (string.Equals(
                supabaseStatus,
                "Rejected",
                StringComparison.OrdinalIgnoreCase))
        {
            return RequestStatus.Rejected;
        }

        return RequestStatus.Pending;
    }

    // تحويل حالة Unity إلى النص المستخدم في Supabase.
    // هذه الدالة لا ترسل تعديلًا إلى قاعدة البيانات.
    private string ConvertStatusToSupabaseText(
        RequestStatus requestStatus)
    {
        switch (requestStatus)
        {
            case RequestStatus.Approved:
                return "Approved";

            case RequestStatus.Rejected:
                return "Rejected";

            default:
                return "Pending";
        }
    }

    // تحويل created_at القادم من Supabase
    // إلى تاريخ مثل: 13 يوليو 2026.
    private string FormatRequestDate(
        string createdAt)
    {
        if (string.IsNullOrWhiteSpace(
                createdAt
            ))
        {
            return "";
        }

        if (!DateTimeOffset.TryParse(
                createdAt,
                out DateTimeOffset parsedDate))
        {
            Debug.LogWarning(
                "AdminRequestCard: Could not parse created_at: " +
                createdAt
            );

            return createdAt;
        }

        DateTimeOffset riyadhDate =
            ConvertToRiyadhTime(
                parsedDate
            );

        string[] arabicMonths =
        {
            "",
            "يناير",
            "فبراير",
            "مارس",
            "أبريل",
            "مايو",
            "يونيو",
            "يوليو",
            "أغسطس",
            "سبتمبر",
            "أكتوبر",
            "نوفمبر",
            "ديسمبر"
        };

        return
            riyadhDate.Day +
            " " +
            arabicMonths[riyadhDate.Month] +
            " " +
            riyadhDate.Year;
    }

    // تحويل وقت Supabase إلى توقيت الرياض.
    // يدعم Windows وAndroid.
    private DateTimeOffset ConvertToRiyadhTime(
        DateTimeOffset originalDate)
    {
        string[] timeZoneIds =
        {
            "Asia/Riyadh",
            "Arab Standard Time"
        };

        foreach (string timeZoneId
                 in timeZoneIds)
        {
            try
            {
                TimeZoneInfo riyadhTimeZone =
                    TimeZoneInfo
                        .FindSystemTimeZoneById(
                            timeZoneId
                        );

                return TimeZoneInfo.ConvertTime(
                    originalDate,
                    riyadhTimeZone
                );
            }
            catch
            {
                // تجربة اسم المنطقة الزمنية التالي.
            }
        }

        // حل احتياطي لأن توقيت الرياض يساوي UTC+3.
        return originalDate
            .ToUniversalTime()
            .AddHours(3);
    }
}