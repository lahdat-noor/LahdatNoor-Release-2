using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public class SupportedMosquesListView : MonoBehaviour
{
    [Header("Remove Success Message")]
    [SerializeField] private GameObject mosqueRemovedToast;

    private Coroutine toastCoroutine;
    [Header("Supabase")]

    // إعدادات مشروع Supabase المستخدمة لجلب المساجد المدعومة.
    [SerializeField] private SupabaseConfig config;

    [Header("Supported Mosque Card")]

    // الكارد المخفي الذي نستخدمه كقالب لإنشاء كروت المساجد.
    [SerializeField] private GameObject cardTemplate;

    // Content الموجود داخل Scroll View.
    [SerializeField] private Transform cardsParent;

    [Header("Search")]

    // حقل البحث عن المسجد بالاسم.
    [SerializeField] private TMP_InputField searchInputField;

    [Header("Navigation")]

    // مسؤول التنقل بين قائمة المساجد وصفحة التفاصيل.
    [SerializeField] private AdminPanelNavigator navigator;

    // صفحة عرض تفاصيل المسجد المحدد.
    [SerializeField] private SupportedMosqueDetailsView detailsView;

    [Header("Empty State")]

    // الرسالة التي تظهر عندما لا توجد مساجد
    // أو عندما لا توجد نتيجة للبحث.
    [SerializeField] private GameObject emptySupportedMosquesText;

    // يحتفظ بالكروت التي أنشأها السكربت
    // حتى نستطيع حذفها عند تحديث القائمة.
    private readonly List<GameObject> generatedCards =
        new List<GameObject>();

    // يحتفظ بالمساجد الحقيقية القادمة من جدول mosque.
    private readonly List<SupportedMosqueRecord> loadedMosques =
        new List<SupportedMosqueRecord>();

    // يمنع تشغيل أكثر من عملية تحميل في الوقت نفسه.
    private Coroutine loadingCoroutine;

    // يمنع تحديث البحث أثناء انتظار تحميل البيانات.
    private bool isLoading;

    // يمثل سجلًا واحدًا من جدول mosque.
    [Serializable]
    private class SupportedMosqueRecord
    {
        public long mosque_id;
        public string name;
        public string location;
        public string admin_id;
        public string imam_id;

        // بيانات الإمام ترجع داخل نفس استجابة المسجد
        // من خلال العلاقة بين mosque.imam_id و imam.user_id.
        public ImamRecord imam;
    }

    // يمثل بيانات الإمام المتداخلة داخل سجل المسجد.
    [Serializable]
    private class ImamRecord
    {
        public string name;
        public string email;
    }

    // JsonUtility لا يقرأ مصفوفة JSON مباشرة،
    // لذلك نغلف نتيجة Supabase داخل items.
    [Serializable]
    private class JsonArrayWrapper<T>
    {
        public T[] items;
    }


    private void OnEnable()
    {
        if (searchInputField != null)
        {
            // منع تكرار مستمع البحث
            searchInputField.onValueChanged.RemoveListener(
                OnSearchChanged
            );

            // مسح البحث السابق عند فتح الصفحة
            searchInputField.SetTextWithoutNotify("");

            // إعادة تفعيل البحث
            searchInputField.onValueChanged.AddListener(
                OnSearchChanged
            );
        }

        // تحميل أحدث المساجد من Supabase
        ReloadFromSupabase();
    }


    private void OnDisable()
    {
        if (searchInputField != null)
        {
            searchInputField.onValueChanged.RemoveListener(
                OnSearchChanged
            );
        }

        // إيقاف التحميل إذا أغلقت الصفحة
        // أثناء الاتصال بقاعدة البيانات.
        if (loadingCoroutine != null)
        {
            StopCoroutine(loadingCoroutine);
            loadingCoroutine = null;
        }
        if (isLoading &&
    GlobalUIManager.Instance != null)
        {
            GlobalUIManager.Instance.HideLoading();
        }

        isLoading = false;
    }

    // يمكن استدعاء هذه الدالة بعد الموافقة أو الحذف
    // لإعادة تحميل القائمة الحقيقية من Supabase.
    public void ReloadFromSupabase()
    {
        if (!isActiveAndEnabled)
        {
            return;
        }

        // منع تداخل أكثر من عملية تحميل.
        if (loadingCoroutine != null)
        {
            StopCoroutine(loadingCoroutine);
        }

        loadingCoroutine =
            StartCoroutine(
                LoadSupportedMosquesFromSupabase()
            );
    }

    // يجلب جميع المساجد النشطة مع بيانات الأئمة
    // في طلب واحد فقط إلى Supabase.
    private IEnumerator LoadSupportedMosquesFromSupabase()
    {
        if (config == null)
        {
            Debug.LogError(
                "SupportedMosquesListView: " +
                "SupabaseConfig is not connected."
            );

            ShowMessage(
                "تعذر تحميل المساجد المدعومة"
            );

            loadingCoroutine = null;
            yield break;
        }

        if (string.IsNullOrWhiteSpace(config.supabaseUrl) ||
            string.IsNullOrWhiteSpace(config.publishableKey))
        {
            Debug.LogError(
                "SupportedMosquesListView: " +
                "Supabase URL or publishable key is empty."
            );

            ShowMessage(
                "تعذر تحميل المساجد المدعومة"
            );

            loadingCoroutine = null;
            yield break;
        }

        // قراءة JWT الخاص بالأدمن المسجل حاليًا.
        string accessToken =
            PlayerPrefs.GetString(
                "access_token",
                ""
            );

        if (string.IsNullOrWhiteSpace(accessToken))
        {
            Debug.LogError(
                "SupportedMosquesListView: " +
                "No access token was found."
            );

            ShowMessage(
                "تعذر تحميل المساجد المدعومة"
            );

            loadingCoroutine = null;
            yield break;
        }
        // إظهار شاشة التحميل أثناء جلب المساجد.
        if (GlobalUIManager.Instance != null)
        {
            GlobalUIManager.Instance.ShowLoading(
                "جاري تحميل المساجد المدعومة..."
            );
        }
        isLoading = true;

        // تنظيف البيانات والكروت القديمة
        // قبل تحميل البيانات الجديدة.
        loadedMosques.Clear();
        ClearGeneratedCards();

        if (cardTemplate != null)
        {
            cardTemplate.SetActive(false);
        }

        // إخفاء رسالة القائمة الفارغة
        // أثناء انتظار استجابة Supabase.
        if (emptySupportedMosquesText != null)
        {
            emptySupportedMosquesText.SetActive(false);
        }

        /*
         * جلب المساجد النشطة وبيانات الإمام في طلب واحد.
         *
         * imam(name,email):
         * يطلب من Supabase تضمين سجل الإمام المرتبط
         * بالـimam_id داخل كل سجل مسجد.
         *
         * المسجد Removed يبقى في قاعدة البيانات
         * لكنه لا يظهر ضمن القائمة.
         */
        string url =
            "https://" +
            config.supabaseUrl +
            ".supabase.co/rest/v1/mosque" +
            "?select=mosque_id,name,location,admin_id,imam_id," +
            "imam(name,email)" +
            "&status=eq.Active" +
            "&order=mosque_id.asc";

        using (UnityWebRequest request =
               UnityWebRequest.Get(url))
        {
            // إضافة مفتاح المشروع وجلسة الأدمن.
            SetSupabaseHeaders(
                request,
                accessToken
            );

            Debug.Log(
                "SupportedMosquesListView: " +
                "Loading supported mosques with imam data..."
            );

            yield return request.SendWebRequest();

            if (request.result !=
                UnityWebRequest.Result.Success)
            {
                Debug.LogError(
                    "Failed to load supported mosques.\n" +
                    "HTTP: " +
                    request.responseCode + "\n" +
                    "Error: " +
                    request.error + "\n" +
                    "Response: " +
                    request.downloadHandler.text + "\n" +
                    "URL: " +
                    url
                );

                isLoading = false;

                ShowMessage(
                    "تعذر تحميل المساجد المدعومة"
                );

                loadingCoroutine = null;

                if (GlobalUIManager.Instance != null)
                {
                    GlobalUIManager.Instance.HideLoading();
                }

                yield break;
            }

            string json =
                request.downloadHandler.text;

            Debug.Log(
                "SupportedMosquesListView response:\n" +
                json
            );

            // تحويل استجابة Supabase
            // إلى مجموعة سجلات مساجد.
            SupportedMosqueRecord[] mosqueRecords =
                ParseJsonArray<SupportedMosqueRecord>(
                    json
                );

            if (mosqueRecords != null)
            {
                loadedMosques.AddRange(
                    mosqueRecords
                );
            }
        }

        /*
         * لم نعد نحتاج إلى المرور على المساجد
         * وإرسال طلب منفصل لكل إمام.
         *
         * اسم الإمام وإيميله موجودان الآن داخل:
         * mosque.imam.name
         * mosque.imam.email
         */

        isLoading = false;
        loadingCoroutine = null;

        // إنشاء الكروت من البيانات الحقيقية
        // بعد اكتمال التحميل.
        RefreshList();

        if (GlobalUIManager.Instance != null)
        {
            GlobalUIManager.Instance.HideLoading();
        }
        Debug.Log(
            "SupportedMosquesListView: Loaded " +
            loadedMosques.Count +
            " supported mosques from Supabase."
        );
    }

    // يضيف Headers المطلوبة
    // لكل طلب يتم إرساله إلى Supabase.
    private void SetSupabaseHeaders(
        UnityWebRequest request,
        string accessToken)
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
    }

    // يحول مصفوفة JSON القادمة من Supabase
    // إلى Array يستطيع JsonUtility قراءته.
    private T[] ParseJsonArray<T>(
        string json)
    {
        if (string.IsNullOrWhiteSpace(json) ||
            json.Trim() == "[]")
        {
            return new T[0];
        }

        string wrappedJson =
            "{\"items\":" + json + "}";

        try
        {
            JsonArrayWrapper<T> wrapper =
                JsonUtility.FromJson<
                    JsonArrayWrapper<T>
                >(wrappedJson);

            return wrapper != null &&
                   wrapper.items != null
                ? wrapper.items
                : new T[0];
        }
        catch (Exception exception)
        {
            Debug.LogError(
                "SupportedMosquesListView: " +
                "Failed to parse Supabase JSON.\n" +
                "Error: " +
                exception.Message + "\n" +
                "JSON: " +
                json
            );

            return new T[0];
        }
    }

    private void OnSearchChanged(
        string searchText)
    {
        // عدم تحديث القائمة أثناء انتظار البيانات.
        if (isLoading)
        {
            return;
        }

        RefreshList(searchText);
    }

    public void RefreshList()
    {
        string searchText =
            searchInputField != null
                ? searchInputField.text
                : "";

        RefreshList(searchText);
    }

    // ينشئ كروت المساجد من البيانات المحملة
    // ويطبق البحث باستخدام اسم المسجد.
    private void RefreshList(
        string searchText)
    {
        ClearGeneratedCards();

        if (cardTemplate == null ||
            cardsParent == null)
        {
            Debug.LogWarning(
                "SupportedMosquesListView: " +
                "Card Template or Cards Parent is missing."
            );

            return;
        }

        cardTemplate.SetActive(false);

        string normalizedSearchText =
      NormalizeArabicText(searchText);

        int totalMosquesCount =
            loadedMosques.Count;

        int displayedMosquesCount = 0;

        foreach (SupportedMosqueRecord mosque
                 in loadedMosques)
        {
            if (mosque == null)
            {
                continue;
            }

            string mosqueName =
                mosque.name ?? "";

            // عند استخدام البحث، نعرض فقط
            // المساجد التي يطابق اسمها النص المكتوب.
            string normalizedMosqueName =
       NormalizeArabicText(mosqueName);

            if (!string.IsNullOrEmpty(normalizedSearchText) &&
                normalizedMosqueName.IndexOf(
                    normalizedSearchText,
                    StringComparison.OrdinalIgnoreCase
                ) < 0)
            {
                continue;
            }

            GameObject newCard =
                Instantiate(
                    cardTemplate,
                    cardsParent
                );

            newCard.name =
                "SupportedMosqueCard_" +
                mosque.mosque_id;

            TMP_Text mosqueNameText =
                newCard.transform
                    .Find("MosqueNameText")
                    ?.GetComponent<TMP_Text>();

            if (mosqueNameText != null)
            {
                mosqueNameText.text =
                    ArabicSupport.Fix(
                        mosqueName
                    );
            }
            else
            {
                Debug.LogWarning(
                    "SupportedMosquesListView: " +
                    "MosqueNameText was not found inside card template."
                );
            }

            Button cardButton =
                newCard.GetComponent<Button>();

            if (cardButton != null)
            {
                cardButton.onClick
                    .RemoveAllListeners();

                // حفظ رقم المسجد الحقيقي داخل متغير مستقل.
                // هذا يمنع استخدام قيمة مسجد آخر عند الضغط.
                long selectedMosqueId =
                    mosque.mosque_id;

                // حفظ بقية بيانات المسجد داخل متغيرات مستقلة.
                string selectedMosqueName =
                    mosque.name ?? "";

                string selectedLocation =
                    mosque.location ?? "";

                // بيانات الإمام جاءت داخل نفس استجابة المسجد.
                string selectedImamName =
                    mosque.imam != null
                        ? mosque.imam.name ?? ""
                        : "";

                string selectedImamEmail =
                    mosque.imam != null
                        ? mosque.imam.email ?? ""
                        : "";

                cardButton.onClick.AddListener(
                    () =>
                    {
                        if (detailsView != null)
                        {
                            // إرسال mosque_id مع بيانات المسجد
                            // إلى صفحة التفاصيل.
                            detailsView.DisplayMosque(
                                selectedMosqueId,
                                selectedMosqueName,
                                selectedLocation,
                                selectedImamName,
                                selectedImamEmail
                            );
                        }
                        else
                        {
                            Debug.LogWarning(
                                "SupportedMosquesListView: " +
                                "Details View is not connected."
                            );
                        }

                        if (navigator != null)
                        {
                            navigator
                                .ShowSupportedMosqueDetailsPanel();
                        }
                        else
                        {
                            Debug.LogWarning(
                                "SupportedMosquesListView: " +
                                "Navigator is not connected."
                            );
                        }
                    }
                );
            }
            else
            {
                Debug.LogWarning(
                    "SupportedMosquesListView: " +
                    "The supported mosque card does not have a Button component."
                );
            }

            newCard.SetActive(true);

            generatedCards.Add(newCard);
            displayedMosquesCount++;
        }

        UpdateEmptyState(
            totalMosquesCount,
            displayedMosquesCount,
            searchText
        );

        // إجبار Unity على تحديث ترتيب عناصر القائمة
        // بعد إنشاء الكروت الجديدة.
        Canvas.ForceUpdateCanvases();

        RectTransform cardsParentRect =
            cardsParent as RectTransform;

        if (cardsParentRect != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(
                cardsParentRect
            );
        }
    }

    private void UpdateEmptyState(
        int totalMosquesCount,
        int displayedMosquesCount,
        string searchText)
    {
        if (emptySupportedMosquesText == null)
        {
            return;
        }

        bool shouldShowMessage =
            displayedMosquesCount == 0;

        emptySupportedMosquesText.SetActive(
            shouldShowMessage
        );

        if (!shouldShowMessage)
        {
            return;
        }

        TMP_Text emptyMessageText =
            emptySupportedMosquesText
                .GetComponent<TMP_Text>();

        if (emptyMessageText == null)
        {
            return;
        }

        bool isSearching =
            !string.IsNullOrWhiteSpace(
                searchText
            );

        string message;

        if (totalMosquesCount == 0)
        {
            message =
                "لا توجد مساجد مدعومة حاليًا";
        }
        else if (isSearching)
        {
            message =
                "لا يوجد مسجد مدعوم بهذا الاسم";
        }
        else
        {
            message =
                "لا توجد مساجد مدعومة حاليًا";
        }

        emptyMessageText.text =
            ArabicSupport.Fix(message);
    }

    // تستخدم رسالة القائمة الفارغة نفسها
    // لعرض خطأ التحميل بشكل واضح.
    private void ShowMessage(
        string message)
    {
        if (emptySupportedMosquesText == null)
        {
            return;
        }

        emptySupportedMosquesText.SetActive(true);

        TMP_Text messageText =
            emptySupportedMosquesText
                .GetComponent<TMP_Text>();

        if (messageText != null)
        {
            messageText.text =
                ArabicSupport.Fix(message);
        }
    }

    // يحذف جميع الكروت التي أنشأها السكربت سابقًا.
    private void ClearGeneratedCards()
    {
        foreach (GameObject generatedCard
                 in generatedCards)
        {
            if (generatedCard != null)
            {
                Destroy(generatedCard);
            }
        }

        generatedCards.Clear();
    }

    // تحذف مسجدًا من القائمة المحلية باستخدام mosque_id.
    // هذه الدالة لا تحذف من Supabase حاليًا.
    public void RemoveMosque(
        long mosqueId)
    {
        if (mosqueId <= 0)
        {
            return;
        }

        loadedMosques.RemoveAll(
            mosque =>
                mosque != null &&
                mosque.mosque_id == mosqueId
        );

        RefreshList();
    }

    // نحافظ على هذه الدالة القديمة حتى لا ينكسر
    // أي استدعاء سابق يعتمد على اسم المسجد.
    // الحذف هنا محلي فقط أيضًا.
    public void RemoveMosque(
        string mosqueName)
    {
        if (string.IsNullOrWhiteSpace(
                mosqueName
            ))
        {
            return;
        }

        loadedMosques.RemoveAll(
            mosque =>
                mosque != null &&
                string.Equals(
                    mosque.name,
                    mosqueName,
                    StringComparison.Ordinal
                )
        );

        RefreshList();
    }

    private string NormalizeArabicText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return "";

        string normalized = text
            .Trim()
            .ToLower()
            .Replace("أ", "ا")
            .Replace("إ", "ا")
            .Replace("آ", "ا")
            .Replace("ة", "ه")
            .Replace("ى", "ي")
            .Replace("ؤ", "و")
            .Replace("ئ", "ي")
            .Replace("ـ", "")
            .Replace("َ", "")
            .Replace("ً", "")
            .Replace("ُ", "")
            .Replace("ٌ", "")
            .Replace("ِ", "")
            .Replace("ٍ", "")
            .Replace("ْ", "")
            .Replace("ّ", "");

        while (normalized.Contains("  "))
        {
            normalized = normalized.Replace("  ", " ");
        }

        return normalized;
    }

    public void ShowRemoveSuccess()
    {
        if (mosqueRemovedToast == null)
            return;

        if (toastCoroutine != null)
            StopCoroutine(toastCoroutine);

        toastCoroutine = StartCoroutine(ShowRemoveSuccessCoroutine());
    }

    private IEnumerator ShowRemoveSuccessCoroutine()
    {
        mosqueRemovedToast.SetActive(true);

        yield return new WaitForSecondsRealtime(3f);

        mosqueRemovedToast.SetActive(false);
        toastCoroutine = null;
    }
}