using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static DatabaseManager;
using TMPro;
public class KhatmahStartPointPickerUI : MonoBehaviour
{
    [Header("Surah Search")]
    [SerializeField] private TMP_InputField surahSearchInput;
    [SerializeField] private RTLTMPro.RTLTextMeshPro arabicSearchPreviewText;
    [Header("Popup")]
    [SerializeField] private GameObject popupRoot;

    [Header("Surah List")]
    [SerializeField] private Transform surahListContent;
    [SerializeField] private GameObject surahItemPrefab;

    [Header("Buttons")]
    [SerializeField] private Button cancelButton;
    [SerializeField] private Button confirmButton;

    [Header("Status")]
    [SerializeField] private GameObject statusTextObject;
    [SerializeField] private RTLTMPro.RTLTextMeshPro statusText;

    private readonly List<KhatmahSurahRowUI> generatedRows =
        new List<KhatmahSurahRowUI>();

    private KhatmahCardUI targetCard;

    private KhatmahSurahRowUI selectedSurahRow;

    private int selectedSurahNumber = -1;
    private string selectedSurahName = "";
    private int selectedAyahNumber = -1;


    private void Start()
    {
        if (surahSearchInput != null)
            surahSearchInput.onValueChanged.AddListener(SearchSurahs);

        if (cancelButton != null)
        {
            cancelButton.onClick.AddListener(
                Close
            );
        }

        if (confirmButton != null)
        {
            confirmButton.onClick.AddListener(
                ConfirmSelection
            );

            confirmButton.interactable = false;
        }

        StartCoroutine(
            WaitForDatabaseAndGenerate()
        );
    }


    public void SelectSurahRow(
        KhatmahSurahRowUI row)
    {
        if (row == null)
            return;

        // ·Ê ÷€ÿ‰« ⁄·Ï ”Ê—… „Œ ·›…
        if (selectedSurahRow != null &&
            selectedSurahRow != row)
        {
            // ‰‘Ì· «· ÕœÌœ „‰ «·”Ê—… «·ﬁœÌ„…
            selectedSurahRow.SetSelected(
                false
            );

            // ‰ﬁ›· Dropdown «·ﬁœÌ„
            selectedSurahRow.CloseDropdown();

            // ‰‘Ì· «Œ Ì«— «·¬Ì… «·ﬁœÌ„…
            selectedSurahRow.RefreshSelectedAyah(
                -1
            );

            selectedAyahNumber = -1;

            // „« ‰”„Õ »«· √ﬂÌœ
            // ≈·« »⁄œ «Œ Ì«— ¬Ì… ÃœÌœ…
            if (confirmButton != null)
            {
                confirmButton.interactable =
                    false;
            }
        }

        selectedSurahRow = row;

        selectedSurahNumber =
            row.SurahNumber;

        selectedSurahName =
            row.SurahName;

        // ‰ŸÂ— ⁄·«„… «Œ Ì«— «·”Ê—…
        row.SetSelected(
            true
        );

        // ‰› Õ ¬Ì«  Â–Â «·”Ê—…
        row.OpenDropdown();
    }


    public void OpenForCard(
        KhatmahCardUI card)
    {
        targetCard = card;

        selectedSurahNumber = card.StartSurahNumber;
        selectedSurahName = card.StartSurahName;
        selectedAyahNumber = card.StartAyahNumber;

        if (confirmButton != null)
        {
            confirmButton.interactable =
                false;
        }

        ClearSelections();
        RestoreSavedSelection();

        if (popupRoot != null)
        {
            popupRoot.SetActive(
                true
            );

            popupRoot.transform.SetAsLastSibling();
        }

        ResetSurahSearch();
    }


    private IEnumerator WaitForDatabaseAndGenerate()
    {
        DatabaseManager databaseManager =
            FindFirstObjectByType<DatabaseManager>();

        if (databaseManager == null)
        {
            ShowStatus(
                " ⁄–—  Õ„Ì· «·”Ê—"
            );

            yield break;
        }

        ShowStatus(
            "Ã«—Ì  Õ„Ì· «·”Ê—..."
        );

        while (!databaseManager.IsReady)
        {
            yield return null;
        }

        GenerateSurahList(
            databaseManager
        );
        SearchSurahs(surahSearchInput != null ? surahSearchInput.text : "");

        HideStatus();
    }


