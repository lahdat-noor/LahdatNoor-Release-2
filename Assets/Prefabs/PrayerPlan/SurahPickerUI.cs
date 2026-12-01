using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using static DatabaseManager;
using UnityEngine.UI;
public class SurahPickerUI : MonoBehaviour
{
    [Header("Duplicate Surah Warning")]
    [SerializeField] private GameObject duplicateSurahWarningPopup;
    [Header("Surah List")]
    [SerializeField] private Transform surahListContent;
    [SerializeField] private GameObject surahItemPrefab;
    [Header("Surah Search")]
    [SerializeField] private TMP_InputField surahSearchInput;
    [SerializeField] private RTLTMPro.RTLTextMeshPro arabicSearchPreviewText;
    [Header("Surah Status")]
    [SerializeField] private GameObject surahStatusTextObject;
    [SerializeField] private RTLTMPro.RTLTextMeshPro surahStatusText;
    [SerializeField] private UnityEngine.UI.Button confirmButton;
    [Header("Navigation")]
    [SerializeField] private GameObject surahPickerPanel;
    [SerializeField] private GameObject ayahRangePickerPanel;
    [SerializeField] private AyahRangePickerUI ayahRangePickerUI;
    [Header("Cancel Navigation")]
    [SerializeField] private GameObject prayerPlanScrollView;
    [SerializeField] private GameObject deleteReadingButton;
    [SerializeField] private GameObject deleteReadingConfirmPopup;
    [Header("Delete Confirmation")]
    [SerializeField] private RTLTMPro.RTLTextMeshPro deleteConfirmText;

    [Header("Delete Button Positions")]
    [SerializeField] private Transform deleteWholePlanButtonSlot;
    [SerializeField] private Transform deleteReadingButtonSlot;

    [Header("Prayer Plan Changes")]
    [SerializeField] private PrayerPlanUI prayerPlanUI;
    private bool deleteWholePlanMode = false;


    private int originalSurahNumber = -1;
    private string originalSurahName = "";
    private readonly List<SurahItemUI> generatedSurahItems =
    new List<SurahItemUI>();
    private SurahReadingCardUI editingReadingCard;
    private void Start()
    {
        StartCoroutine(WaitForDatabaseAndGenerate());
        if (confirmButton != null)
            confirmButton.interactable = false;
    }

    /// <summary>
    /// Waits until the Quran database is ready,
    /// then generates the Surah list.
    /// </summary>
    //



    /// <summary>
    /// Opens the delete confirmation popup.
    /// </summary>
    public void OpenDeleteReadingConfirmation()
    {
        if (prayerPlanUI != null &&
            !prayerPlanUI.CanRemoveReading(editingReadingCard))
        {
            Debug.Log(
                "[PrayerPlan] Action blocked: Read Only."
            );

            return;
        }

        deleteWholePlanMode = false;

        if (editingReadingCard == null)
            return;

        SurahReadingCardUI reading = editingReadingCard;

        bool isPartOfChain = !string.IsNullOrWhiteSpace(reading.ChainId) &&
                             reading.ChainOrder.HasValue;
        if (!isPartOfChain)
        {
            if (deleteReadingConfirmPopup == null)
                return;

            if (deleteConfirmText != null)
                deleteConfirmText.text = "هل تريد حذف هذه القراءة؟";

            SetConfirmationLabel("RemoveMosqueConfirmBox/RemoveMosqueTitle", "حذف قراءة");
            SetConfirmationLabel("RemoveMosqueConfirmBox/ConfirmRemoveButton/Text", "تأكيد الحذف");
            SetConfirmationLabel("RemoveMosqueConfirmBox/CancelRemoveButton/Text", "إلغاء");
            deleteReadingConfirmPopup.transform.SetAsLastSibling();
            deleteReadingConfirmPopup.SetActive(true);
            return;
        }

        if (prayerPlanUI != null)
        {
            prayerPlanUI.ShowDeleteContinuousReadingPopup(
                reading,
                () => reading != null && editingReadingCard == reading,
                () => prayerPlanUI.RequestContinuousDelete(reading, false, () => DeleteSingleReading(reading)),
                () => prayerPlanUI.RequestContinuousDelete(reading, true, () => DeleteWholeReadingChainLocally(reading))
            );
        }
    }


    /// <summary>
    /// Opens Edit mode for one specific reading card.
    /// </summary>
    /// public void OpenReadingCardForEdit(...)

