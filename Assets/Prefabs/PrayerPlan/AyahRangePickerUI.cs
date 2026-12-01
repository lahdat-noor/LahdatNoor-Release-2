using UnityEngine;
using RTLTMPro;
using System.Collections.Generic;
using TMPro;


public class AyahRangePickerUI : MonoBehaviour
{
    [SerializeField] private UnityEngine.UI.ScrollRect ayahPreviewScrollRect;
    [Header("Ayah Preview")]
    [SerializeField] private GameObject ayahStatusTextObject;
    [SerializeField] private RTLTMPro.RTLTextMeshPro ayahStatusText;
    [Header("Ayah List")]
    [SerializeField] private Transform ayahListContent;
    [SerializeField] private GameObject ayahPreviewItemPrefab;

    [Header("Selected Surah")]
    [SerializeField] private RTLTextMeshPro selectedSurahText;
    [Header("Ayah Range Inputs")]
    [SerializeField] private TMP_InputField startAyahInput;
    [SerializeField] private RTLTMPro.RTLTextMeshPro startAyahErrorText;
    [SerializeField] private TMP_InputField endAyahInput;
    [SerializeField] private RTLTMPro.RTLTextMeshPro endAyahErrorText;
    [SerializeField] private UnityEngine.UI.Toggle fullSurahToggle;
    [SerializeField] private RTLTMPro.RTLTextMeshPro fullSurahText;
    [SerializeField] private RectTransform fullSurahHandle;
    [Header("Navigation")]
    [SerializeField] private GameObject prayerPlanScrollView;
    [SerializeField] private GameObject surahPickerPanel;
    [SerializeField] private UnityEngine.UI.Button confirmButton;
    [SerializeField] private RTLTMPro.RTLTextMeshPro confirmButtonText;

    [Header("Reading Cards")]
    [SerializeField] private Transform readingsContainer;
    [SerializeField] private GameObject surahReadingCardPrefab;
    [SerializeField] private GameObject noReadingText;
    [SerializeField] private SurahPickerUI surahPickerUI;
    [Header("Prayer Plan Changes")]
    [SerializeField] private PrayerPlanUI prayerPlanUI;


    private List<DatabaseManager.QuranAyahRecord> currentPreviewAyahs =
    new List<DatabaseManager.QuranAyahRecord>();

    private int nextPreviewAyahIndex = 0;
    private bool isLoadingPreviewBatch = false;
    private int selectedSurahNumber;
    private int readingDraftRevision;
    private string selectedSurahName;
    private int selectedSurahAyahCount = 0;
    private int validStartAyah = 1;
    private int validEndAyah = -1;
    private int savedManualStartAyah = 1;
    private int savedManualEndAyah = -1;
    // Saved reading data used later for Edit mode.
    private int savedReadingSurahNumber = -1;
    private string savedReadingSurahName = "";
    private int savedReadingStartAyah = -1;
    private int savedReadingEndAyah = -1;
    private bool savedReadingIsFullSurah = false;
    private SurahReadingCardUI editingReadingCard = null;
    private RakahCardUI targetRakahCard;


    private string pendingContinuousChainId = null;
    private SurahReadingCardUI pendingLocalChainSource;
    private SurahReadingCardUI sameRakahSource;
    private ImamScheduleDataManager.RecitationRecord pendingSavedChainSource;
    private bool savedSourcePermissionChecked;
    private int? pendingContinuousChainOrder = null;

    private int expectedContinuousSurahNumber = -1;
    private int expectedContinuousStartAyah = -1;

    private bool addingInCurrentRakah;
    private int staySuggestedSurahNumber = -1;
    private int staySuggestedStartAyah = -1;
    public int SavedReadingSurahNumber => savedReadingSurahNumber;
    public string SavedReadingSurahName => savedReadingSurahName;
    public int SavedReadingStartAyah => savedReadingStartAyah;
    public int SavedReadingEndAyah => savedReadingEndAyah;
    public bool SavedReadingIsFullSurah => savedReadingIsFullSurah;

    private int previewBatchSize = 20;
    private int currentlyDisplayedAyahs = 0;



    /// <summary>
    /// Opens the Ayah picker for the selected Surah.
    /// </summary>

