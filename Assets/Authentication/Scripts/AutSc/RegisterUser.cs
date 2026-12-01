
using UnityEngine;
using UnityEngine.Networking;
using TMPro;
using System.Collections;
using System.Text;
using System.Text.RegularExpressions;



// This script handles the user registration process using Supabase



public class RegisterUser : MonoBehaviour
{
    [Header("Supabase")]
    public SupabaseConfig config; // Contains Supabase URL and API key

    [Header("Register Inputs")]
    public TMP_InputField fullNameInput; // User full name input
    public TMP_InputField emailInput; // User email input
    public TMP_InputField passwordInput; // Password input
    public TMP_InputField confirmPasswordInput; // Confirm password input
    public TMP_Dropdown genderDropdown; // Gender selection
    public TMP_Dropdown roleDropdown; // Role selection (Imam or Worshipper)
    public TMP_InputField yearOfBirthInput; // Year of birth input
    public TMP_Text registerErrorText; // Error message display

    [Header("Panels")]
    public GameObject loginPanel;
    public GameObject registerPanel;
    public GameObject forgotPasswordPanel;

    [Header("Login Screen Message")]
    public TMP_Text loginErrorText;

    // Display Arabic error message in Register screen
    private void ShowArabicRegisterMessage(string message)
    {
        if (registerErrorText != null)
            registerErrorText.text = ArabicSupport.Fix(message, true, true);
    }

    // Display Arabic message in Login screen
    private void ShowArabicLoginMessage(string message)
    {
        if (loginErrorText != null)
            loginErrorText.text = ArabicSupport.Fix(message, true, true);
    }

    // Called when user presses Register button
    public void Register()
    {
        StartCoroutine(RegisterCoroutine());
    }