    public void OpenReadingCardForEdit(SurahReadingCardUI card)
    {
        if (prayerPlanUI != null &&
    prayerPlanUI.IsReadOnly)
        {
            Debug.Log("[PrayerPlan] Action blocked: Read Only.");
            return;
        }
        if (card == null)
            return;
        editingReadingCard = card;

        if (ayahRangePickerUI != null)
        {
            var targetRakah = card.GetComponentInParent<RakahCardUI>();
            if (targetRakah != null)
            {
                ayahRangePickerUI.SetTargetRakah(
                    targetRakah,
                    targetRakah.ReadingsContainer,
                    targetRakah.NoReadingText
                );
            }

            ayahRangePickerUI.SetEditingReadingCard(card);
            ayahRangePickerUI.SetEditMode();
        }

        OpenForEdit(
            card.SurahNumber,
            card.SurahName
        );
    }
    private void DeleteWholePlanReadings()
    {
        if (prayerPlanUI == null || !prayerPlanUI.CanRemoveWholePlan())
            return;

        deleteWholePlanMode = false;
        if (deleteReadingConfirmPopup != null)
            deleteReadingConfirmPopup.SetActive(false);

        prayerPlanUI.ClearOpenPrayerReadingCards();
        prayerPlanUI.MarkPlanAsChanged();
        prayerPlanUI.DeleteWholePlanAndSave();
    }

    public void ConfirmDeleteReading()
    {

        if (prayerPlanUI != null &&
        prayerPlanUI.IsReadOnly)
        {
            Debug.Log("[PrayerPlan] Delete blocked: Read Only.");
            return;
        }

        if (deleteWholePlanMode)
        {
            DeleteWholePlanReadings();
            return;
        }
        if (editingReadingCard != null)
        {
            // Update the "No Reading" state BEFORE destroying the current card.
            if (ayahRangePickerUI != null)
            {
                ayahRangePickerUI.UpdateNoReadingTextAfterDelete(
                    editingReadingCard
                );
            }

            Destroy(editingReadingCard.gameObject);
            editingReadingCard = null;


            if (prayerPlanUI != null)
                prayerPlanUI.MarkPlanAsChanged();
           
        }

        if (deleteReadingConfirmPopup != null)
            deleteReadingConfirmPopup.SetActive(false);

        if (deleteReadingButton != null)
            deleteReadingButton.SetActive(false);

        if (surahPickerPanel != null)
            surahPickerPanel.SetActive(false);

        if (ayahRangePickerPanel != null)
            ayahRangePickerPanel.SetActive(false);

        if (prayerPlanScrollView != null)
            prayerPlanScrollView.SetActive(true);
    }

    /// 
    /// <summary>
    /// Opens the Surah picker for editing the currently saved reading.
    /// The current Surah stays selected.
    /// </summary>
    public void OpenSavedReadingForEdit()

    {
        if (prayerPlanUI != null &&
    prayerPlanUI.IsReadOnly)
        {
            Debug.Log("[PrayerPlan] Action blocked: Read Only.");
            return;
        }
        if (ayahRangePickerUI == null)
        {
            Debug.LogWarning("AyahRangePickerUI reference is missing.");
            return;
        }

        int savedSurahNumber =
            ayahRangePickerUI.SavedReadingSurahNumber;

        string savedSurahName =
            ayahRangePickerUI.SavedReadingSurahName;

        if (savedSurahNumber <= 0 ||
            string.IsNullOrEmpty(savedSurahName))
        {
            Debug.LogWarning("No saved reading is available for editing.");
            return;
        }


        // Open Surah picker in Edit mode
        // and keep the current Surah selected.
        OpenForEdit(
            savedSurahNumber,
            savedSurahName

        );
        if (deleteReadingButton != null)
            deleteReadingButton.SetActive(true);
    }

    private void SetConfirmationLabel(string path, string value)
    {
        TMP_Text label = deleteReadingConfirmPopup.transform.Find(path)?.GetComponent<TMP_Text>();
        if (label is RTLTMPro.RTLTextMeshPro rtl)
            rtl.text = value;
        else if (label != null)
        {
            label.isRightToLeftText = false;
            label.text = ArabicSupport.Fix(value, false, true);
        }
    }