    public void OpenForSurah(
    int surahNumber,
    string surahName)
    {
        selectedSurahNumber = surahNumber;
        selectedSurahName = surahName;

        if (selectedSurahText != null)
            selectedSurahText.text =
                "سورة " + selectedSurahName;

        DatabaseManager databaseManager =
            FindFirstObjectByType<DatabaseManager>();

        selectedSurahAyahCount = databaseManager != null
            ? databaseManager.GetAyahCount(selectedSurahNumber)
            : 0;

        // -------------------------
        // Edit existing reading
        // -------------------------
        bool editingSameSurah =
            currentMode == AyahPickerMode.Edit &&
            editingReadingCard != null &&
            selectedSurahNumber ==
            editingReadingCard.SurahNumber;

        if (editingSameSurah)
        {
            validStartAyah =
                editingReadingCard.StartAyah;

            validEndAyah =
                editingReadingCard.EndAyah;

            if (startAyahInput != null)
            {
                startAyahInput.SetTextWithoutNotify(
                    ToArabicDigits(validStartAyah)
                );

                startAyahInput.interactable = true;
            }

            if (endAyahInput != null)
            {
                endAyahInput.SetTextWithoutNotify(
                    ToArabicDigits(validEndAyah)
                );

                endAyahInput.interactable = true;
            }

            InitializeFullSurahToggle(
                validStartAyah == 1 && validEndAyah == selectedSurahAyahCount
            );

            UpdateAyahPreview();
            UpdateConfirmButtonState();

            return;
        }

        // -------------------------
        // New reading
        // -------------------------

        foreach (Transform child in ayahListContent)
        {
            Destroy(child.gameObject);
        }

        currentPreviewAyahs.Clear();
        nextPreviewAyahIndex = 0;
        currentlyDisplayedAyahs = 0;

        bool useStaySuggestion =
            currentMode == AyahPickerMode.Add &&
            staySuggestedSurahNumber > 0 &&
            selectedSurahNumber ==
            staySuggestedSurahNumber &&
            staySuggestedStartAyah > 0;

        validStartAyah =
            useStaySuggestion
                ? staySuggestedStartAyah
                : 1;

        validEndAyah = -1;

        if (startAyahInput != null)
        {
            startAyahInput.SetTextWithoutNotify(
                ToArabicDigits(validStartAyah)
            );

            startAyahInput.interactable = true;
        }

        if (endAyahInput != null)
        {
            endAyahInput.SetTextWithoutNotify("");
            endAyahInput.interactable = true;
        }

        InitializeFullSurahToggle(false);

        UpdateConfirmButtonState();
    }
    /// <summary>
    /// Confirms the selected Ayah range and adds it
    /// to the current Prayer Plan
    internal void ClearEndAyahForChainEdit()
    {
        validEndAyah = -1;
        if (endAyahInput != null)
            endAyahInput.SetTextWithoutNotify("");
        InitializeFullSurahToggle(false);
        UpdateAyahPreview();
        UpdateConfirmButtonState();
    }

    public void ConfirmReading() => ConfirmReading(false);