    // Main registration process
    private IEnumerator RegisterCoroutine()
    {
        // Collect user input
        string fullName = fullNameInput.text.Trim();
        string email = emailInput.text.Trim();
        string password = passwordInput.text;
        string confirmPassword = confirmPasswordInput.text;
        string yearText = ToEnglishDigits(yearOfBirthInput.text.Trim());
        string gender = "";
        string role = "";

        // Convert dropdown values to text
        if (genderDropdown.value == 1)
            gender = "Male";
        else if (genderDropdown.value == 2)
            gender = "Female";

        if (roleDropdown.value == 1)
            role = "Worshipper";
        else if (roleDropdown.value == 2)
            role = "Imam";

        registerErrorText.text = "";

        // Validation: Full name required
        if (string.IsNullOrWhiteSpace(fullName))
        {
            ShowArabicRegisterMessage("الاسم الكامل مطلوب.");
            yield break;
        }

        // Validation: Only Arabic characters allowed
        if (Regex.IsMatch(fullName, @"[A-Za-z]"))
        {
            ShowArabicRegisterMessage("الاسم يجب أن يكون باللغة العربية فقط.");
            yield break;
        }

        // Validation: Email required
        if (string.IsNullOrWhiteSpace(email))
        {
            ShowArabicRegisterMessage("البريد الإلكتروني مطلوب.");
            yield break;
        }

        // Validation: Email format
        if (!Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
        {
            ShowArabicRegisterMessage("يرجى إدخال بريد إلكتروني صحيح.");
            yield break;
        }

        // Validation: Password required
        if (string.IsNullOrWhiteSpace(password))
        {
            ShowArabicRegisterMessage("كلمة المرور مطلوبة.");
            yield break;
        }

        // Validation: Password strength
        string passwordError;
        if (!IsValidPassword(password, out passwordError))
        {
            ShowArabicRegisterMessage(passwordError);
            yield break;
        }

        // Validation: Confirm password
        if (string.IsNullOrWhiteSpace(confirmPassword))
        {
            ShowArabicRegisterMessage("تأكيد كلمة المرور مطلوب.");
            yield break;
        }

        // Validation: Password match
        if (password != confirmPassword)
        {
            ShowArabicRegisterMessage("كلمتا المرور غير متطابقتين.");
            yield break;
        }

        // Validation: Gender selection
        if (genderDropdown.value == 0)
        {
            ShowArabicRegisterMessage("يرجى اختيار الجنس.");
            yield break;
        }

        // Validation: Role selection
        if (roleDropdown.value == 0)
        {
            ShowArabicRegisterMessage("يرجى اختيار الفئة.");
            yield break;
        }

        // Business Rule: Female cannot register as Imam
        if (role == "Imam" && gender == "Female")
        {
            ShowArabicRegisterMessage("لا يمكن التسجيل كإمام إذا كان الجنس أنثى.");
            yield break;
        }

        // Validation: Year of birth required
        if (string.IsNullOrWhiteSpace(yearText))
        {
            ShowArabicRegisterMessage("سنة الميلاد مطلوبة.");
            yield break;
        }

        // Validation: Year must be number
        if (!int.TryParse(yearText, out int yearOfBirth))
        {
            ShowArabicRegisterMessage("يجب أن تكون سنة الميلاد رقمًا.");
            yield break;
        }

        // Validation: 4 digits
        if (yearText.Length != 4)
        {
            ShowArabicRegisterMessage("يجب أن تكون سنة الميلاد مكوّنة من 4 أرقام.");
            yield break;
        }

        int currentYear = System.DateTime.Now.Year;
        int age = currentYear - yearOfBirth;

        // Validation: Future year
        if (yearOfBirth > currentYear)
        {
            ShowArabicRegisterMessage("لا يمكن أن تكون سنة الميلاد في المستقبل.");
            yield break;
        }

        // Validation: Age constraints
        if (role == "Imam")
        {
            if (age < 21 || age > 100)
            {
                ShowArabicRegisterMessage("عمر الإمام يجب أن يكون بين 21 و 100 سنة.");
                yield break;
            }
        }
        else
        {
            if (age < 10 || age > 100)
            {
                ShowArabicRegisterMessage("العمر المسموح به يجب أن يكون بين 10 و 100 سنة.");
                yield break;
            }
        }

        // Check if email already exists in profiles table
        string checkEmailUrl =
            "https://" + config.supabaseUrl +
            ".supabase.co/rest/v1/profiles?email=eq." +
            UnityWebRequest.EscapeURL(email) +
            "&select=email";

        UnityWebRequest checkEmailRequest = UnityWebRequest.Get(checkEmailUrl);
        checkEmailRequest.downloadHandler = new DownloadHandlerBuffer();

        checkEmailRequest.SetRequestHeader("apikey", config.publishableKey);
        checkEmailRequest.SetRequestHeader("Authorization", "Bearer " + config.publishableKey);

        yield return checkEmailRequest.SendWebRequest();

        // If request fails
        if (checkEmailRequest.result != UnityWebRequest.Result.Success)
        {
            ShowArabicRegisterMessage("تعذر التحقق من البريد الإلكتروني.");
            yield break;
        }

        string emailCheckResponse = checkEmailRequest.downloadHandler.text;

        // If email already exists
        if (!string.IsNullOrEmpty(emailCheckResponse) && emailCheckResponse != "[]")
        {
            ShowArabicRegisterMessage("هذا البريد الإلكتروني مستخدم مسبقًا.");
            yield break;
        }

        // Show loading UI
        GlobalUIManager.Instance.ShowLoading("جاري إنشاء الحساب...");

        // Supabase signup request
        string signUpUrl = "https://" + config.supabaseUrl + ".supabase.co/auth/v1/signup";

        string signUpBody =
            "{"
            + "\"email\":\"" + email + "\","
            + "\"password\":\"" + password + "\","
            + "\"data\":{"
            + "\"full_name\":\"" + fullName + "\","
            + "\"gender\":\"" + gender + "\","
            + "\"year_of_birth\":" + yearOfBirth + ","
            + "\"role\":\"" + role + "\""
            + "}"
            + "}";

        UnityWebRequest signUpRequest = new UnityWebRequest(signUpUrl, "POST");
        byte[] signUpRaw = Encoding.UTF8.GetBytes(signUpBody);

        signUpRequest.uploadHandler = new UploadHandlerRaw(signUpRaw);
        signUpRequest.downloadHandler = new DownloadHandlerBuffer();

        signUpRequest.SetRequestHeader("Content-Type", "application/json");
        signUpRequest.SetRequestHeader("apikey", config.publishableKey);

        yield return signUpRequest.SendWebRequest();

        // Handle signup errors
        if (signUpRequest.result != UnityWebRequest.Result.Success)
        {
            ShowArabicRegisterMessage("فشل إنشاء الحساب.");
            yield break;
        }

        // Success message
        GlobalUIManager.Instance.HideLoading();
        ShowArabicRegisterMessage("تم إنشاء الحساب بنجاح. يرجى تأكيد البريد الإلكتروني.");

        yield return new WaitForSeconds(3f);

        // Clear inputs
        fullNameInput.text = "";
        emailInput.text = "";
        passwordInput.text = "";
        confirmPasswordInput.text = "";
        yearOfBirthInput.text = "";

        genderDropdown.value = 0;
        roleDropdown.value = 0;

        // Navigate to login screen
        registerPanel.SetActive(false);
        loginPanel.SetActive(true);
    }
     private bool IsValidPassword(string password, out string passwordError)
    {
        passwordError = "";

        if (password.Length < 8)
        {
            passwordError = "كلمة المرور يجب أن تحتوي على 8 أحرف على الأقل.";
            return false;
        }

        if (!Regex.IsMatch(password, @"[A-Z]"))
        {
            passwordError = "كلمة المرور يجب أن تحتوي على حرف كبير واحد على الأقل.";
            return false;
        }

        if (!Regex.IsMatch(password, @"[a-z]"))
        {
            passwordError = "كلمة المرور يجب أن تحتوي على حرف صغير واحد على الأقل.";
            return false;
        }

        if (!Regex.IsMatch(password, @"[0-9]"))
        {
            passwordError = "كلمة المرور يجب أن تحتوي على رقم واحد على الأقل.";
            return false;
        }

        if (!Regex.IsMatch(password, @"[^a-zA-Z0-9]"))
        {
            passwordError = "كلمة المرور يجب أن تحتوي على رمز خاص واحد على الأقل.";
            return false;
        }

        return true;
    }
    private void Start()
    {
        if (passwordInput != null)
        {
            passwordInput.onSelect.AddListener(ShowPasswordRules);
            passwordInput.onDeselect.AddListener(HidePasswordRules);
        }

        if (yearOfBirthInput != null)
        {
            yearOfBirthInput.onValueChanged.AddListener(OnBirthYearChanged);

            yearOfBirthInput.SetTextWithoutNotify(
                ToArabicDigits(yearOfBirthInput.text)
            );
        }
    }

    private void ShowPasswordRules(string value)
    {
        if (registerErrorText != null)
        {
            registerErrorText.text = ArabicSupport.Fix(
                "يجب أن تحتوي كلمة المرور على:\n" +
"• ٨ أحرف على الأقل\n" +
"• حرف كبير واحد على الأقل\n" +
                "• حرف صغير واحد على الأقل\n" +
                "• رقم واحد على الأقل\n" +
                "• رمز خاص واحد على الأقل",
                true, true);
        }
    }

    private void HidePasswordRules(string value)
    {
        if (registerErrorText != null)
        {
            registerErrorText.text = "";
        }
    }
    private string ToArabicDigits(string text)
    {
        return text
            .Replace('0', '٠')
            .Replace('1', '١')
            .Replace('2', '٢')
            .Replace('3', '٣')
            .Replace('4', '٤')
            .Replace('5', '٥')
            .Replace('6', '٦')
            .Replace('7', '٧')
            .Replace('8', '٨')
            .Replace('9', '٩');
    }

    private string ToEnglishDigits(string text)
    {
        return text
            .Replace('٠', '0')
            .Replace('١', '1')
            .Replace('٢', '2')
            .Replace('٣', '3')
            .Replace('٤', '4')
            .Replace('٥', '5')
            .Replace('٦', '6')
            .Replace('٧', '7')
            .Replace('٨', '8')
            .Replace('٩', '9');
    }

    private void OnBirthYearChanged(string value)
    {
        string arabicValue = ToArabicDigits(value);

        if (arabicValue != value)
        {
            int cursor = yearOfBirthInput.caretPosition;
            yearOfBirthInput.SetTextWithoutNotify(arabicValue);
            yearOfBirthInput.caretPosition = cursor;
        }
    }
}