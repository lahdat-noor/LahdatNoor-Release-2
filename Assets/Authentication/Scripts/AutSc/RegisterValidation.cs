using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

public class RegisterValidation : MonoBehaviour
{
    [Header("Input Fields")]
    public TMP_InputField fullNameInput;
    public TMP_InputField emailInput;
    public TMP_InputField passwordInput;
    public TMP_InputField confirmPasswordInput;
    public TMP_Dropdown genderDropdown;
    public TMP_InputField yearOfBirthInput;
    public TMP_Dropdown roleDropdown;

    [Header("UI")]
    public TMP_Text registerErrorText;

    public bool ValidateRegisterForm()
    {
        registerErrorText.text = "";

        string fullName = fullNameInput.text.Trim();
        string email = emailInput.text.Trim();
        string password = passwordInput.text;
        string confirmPassword = confirmPasswordInput.text;
        string yearOfBirth = yearOfBirthInput.text.Trim();
        string selectedRole = roleDropdown.options[roleDropdown.value].text;
        string selectedGender = genderDropdown.options[genderDropdown.value].text;

        // Required fields
        if (string.IsNullOrEmpty(fullName) ||
            string.IsNullOrEmpty(email) ||
            string.IsNullOrEmpty(password) ||
            string.IsNullOrEmpty(confirmPassword) ||
            string.IsNullOrEmpty(yearOfBirth))
        {
            registerErrorText.text = "Please fill in all required fields.";
            return false;
        }

        // Gender validation
        if (selectedGender == "Select Gender" || string.IsNullOrEmpty(selectedGender))
        {
            registerErrorText.text = "Please select a gender.";
            return false;
        }

        // Role validation
        if (selectedRole == "Select Role" || string.IsNullOrEmpty(selectedRole))
        {
            registerErrorText.text = "Please select a role.";
            return false;
        }

        // Email validation
        if (!IsValidEmail(email))
        {
            registerErrorText.text = "Please enter a valid email address.";
            return false;
        }

        // Password validation
        string passwordError;
        if (!IsValidPassword(password, out passwordError))
        {
            registerErrorText.text = passwordError;
            return false;
        }

        // Confirm password validation
        if (password != confirmPassword)
        {
            registerErrorText.text = "Passwords do not match.";
            return false;
        }

        // Year of birth validation
        if (!int.TryParse(yearOfBirth, out int year))
        {
            registerErrorText.text = "Year of birth must be numbers only.";
            return false;
        }

        if (year > System.DateTime.Now.Year)
        {
            registerErrorText.text = "Year of birth cannot be in the future.";
            return false;
        }

        return true;
    }

    private bool IsValidEmail(string email)
    {
        string pattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";
        return Regex.IsMatch(email, pattern);
    }

    private bool IsValidPassword(string password, out string errorMessage)
    {
        if (password.Length < 8)
        {
            errorMessage = "Password must be at least 8 characters long.";
            return false;
        }

        if (!Regex.IsMatch(password, @"[A-Z]"))
        {
            errorMessage = "Password must contain at least one uppercase letter.";
            return false;
        }

        if (!Regex.IsMatch(password, @"[a-z]"))
        {
            errorMessage = "Password must contain at least one lowercase letter.";
            return false;
        }

        if (!Regex.IsMatch(password, @"[0-9]"))
        {
            errorMessage = "Password must contain at least one number.";
            return false;
        }

        if (!Regex.IsMatch(password, @"[!@#$%^&*(),.?""':{}|<>_\-\\/\[\]]"))
        {
            errorMessage = "Password must contain at least one special character.";
            return false;
        }

        errorMessage = "";
        return true;
    }
}