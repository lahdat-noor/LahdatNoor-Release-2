using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

public class LoginValidation : MonoBehaviour
{
    [Header("Input Fields")]
    public TMP_InputField emailInput;
    public TMP_InputField passwordInput;

    [Header("UI")]
    public TMP_Text loginErrorText;

    public void ValidateLoginForm()
    {
        loginErrorText.text = "";

        string email = emailInput.text.Trim();
        string password = passwordInput.text;

        // Required fields
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            loginErrorText.text = "Please enter your email and password.";
            return;
        }

        // Email validation
        if (!IsValidEmail(email))
        {
            loginErrorText.text = "Please enter a valid email address.";
            return;
        }

        // If everything is valid
        loginErrorText.text = "Validation passed.";
        Debug.Log("Login form is valid. Ready to send to Supabase.");
    }

    private bool IsValidEmail(string email)
    {
        string pattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";
        return Regex.IsMatch(email, pattern);
    }
}