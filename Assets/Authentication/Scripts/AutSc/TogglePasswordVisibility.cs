using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TogglePasswordVisibility : MonoBehaviour
{
    public TMP_InputField passwordField;
    public Image eyeIcon;

    public Sprite eyeOpen;
    public Sprite eyeClosed;

    private bool isVisible = false;

    private void Start()
    {
        // Start with password hidden
        passwordField.contentType = TMP_InputField.ContentType.Password;
        passwordField.ForceLabelUpdate();

        eyeIcon.sprite = eyeClosed;
        isVisible = false;
    }

    // Switches password field between hidden and visible
    public void TogglePassword()
    {
        if (isVisible)
        {
            passwordField.contentType = TMP_InputField.ContentType.Password;
            eyeIcon.sprite = eyeClosed;
            isVisible = false;
        }
        else
        {
            passwordField.contentType = TMP_InputField.ContentType.Standard;
            eyeIcon.sprite = eyeOpen;
            isVisible = true;
        }

        passwordField.ForceLabelUpdate();
    }
}