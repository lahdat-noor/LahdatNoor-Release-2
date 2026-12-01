using UnityEngine;
using RTLTMPro;

public class TasleemCardUI : MonoBehaviour
{
    [Header("Tasleem Info")]
    [SerializeField] private RTLTextMeshPro tasleemTitleText;

    [Header("Rakahs")]
    [SerializeField] private Transform rakahsContainer;
    [SerializeField] private GameObject rakahCardPrefab;

    [Header("Reading Card")]
    [SerializeField] private GameObject surahReadingCardPrefab;

    [Header("Navigation")]
    [SerializeField] private SurahPickerUI surahPickerUI;

    public int TasleemNumber { get; private set; }
    public string Section { get; private set; }

    // Normal Taraweeh / Qiyam Tasleem.
    public void Setup(
    int tasleemNumber,
    SurahPickerUI pickerUI)
    {
        surahPickerUI = pickerUI;

        TasleemNumber = tasleemNumber;
        Section = "main";

        UpdateTitle(tasleemNumber);

        BuildRakahs(
            2,
            ""
        );
    }

    // Shaf or Witr.
    public void SetupSpecialPrayer(
     string title,
     int rakahCount,
     SurahPickerUI pickerUI)
    {
        surahPickerUI = pickerUI;

        TasleemNumber = 0;

        if (title == "«·‘›⁄")
            Section = "shaf";
        else if (title == "«·Ê —")
            Section = "witr";
        else
            Section = "main";

        if (tasleemTitleText != null)
            tasleemTitleText.text = title;

        BuildRakahs(
            rakahCount,
            title
        );
    }
    private void BuildRakahs(
        int rakahCount,
        string specialPrayer)
    {
        if (rakahsContainer == null ||
            rakahCardPrefab == null)
        {
            Debug.LogWarning(
                "TasleemCardUI: Missing Rakah references."
            );

            return;
        }






        // Clear old generated rakahs.
        foreach (Transform child in rakahsContainer)
        {
            Destroy(child.gameObject);
        }

        for (int i = 1; i <= rakahCount; i++)
        {
            GameObject rakahObject =
                Instantiate(
                    rakahCardPrefab,
                    rakahsContainer
                );

            RakahCardUI rakahCardUI =
                rakahObject.GetComponent<RakahCardUI>();

            if (rakahCardUI == null)
                continue;

            rakahCardUI.SetSurahPickerUI(
                surahPickerUI
            );

            // All these rakahs allow reading after Al-Fatihah.
            rakahCardUI.Setup(
                i,
                true
            );

            // Default Sunnah readings for Shaf.
            if (specialPrayer == "«·‘›⁄")
            {
                if (i == 1)
                {
                    AddDefaultReading(
                        rakahCardUI,
                        87,
                        "«·√⁄·Ï",
                        19
                    );
                }
                else if (i == 2)
                {
                    AddDefaultReading(
                        rakahCardUI,
                        109,
                        "«·ﬂ«›—Ê‰",
                        6
                    );
                }
            }

            // Default reading for Witr.
            else if (specialPrayer == "«·Ê —")
            {
                if (i == 1)
                {
                    AddDefaultReading(
                        rakahCardUI,
                        112,
                        "«·≈Œ·«’",
                        4
                    );
                }
            }
        }
    }

    //⁄ÿÌ‰« «·—ﬂ⁄«  «·„ÊÃÊœ… œ«Œ· «·ﬂ— :

    public RakahCardUI[] GetRakahCards()
    {
        if (rakahsContainer == null)
            return new RakahCardUI[0];

        return rakahsContainer
            .GetComponentsInChildren<RakahCardUI>(
                true
            );
    }
    private void AddDefaultReading(
        RakahCardUI rakahCardUI,
        int surahNumber,
        string surahName,
        int endAyah)
    {
        if (surahReadingCardPrefab == null ||
            rakahCardUI == null ||
            rakahCardUI.ReadingsContainer == null)
        {
            Debug.LogWarning(
                "TasleemCardUI: Cannot add default reading."
            );

            return;
        }

        GameObject readingObject =
            Instantiate(
                surahReadingCardPrefab,
                rakahCardUI.ReadingsContainer
            );

        SurahReadingCardUI readingCard =
            readingObject.GetComponent<SurahReadingCardUI>();

        if (readingCard != null)
        {
            readingCard.SetSurahPickerUI(
                surahPickerUI
            );

            readingCard.Setup(
                surahNumber,
                surahName,
                1,
                endAyah,
                true
            );
        }

        // A reading now exists, so hide
        // "·„   „ ≈÷«›… ”Ê—…".
        if (rakahCardUI.NoReadingText != null)
        {
            rakahCardUI.NoReadingText.SetActive(false);
        }
    }

    private void UpdateTitle(
        int tasleemNumber)
    {
        if (tasleemTitleText == null)
            return;

        tasleemTitleText.text =
            "«· ”·Ì„… " +
            GetArabicOrdinal(tasleemNumber);
    }

    private string GetArabicOrdinal(
        int number)
    {
        switch (number)
        {
            case 1:
                return "«·√Ê·Ï";

            case 2:
                return "«·À«‰Ì…";

            case 3:
                return "«·À«·À…";

            case 4:
                return "«·—«»⁄…";

            case 5:
                return "«·Œ«„”…";

            default:
                return number.ToString();
        }
    }
}