
using RTLTMPro;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public class MosqueRequestForm : MonoBehaviour
{
    [Header("Supabase Configuration")]
    public SupabaseConfig config;

    [Header("UI Input Fields")]
    public TMP_InputField mosqueNameInput;
    public TMP_InputField nationalAddressInput;
    public TMP_InputField associationIdInput;

    // [NEW - Location]
    // ربط خريطة الإمام بالفورم
    [Header("Mosque Location")]
    public ImamMosqueLocationPicker locationPicker;

    [Header("Validation Feedback")]
    public RTLTextMeshPro errorText;
    public Button submitButton;

    // Dispatcher State
    private bool isEditMode = false;
    private bool isSubmitting;

    public ArabicLiveInput arabicLiveInput;

    private TMP_InputField validationErrorInput;
    private string validationErrorMessage;

    public void SetEditMode(bool editMode)
    {
        isEditMode = editMode;
        ClearValidationFeedback();
        if (!editMode) PopulateFields("", "", "");
        Debug.Log($"[FormDispatcher] Mode set to: {(isEditMode ? "Edit (RPC)" : "Create (POST)")}");
    }

    public void PopulateFields(string mosqueName, string nationalAddress, string associationId)
    {
        // Loading is not validation. Keep the complete saved name and normalize only ASCII case.
        mosqueNameInput.text = mosqueName ?? "";
        nationalAddressInput.SetTextWithoutNotify(NormalizeIdentifier(nationalAddress ?? ""));
        associationIdInput.SetTextWithoutNotify(NormalizeIdentifier(associationId ?? ""));
        if (arabicLiveInput != null) arabicLiveInput.RefreshArabicPreview();
        ClearValidationFeedback();
    }

    private void ClearValidationFeedback()
    {
        validationErrorInput = null;
        validationErrorMessage = null;
        if (errorText == null) return;
        bool changed = errorText.gameObject.activeSelf || !string.IsNullOrEmpty(errorText.OriginalText);
        errorText.text = "";
        errorText.gameObject.SetActive(false);
        if (changed) RefreshValidationLayout();
    }

    private void RefreshValidationLayout()
    {
        if (errorText == null) return;
        if (errorText.gameObject.activeInHierarchy) errorText.ForceMeshUpdate();
        var layoutRoot = errorText.rectTransform.parent as RectTransform;
        if (layoutRoot != null) LayoutRebuilder.MarkLayoutForRebuild(layoutRoot);
    }

    private string GetFieldError(TMP_InputField input)
    {
        if (input == null) return null;
        string value = (input.text ?? "").Trim();
        if (input == mosqueNameInput) return ValidateMosqueName(value);
        if (input == nationalAddressInput)
            return ValidateIdentifier(NormalizeIdentifier(value), "العنوان الوطني");
        if (input == associationIdInput)
            return ValidateIdentifier(NormalizeIdentifier(value), "رقم رخصة المسجد");
        return null;
    }

    private void ClearResolvedFieldError(TMP_InputField input)
    {
        if (validationErrorInput != input || errorText == null) return;
        // A location/status message may have replaced the validation message.
        if (errorText.OriginalText != validationErrorMessage)
        {
            validationErrorInput = null;
            validationErrorMessage = null;
            return;
        }
        if (GetFieldError(input) == null) ClearValidationFeedback();
    }

    private void OnMosqueNameChanged(string value)
    {
        ClearResolvedFieldError(mosqueNameInput);
    }

    private void OnDestroy()
    {
        if (mosqueNameInput != null)
            mosqueNameInput.onValueChanged.RemoveListener(OnMosqueNameChanged);
        if (nationalAddressInput != null)
            nationalAddressInput.onValueChanged.RemoveListener(OnNationalAddressChanged);
        if (associationIdInput != null)
            associationIdInput.onValueChanged.RemoveListener(OnAssociationIdChanged);
    }

    private void OnNationalAddressChanged(string value)
    {
        NormalizeIdentifierInput(nationalAddressInput);
        ClearResolvedFieldError(nationalAddressInput);
    }

    private void OnAssociationIdChanged(string value)
    {
        NormalizeIdentifierInput(associationIdInput);
        ClearResolvedFieldError(associationIdInput);
    }
    // Shared by the create/edit form and the alternate edit path.
    public static bool TryValidateRequestFields(
        string rawName, string rawAddress, string rawAssociationId,
        out string mosqueName, out string address, out string assocId, out string error)
    {
        mosqueName = (rawName ?? "").Trim();
        address = NormalizeIdentifier((rawAddress ?? "").Trim());
        assocId = NormalizeIdentifier((rawAssociationId ?? "").Trim());

        error = ValidateMosqueName(mosqueName);
        if (error != null) return false;
        error = ValidateIdentifier(address, "العنوان الوطني");
        if (error != null) return false;
        error = ValidateIdentifier(assocId, "رقم رخصة المسجد");
        return error == null;
    }

    private static string ValidateMosqueName(string mosqueName)
    {
        if (mosqueName.Length == 0) return "يرجى إدخال اسم المسجد";

        bool hasLetter = false;
        foreach (char c in mosqueName)
        {
            bool english = (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');
            bool arabic = char.IsLetter(c) &&
                ((c >= '\u0600' && c <= '\u06FF') ||
                 (c >= '\u0750' && c <= '\u077F') ||
                 (c >= '\u0870' && c <= '\u089F') ||
                 (c >= '\u08A0' && c <= '\u08FF') ||
                 (c >= '\uFB50' && c <= '\uFDFF') ||
                 (c >= '\uFE70' && c <= '\uFEFF'));
            if (english || arabic)
            {
                hasLetter = true;
                break;
            }
        }
        if (!hasLetter || mosqueName.IndexOfAny(new[] { '@', '#' }) >= 0)
        {
            return "يرجى إدخال اسم مسجد صالح";
        }
        return null;
    }

    private static string ValidateIdentifier(string value, string fieldName)
    {
        if (value.Length == 0) return $"يرجى إدخال {fieldName}";
        if (value.Length != 8) return $"يجب أن يتكون {fieldName} من 8 خانات";
        for (int i = 0; i < value.Length; i++)
        {
            bool valid = i < 4 ? value[i] >= 'A' && value[i] <= 'Z'
                               : value[i] >= '0' && value[i] <= '9';
            if (!valid)
                return $"يجب أن يتكون {fieldName} من 4 حروف إنجليزية متبوعة بـ4 أرقام";
        }
        return null;
    }
    // ASCII-only conversion preserves length, digits, and all existing validation rules.
    public static string NormalizeIdentifier(string value)
    {
        if (string.IsNullOrEmpty(value)) return value;
        var normalized = new StringBuilder(value);
        for (int i = 0; i < normalized.Length; i++)
            if (normalized[i] >= 'a' && normalized[i] <= 'z')
                normalized[i] = (char)(normalized[i] - 'a' + 'A');
        return normalized.ToString();
    }

    public static string EscapeJson(string value)
    {
        var escaped = new StringBuilder();
        foreach (char c in value)
        {
            if (c == '"' || c == '\\') escaped.Append('\\').Append(c);
            else if (c < ' ') escaped.Append("\\u").Append(((int)c).ToString("x4"));
            else escaped.Append(c);
        }
        return escaped.ToString();
    }

    public static void NormalizeIdentifierInput(TMP_InputField input)
    {
        if (input == null) return;
        string normalized = NormalizeIdentifier(input.text);
        if (normalized == input.text) return;

        // TMP preserves string/caret positions for a same-length replacement.
        // Native keyboards may reset their selection when their text is replaced.
        var keyboard = input.touchScreenKeyboard;
        bool restoreSelection = keyboard != null && keyboard.canGetSelection && keyboard.canSetSelection;
        var selection = restoreSelection ? keyboard.selection : default(RangeInt);
        input.SetTextWithoutNotify(normalized);
        if (restoreSelection) keyboard.selection = selection;

    }
    private void Start()
    {
        if (mosqueNameInput != null)
            mosqueNameInput.onValueChanged.AddListener(OnMosqueNameChanged);
        if (nationalAddressInput != null)
        {
            nationalAddressInput.onValueChanged.AddListener(OnNationalAddressChanged);
            OnNationalAddressChanged(nationalAddressInput.text);
        }
        if (associationIdInput != null)
        {
            associationIdInput.onValueChanged.AddListener(OnAssociationIdChanged);
            OnAssociationIdChanged(associationIdInput.text);
        }

        ClearValidationFeedback();

        if (submitButton != null)
        {
            submitButton.onClick.RemoveAllListeners();
            submitButton.onClick.AddListener(OnSubmitButtonClick);
        }
    }

    private void OnSubmitButtonClick()
    {
        if (isSubmitting) return;
        Debug.Log($"[TRUTH_CHECK] " +
                  $"Name Object: {mosqueNameInput.name} | Value: '{mosqueNameInput.text}' | " +
                  $"Address Object: {nationalAddressInput.name} | Value: '{nationalAddressInput.text}' | " +
                  $"ID Object: {associationIdInput.name} | Value: '{associationIdInput.text}'");

        // 1. تحديث المكتبة العربية قبل القراءة
        if (arabicLiveInput != null)
            arabicLiveInput.RefreshArabicPreview();

        // 2. قراءة البيانات
        NormalizeIdentifierInput(nationalAddressInput);
        NormalizeIdentifierInput(associationIdInput);
        bool validFields = TryValidateRequestFields(
            mosqueNameInput.text, nationalAddressInput.text, associationIdInput.text,
            out string mosqueName, out string address, out string assocId, out string fieldError);

        Debug.Log($"[DEBUG] Reading values -> Name: '{mosqueName}', Address: '{address}', ID: '{assocId}'");
        ClearValidationFeedback();

        if (!validFields)
        {
            ShowError(fieldError);
            return;
        }
        // [NEW - Location]
        // طلب جديد فقط: يجب أن يؤكد الإمام موقع المسجد
        if (!isEditMode)
        {
            if (locationPicker == null)
            {
                ShowError("يرجى ربط خريطة تحديد موقع المسجد");
                return;
            }

            if (!locationPicker.HasConfirmedLocation)
            {
                ShowError("يرجى تحديد موقع المسجد وتأكيده على الخريطة");
                return;
            }
        }

        submitButton.interactable = false;

        if (isEditMode)
            StartCoroutine(SubmitWithLoading(UpdateMosqueRequestCoroutine(mosqueName, address, assocId)));
        else
            StartCoroutine(SubmitWithLoading(CreateMosqueRequestCoroutine(mosqueName, address, assocId)));
    }

    private IEnumerator SubmitWithLoading(IEnumerator operation)
    {
        isSubmitting = true;
        GlobalUIManager.Instance?.ShowLoading("جاري التحميل...");
        try
        {
            yield return operation;
        }
        finally
        {
            GlobalUIManager.Instance?.HideLoading();
            isSubmitting = false;
            if (submitButton != null) submitButton.interactable = true;
        }
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        if (isSubmitting) GlobalUIManager.Instance?.HideLoading();
        isSubmitting = false;
        if (submitButton != null) submitButton.interactable = true;
    }

    // RPC Logic for Update - بدون تغيير
    private IEnumerator UpdateMosqueRequestCoroutine(
        string mosqueName,
        string address,
        string assocId)
    {
        Debug.Log($"[Tracing] Values to be sent: Name={mosqueName}, Address={address}, ID={assocId}");
        Debug.Log("[FormDispatcher] Executing RPC Update...");

        string currentUserId = PlayerPrefs.GetString("user_id", "");
        string accessToken = PlayerPrefs.GetString("access_token", "");
        string url = $"https://{config.supabaseUrl}.supabase.co/rest/v1/rpc/update_mosque_request";

        string jsonBody =
            $"{{\"p_imam_id\":\"{currentUserId}\", " +
            $"\"p_mosque_name\":\"{EscapeJson(mosqueName)}\", " +
            $"\"p_address\":\"{address}\", " +
            $"\"p_assoc_id\":\"{assocId}\"}}";

        using UnityWebRequest request = new UnityWebRequest(url, "POST");
        request.timeout = 30;
        byte[] rawData = Encoding.UTF8.GetBytes(jsonBody);

        request.uploadHandler = new UploadHandlerRaw(rawData);
        request.downloadHandler = new DownloadHandlerBuffer();

        request.SetRequestHeader("Content-Type", "application/json");
        request.SetRequestHeader("apikey", config.publishableKey);
        request.SetRequestHeader("Authorization", "Bearer " + accessToken);

        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError($"[FormDispatcher] Update Failed: {request.error}");
            ShowError("فشل التعديل. حاول مجدداً.");
            submitButton.interactable = true;
        }
        else
        {
            Debug.Log("[FormDispatcher] Update Successful.");

            ImamPanelController.Instance.TriggerDynamicPopup(
                "تم تحديث الطلب بنجاح.",
                () =>
                {
                    ImamPanelController.Instance.RefreshRequestStatusAfterSubmission();
                }
            );
        }
    }

    // REST Logic for Creation
    private IEnumerator CreateMosqueRequestCoroutine(
        string mosqueName,
        string address,
        string assocId)
    {
        Debug.Log("[FormDispatcher] Executing POST Create...");

        string currentUserId = PlayerPrefs.GetString("user_id", "");
        string accessToken = PlayerPrefs.GetString("access_token", "");

        string url =
            $"https://{config.supabaseUrl}.supabase.co/rest/v1/mosque_request";

        // [NEW - Location]
        // قراءة الموقع الذي أكده الإمام
        double latitude = locationPicker.ConfirmedLatitude;
        double longitude = locationPicker.ConfirmedLongitude;
        string googleMapUrl = locationPicker.ConfirmedGoogleMapsUrl;

        // [NEW - Location]
        // تحويل الإحداثيات لنص بصيغة ثابتة مناسبة لـ JSON
        string latitudeJson = latitude.ToString(
            "R",
            System.Globalization.CultureInfo.InvariantCulture
        );

        string longitudeJson = longitude.ToString(
            "R",
            System.Globalization.CultureInfo.InvariantCulture
        );

        // نفس JSON الأصلي مع إضافة ثلاثة حقول فقط
        string jsonBody =
            $"{{\"mosque_name\":\"{EscapeJson(mosqueName)}\", " +
            $"\"national_address\":\"{address}\", " +
            $"\"association_id\":\"{assocId}\", " +
            $"\"imam_id\":\"{currentUserId}\", " +
            $"\"status\":\"Pending\", " +
            // [NEW - Location]
            $"\"latitude\":{latitudeJson}, " +
            $"\"longitude\":{longitudeJson}, " +
            $"\"google_map_url\":\"{googleMapUrl}\"}}";

        using UnityWebRequest request = new UnityWebRequest(url, "POST");
        request.timeout = 30;
        byte[] rawData = Encoding.UTF8.GetBytes(jsonBody);

        request.uploadHandler = new UploadHandlerRaw(rawData);
        request.downloadHandler = new DownloadHandlerBuffer();

        request.SetRequestHeader("Content-Type", "application/json");
        request.SetRequestHeader("apikey", config.publishableKey);
        request.SetRequestHeader("Authorization", "Bearer " + accessToken);

        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError($"[FormDispatcher] Create Failed: {request.error}");
            ShowError("حدث خطأ أثناء إرسال الطلب.");
            submitButton.interactable = true;
        }
        else
        {
            ImamPanelController.Instance.TriggerDynamicPopup(
                "تم إرسال طلبك بنجاح، يمكنك الان متابعة حاله طلبك",
                () =>
                {
                    ImamPanelController.Instance.RefreshRequestStatusAfterSubmission();
                }
            );
        }
    }
    public void ShowLocationConfirmed()
    {
        if (errorText != null)
        {
            errorText.text = "تم تأكيد الموقع بنجاح";
            errorText.color = new Color32(46, 125, 50, 255);
            errorText.gameObject.SetActive(true);
        }
    }
    public void ShowError(string message)
    {
        validationErrorInput = null;
        validationErrorMessage = message;
        foreach (var input in new[] { mosqueNameInput, nationalAddressInput, associationIdInput })
        {
            string fieldError = GetFieldError(input);
            if (fieldError != null && fieldError == message)
            {
                validationErrorInput = input;
                break;
            }
        }
        if (errorText != null)
        {
            errorText.text = message;
            errorText.color = new Color32(179, 75, 92, 255);
            errorText.gameObject.SetActive(true);
            RefreshValidationLayout();
        }

        if (submitButton != null)
            submitButton.interactable = true;
    }
}
