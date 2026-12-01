using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class KhatmahAyahOptionUI : MonoBehaviour
{
    [Header("Ayah")]
    [SerializeField] private TMP_Text ayahNumberText;

    [Header("Selection")]
    [SerializeField] private Image selectedIcon;

    [Header("Button")]
    [SerializeField] private Button button;

    public int AyahNumber { get; private set; }

    private KhatmahSurahRowUI owner;


    public void Setup(
        int ayahNumber,
        KhatmahSurahRowUI ownerRow)
    {
        AyahNumber = ayahNumber;
        owner = ownerRow;

        if (ayahNumberText != null)
        {
            ayahNumberText.text =
                ToArabicDigits(ayahNumber);
        }

        SetSelected(false);

        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(
                OnPressed
            );
        }
    }


    private void OnPressed()
    {
        if (owner == null)
            return;

        owner.SelectAyah(
            AyahNumber
        );
    }


    public void SetSelected(
        bool selected)
    {
        if (selectedIcon != null)
        {
            selectedIcon.gameObject.SetActive(
                selected
            );
        }
    }


    private string ToArabicDigits(
        int number)
    {
        string value =
            number.ToString();

        return value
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
}