    private void ConfirmReading(bool acceptNewChain)
    {
        if (prayerPlanUI != null &&
    prayerPlanUI.IsReadOnly)
        {
            Debug.Log("[PrayerPlan] Confirm blocked: Read Only.");
            return;
        }

        if (validStartAyah <= 0 || validEndAyah < validStartAyah ||
            validEndAyah > selectedSurahAyahCount ||
            (startAyahInput != null && (!int.TryParse(NormalizeDigits(startAyahInput.text), out int visibleStart) ||
                visibleStart != validStartAyah)) ||
            (endAyahInput != null && (!int.TryParse(NormalizeDigits(endAyahInput.text), out int visibleEnd) ||
                visibleEnd != validEndAyah)))
            return;
        if (currentMode == AyahPickerMode.Edit && editingReadingCard != null)
        {
            SurahReadingCardUI card = editingReadingCard;
            int surah = selectedSurahNumber;
            string surahName = selectedSurahName;
            int start = validStartAyah;
            int end = validEndAyah;
            int ayahCount = selectedSurahAyahCount;
            int revision = readingDraftRevision;

            bool IsCurrentDraft() => isActiveAndEnabled && revision == readingDraftRevision &&
                editingReadingCard == card &&
                selectedSurahNumber == surah && validStartAyah == start && validEndAyah == end &&
                (startAyahInput == null || (int.TryParse(NormalizeDigits(startAyahInput.text), out int visibleStart) && visibleStart == start)) &&
                (endAyahInput == null || (int.TryParse(NormalizeDigits(endAyahInput.text), out int visibleEnd) && visibleEnd == end));

            void Close()
            {
                SetAddMode();
                gameObject.SetActive(false);
                if (prayerPlanScrollView != null)
                    prayerPlanScrollView.SetActive(true);
                if (surahPickerUI != null)
                    surahPickerUI.ExitEditMode();
            }

            void Apply()
            {
                card.Setup(surah, surahName, start, end, start == 1 && end == ayahCount);
                Close();
            }

            if (!IsCurrentDraft())
                return;

            if (prayerPlanUI == null)
                Apply();
            else
                prayerPlanUI.RequestContinuousEdit(card, surah, start, end, IsCurrentDraft, Apply, Close);

            return;
        }


        bool khatmahPlan = prayerPlanUI != null && prayerPlanUI.IsLoadedKhatmahPlan;
        if (khatmahPlan && !prayerPlanUI.CanAddIndependentReadingToKhatmahRakah(targetRakahCard))
        {
            prayerPlanUI.ShowPlanFeedback("تعذّر تحديد ركعة الختمة المحفوظة");
            return;
        }

        if (readingsContainer == null)
            return;

        var staySource = sameRakahSource;
        bool explicitSameRakahContinuation = addingInCurrentRakah && !khatmahPlan &&
            staySource != null && staySource.gameObject.activeInHierarchy &&
            prayerPlanUI != null && prayerPlanUI.IsContinuousReadingEnabled;
        bool connectsToSameRakahSource = explicitSameRakahContinuation &&
            selectedSurahNumber == staySuggestedSurahNumber && validStartAyah == staySuggestedStartAyah;

        if (explicitSameRakahContinuation && !connectsToSameRakahSource && !acceptNewChain)
        {
            int revision = readingDraftRevision;
            int surah = selectedSurahNumber;
            int start = validStartAyah;
            int end = validEndAyah;
            prayerPlanUI.ShowNewReadingChainConfirmation(() =>
            {
                if (isActiveAndEnabled && revision == readingDraftRevision && staySource != null &&
                    staySource == sameRakahSource && surah == selectedSurahNumber &&
                    start == validStartAyah && end == validEndAyah)
                    ConfirmReading(true);
            });
            return;
        }

        bool rakahContainsChain = System.Array.Exists(
            readingsContainer.GetComponentsInChildren<SurahReadingCardUI>(true),
            reading => reading.gameObject.activeSelf && reading.ChainOrder.HasValue &&
                !string.IsNullOrWhiteSpace(reading.ChainId));

        if (pendingSavedChainSource != null && !savedSourcePermissionChecked && !rakahContainsChain &&
            !addingInCurrentRakah && !khatmahPlan && selectedSurahNumber == expectedContinuousSurahNumber &&
            validStartAyah == expectedContinuousStartAyah)
        {
            var source = pendingSavedChainSource;
            int revision = readingDraftRevision;
            prayerPlanUI.ConfirmSavedChainStart(source, () =>
            {
                if (!isActiveAndEnabled || revision != readingDraftRevision || source != pendingSavedChainSource)
                    return;
                savedSourcePermissionChecked = true;
                ConfirmReading();
            });
            return;
        }

        // Add Mode: create a new reading card.
        GameObject newCardObject =
            Instantiate(surahReadingCardPrefab, readingsContainer);

        SurahReadingCardUI newCardUI =
            newCardObject.GetComponent<SurahReadingCardUI>();



        if (newCardUI != null)
        {
            newCardUI.SetSurahPickerUI(surahPickerUI);
            newCardUI.Setup(
                selectedSurahNumber,
                selectedSurahName,
                validStartAyah,
                validEndAyah,
                validStartAyah == 1 &&
                validEndAyah == selectedSurahAyahCount
            );
            if (prayerPlanUI != null)
                prayerPlanUI.MarkPlanAsChanged();
        }

        bool matchesContinuousSuggestion =
    !string.IsNullOrWhiteSpace(pendingContinuousChainId) &&
    pendingContinuousChainOrder.HasValue &&
    selectedSurahNumber == expectedContinuousSurahNumber &&
    validStartAyah == expectedContinuousStartAyah;

        var addition = ContinuousReadingRules.DecideAddition(
            addingInCurrentRakah || khatmahPlan, rakahContainsChain, matchesContinuousSuggestion,
            prayerPlanUI != null && prayerPlanUI.IsContinuousReadingEnabled);

        if (connectsToSameRakahSource && newCardUI != null)
        {
            string chainId = staySource.ChainId;
            if (string.IsNullOrWhiteSpace(chainId) || !staySource.ChainOrder.HasValue)
            {
                chainId = System.Guid.NewGuid().ToString("N");
                staySource.SetContinuousChain(chainId, 1);
            }
            newCardUI.SetContinuousChain(chainId, staySource.ChainOrder.Value + 1);
        }

        if (addition.join && newCardUI != null &&
            (pendingLocalChainSource == null || string.IsNullOrWhiteSpace(pendingLocalChainSource.ChainId)))
        {
            if (pendingLocalChainSource != null)
                pendingLocalChainSource.SetContinuousChain(pendingContinuousChainId, 1);
            if (pendingSavedChainSource != null)
                prayerPlanUI.StageSavedChainStart(pendingSavedChainSource, pendingContinuousChainId);

            newCardUI.SetContinuousChain(
                pendingContinuousChainId,
                pendingContinuousChainOrder
            );
        }

        // Hide the empty-state text after adding the first reading.
        if (noReadingText != null)
            noReadingText.SetActive(false);

        if ((addition.offerContinuation || explicitSameRakahContinuation) && newCardUI != null)
        {
            prayerPlanUI.TryShowContinuousReadingAfterAdd(
         targetRakahCard,
         newCardUI,
         selectedSurahNumber,
         selectedSurahName,
         validEndAyah
     );
        }


        // Close the Ayah picker.
        gameObject.SetActive(false);

        // Return to the Prayer Plan.
        if (prayerPlanScrollView != null)
            prayerPlanScrollView.SetActive(true);

        Debug.Log(
            "Reading added: " +
            selectedSurahNumber + " - " +
            selectedSurahName +
            " | " +
            validStartAyah + " - " +
            validEndAyah
        );
    }

