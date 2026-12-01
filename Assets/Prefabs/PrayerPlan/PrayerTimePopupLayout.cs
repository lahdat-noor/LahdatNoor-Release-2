using System.Collections.Generic;
using RTLTMPro;
using TMPro;
using UnityEngine;

public class PrayerTimePopupLayout : MonoBehaviour
{
    [Header("Popup")]
    [SerializeField] private RectTransform popupCard;

    [Header("Time Inputs")]
    [SerializeField] private TMP_InputField hourInput;
    [SerializeField] private TMP_InputField minuteInput;
    [SerializeField] private TMP_Dropdown periodDropdown;

    [Header("Arabic Text")]
    [SerializeField] private bool enableFarsi = true;

    private void OnEnable()
    {
        ApplyLayout();
    }

    public void ApplyLayout()
    {
        ConfigureNumberInput(hourInput);
        ConfigureNumberInput(minuteInput);

        if (periodDropdown != null)
        {
            int selected = Mathf.Clamp(periodDropdown.value, 0, 1);

            // PrayerPlanUI uses 0 for AM and 1 for PM.
            periodDropdown.options = new List<TMP_Dropdown.OptionData>
            {
                new TMP_Dropdown.OptionData("ص"),
                new TMP_Dropdown.OptionData("م")
            };

            periodDropdown.SetValueWithoutNotify(selected);
            periodDropdown.RefreshShownValue();
        }

        ApplyRTLSettings();
    }

    private static void ConfigureNumberInput(TMP_InputField input)
    {
        if (input == null)
            return;

        input.contentType = TMP_InputField.ContentType.Custom;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.keyboardType = TouchScreenKeyboardType.NumberPad;
        input.characterValidation = TMP_InputField.CharacterValidation.None;
        input.characterLimit = 2;
        input.onValidateInput = ValidateTimeDigit;

        if (input.textComponent != null)
            input.textComponent.isRightToLeftText = false;
    }

    private static char ValidateTimeDigit(string text, int index, char character)
    {
        bool englishDigit = character >= '0' && character <= '9';
        bool arabicDigit = character >= '٠' && character <= '٩';

        return englishDigit || arabicDigit ? character : '\0';
    }

    private void ApplyRTLSettings()
    {
        if (popupCard == null)
            return;

        foreach (RTLTextMeshPro text in
                 popupCard.GetComponentsInChildren<RTLTextMeshPro>(true))
        {
            if ((hourInput != null && text == hourInput.textComponent) ||
                (minuteInput != null && text == minuteInput.textComponent))
            {
                continue;
            }

            text.Farsi = enableFarsi;
            text.ForceFix = true;
            text.SetAllDirty();
        }
    }
}