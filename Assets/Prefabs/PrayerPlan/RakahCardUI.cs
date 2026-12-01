using UnityEngine;
using UnityEngine.UI;
using RTLTMPro;

public class RakahCardUI : MonoBehaviour
{
    [Header("Rakah Info")]
    [SerializeField] private RTLTextMeshPro rakahTitleText;

    [Header("Reading Area")]
    [SerializeField] private GameObject additionalReadingTitle;
    [SerializeField] private Transform readingsContainer;
    [SerializeField] private GameObject noReadingText;
    [SerializeField] private Button addSurahButton;

    [Header("Navigation")]
    [SerializeField] private SurahPickerUI surahPickerUI;

    public Transform ReadingsContainer => readingsContainer;
    public GameObject NoReadingText => noReadingText;
    public int RakahNumber { get; private set; }
public bool AllowsAdditionalReading { get; private set; }

    private bool isReadOnly = false;
    /// <summary>
    /// Sets the rakah number and controls whether
    /// this rakah allows additional reading after Al-Fatihah.
    /// </summary>
    public void Setup(
      int rakahNumber,
      bool allowAdditionalReading)
    {
        RakahNumber = rakahNumber;
        AllowsAdditionalReading =
            allowAdditionalReading;

        if (rakahTitleText != null)
        {
            rakahTitleText.text =
                "«·—ﬂ⁄… " +
                GetArabicOrdinal(rakahNumber);
        }
        // Show or hide the additional reading area.
        if (additionalReadingTitle != null)
            additionalReadingTitle.SetActive(
                allowAdditionalReading
            );

        if (readingsContainer != null)
            readingsContainer.gameObject.SetActive(
                allowAdditionalReading
            );

        if (addSurahButton != null)
        {
            addSurahButton.gameObject.SetActive(
     allowAdditionalReading &&
     !isReadOnly
 );

            addSurahButton.onClick.RemoveAllListeners();

            if (allowAdditionalReading)
            {
                addSurahButton.onClick.AddListener(() =>
                {
                    if (surahPickerUI != null)
                    {
                        surahPickerUI.OpenForAddToRakah(
     this,
     readingsContainer,
     noReadingText
 );
                    }
                });
            }
        }
    }

    public SurahReadingCardUI[] GetReadingCards()
    {
        if (readingsContainer == null)
            return new SurahReadingCardUI[0];

        return readingsContainer
      .GetComponentsInChildren<SurahReadingCardUI>(false);
    }

    /// <summary>
    /// Sets the SurahPickerUI reference at runtime.
    /// </summary>
    public void SetSurahPickerUI(
        SurahPickerUI pickerUI)
    {
        surahPickerUI = pickerUI;
    }

    /// <summary>
    /// Converts the rakah number
    /// to the Arabic ordinal used in the UI.
    /// </summary>
    private string GetArabicOrdinal(int rakahNumber)
    {
        switch (rakahNumber)
        {
            case 1:
                return "«·√Ê·Ï";

            case 2:
                return "«·À«‰Ì…";

            case 3:
                return "«·À«·À…";

            case 4:
                return "«·—«»⁄…";

            default:
                return rakahNumber.ToString();
        }
    }


    public void SetReadOnly(bool readOnly)
    {
        isReadOnly = readOnly;

        if (addSurahButton != null)
        {
            addSurahButton.gameObject.SetActive(
                AllowsAdditionalReading &&
                !isReadOnly
            );
        }
    }
}