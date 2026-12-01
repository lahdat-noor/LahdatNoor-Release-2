using RTLTMPro;
using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;

public class EditMosqueRequestManager : MonoBehaviour
{
    [Header("Supabase Config")]
    public SupabaseConfig config;

    [Header("Inputs")]
    public TMP_InputField mosqueNameInput;
    public TMP_InputField nationalAddressInput;
    public TMP_InputField associationIdInput;

    [Header("Message Text")]
    public RTLTextMeshPro statusMessageText;

    [Header("Visual Components (DisplayTxt)")]
    public RTLTextMeshPro mosqueNameDisplay;
    public RTLTextMeshPro nationalAddressDisplay;
    public RTLTextMeshPro associationIdDisplay;


    private string requestId;

    void Start()
    {
        // استعادة الـ ID فقط
        requestId = PlayerPrefs.GetString("current_request_id", "");
    }

    // هذه هي الدالة الجديدة التي سنستدعيها من ImamPanelController
    public void PopulateData(string mosqueName, string nationalAddress, string associationId)
    {
        var form = mosqueNameInput.GetComponentInParent<MosqueRequestForm>();
        if (form != null)
        {
            form.SetEditMode(true);
            form.PopulateFields(mosqueName, nationalAddress, associationId);
            return;
        }
        // 1. تحديث الـ InputField (لتحديث البيانات الخام في ReceiverTxt)
        mosqueNameInput.text = mosqueName;
        nationalAddress = MosqueRequestForm.NormalizeIdentifier(nationalAddress);
        nationalAddressInput.text = nationalAddress;
        associationId = MosqueRequestForm.NormalizeIdentifier(associationId);
        associationIdInput.text = associationId;

        // 2. تحديث الـ DisplayTxt يدوياً (للتأكد من أن النص يظهر بشكل صحيح ومشبوك)
        if (mosqueNameDisplay != null) mosqueNameDisplay.text = mosqueName;
        if (nationalAddressDisplay != null) nationalAddressDisplay.text = nationalAddress;
        if (associationIdDisplay != null) associationIdDisplay.text = associationId;

        Debug.Log("تم تعبئة البيانات في صفحة التعديل والـ Display بنجاح");
    }

    public void OnSaveClicked()
    {
        // تأكدي من تفعيل الكائن الذي يحمل هذا السكربت قبل تشغيل الـ Coroutine
        if (!this.gameObject.activeInHierarchy)
        {
            this.gameObject.SetActive(true);
        }

        // الآن يمكن تشغيل الـ Coroutine لأن الكائن أصبح مفعلاً
        StartCoroutine(UpdateMosqueRequestCoroutine());
    }

    IEnumerator UpdateMosqueRequestCoroutine()
    {
        MosqueRequestForm.NormalizeIdentifierInput(nationalAddressInput);
        MosqueRequestForm.NormalizeIdentifierInput(associationIdInput);
        if (!MosqueRequestForm.TryValidateRequestFields(
            mosqueNameInput.text, nationalAddressInput.text, associationIdInput.text,
            out string mosqueName, out string address, out string assocId, out string fieldError))
        {
            var form = mosqueNameInput.GetComponentInParent<MosqueRequestForm>();
            if (form != null) form.ShowError(fieldError);
            else if (statusMessageText != null) statusMessageText.text = fieldError;
            yield break;
        }
        string body = "{"
            + "\"mosque_name\":\"" + EscapeJson(mosqueName) + "\","
            + "\"national_address\":\"" + EscapeJson(address) + "\","
            + "\"association_id\":\"" + EscapeJson(assocId) + "\","
           + "\"status\":\"Pending\""
            + "}";

        string url = "https://" + config.supabaseUrl + ".supabase.co/rest/v1/mosque_request?request_id=eq." + requestId;

        UnityWebRequest request = new UnityWebRequest(url, "PATCH");
        byte[] raw = Encoding.UTF8.GetBytes(body);
        request.uploadHandler = new UploadHandlerRaw(raw);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");
        request.SetRequestHeader("apikey", config.publishableKey);
        request.SetRequestHeader("Authorization", "Bearer " + PlayerPrefs.GetString("access_token", ""));

        yield return request.SendWebRequest();

        if (request.result == UnityWebRequest.Result.Success)
        {
            if (statusMessageText != null) statusMessageText.text = "تم التعديل بنجاح!";
        }
        else
        {
            if (statusMessageText != null) statusMessageText.text = "فشل التعديل: " + request.error;
        }
    }

    string EscapeJson(string text) => MosqueRequestForm.EscapeJson(text);
}