    private void GenerateSurahList(
        DatabaseManager databaseManager)
    {
        if (surahListContent == null ||
            surahItemPrefab == null)
        {
            Debug.LogWarning(
                "[Khatmah] Missing Surah List references."
            );

            return;
        }

        foreach (Transform child
                 in surahListContent)
        {
            Destroy(
                child.gameObject
            );
        }

        generatedRows.Clear();

        var surahs =
            databaseManager.GetAllSurahs();

        foreach (QuranSurahRecord surah
                 in surahs)
        {
            GameObject itemObject =
                Instantiate(
                    surahItemPrefab,
                    surahListContent
                );

            KhatmahSurahRowUI row =
                itemObject.GetComponent<
                    KhatmahSurahRowUI
                >();

            if (row == null)
                continue;

            row.Setup(
                surah.surahNumber,
                surah.surahNameArabic,
                this
            );

            // «·›« Õ… €Ì— ﬁ«»·… ··«Œ Ì«—
            if (surah.surahNumber == 1)
            {
                row.SetDisabled(
                    true
                );
            }

            generatedRows.Add(
                row
            );
        }

        Debug.Log(
            "[Khatmah] Generated Surahs = " +
            generatedRows.Count
        );
    }


    public void SelectAyah(
        KhatmahSurahRowUI row,
        int ayahNumber)
    {
        if (row == null)
            return;

        selectedSurahRow = row;

        selectedSurahNumber =
            row.SurahNumber;

        selectedSurahName =
            row.SurahName;

        selectedAyahNumber =
            ayahNumber;

        foreach (KhatmahSurahRowUI item
                 in generatedRows)
        {
            if (item != null && item != row)
                item.RefreshSelectedAyah(-1);
        }

        if (confirmButton != null)
        {
            confirmButton.interactable =
                true;
        }
    }
    public void InvalidateAyahSelection(KhatmahSurahRowUI row)
    {
        if (row != selectedSurahRow)
            return;

        selectedAyahNumber = -1;

        if (confirmButton != null)
            confirmButton.interactable = false;
    }

    private void ConfirmSelection()
    {
        if (targetCard == null)
            return;

        if (selectedSurahNumber <= 1 || selectedSurahRow == null ||
            !selectedSurahRow.IsAyahInRange(selectedAyahNumber))
        {
            return;
        }

        targetCard.SetStartPoint(
            selectedSurahNumber,
            selectedSurahName,
            selectedAyahNumber
        );

        Close();
    }


    public void Close()
    {
        ResetSurahSearch();
        // ‰„”Õ √Ì  €ÌÌ—«  „ƒﬁ … ›Ì «·»Ê» √»
        ClearSelections();

        selectedSurahNumber = -1;
        selectedSurahName = "";
        selectedAyahNumber = -1;

        targetCard = null;

        if (popupRoot != null)
        {
            popupRoot.SetActive(false);
        }
    }


    private void ClearSelections()
    {
        foreach (KhatmahSurahRowUI row in generatedRows)
        {
            if (row == null)
                continue;

            row.ResetTemporarySelection();
        }

        selectedSurahRow = null;
    }

    private void ShowStatus(
        string message)
    {
        if (statusTextObject != null)
        {
            statusTextObject.SetActive(
                true
            );
        }

        if (statusText != null)
        {
            statusText.text =
                message;
        }
    }


    private void HideStatus()
    {
        if (statusTextObject != null)
        {
            statusTextObject.SetActive(
                false
            );
        }
    }

    private void RestoreSavedSelection()
    {
        selectedSurahRow = null;

        foreach (KhatmahSurahRowUI row in generatedRows)
        {
            if (row == null)
                continue;

            if (row.SurahNumber == selectedSurahNumber)
            {
                selectedSurahRow = row;

                row.SetSelected(true);
                row.OpenDropdown();
                row.RefreshSelectedAyah(selectedAyahNumber);

                break;
            }
        }

        if (confirmButton != null)
        {
            confirmButton.interactable =
                selectedSurahNumber > 1 &&
                selectedAyahNumber > 0;
        }
    }
    private void SearchSurahs(string searchText)
    {
        if (arabicSearchPreviewText != null)
            arabicSearchPreviewText.text = searchText ?? "";

        string normalizedSearch = PrayerTextNormalizer.Clean(searchText ?? "");

        foreach (KhatmahSurahRowUI row in generatedRows)
        {
            if (row == null)
                continue;

            string normalizedName = PrayerTextNormalizer.Clean(row.SurahName);
            bool matches = string.IsNullOrEmpty(normalizedSearch) ||
                           normalizedName.Contains(normalizedSearch);

            row.gameObject.SetActive(matches);
        }
    }

    private void ResetSurahSearch()
    {
        if (surahSearchInput != null)
        {
            surahSearchInput.DeactivateInputField();
            surahSearchInput.SetTextWithoutNotify("");
            surahSearchInput.ForceLabelUpdate();
        }

        SearchSurahs("");
    }

    private void OnDestroy()
    {
        if (surahSearchInput != null)
            surahSearchInput.onValueChanged.RemoveListener(SearchSurahs);
    }

}
