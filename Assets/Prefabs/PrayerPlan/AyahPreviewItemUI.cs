using System.Globalization;
using RTLTMPro;
using TMPro;
using UnityEngine;

public class AyahPreviewItemUI : MonoBehaviour
{
    [SerializeField] private TMP_Text ayahText;

    public void Setup(int ayahNumber, string ayahDisplayText)
    {
        if (ayahText == null)
            return;

        var shapedAyah = new FastStringBuilder(RTLSupport.DefaultBufferSize);
        RTLSupport.FixRTL(ayahDisplayText, shapedAyah, false, false, true);

        string displayNumber = ToArabicDigits(ayahNumber);

        ayahText.isRightToLeftText = false;
        ayahText.text = $"\uFD3E{displayNumber}\uFD3F {shapedAyah.ToString()}";
    }

    private static string ToArabicDigits(int number)
    {
        const string arabicDigits = "٠١٢٣٤٥٦٧٨٩";
        char[] digits = number.ToString(CultureInfo.InvariantCulture).ToCharArray();

        for (int i = 0; i < digits.Length; i++)
        {
            if (digits[i] >= '0' && digits[i] <= '9')
                digits[i] = arabicDigits[digits[i] - '0'];
        }

        return new string(digits);
    }
}