    public void OpenDeleteWholePlanConfirmation()
    {
        if (prayerPlanUI != null &&
    prayerPlanUI.IsReadOnly)
        {
            Debug.Log("[PrayerPlan] Action blocked: Read Only.");
            return;
        }



        if (deleteReadingConfirmPopup == null)
            return;

        deleteWholePlanMode = true;

        if (deleteConfirmText != null)
            deleteConfirmText.text = "هل تريد حذف جميع القراءات من هذه الصلاة؟";

        SetConfirmationLabel("RemoveMosqueConfirmBox/RemoveMosqueTitle", "حذف قراءات الصلاة");
        SetConfirmationLabel("RemoveMosqueConfirmBox/ConfirmRemoveButton/Text", "تأكيد الحذف");
        SetConfirmationLabel("RemoveMosqueConfirmBox/CancelRemoveButton/Text", "إلغاء");

        if (deleteReadingConfirmPopup != null)
        {
            deleteReadingConfirmPopup.transform.SetAsLastSibling();
            deleteReadingConfirmPopup.SetActive(true);
        }
    }
    /// <summary>
    /// Opens the Surah picker in Edit mode
    /// while keeping the currently saved Surah selected.
    /// </summary>
    public void OpenForEdit(int surahNumber, string surahName)
    {
        if (prayerPlanUI != null &&
      prayerPlanUI.IsReadOnly)
        {
            Debug.Log("[PrayerPlan] Action blocked: Read Only.");
            return;
        }

        // Reset Surah search when opening Edit mode.
        if (surahSearchInput != null)
            surahSearchInput.SetTextWithoutNotify("");

        if (arabicSearchPreviewText != null)
            arabicSearchPreviewText.text = "";

        SearchSurahs("");
        if (ayahRangePickerUI != null)
            ayahRangePickerUI.SetEditMode();

        originalSurahNumber = surahNumber;
        originalSurahName = surahName;

        selectedSurahNumber = surahNumber;
        selectedSurahName = surahName;

        // Find the matching generated Surah item and select it.
        foreach (SurahItemUI item in generatedSurahItems)
        {
            if (item == null)
                continue;

            bool isCurrentSurah =
                item.SurahNumber == surahNumber;

            item.SetSelected(isCurrentSurah);

            if (isCurrentSurah)
                selectedSurahItem = item;
        }

        if (confirmButton != null)
            confirmButton.interactable = true;

        if (prayerPlanScrollView != null)
            prayerPlanScrollView.SetActive(false);

        if (surahPickerPanel != null)
            surahPickerPanel.SetActive(true);
        if (deleteReadingButton != null)
        {
            deleteReadingButton.SetActive(editingReadingCard != null &&
                (prayerPlanUI == null || prayerPlanUI.CanRemoveReading(editingReadingCard)));

            TMP_Text label = deleteReadingButton.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                string text = prayerPlanUI != null && prayerPlanUI.OwnsLoadedKhatmahReading(editingReadingCard)
                    ? "حذف هذه القراءة" : "حذف السورة من الخطة";
                if (label is RTLTMPro.RTLTextMeshPro rtl)
                    rtl.text = text;
                else
                {
                    label.isRightToLeftText = false;
                    label.text = ArabicSupport.Fix(text, false, true);
                }
            }

            // Keep the shared Delete button above the picker panels
            // so it can receive clicks.
            deleteReadingButton.transform.SetAsLastSibling();
        }
    }
    private IEnumerator WaitForDatabaseAndGenerate()
    {
        DatabaseManager databaseManager =
            FindFirstObjectByType<DatabaseManager>();

        if (databaseManager == null)
        {
            Debug.LogWarning("DatabaseManager was not found in the scene.");
            yield break;
        }
        // Show loading state while waiting for quran.db.
        if (surahStatusTextObject != null)
            surahStatusTextObject.SetActive(true);

        if (surahStatusText != null)
            surahStatusText.text = "���� ����� �����...";
        // Wait until quran.db finishes loading.
        while (!databaseManager.IsReady)
        {
            yield return null;
        }

        GenerateSurahList();
        // Hide status text after the Surah list is loaded successfully.
        if (surahStatusTextObject != null)
            surahStatusTextObject.SetActive(false);
    }
    public void OpenForAddToRakah(
       RakahCardUI targetRakah,
       Transform targetReadingsContainer,
       GameObject targetNoReadingText)
    {
        if (prayerPlanUI != null &&
            prayerPlanUI.IsReadOnly)
        {
            Debug.Log("[PrayerPlan] Action blocked: Read Only.");
            return;
        }

        OpenForAdd();

        if (ayahRangePickerUI != null)
        {
            ayahRangePickerUI.SetTargetRakah(
                targetRakah,
                targetReadingsContainer,
                targetNoReadingText
            );
        }
    }
    private void GenerateSurahList()
    {
        if (surahListContent == null || surahItemPrefab == null)
        {
            Debug.LogWarning(
                "SurahPickerUI is missing the list content or item prefab reference."
            );

            return;
        }

        // Find the DatabaseManager that already exists in the scene.
        DatabaseManager databaseManager = FindFirstObjectByType<DatabaseManager>();

        if (databaseManager == null)
        {
            Debug.LogWarning("DatabaseManager was not found in the scene.");
            return;
        }

        // Get all Surahs directly from quran.db.
        var surahs = databaseManager.GetAllSurahs();

        foreach (QuranSurahRecord surah in surahs)
        {
            GameObject itemObject =
                Instantiate(surahItemPrefab, surahListContent);

            SurahItemUI itemUI =
                itemObject.GetComponent<SurahItemUI>();

            if (itemUI != null)
            {
                itemUI.Setup(
     surah.surahNumber,
     surah.surahNameArabic,
     this
 );
                if (surah.surahNumber == 1)
                {
                    itemUI.SetDisabled(true);
                }
                generatedSurahItems.Add(itemUI);
            }
        }

        Debug.Log("Generated Surah list count: " + surahs.Count);
    }


    private int selectedSurahNumber = -1;
    private string selectedSurahName = "";
    private SurahItemUI selectedSurahItem;
    private SurahItemUI pendingDuplicateSurah;
    public void ConfirmDuplicateSurah()
    {
        if (duplicateSurahWarningPopup != null)
            duplicateSurahWarningPopup.SetActive(false);

        if (pendingDuplicateSurah == null)
            return;

        selectedSurahNumber = pendingDuplicateSurah.SurahNumber;
        selectedSurahName = pendingDuplicateSurah.SurahName;
        pendingDuplicateSurah = null;
        ConfirmSelectedSurah();
    }
    public void CancelDuplicateSurah()
    {
        pendingDuplicateSurah = null;
        if (duplicateSurahWarningPopup != null)
            duplicateSurahWarningPopup.SetActive(false);
    }
    /// <summary>
    /// Selects one Surah item and updates the selection icon.
    /// </summary>
    public void SelectSurah(SurahItemUI item)
    {
        if (item == null)
            return;
        Debug.Log("SelectSurah RECEIVED: " + item.SurahName);
        int surahNumber = item.SurahNumber;

        // Check duplicate immediately when the Surah is selected.
        if (ayahRangePickerUI != null &&
        ayahRangePickerUI.IsSurahAlreadyAdded(
            surahNumber,
            editingReadingCard
        ))
        {
            pendingDuplicateSurah = item;

            if (duplicateSurahWarningPopup != null)
                duplicateSurahWarningPopup.SetActive(true);

            return;
        }

        // ���� ��� SelectSurah ������ ���� ���� ���...

        // Hide the check mark from the previously selected Surah.
        if (selectedSurahItem != null)
            selectedSurahItem.SetSelected(false);

        // Save the newly selected item.
        selectedSurahItem = item;

        // Show the check mark on the selected Surah.
        selectedSurahItem.SetSelected(true);

        // Save the selected Surah information.
        selectedSurahNumber = item.SurahNumber;
        selectedSurahName = item.SurahName;

        Debug.Log(
            "Selected Surah: " +
            selectedSurahNumber + " - " +
            selectedSurahName
        );
        if (confirmButton != null)
            confirmButton.interactable = true;
    }
    /// <summary>
    /// Opens the Ayah range picker for the currently selected Surah.
    /// </summary>
    public void ConfirmSelectedSurah()
    {
        if (selectedSurahNumber <= 0 || string.IsNullOrEmpty(selectedSurahName))
            return;

        if (ayahRangePickerUI != null)
        {
            ayahRangePickerUI.OpenForSurah(
                selectedSurahNumber,
                selectedSurahName
            );
        }

        if (surahPickerPanel != null)
            surahPickerPanel.SetActive(false);

        if (ayahRangePickerPanel != null)
            ayahRangePickerPanel.SetActive(true);
    }
    /// <summary>
    /// Cancels Surah selection and returns to the Prayer Plan
    /// without saving any new reading.
    /// </summary>
    public void CancelSurahSelection()
    {
        prayerPlanUI?.CancelFirstReadingDraft();
        // Close the Surah picker.
        if (surahPickerPanel != null)
            surahPickerPanel.SetActive(false);

        // Return to the main Prayer Plan view.
        if (prayerPlanScrollView != null)
            prayerPlanScrollView.SetActive(true);

        // Clear only the temporary Surah selection.
        if (selectedSurahItem != null)
            selectedSurahItem.SetSelected(false);

        selectedSurahItem = null;
        selectedSurahNumber = -1;
        selectedSurahName = "";

        if (confirmButton != null)
            confirmButton.interactable = false;

        if (deleteReadingButton != null)
            deleteReadingButton.SetActive(false);
        if (ayahRangePickerUI != null)
            ayahRangePickerUI.SetAddMode();

        ExitEditMode();
    }

    public void ExitEditMode()
    {
        editingReadingCard = null;

        if (deleteReadingButton != null)
            deleteReadingButton.SetActive(false);
    }
    /// <summary>
    /// Opens the Surah picker to add a new reading.
    /// No reading is saved until the full Add flow is confirmed.
    /// </summary>
    /// 
    /// <summary>
    /// Filters the Surah list by Arabic Surah name.
    /// </summary>
    /// <summary>
    /// Filters the Surah list by normalized Arabic Surah name.
    /// </summary>
    public void SearchSurahs(string searchText)
    {
        string normalizedSearch =
            PrayerTextNormalizer.Clean(searchText);

        foreach (SurahItemUI item in generatedSurahItems)
        {
            if (item == null)
                continue;

            string normalizedSurahName =
                PrayerTextNormalizer.Clean(item.SurahName);

            bool shouldShow =
                string.IsNullOrEmpty(normalizedSearch) ||
                normalizedSurahName.Contains(normalizedSearch);

            item.gameObject.SetActive(shouldShow);
        }
    }
    /// <summary>
    /// Opens Edit mode using the currently saved reading Surah.
    /// This will be called from the Edit button.
    /// </summary>
    public void OpenCurrentReadingForEdit()
    {
        if (originalSurahNumber <= 0 || string.IsNullOrEmpty(originalSurahName))
        {
            Debug.LogWarning("No saved Surah is available for editing.");
            return;
        }

        OpenForEdit(
            originalSurahNumber,
            originalSurahName
        );
    }
    public void OpenForAdd()
    {
        if (prayerPlanUI != null &&
      prayerPlanUI.IsReadOnly)
        {
            Debug.Log("[PrayerPlan] Action blocked: Read Only.");
            return;
        }


        SearchSurahs("");


        ExitEditMode();
        if (ayahRangePickerUI != null)
            ayahRangePickerUI.SetAddMode();
        if (surahSearchInput != null)
            surahSearchInput.SetTextWithoutNotify("");

        if (arabicSearchPreviewText != null)
            arabicSearchPreviewText.text = "";

        SearchSurahs("");

        originalSurahNumber = -1;
        originalSurahName = "";
        // Clear any temporary Surah selection from a previous attempt.
        if (selectedSurahItem != null)
            selectedSurahItem.SetSelected(false);

        selectedSurahItem = null;
        selectedSurahNumber = -1;
        selectedSurahName = "";

        // The Imam must select a Surah before continuing.
        if (confirmButton != null)
            confirmButton.interactable = false;

        // Hide the Prayer Plan main content.
        if (prayerPlanScrollView != null)
            prayerPlanScrollView.SetActive(false);

        // Open the Surah picker.
        if (surahPickerPanel != null)
            surahPickerPanel.SetActive(true);

        // Clear the visible search text after
        // the picker panel becomes active.
        if (surahSearchInput != null)
        {
            surahSearchInput.SetTextWithoutNotify("");

            if (surahSearchInput.textComponent != null)
                surahSearchInput.textComponent.text = "";

            surahSearchInput.ForceLabelUpdate();
        }
    }
    public void OpenContinuousReadingForRakah(
        RakahCardUI targetRakah,
        int surahNumber,
        string surahName,
        int startAyah,
        string chainId,
        int chainOrder,
        SurahReadingCardUI source = null,
        ImamScheduleDataManager.RecitationRecord savedSource = null)
    {
        if (ayahRangePickerUI == null ||
            targetRakah == null)
        {
            return;
        }

        if (surahPickerPanel != null)
            surahPickerPanel.SetActive(false);

        if (ayahRangePickerPanel != null)
            ayahRangePickerPanel.SetActive(true);

        ExitEditMode();
        pendingDuplicateSurah = null;
        selectedSurahNumber = surahNumber;
        selectedSurahName = surahName;
        selectedSurahItem = null;
        foreach (var item in generatedSurahItems)
        {
            if (item == null)
                continue;

            bool selected = item.SurahNumber == surahNumber;
            item.SetSelected(selected);
            if (selected)
                selectedSurahItem = item;
        }

        if (confirmButton != null)
            confirmButton.interactable = true;
        ayahRangePickerUI.OpenForContinuousReading(
            targetRakah,
            surahNumber,
            surahName,
            startAyah,
            chainId,
            chainOrder,
            source,
            savedSource
        );
    }

    public void OpenChainEditForReading(SurahReadingCardUI card, bool clearEndAyah = false)
    {
        if (card == null || ayahRangePickerUI == null ||
            (prayerPlanUI != null && prayerPlanUI.IsReadOnly))
        {
            return;
        }

        OpenReadingCardForEdit(card);
        ConfirmSelectedSurah();
        if (clearEndAyah)
            ayahRangePickerUI.ClearEndAyahForChainEdit();
    }


    private void DeleteSingleReading(
       SurahReadingCardUI reading)
    {
        if (reading == null)
            return;

        if (ayahRangePickerUI != null)
        {
            ayahRangePickerUI
                .UpdateNoReadingTextAfterDelete(
                    reading
                );
        }

        Destroy(reading.gameObject);

        if (editingReadingCard == reading)
            editingReadingCard = null;

        if (prayerPlanUI != null)
        {
            prayerPlanUI.MarkReadingDeletionPending();
        }

        CloseReadingEditAfterDelete();
    }
    private void DeleteWholeReadingChainLocally(
    SurahReadingCardUI reading)
    {
        if (reading == null ||
            prayerPlanUI == null)
        {
            return;
        }

        SurahReadingCardUI[] readingsToDelete =
            prayerPlanUI
                .GetCurrentPrayerReadingsInSameChain(
                    reading
                );

        foreach (SurahReadingCardUI item
                 in readingsToDelete)
        {
            if (item == null)
                continue;

            if (ayahRangePickerUI != null)
            {
                ayahRangePickerUI
                    .UpdateNoReadingTextAfterDelete(
                        item
                    );
            }

            item.gameObject.SetActive(false);
            item.transform.SetParent(null, false);
            Destroy(item.gameObject);
        }

        editingReadingCard = null;

        prayerPlanUI.MarkReadingDeletionPending();

        CloseReadingEditAfterDelete();
    }

    private void CloseReadingEditAfterDelete()
    {
        if (deleteReadingConfirmPopup != null)
            deleteReadingConfirmPopup.SetActive(false);

        if (deleteReadingButton != null)
            deleteReadingButton.SetActive(false);

        if (surahPickerPanel != null)
            surahPickerPanel.SetActive(false);

        if (ayahRangePickerPanel != null)
            ayahRangePickerPanel.SetActive(false);

        if (prayerPlanScrollView != null)
            prayerPlanScrollView.SetActive(true);

        if (ayahRangePickerUI != null)
            ayahRangePickerUI.SetAddMode();

        ExitEditMode();
    }

    public void OpenStayInSameRakah(
    RakahCardUI targetRakah,
    int previousSurahNumber,
    int suggestedStartAyah,
    SurahReadingCardUI source)
    {
        if (targetRakah == null)
            return;

        OpenForAddToRakah(
            targetRakah,
            targetRakah.ReadingsContainer,
            targetRakah.NoReadingText
        );

        if (ayahRangePickerUI != null)
        {
            ayahRangePickerUI.SetStayReadingSuggestion(
                previousSurahNumber,
                suggestedStartAyah,
                source
            );
        }
    }


    /// <summary>
    /// Closes the delete confirmation popup without deleting anything.
    /// Used for both: single reading delete and whole plan delete.
    /// </summary>
    public void CancelDeleteReading()
    {
        // ��� ����� �� ������� ���� ������� ���� ����� ����ɡ
        // ����� ����� ����� ��������� ���� ����� ������ �� ���� ����� ������.
        deleteWholePlanMode = false;

        if (deleteReadingConfirmPopup != null)
            deleteReadingConfirmPopup.SetActive(false);

        // �� ����� editingReadingCard ��� ����� ���� ��������:
        // �������� ���� ���� ���� ������� ���� ��� ����.
    }
}