    public bool IsSurahAlreadyAdded(
     int surahNumber,
     SurahReadingCardUI cardToIgnore = null)
    {
        Debug.Log(
            "Duplicate check | Surah: " + surahNumber +
            " | Container: " +
            (readingsContainer != null ? readingsContainer.name : "NULL")
        );

        foreach (Transform child in readingsContainer)
        {
            SurahReadingCardUI card =
                child.GetComponent<SurahReadingCardUI>();

            if (card != null)
            {
                Debug.Log(
                    "Found reading card: " +
                    card.SurahNumber +
                    " - " +
                    card.SurahName
                );
            }

            if (card == cardToIgnore)
                continue;

            if (card != null &&
                card.SurahNumber == surahNumber)
            {
                return true;
            }
        }

        return false;
    }
    public void RefreshNoReadingTextNextFrame()
    {
        StartCoroutine(RefreshNoReadingTextCoroutine());
    }
    public void ShowNoReadingText()
    {
        if (noReadingText != null)
            noReadingText.SetActive(true);
    }

    private System.Collections.IEnumerator RefreshNoReadingTextCoroutine()
    {
        yield return null;

        int readingCardCount = 0;

        foreach (Transform child in readingsContainer)
        {
            SurahReadingCardUI card =
                child.GetComponent<SurahReadingCardUI>();

            if (card != null)
                readingCardCount++;
        }

        if (noReadingText != null)
            noReadingText.SetActive(readingCardCount == 0);
    }
    public void RefreshNoReadingText()
    {
        int readingCardCount = 0;

        foreach (Transform child in readingsContainer)
        {
            SurahReadingCardUI card =
                child.GetComponent<SurahReadingCardUI>();

            if (card != null)
                readingCardCount++;
        }

        if (noReadingText != null)
            noReadingText.SetActive(readingCardCount == 0);
    }

    /// <summary>
    /// Loads all Ayahs for the currently selected Surah
    /// and creates one UI item for each Ayah.
    /// </summary>
    /// 
    /// <summary>
    /// Updates the Confirm button based on whether
    /// the current Ayah selection is valid.
    /// </summary>
    /// 
    /// <summary>
    /// Sets the reading card currently being edited.
    /// </summary>
    public void SetEditingReadingCard(SurahReadingCardUI card)
    {
        editingReadingCard = card;
    }

    /// <summary>
    /// Clears the current editing card reference.
    /// </summary>
    public void ClearEditingReadingCard()
    {
        editingReadingCard = null;
    }
    /// <summary>
    /// Prepares the Ayah picker for editing the currently saved reading.
    /// </summary>
    public void PrepareEditMode()
    {
        // Make sure there is a saved reading to edit.
        if (savedReadingSurahNumber <= 0)
        {
            Debug.LogWarning("No saved reading is available for editing.");
            return;
        }

        currentMode = AyahPickerMode.Edit;
    }
    private void UpdateConfirmButtonState()
    {
        if (confirmButton == null)
            return;

        bool hasValidRange =
            validStartAyah > 0 &&
            validEndAyah >= validStartAyah;

        confirmButton.interactable = hasValidRange;
    }
    /// <summary>
    /// Returns from the Ayah picker to the Surah picker
    /// without cancelling the whole Add/Edit flow.
    /// </summary>
    public void BackToSurahPicker()
    {
        // Close the Ayah range picker.
        gameObject.SetActive(false);

        // Re-open the Surah picker.
        if (surahPickerPanel != null)
            surahPickerPanel.SetActive(true);
    }
    
