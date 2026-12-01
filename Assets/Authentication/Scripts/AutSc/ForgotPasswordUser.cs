using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;

public class ForgotPasswordUser : MonoBehaviour
{
    [Header("Supabase")]
    public SupabaseConfig config;

    [Header("Forgot Password Inputs")]
    public TMP_InputField emailInput;
    public TMP_Text forgotErrorText;

    [Header("Panels")]
    public GameObject forgotPasswordPanel;
    public GameObject loginPanel;

    [Header("Login Screen Message")]
    public TMP_Text loginErrorText;

    [Header("Redirect")]
    public string redirectTo = "https://69d5d079f7f248504f63c4f3--frolicking-gumption-b279fd.netlify.app/";

    // Called when the user presses the reset password button
    public void SendResetEmail()
    {
        StartCoroutine(SendResetEmailCoroutine());
    }

    // Handles the full forgot password process
    private IEnumerator SendResetEmailCoroutine()
    {
        string email = emailInput.text.Trim();

        ShowArabicMessage(forgotErrorText, "");

        // Validate required email field
        if (string.IsNullOrEmpty(email))
        {
            ShowArabicMessage(forgotErrorText, "الرجاء إدخال البريد الإلكتروني");
              GlobalUIManager.Instance?.HideLoading();

            yield break;
            
        }

        // Validate email format before sending any request
        if (!IsValidEmail(email))
        {
            ShowArabicMessage(forgotErrorText, "صيغة البريد الإلكتروني غير صحيحة");
            GlobalUIManager.Instance?.HideLoading();
            yield break;
        }

        // Check if the email exists in the profiles table before sending reset link
        string checkUrl = "https://" + config.supabaseUrl +
                          ".supabase.co/rest/v1/profiles?email=eq." +
                          UnityWebRequest.EscapeURL(email) +
                          "&select=email";

        using (UnityWebRequest checkRequest = UnityWebRequest.Get(checkUrl))
        {
            checkRequest.downloadHandler = new DownloadHandlerBuffer();
            checkRequest.SetRequestHeader("Content-Type", "application/json");
            checkRequest.SetRequestHeader("apikey", config.publishableKey);
            checkRequest.SetRequestHeader("Authorization", "Bearer " + config.publishableKey);

            yield return checkRequest.SendWebRequest();

            string checkResponse = checkRequest.downloadHandler.text;

            if (checkRequest.result != UnityWebRequest.Result.Success)
            {
                GlobalUIManager.Instance.HideLoading();
                ShowArabicMessage(forgotErrorText, "تعذر التحقق من البريد الإلكتروني حاليًا");
                yield break;
            }

            // Stop the process if the email is not registered
            if (string.IsNullOrEmpty(checkResponse) || checkResponse == "[]")
            {
                GlobalUIManager.Instance.HideLoading();
                ShowArabicMessage(forgotErrorText, "البريد الإلكتروني غير صحيح");
                yield break;
            }

            GlobalUIManager.Instance.ShowLoading("جاري إرسال الرابط...");
        }

        // Send password reset request to Supabase Auth
        string resetUrl = "https://" + config.supabaseUrl + ".supabase.co/auth/v1/recover";
        string resetBody = "{\"email\":\"" + EscapeJson(email) + "\",\"redirect_to\":\"" + EscapeJson(redirectTo) + "\"}";

        using (UnityWebRequest resetRequest = new UnityWebRequest(resetUrl, "POST"))
        {
            byte[] resetRaw = Encoding.UTF8.GetBytes(resetBody);

            resetRequest.uploadHandler = new UploadHandlerRaw(resetRaw);
            resetRequest.downloadHandler = new DownloadHandlerBuffer();

            resetRequest.SetRequestHeader("Content-Type", "application/json");
            resetRequest.SetRequestHeader("apikey", config.publishableKey);
            resetRequest.SetRequestHeader("Authorization", "Bearer " + config.publishableKey);

            yield return resetRequest.SendWebRequest();

            string responseText = resetRequest.downloadHandler.text;

            if (resetRequest.result != UnityWebRequest.Result.Success)
            {
                GlobalUIManager.Instance.HideLoading();

                string lowerResponse = responseText.ToLower();

                // Supabase may block repeated reset requests for a short time
                if (lowerResponse.Contains("you can only request this after"))
                {
                    ShowArabicMessage(forgotErrorText, "تعذر إرسال الطلب حاليًا، يجب الانتظار 40 ثانية قبل إعادة الإرسال.");
                }
                else
                {
                    ShowArabicMessage(forgotErrorText, "تعذر إرسال الطلب حاليًا، حاول مرة أخرى لاحقًا");
                }

                yield break;
            }
        }

        GlobalUIManager.Instance.HideLoading();

        // Show success message after reset email is sent
        ShowArabicMessage(forgotErrorText, "تم إرسال رابط إعادة تعيين كلمة المرور");

        yield return new WaitForSeconds(3f);

        // Clear input and return user to login screen
        emailInput.text = "";
        ShowArabicMessage(forgotErrorText, "");

        forgotPasswordPanel.SetActive(false);
        loginPanel.SetActive(true);

        if (loginErrorText != null)
        {
            loginErrorText.text = "";
        }
    }

    // Displays Arabic messages correctly in the UI
    private void ShowArabicMessage(TMP_Text target, string message)
    {
        if (target == null) return;
        target.text = ArabicSupport.Fix(message, true, true);
    }

    // Validates email format using MailAddress
    private bool IsValidEmail(string email)
    {
        try
        {
            var addr = new System.Net.Mail.MailAddress(email);
            return addr.Address == email;
        }
        catch
        {
            return false;
        }
    }

    // Escapes special characters before inserting values into JSON body
    private string EscapeJson(string value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        return value.Replace("\\", "\\\\").Replace("\"", "\\\"");
    }
}