    /// <summary>
    /// Cancels the current Ayah selection and returns to the Prayer Plan
    /// without saving any reading.
    /// </summary>
    public void CancelAyahSelection()
    {
        prayerPlanUI?.CancelFirstReadingDraft();
        // Close the Ayah picker.
        gameObject.SetActive(false);

        // Return to the main Prayer Plan view.
        if (prayerPlanScrollView != null)
            prayerPlanScrollView.SetActive(true);

        SetAddMode();

        if (surahPickerUI != null)
            surahPickerUI.ExitEditMode();
    }
    /// <summary>
    /// Validates the start Ayah entered by the Imam.
    /// </summary>
    public void ValidateStartAyah(string value)
    {
        if (startAyahErrorText != null)
            startAyahErrorText.gameObject.SetActive(false);

        // Convert Arabic digits like ٣ to 3.
        value = NormalizeDigits(value);

        // Empty value is invalid.
        if (string.IsNullOrWhiteSpace(value))
        {
            if (startAyahErrorText != null)
            {
                startAyahErrorText.text = "أدخل رقم الآية";
                startAyahErrorText.gameObject.SetActive(true);
            }

            return;
        }

        // Reject anything that is not a valid number.
        if (!int.TryParse(value, out int startAyah))
        {
            if (startAyahErrorText != null)
            {
                startAyahErrorText.text = "أدخل رقمًا صحيحًا";
                startAyahErrorText.gameObject.SetActive(true);
            }

            return;
        }

        // Make sure the number exists in this Surah.
        if (startAyah < 1 || startAyah > selectedSurahAyahCount)
        {
            if (startAyahErrorText != null)
            {
                startAyahErrorText.text =
                    "اختر رقمًا من 1 إلى " + selectedSurahAyahCount;

                startAyahErrorText.gameObject.SetActive(true);
            }

            return;
        }
        validStartAyah = startAyah;

        // If an end Ayah already exists, keep it only if it is still valid.
        if (validEndAyah > 0)
        {
            // Example:
            // Start = 3, End = 7
            // If Start changes to 5, keep End = 7 and refresh the preview.
            if (validEndAyah >= validStartAyah)
            {
                UpdateAyahPreview();
            }
            else
            {
                // The old End is now before the new Start,
                // so clear the End input and old preview.
                validEndAyah = -1;

                if (endAyahInput != null)
                    endAyahInput.text = "";

            
            }
        }
        else
        {
           
        }
        Debug.Log("Valid Start Ayah: " + startAyah);


    }
    /// <summary>
    /// Converts Arabic-Indic digits to English digits
    /// so both 3 and ٣ are accepted.
    /// </summary>
    private string NormalizeDigits(string value)
    {
        if (string.IsNullOrEmpty(value))
            return value;

        return value
            .Replace('٠', '0')
            .Replace('١', '1')
            .Replace('٢', '2')
            .Replace('٣', '3')
            .Replace('٤', '4')
            .Replace('٥', '5')
            .Replace('٦', '6')
            .Replace('٧', '7')
            .Replace('٨', '8')
            .Replace('٩', '9');
    }
    /// <summary>
    /// Validates the end Ayah entered by the Imam.
    /// </summary>
    /// <summary>
/// Validates the end Ayah entered by the Imam.
/// Clears the preview whenever the current End value is invalid.
/// </summary>
public void ValidateEndAyah(string value)
{

    // Hide the old error first.
    if (endAyahErrorText != null)
        endAyahErrorText.gameObject.SetActive(false);

    // The previous End is no longer trusted while the user is editing.
    validEndAyah = -1;

        // Clear the old preview immediately.
        ClearAyahPreview();

        // Convert Arabic digits like ٧ to 7.
        value = NormalizeDigits(value);

    // Empty value.
    if (string.IsNullOrWhiteSpace(value))
    {
        if (endAyahErrorText != null)
        {
            endAyahErrorText.text = "أدخل رقم الآية";
            endAyahErrorText.gameObject.SetActive(true);
        }

        return;
    }

    // Not a valid number.
    if (!int.TryParse(value, out int endAyah))
    {
        if (endAyahErrorText != null)
        {
            endAyahErrorText.text = "أدخل رقمًا صحيحًا";
            endAyahErrorText.gameObject.SetActive(true);
        }

        return;
    }

    // End cannot be before Start.
    if (endAyah < validStartAyah)
    {
        if (endAyahErrorText != null)
        {
            endAyahErrorText.text =
                "النهاية يجب أن تكون من الآية " +
                validStartAyah +
                " فما بعد";

            endAyahErrorText.gameObject.SetActive(true);
        }

        return;
    }

    // End cannot exceed the Surah's last Ayah.
    if (endAyah > selectedSurahAyahCount)
    {
        if (endAyahErrorText != null)
        {
            endAyahErrorText.text =
                "آخر آية في السورة هي " +
                selectedSurahAyahCount;

            endAyahErrorText.gameObject.SetActive(true);
        }

        return;
    }

    // Only a valid End reaches this point.
    validEndAyah = endAyah;

    UpdateAyahPreview();
        UpdateConfirmButtonState();

        Debug.Log(
        "Valid Ayah Range: " +
        validStartAyah + " - " + validEndAyah
    );
}
    /// <summary>
    /// Loads and displays the selected Ayah range from quran.db.
    /// </summary>
    private void UpdateAyahPreview()
    {
        if (validStartAyah <= 0 || validEndAyah <= 0)
            return;

        DatabaseManager databaseManager =
            FindFirstObjectByType<DatabaseManager>();

        if (databaseManager == null)
        {
            ShowAyahStatus("تعذر تحميل الآيات");
            return;
        }

        ShowAyahStatus("جاري تحميل الآيات...");

        // Clear old preview items.
        foreach (Transform child in ayahListContent)
        {
            Destroy(child.gameObject);
        }

        currentPreviewAyahs.Clear();
        nextPreviewAyahIndex = 0;
        currentlyDisplayedAyahs = 0;

        var allAyahs =
            databaseManager.GetAyahsForSurah(selectedSurahNumber);

        foreach (DatabaseManager.QuranAyahRecord ayah in allAyahs)
        {
            if (ayah.ayah >= validStartAyah &&
                ayah.ayah <= validEndAyah)
            {
                currentPreviewAyahs.Add(ayah);
            }
        }

        // Load only the first batch.
        LoadMorePreviewAyahs();

        HideAyahStatus();
   
    }
    private string ToArabicDigits(int number)
    {
        return number.ToString()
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
    private void ShowAyahStatus(string message)
    {
        if (ayahStatusTextObject != null)
            ayahStatusTextObject.SetActive(true);

        if (ayahStatusText != null)
            ayahStatusText.text = message;
    }

    private void HideAyahStatus()
    {
        if (ayahStatusTextObject != null)
            ayahStatusTextObject.SetActive(false);
    }
    /// <summary>
    /// Handles selecting or unselecting the full Surah option.
    /// </summary>
    /// 
    /// <summary>
    /// Handles switching between manual Ayah range
    /// and reading the full Surah.
    /// </summary>
    public void OnFullSurahToggleChanged(bool isOn)
    {
        if (isOn)
        {
            // Save the current manual range before switching to full Surah.
            savedManualStartAyah = validStartAyah;
            savedManualEndAyah = validEndAyah;

            // Full Surah range.
            validStartAyah = 1;
            validEndAyah = selectedSurahAyahCount;

            if (startAyahInput != null)
            {
                startAyahInput.SetTextWithoutNotify("1");
                startAyahInput.interactable = false;
            }

            if (endAyahInput != null)
            {
                endAyahInput.SetTextWithoutNotify(
                    selectedSurahAyahCount.ToString()
                );

                endAyahInput.interactable = false;
            }

            // Hide validation errors.
            if (startAyahErrorText != null)
                startAyahErrorText.gameObject.SetActive(false);

            if (endAyahErrorText != null)
                endAyahErrorText.gameObject.SetActive(false);

            UpdateAyahPreview();
        }
        else
        {
            // Return to manual mode.
            if (startAyahInput != null)
                startAyahInput.interactable = true;

            if (endAyahInput != null)
                endAyahInput.interactable = true;

            // Restore previous manual Start.
            validStartAyah = savedManualStartAyah;

            if (startAyahInput != null)
            {
                startAyahInput.SetTextWithoutNotify(
          ToArabicDigits(validStartAyah)
      );
            }

            // Restore previous manual End if it existed.
            if (savedManualEndAyah > 0)
            {
                validEndAyah = savedManualEndAyah;

                if (endAyahInput != null)
                {
                    endAyahInput.SetTextWithoutNotify(
                        validEndAyah.ToString()
                    );
                }

                UpdateAyahPreview();
            }
            else
            {
                validEndAyah = -1;

                if (endAyahInput != null)
                    endAyahInput.SetTextWithoutNotify("");

                // Clear the old full-Surah preview.
                ClearAyahPreview();

                UpdateConfirmButtonState();
            }
        }

        UpdateFullSurahVisuals(isOn);
        UpdateConfirmButtonState();
    }

    private void InitializeFullSurahToggle(bool isOn)
    {
        savedManualStartAyah = validStartAyah;
        savedManualEndAyah = validEndAyah;

        if (fullSurahToggle != null)
            fullSurahToggle.SetIsOnWithoutNotify(isOn);

        if (startAyahErrorText != null)
            startAyahErrorText.gameObject.SetActive(false);
        if (endAyahErrorText != null)
            endAyahErrorText.gameObject.SetActive(false);

        UpdateFullSurahVisuals(isOn);
    }

    private void UpdateFullSurahVisuals(bool isOn)
    {
        if (startAyahInput != null)
            startAyahInput.interactable = !isOn;
        if (endAyahInput != null)
            endAyahInput.interactable = !isOn;

        Color32 burgundy = new Color32(0x73, 0x3A, 0x45, 0xFF);
        if (fullSurahToggle != null && fullSurahToggle.targetGraphic != null)
        {
            fullSurahToggle.targetGraphic.color = isOn
                ? burgundy
                : new Color32(0xED, 0xEA, 0xE8, 0xFF);
        }

        if (fullSurahText != null)
            fullSurahText.color = isOn ? new Color32(0x6F, 0xA8, 0x6B, 0xFF) : burgundy;

        if (fullSurahHandle != null)
        {
            Vector2 position = fullSurahHandle.anchoredPosition;
            position.x = isOn ? 24f : -24f;
            fullSurahHandle.anchoredPosition = position;

            if (fullSurahHandle.TryGetComponent(out UnityEngine.UI.Graphic handleGraphic))
                handleGraphic.color = isOn ? Color.white : burgundy;
        }
    }


    private void ClearAyahPreview()
    {
        if (ayahListContent != null)
        {
            foreach (Transform child in ayahListContent)
            {
                Destroy(child.gameObject);
            }
        }

        currentPreviewAyahs.Clear();
        nextPreviewAyahIndex = 0;
        currentlyDisplayedAyahs = 0;

        if (ayahStatusTextObject != null)
            ayahStatusTextObject.SetActive(false);
    }

    private void LoadMorePreviewAyahs()
    {
        if (isLoadingPreviewBatch)
            return;

        if (nextPreviewAyahIndex >= currentPreviewAyahs.Count)
            return;

        isLoadingPreviewBatch = true;

        int endIndex = Mathf.Min(
            nextPreviewAyahIndex + previewBatchSize,
            currentPreviewAyahs.Count
        );

        for (int i = nextPreviewAyahIndex; i < endIndex; i++)
        {
            DatabaseManager.QuranAyahRecord ayah =
                currentPreviewAyahs[i];

            GameObject itemObject =
Instantiate(ayahPreviewItemPrefab, ayahListContent);
            AyahPreviewItemUI itemUI =
           itemObject.GetComponent<AyahPreviewItemUI>();

            if (itemUI != null)
            {
                itemUI.Setup(
                    ayah.ayah,
                    ayah.displayText
                );
            }
        }

        nextPreviewAyahIndex = endIndex;
        currentlyDisplayedAyahs = endIndex;

        isLoadingPreviewBatch = false;
    }
    private void OnAyahPreviewScrollChanged(Vector2 position)
    {
        // verticalNormalizedPosition:
        // 1 = top
        // 0 = bottom

        if (ayahPreviewScrollRect == null)
            return;

        // Load more when the user gets close to the bottom.
        if (ayahPreviewScrollRect.verticalNormalizedPosition <= 0.15f)
        {
            LoadMorePreviewAyahs();
        }
    }
    private enum AyahPickerMode
    {
        Add,
        Edit
    }
    public void SetAddMode()
    {
        currentMode = AyahPickerMode.Add;
        editingReadingCard = null;
        if (confirmButtonText != null)
            confirmButtonText.text = "إضافة";
        pendingContinuousChainId = null;
        pendingLocalChainSource = null;
        sameRakahSource = null;
        pendingSavedChainSource = null;
        savedSourcePermissionChecked = false;
        pendingContinuousChainOrder = null;
        expectedContinuousSurahNumber = -1;
        expectedContinuousStartAyah = -1;
        addingInCurrentRakah = false;
        staySuggestedSurahNumber = -1;
        staySuggestedStartAyah = -1;
    }
    private void OnEnable()
    {
        if (ayahPreviewScrollRect != null)
        {
            ayahPreviewScrollRect.onValueChanged.AddListener(
                OnAyahPreviewScrollChanged
            );
        }
    }
    private void OnDisable()
    {
        readingDraftRevision++;
        if (ayahPreviewScrollRect != null)
        {
            ayahPreviewScrollRect.onValueChanged.RemoveListener(
                OnAyahPreviewScrollChanged
            );
        }
    }
    public void SetEditMode()
    {
        currentMode = AyahPickerMode.Edit;
        if (confirmButtonText != null)
            confirmButtonText.text = "تعديل";
    }

    public void SetTargetRakah(
        RakahCardUI targetRakah,
        Transform targetReadingsContainer,
        GameObject targetNoReadingText)
    {
        targetRakahCard = targetRakah;
        readingsContainer = targetReadingsContainer;
        noReadingText = targetNoReadingText;
    }
    private AyahPickerMode currentMode = AyahPickerMode.Add;

    public void UpdateNoReadingTextAfterDelete(
        SurahReadingCardUI cardBeingDeleted)
    {
        RakahCardUI rakah = cardBeingDeleted.GetComponentInParent<RakahCardUI>();
        if (rakah == null)
            return;

        Transform readingsContainer = rakah.ReadingsContainer;
        GameObject noReadingText = rakah.NoReadingText;
        if (readingsContainer == null)
        {
            Debug.LogWarning(
                "[AyahRangePicker] Readings container is missing or destroyed."
            );
            return;
        }

        bool hasAnotherReadingCard = false;

        foreach (Transform child in readingsContainer)
        {
            if (child == null)
                continue;

            SurahReadingCardUI card =
                child.GetComponent<SurahReadingCardUI>();

            if (card == null || card == cardBeingDeleted)
                continue;

            if (card.gameObject.activeSelf)
            {
                hasAnotherReadingCard = true;
                break;
            }
        }

        if (noReadingText != null)
            noReadingText.SetActive(!hasAnotherReadingCard);
    }


    public void OpenForContinuousReading(
        RakahCardUI targetRakah,
        int surahNumber,
        string surahName,
        int startAyah,
        string chainId,
        int chainOrder,
        SurahReadingCardUI source,
        ImamScheduleDataManager.RecitationRecord savedSource)
    {
        if (targetRakah == null)
            return;

        SetAddMode();
        targetRakahCard = targetRakah;
        pendingContinuousChainId = chainId;
        pendingLocalChainSource = source;
        pendingSavedChainSource = savedSource;
        pendingContinuousChainOrder = chainOrder;

        expectedContinuousSurahNumber = surahNumber;
        expectedContinuousStartAyah = startAyah;

        readingsContainer =
            targetRakah.ReadingsContainer;

        noReadingText =
            targetRakah.NoReadingText;

        selectedSurahNumber = surahNumber;
        selectedSurahName = surahName;

        DatabaseManager databaseManager =
            FindFirstObjectByType<DatabaseManager>();

        selectedSurahAyahCount = databaseManager != null
            ? databaseManager.GetAyahCount(selectedSurahNumber)
            : 0;

        if (selectedSurahText != null)
        {
            selectedSurahText.text =
                "سورة " + selectedSurahName;
        }

        validStartAyah = startAyah;
        validEndAyah = -1;

        if (startAyahInput != null)
        {
            startAyahInput.SetTextWithoutNotify(
       ToArabicDigits(startAyah)
   );

            startAyahInput.interactable = true;
        }

        if (endAyahInput != null)
        {
            endAyahInput.SetTextWithoutNotify("");
            endAyahInput.interactable = true;
        }

        InitializeFullSurahToggle(false);

        ClearAyahPreview();
        UpdateConfirmButtonState();

        if (prayerPlanScrollView != null)
            prayerPlanScrollView.SetActive(false);

        if (surahPickerPanel != null)
            surahPickerPanel.SetActive(false);

        gameObject.SetActive(true);
    }


    public void SetStayReadingSuggestion(
    int surahNumber,
    int startAyah,
    SurahReadingCardUI source)
    {
        addingInCurrentRakah = true;
        sameRakahSource = source;
        staySuggestedSurahNumber = surahNumber;
        staySuggestedStartAyah = startAyah;
    }
}
