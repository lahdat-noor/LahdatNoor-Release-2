using System;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Collections;
using Newtonsoft.Json.Linq;

public class MonthlyScheduleUI : MonoBehaviour
{
    // =========================================================
    // Panels
    // =========================================================


    [SerializeField] private GameObject khatmahDownloadFailedPopup;

    public void CloseKhatmahDownloadFailedPopup()
    {
        if (khatmahDownloadFailedPopup != null)
            khatmahDownloadFailedPopup.SetActive(false);
    }
    [Header("Panels")]
    [SerializeField]
    private GameObject monthlySchedulePanel;
    [SerializeField] private RectTransform monthlyScheduleScrollRect;
    [SerializeField, Min(0f)] private float calendarTopGap = 16f;

    [SerializeField]
    private GameObject imamSchedulePanel;

    [SerializeField] private MonthlyCalendarTestUI monthlyCalendarUI;
    // =========================================================
    // Schedule Page
    // =========================================================

    [Header("Schedule Page")]
    [SerializeField]
    private ImamSchedulePageUI imamSchedulePageUI;

    [Header("Khatmah Save Preparation")]
    [SerializeField]
    private KhatmahScheduleSaveManager khatmahSaveManager;


    // =========================================================
    // Schedule Database
    // =========================================================

    [Header("Schedule Database")]
    [SerializeField]
    private ImamScheduleDataManager scheduleDataManager;

    [Header("Khatmah Supabase Check")]
    [SerializeField] private bool testSupabaseCheck = false;
    [SerializeField] private long testMosqueId;
    [SerializeField] private string testSupabaseUrl;
    [SerializeField] private string testPublishableKey;
    [SerializeField]
    private SupabaseConfig khatmahSupabaseConfig;

    // =========================================================
    // Khatmah Popup
    // =========================================================
    [Header("Khatmah Setup Card")]
    [SerializeField] private GameObject khatmahSetupCard;
    [SerializeField]
    private TMPro.TMP_Text khatmahSetupDescriptionText;

    private bool ramadanDemoEnabled = false;
    private int ramadanDemoDays = 30;
    [Header("Khatmah Popup")]
    [SerializeField]
    private GameObject khatmahSetupPopup;

    [SerializeField]
    private Button khatmahSetupButton;

    [SerializeField]
    private Button khatmahCloseButton;

    [Header("Khatmah Schedule Information")]
    [SerializeField] private GameObject scheduleInfoPopup;
    [SerializeField] private Button scheduleInfoButton;
    [SerializeField] private Button closeScheduleInfoButton;


    // =========================================================
    // Khatmah Cards
    // =========================================================



    [Header("Khatmah Cards")]
    [SerializeField]
    private Transform khatmahCardsContainer;

    [SerializeField]
    private GameObject khatmahCardPrefab;

    [SerializeField]
    private Button addKhatmahButton;

    [SerializeField]
    private KhatmahCardUI firstKhatmahCard;

    [Header("Khatmah Start Point")]
    [SerializeField]
    private GameObject khatmahStartPointPopup;

    [SerializeField]
    private KhatmahStartPointPickerUI khatmahStartPointPickerUI;

    private KhatmahCardUI currentStartPointTarget;

    // =========================================================
    // Selected Date
    // =========================================================
    [ContextMenu("TEST - Load Saved Khatmahs")]
    private void TestLoadSavedKhatmahs()
    {
        if (!Application.isPlaying || !gameObject.activeInHierarchy)
        {
            Debug.LogWarning(
                "[Khatmah Connection] Open monthly schedule in Play."
            );
            return;
        }

        if (!HasKhatmahConnection())
        {
            Debug.LogError(
                "[Khatmah Connection] Connection settings or session missing."
            );
            return;
        }

        Debug.Log(
            "[Khatmah Connection] Mosque=" + testMosqueId
        );

        RequestLoadApprovedKhatmahs();
    }
    public DateTime SelectedGregorianDate
    {
        get;
        private set;
    }

    public int SelectedHijriYear
    {
        get;
        private set;
    }

    public int SelectedHijriMonth
    {
        get;
        private set;
    }

    public int SelectedHijriDay
    {
        get;
        private set;
    }

    private bool CanSaveEditorKhatmahTest()
    {
        return ramadanDemoEnabled &&
            HasKhatmahConnection() &&
            khatmahSaveManager != null &&
            khatmahSaveManager.IsEditorKhatmahTestAllowed(
                testMosqueId
            );
    }
    // =========================================================
    // Khatmah Settings
    // =========================================================

    private const int MaxKhatmahCount = 3;

    [Header("Khatmah Distribution Validation")]
    [SerializeField] private DatabaseManager khatmahQuranDatabase;

    // Temporary until linked to actual Imam settings.
    [SerializeField] private int taraweehReadingRakahs = 0;
    [SerializeField] private int qiyamReadingRakahs = 0;

    // Approved plans are tracked separately from local draft cards.
    // Do not enable writes until RPC permissions and rollback tests pass.
    [Header("Approved Khatmah Popup")]
    [SerializeField] private KhatmahApprovedPopupBuilder khatmahApprovedPopup;
    [Header("Khatmah Summary UI")]
    [SerializeField] private KhatmahSummaryPopupUI khatmahSummaryPopup;
    [SerializeField, Min(1)] private int heavyReadingPagesPerRakah = 2;
    [SerializeField, Min(1)] private int shortReadingMaxAyahsPerRakah = 4;
    [SerializeField] private Button deleteKhatmahsButton;
    [SerializeField] private Button viewLoadedKhatmahsButton;
    [SerializeField] private GameObject khatmahLimitMessage;
    [SerializeField] private Button[] loadedKhatmahWarningButtons = new Button[MaxKhatmahCount];

    [Header("Edited Khatmah Warning")]
    [SerializeField] private Button editedKhatmahWarningButton;
    [SerializeField] private GameObject editedKhatmahWarningPopup;
    [SerializeField] private Button editedKhatmahWarningDismissButton;

    [Header("Khatmah Approval UI")]
    [SerializeField] private GameObject approvedDeleteConfirmationPopup;
    [SerializeField] private Button confirmApprovedDeleteButton;
    [SerializeField] private Button cancelApprovedDeleteButton;
    [SerializeField] private RTLTMPro.RTLTextMeshPro khatmahOperationMessage;

    private readonly Dictionary<KhatmahCardUI, string> approvedKhatmahIds =
        new Dictionary<KhatmahCardUI, string>();
    private readonly HashSet<string> editedKhatmahIds = new HashSet<string>();
    private KhatmahCardUI awaitingDeleteConfirmation;
    private bool khatmahOperationBusy;

    private bool isRefreshingKhatmahState = false;

    private static readonly string[] KhatmahPrayers =
    {
        "Fajr",
        "Dhuhr",
        "Asr",
        "Maghrib",
        "Isha",
        "Taraweeh",
        "Qiyam"
    };


    // =========================================================
    // Start
    // =========================================================

    private void Start()
    {
        InitializeScheduleInfoButton();
        closeScheduleInfoButton?.onClick.AddListener(CloseScheduleInfo);
        CloseScheduleInfo();

        if (khatmahSetupButton != null)
        {
            khatmahSetupButton.onClick.AddListener(
                OpenKhatmahSetupPopup
            );
        }


        if (khatmahCloseButton != null)
        {
            khatmahCloseButton.onClick.AddListener(
                CloseKhatmahSetupPopup
            );
        }


        if (addKhatmahButton != null)
        {
            addKhatmahButton.onClick.AddListener(
                AddKhatmahCard
            );

        }

        if (deleteKhatmahsButton != null)
            deleteKhatmahsButton.onClick.AddListener(OpenLoadedKhatmahsForDelete);
        if (viewLoadedKhatmahsButton != null)
            viewLoadedKhatmahsButton.onClick.AddListener(OpenLoadedKhatmahsForView);
        if (khatmahSummaryPopup != null) khatmahSummaryPopup.Hide();
        if (loadedKhatmahWarningButtons != null)
        {
            foreach (var button in loadedKhatmahWarningButtons)
            {
                if (button == null)
                    continue;

                button.gameObject.SetActive(false);
                button.onClick.AddListener(OpenEditedKhatmahWarning);
            }
        }
        if (editedKhatmahWarningButton != null)
            editedKhatmahWarningButton.onClick.AddListener(OpenEditedKhatmahWarning);
        if (editedKhatmahWarningDismissButton != null)
            editedKhatmahWarningDismissButton.onClick.AddListener(CloseEditedKhatmahWarning);
        CloseEditedKhatmahWarning();



        // ---------------------------------
        // Initialize first card
        // ---------------------------------

        int ramadanDays =
            GetRamadanDayCount();

        if (firstKhatmahCard != null)
        {
            firstKhatmahCard.Initialize(
                this,
                1,
                ramadanDays
            );
        }
        else
        {
            InitializeExistingCards(
                ramadanDays
            );
        }


        RefreshKhatmahState();


        if (approvedDeleteConfirmationPopup != null)
            approvedDeleteConfirmationPopup.SetActive(false);
        if (confirmApprovedDeleteButton != null)
            confirmApprovedDeleteButton.onClick.AddListener(ConfirmApprovedKhatmahDelete);
        if (cancelApprovedDeleteButton != null)
            cancelApprovedDeleteButton.onClick.AddListener(CancelApprovedKhatmahDelete);

        RefreshKhatmahSetupCardVisibility();
        StartCoroutine(RefreshOfficialRamadanDatesAndKhatmah());

        // Popup starts closed.
        if (khatmahSetupPopup != null)
        {
            khatmahSetupPopup.SetActive(
                false
            );
        }
    }


    // =========================================================
    // Popup
    // =========================================================


    private void OpenKhatmahSetupPopup()
    {
        if (khatmahOperationBusy || downloadingMonthPlan)
        {
            ShowKhatmahOperationMessage("هناك عملية قيد التنفيذ.");
            return;
        }

        if (approvedKhatmahIds.Count >= MaxKhatmahCount)
        {
            CloseKhatmahSetupPopup();
            OpenLoadedKhatmahsSummary(limitReached: true);
            return;
        }

        if (khatmahSetupPopup != null)
            khatmahSetupPopup.SetActive(true);

        RefreshKhatmahState();
        StartCoroutine(RefreshOfficialRamadanDatesAndKhatmah());
    }
    private System.Collections.IEnumerator
        RefreshOfficialRamadanDatesAndKhatmah()
    {
        if (scheduleDataManager != null)
        {
            yield return StartCoroutine(
                scheduleDataManager
                    .LoadRamadanConfirmationCoroutine()
            );

            yield return StartCoroutine(
                scheduleDataManager
                    .LoadShawwalConfirmationCoroutine()
            );
        }
        RefreshKhatmahSetupCardVisibility();

        monthlyCalendarUI?.RefreshAfterPrayerPlansChanged();
        ApplyRamadanDayCountToCards();
        RefreshKhatmahState();
        RequestLoadApprovedKhatmahs();
    }
    private void OpenEditedKhatmahWarning()
    {
        if (editedKhatmahIds.Count == 0 || editedKhatmahWarningPopup == null)
            return;

        editedKhatmahWarningPopup.transform.SetAsLastSibling();
        editedKhatmahWarningPopup.SetActive(true);
    }

    private void CloseEditedKhatmahWarning()
    {
        if (editedKhatmahWarningPopup != null)
            editedKhatmahWarningPopup.SetActive(false);
    }

    private void InitializeScheduleInfoButton()
    {
        if (scheduleInfoButton == null)
            return;

        scheduleInfoButton.gameObject.SetActive(true);
        scheduleInfoButton.onClick.AddListener(OpenScheduleInfo);
    }

    public void OpenScheduleInfo()
    {
        if (scheduleInfoPopup == null) return;
        scheduleInfoPopup.SetActive(true);
        scheduleInfoPopup.transform.SetAsLastSibling();
    }

    public void CloseScheduleInfo()
    {
        if (scheduleInfoPopup != null)
            scheduleInfoPopup.SetActive(false);
    }

    private void CloseKhatmahSetupPopup()
    {
        CloseScheduleInfo();
        if (khatmahSetupPopup != null)
        {
            khatmahSetupPopup.SetActive(
                false
            );
        }
    }


    // =========================================================
    // Monthly Schedule
    // =========================================================

    public void OpenMonthlySchedule()
    {
        if (imamSchedulePanel != null)
        {
            imamSchedulePanel.SetActive(
                false
            );
        }

        if (monthlySchedulePanel != null)
        {
            monthlySchedulePanel.SetActive(
                true
            );
        }
        RefreshKhatmahSetupCardVisibility();

        StartCoroutine(
            RefreshOfficialRamadanDatesAndKhatmah()
        );
    }


    // =========================================================
    // Open Selected Day
    // =========================================================

    public void OpenSelectedDay(
        DateTime gregorianDate,
        int hijriYear,
        int hijriMonth,
        int hijriDay)
    {
        // Remember that the schedule was opened from Month.
        if (imamSchedulePageUI != null)
        {
            imamSchedulePageUI.SetEntrySourceFromMonth();
            monthlyCalendarUI?.RememberMonthForDayReturn();
        }
        SelectedGregorianDate =
            gregorianDate;

        SelectedHijriYear =
            hijriYear;

        SelectedHijriMonth =
            hijriMonth;

        SelectedHijriDay =
            hijriDay;


        if (scheduleDataManager != null)
        {
            scheduleDataManager.SetSelectedDate(
                gregorianDate,
                hijriYear,
                hijriMonth,
                hijriDay
            );
        }



        Debug.Log(
            "[MonthlyScheduleUI] Selected Day = " +
            hijriDay + "/" +
            hijriMonth + "/" +
            hijriYear +
            " | Gregorian = " +
            gregorianDate.ToString(
                "yyyy-MM-dd"
            )
        );


        if (monthlySchedulePanel != null)
        {
            monthlySchedulePanel.SetActive(false);
        }

        if (imamSchedulePageUI != null)
        {
            if (ramadanDemoEnabled)
            {
                imamSchedulePageUI.SetRamadanLengthDemo(
                    ramadanDemoDays
                );
            }

            imamSchedulePageUI.SetSelectedDate(gregorianDate);
        }
        if (imamSchedulePanel != null)
        {
            imamSchedulePanel.SetActive(true);
        }



    }


    // =========================================================
    // Back
    // =========================================================

    public void BackToImamSchedule()
    {
        if (monthlySchedulePanel != null)
        {
            monthlySchedulePanel.SetActive(
                false
            );
        }

        if (imamSchedulePanel != null)
        {
            imamSchedulePanel.SetActive(
                true
            );
        }
    }


    // =========================================================
    // Add Khatmah
    // =========================================================

    private void AddKhatmahCard()
    {
        if (khatmahCardsContainer == null ||
            khatmahCardPrefab == null)
        {
            Debug.LogWarning(
                "[Khatmah] Missing container or prefab."
            );

            return;
        }


        if (!CanAddAnotherKhatmah())
        {
            RefreshKhatmahState();

            return;
        }



        GameObject newCard =
            Instantiate(
                khatmahCardPrefab,
                khatmahCardsContainer
            );


        KhatmahCardUI cardUI =
            newCard.GetComponent<KhatmahCardUI>();


        if (cardUI != null)
        {
            cardUI.Initialize(
                this,
                1,
                GetRamadanDayCount()
            );
        }


        RenumberKhatmahCards();

        RefreshKhatmahState();


        Debug.Log(
            "[Khatmah] Added Khatmah."
        );
    }


    // =========================================================
    // Delete Khatmah
    // =========================================================

    public void RequestDeleteKhatmah(KhatmahCardUI card)
    {
        if (card == null || khatmahOperationBusy) return;

        if (approvedKhatmahIds.ContainsKey(card))
        {
            // A saved khatmah must NEVER be removed locally without RPC success.
            awaitingDeleteConfirmation = card;
            if (approvedDeleteConfirmationPopup != null)
            {
                approvedDeleteConfirmationPopup.SetActive(true);
                approvedDeleteConfirmationPopup.transform.SetAsLastSibling();
            }
            else
            {
                ShowKhatmahOperationMessage(
                    "نافذة تأكيد حذف الختمة غير مربوطة في Inspector.");
            }
            return;
        }

        // An unsaved card has no database data to restore.
        KhatmahCardUI[] cards = GetActiveKhatmahCards();
        if (cards.Length <= 1) return;
        card.gameObject.SetActive(false);
        Destroy(card.gameObject);
        RenumberKhatmahCards();
        RefreshKhatmahState();
    }

    // Open the independent summary window for one approved card.
    // This is UI-only: it does not save or delete database records.
    public void OpenApprovedKhatmah(KhatmahCardUI card)
    {
        if (card == null || !approvedKhatmahIds.ContainsKey(card)) return;
        OpenLoadedKhatmahsSummary();
    }

    private void CancelApprovedKhatmahDelete()
    {
        awaitingDeleteConfirmation = null;
        if (approvedDeleteConfirmationPopup != null)
            approvedDeleteConfirmationPopup.SetActive(false);
    }

    private void ConfirmApprovedKhatmahDelete()
    {
        KhatmahCardUI card = awaitingDeleteConfirmation;
        if (card == null || khatmahOperationBusy) return;
        string khatmahId;
        if (!approvedKhatmahIds.TryGetValue(card, out khatmahId)) return;
        if (khatmahSaveManager == null || !HasKhatmahConnection())
        {
            ShowKhatmahOperationMessage("إعدادات Supabase غير مكتملة.");
            return;
        }
        StartCoroutine(DeleteApprovedKhatmahRoutine(card, khatmahId));
    }

    private IEnumerator DeleteApprovedKhatmahRoutine(
        KhatmahCardUI card, string khatmahId)
    {
        khatmahOperationBusy = true;
        GlobalUIManager ui = GlobalUIManager.Instance;
        bool success = false;
        string resultMessage = "تعذّر حذف الختمة.";
        try
        {
            if (ui != null) { ui.AcquireLoading(this); ui.ShowLoading("جاري حذف الختمة..."); }
            yield return StartCoroutine(khatmahSaveManager.DeleteKhatmahCoroutine(
                khatmahId, testSupabaseUrl, testPublishableKey,
                (ok, message) => { success = ok; resultMessage = message; }));
            if (!success) yield break;

            CancelApprovedKhatmahDelete();
            if (khatmahApprovedPopup != null) khatmahApprovedPopup.Hide();
            if (khatmahSummaryPopup != null) khatmahSummaryPopup.Hide();
            approvedKhatmahIds.Remove(card);
            editedKhatmahIds.Remove(khatmahId);
            if (card != null)
            {
                if (GetActiveKhatmahCards().Length > 0)
                {
                    card.gameObject.SetActive(false);
                    Destroy(card.gameObject);
                }
                else
                {
                    card.SetDraftState();
                    card.gameObject.SetActive(true);
                }
            }
            RefreshKhatmahState();
        }
        finally
        {
            khatmahOperationBusy = false;
            if (ui != null) ui.ReleaseLoading(this);
            ShowKhatmahOperationMessage(resultMessage);
        }
        if (success)
        {
            imamSchedulePageUI?.RefreshPrayerPlanStatusesAfterSave();
            monthlyCalendarUI?.RefreshAfterPrayerPlansChanged();
        }
        if (success && approvedKhatmahIds.Count > 0)
            OpenLoadedKhatmahsSummary();
    }

    private bool HasKhatmahConnection()
    {
        if (khatmahSupabaseConfig == null)
        {
            khatmahSupabaseConfig =
                FindFirstObjectByType<SupabaseConfig>();
        }

        if (khatmahSupabaseConfig == null)
            return false;

        string mosqueIdText =
            PlayerPrefs.GetString("mosque_id", "");

        if (!long.TryParse(mosqueIdText, out long mosqueId) ||
            mosqueId <= 0)
        {
            return false;
        }

        testMosqueId = mosqueId;
        testSupabaseUrl = khatmahSupabaseConfig.supabaseUrl;
        testPublishableKey = khatmahSupabaseConfig.publishableKey;

        return
            !string.IsNullOrWhiteSpace(testSupabaseUrl) &&
            !string.IsNullOrWhiteSpace(testPublishableKey) &&
            !string.IsNullOrWhiteSpace(
                PlayerPrefs.GetString("access_token", "")
            );
    }

    private void ShowKhatmahOperationMessage(string message)
    {
        Debug.Log("[Khatmah UI] " + message);
        if (khatmahOperationMessage != null)
            khatmahOperationMessage.text = message;
    }

    // Invoked from a card's Download button after its settings are completed.
    public void RequestDownloadKhatmah(KhatmahCardUI card)
    {
        if (card == null || approvedKhatmahIds.ContainsKey(card)) return;
        ShowDownloadConfirmation(new List<KhatmahCardUI> { card });
    }

    private IEnumerator DownloadKhatmahRoutine(
        KhatmahCardUI card, KhatmahSaveBatch batch, long mosqueId, string supabaseUrl, string publishableKey)
    {
        bool timesOk = false;
        yield return StartCoroutine(khatmahSaveManager.PrepareBatchTimesCoroutine(
            batch, ok => timesOk = ok));
        if (!timesOk)
        {
            ShowKhatmahOperationMessage("تعذّر تجهيز أوقات الصلاة للختمة.");
            yield break;
        }
        bool saved = false;
        string id = null;
        string resultMessage = null;
        yield return StartCoroutine(khatmahSaveManager.CommitBatchCoroutine(
            batch, mosqueId, supabaseUrl, publishableKey,
            (ok, savedId, message) =>
            { saved = ok; id = savedId; resultMessage = message; }));
        if (saved && !string.IsNullOrWhiteSpace(id))
        {
            approvedKhatmahIds[card] = id;
            card.SetApprovedState(id);
            card.transform.SetAsLastSibling();
            ShowKhatmahOperationMessage("تم حفظ الختمة. " + resultMessage);
        }
        else
        {
            ShowKhatmahOperationMessage(resultMessage ?? "تعذّر حفظ الختمة.");
        }
        RefreshKhatmahState();
    }

    // Read persisted plans. Their settings must be re-applied by KhatmahCardUI;
    // never silently claim a new draft is an approved plan.
    public void RequestLoadApprovedKhatmahs()
    {
        if (khatmahSaveManager == null || !HasKhatmahConnection() ||
            khatmahOperationBusy || downloadingMonthPlan) return;
        StartCoroutine(LoadApprovedKhatmahsRoutine());
    }

    private IEnumerator LoadApprovedKhatmahsRoutine(bool openViewAfterLoad = false)
    {
        khatmahOperationBusy = true;
        bool loaded = false;
        JArray plans = null;
        string error = null;
        yield return StartCoroutine(khatmahSaveManager.LoadActiveKhatmahCoroutine(
            testMosqueId, testSupabaseUrl, testPublishableKey,
            (ok, rows, message) => { loaded = ok; plans = rows; error = message; }));
        khatmahOperationBusy = false;
        if (!loaded)
        {
            ShowKhatmahOperationMessage("تعذّر تحميل الختمات: " + error);
            yield break;
        }
        var activeIds = new HashSet<string>(plans.Children<JObject>()
            .Select(row => (string)row["khatmah_id"]));
        foreach (var entry in approvedKhatmahIds.ToArray())
        {
            if (activeIds.Contains(entry.Value))
                continue;
            approvedKhatmahIds.Remove(entry.Key);
            if (entry.Key == null) continue;
            entry.Key.gameObject.SetActive(false);
            Destroy(entry.Key.gameObject);
        }

        editedKhatmahIds.Clear();
        foreach (JObject row in plans.Children<JObject>())
        {
            string id = (string)row["khatmah_id"];
            int number = (int?)row["khatmah_number"] ?? 0;
            if (number < 1 || number > MaxKhatmahCount || string.IsNullOrEmpty(id)) continue;
            KhatmahCardUI target = null;
            foreach (var kv in approvedKhatmahIds)
                if (kv.Value == id) { target = kv.Key; break; }
            if (target == null)
            {
                foreach (KhatmahCardUI candidate in GetActiveKhatmahCards())
                    if (!approvedKhatmahIds.ContainsKey(candidate) &&
                        candidate.KhatmahNumber == number && !candidate.HasAnySelectedPrayer())
                    { target = candidate; break; }
            }
            if (target == null && khatmahCardPrefab != null && khatmahCardsContainer != null)
            {
                GameObject obj = Instantiate(khatmahCardPrefab, khatmahCardsContainer);
                target = obj.GetComponent<KhatmahCardUI>();
                if (target != null) target.Initialize(this, number, GetRamadanDayCount());
            }
            if (target == null) continue;
            target.Setup(number);
            var settings = row["settings"] as JObject;
            target.SetApprovedState(id, settings);
            if (settings?["readingsEdited"]?.Type == JTokenType.Boolean &&
                (bool)settings["readingsEdited"])
            {
                editedKhatmahIds.Add(id);
            }
            if (!approvedKhatmahIds.ContainsKey(target))
                target.transform.SetAsLastSibling();
            approvedKhatmahIds[target] = id;
        }
        RefreshKhatmahState();
        bool setupReachedLimit = approvedKhatmahIds.Count >= MaxKhatmahCount &&
            khatmahSetupPopup != null && khatmahSetupPopup.activeSelf;
        if (setupReachedLimit)
            CloseKhatmahSetupPopup();
        if (openViewAfterLoad || setupReachedLimit)
            OpenLoadedKhatmahsSummary(limitReached: setupReachedLimit && !openViewAfterLoad);

        Debug.Log("[Khatmah] Restored " + plans.Count + " active plan records.");
    }

    // =========================================================
    // Refresh Everything
    // =========================================================

    public void RefreshKhatmahState()
    {
        if (isRefreshingKhatmahState)
            return;

        isRefreshingKhatmahState = true;

        KhatmahCardUI[] cards =
            GetActiveKhatmahCards();

        foreach (var card in cards)
        {
            if (approvedKhatmahIds.ContainsKey(card))
                card.gameObject.SetActive(false);
        }

        if (!khatmahOperationBusy && !downloadingMonthPlan &&
            khatmahSetupPopup != null && khatmahSetupPopup.activeSelf &&
            cards.Length < MaxKhatmahCount &&
            !Array.Exists(cards, card => !approvedKhatmahIds.ContainsKey(card)))
        {
            AddKhatmahCard();
            cards = GetActiveKhatmahCards();
        }

        // ---------------------------------
        // Numbering
        // ---------------------------------

        RenumberKhatmahCards();

        // ---------------------------------
        // Availability
        // ---------------------------------

        for (int i = 0;
             i < cards.Length;
             i++)
        {
            if (cards[i] == null)
                continue;

            if (!approvedKhatmahIds.ContainsKey(cards[i]))
                cards[i].RefreshAvailability();
        }

        // ---------------------------------
        // Delete X
        // ---------------------------------

        int draftCount = 0;
        foreach (var card in cards)
        {
            if (!approvedKhatmahIds.ContainsKey(card))
                draftCount++;
        }

        bool canDelete = draftCount > 1;

        for (int i = 0;
             i < cards.Length;
             i++)
        {
            if (cards[i] == null)
                continue;

            cards[i].SetDeleteAvailable(
                canDelete || approvedKhatmahIds.ContainsKey(cards[i])
            );
        }

        // ---------------------------------
        // Add Button
        // ---------------------------------

        if (addKhatmahButton != null &&
            addKhatmahButton.GetComponentInParent<KhatmahCardUI>() != null)
        {
            Debug.LogError(
                "[Khatmah] Add Khatmah Button references a button inside a Khatmah card!",
                addKhatmahButton
            );
        }

        if (addKhatmahButton != null)
        {
            KeepAddKhatmahButtonBelowCards();
            addKhatmahButton.interactable =
                CanAddAnotherKhatmah();
        }
        TestKhatmahReadingSlots();

        isRefreshingKhatmahState = false;
        RefreshKhatmahSetupCardVisibility();
    }

    // =========================================================
    // Conflict Check
    // =========================================================

    public bool IsPrayerUsedByAnotherKhatmah(
        KhatmahCardUI requester, string prayerName)
    {
        var requestedDays = GetPrayerDays(requester, prayerName);
        if (requestedDays.Count == 0)
            return true;

        foreach (var card in GetActiveKhatmahCards())
        {
            if (card != requester && card.IsPrayerSelected(prayerName) &&
                requestedDays.Overlaps(GetPrayerDays(card, prayerName)))
                return true;
        }

        return false;
    }

    private HashSet<int> GetPrayerDays(KhatmahCardUI card, string prayerName)
    {
        var config = card.GetDistributionConfig();
        // Evaluate toggling on a prayer against the entire proposed Khatmah.
        int ramadanDays = GetRamadanDayCount();
        if (!config.selectedPrayers.Contains(prayerName))
        {
            bool wasQiyamOnly = KhatmahDistributionEngine.IsQiyamOnly(config);
            config.selectedPrayers.Add(prayerName);
            if (wasQiyamOnly != KhatmahDistributionEngine.IsQiyamOnly(config))
                card.ApplyDraftPeriod(config, ramadanDays);
            card.ApplyFirstTaraweehSetting(config);
        }
        // Plans saved with night-priority completion keep their original scope.
        var slots = card.IsApproved && card.UsesAutomaticCompletion
            ? KhatmahDistributionEngine.BuildLegacyCompletionSlots(config, ramadanDays)
            : KhatmahDistributionEngine.BuildKhatmahReadingSlots(config, ramadanDays);

        var days = new HashSet<int>();
        foreach (var slot in slots)
        {
            if (slot.prayerName == prayerName)
                days.Add(slot.day);
        }

        return days;
    }

    private bool CanCheckKhatmah(KhatmahCardUI card)
    {
        if (card == null)
            return false;

        // 1. Basic card settings
        if (!card.HasAnySelectedPrayer())
        {
            card.SetDistributionValidation(
                false,
                "اختر صلاة واحدة على الأقل."
            );
            return false;
        }

        if (!card.IsBasicSetupValid())
        {
            card.SetDistributionValidation(
                false,
                "راجع إعدادات الختمة."
            );
            return false;
        }

        // 2. Quran database
        if (khatmahQuranDatabase == null ||
            !khatmahQuranDatabase.IsReady)
        {
            card.SetDistributionValidation(
                false,
                "بيانات القرآن غير جاهزة. أعد المحاولة بعد قليل."
            );
            return false;
        }

        // 3. Ramadan date
        if (!ramadanDemoEnabled &&
            (scheduleDataManager == null ||
             !scheduleDataManager.RamadanStartConfirmed ||
             !scheduleDataManager.ConfirmedRamadanStartDate.HasValue))
        {
            card.SetDistributionValidation(
                false,
                "بانتظار اعتماد تاريخ بداية رمضان."
            );
            return false;
        }

        KhatmahDistributionConfig config =
            card.GetDistributionConfig();

        foreach (string prayerName in config.selectedPrayers)
        {
            if (IsPrayerUsedByAnotherKhatmah(card, prayerName))
            {
                card.SetDistributionValidation(
                    false,
                    "إحدى الصلوات المختارة مستخدمة في اليوم نفسه ضمن ختمة أخرى."
                );
                return false;
            }
        }

        // 4. Night prayer rakah counts
        if (config.selectedPrayers.Contains("Taraweeh") &&
            (card.TaraweehReadingRakahs < 2 ||
             card.TaraweehReadingRakahs % 2 != 0))
        {
            card.SetDistributionValidation(
                false,
                "عدد ركعات التراويح يجب أن يكون زوجيًا ولا يقل عن ركعتين."
            );
            return false;
        }

        if (config.selectedPrayers.Contains("Qiyam") &&
            (card.QiyamReadingRakahs < 2 ||
             card.QiyamReadingRakahs % 2 != 0))

        {
            card.SetDistributionValidation(
                false,
                "عدد ركعات القيام يجب أن يكون زوجيًا ولا يقل عن ركعتين."
            );
            return false;
        }

        return true;
    }

    private bool CanDistributeKhatmah(KhatmahCardUI card)
    {
        if (!CanCheckKhatmah(card))
            return false;

        var config = card.GetDistributionConfig();
        var rakahCounts = new Dictionary<string, int>
        {
            { "Taraweeh", card.TaraweehReadingRakahs },
            { "Qiyam", card.QiyamReadingRakahs }
        };

        DateTime ramadanStartDate = ramadanDemoEnabled
            ? new DateTime(2027, 2, 8)
            : scheduleDataManager.ConfirmedRamadanStartDate.Value;

        List<KhatmahAssignedReading> readings;
        string error;

        bool distributed =
            KhatmahQuranDistributionEngine.TryBuildDistribution(
                khatmahQuranDatabase,
                config,
                GetRamadanDayCount(),
                ramadanStartDate,
                rakahCounts,
                out readings,
                out error
            );

        if (!distributed)
        {
            card.SetDistributionValidation(
                false,
                string.IsNullOrEmpty(error)
                    ? "تعذّر توزيع آيات الختمة على الصلوات المختارة."
                    : error
            );
            return false;
        }

        // 6. Rakah distribution
        List<KhatmahRakahAssignment> rakahs;

        bool rakahSuccess =
            KhatmahRakahDistributionEngine.TryDistribute(
                readings,
                rakahCounts,
                out rakahs,
                out error
            );

        if (!rakahSuccess)
        {
            card.SetDistributionValidation(
                false,
                string.IsNullOrEmpty(error)
                    ? "تعذّر توزيع القراءة على الركعات."
                    : error
            );
            return false;
        }

        // 7. Both distribution engines succeeded
        card.SetDistributionValidation(
            true,
            ""
        );

        return true;
    }


    private bool CanAddAnotherKhatmah()
    {
        KhatmahCardUI[] cards =
            GetActiveKhatmahCards();


        if (cards.Length >=
            MaxKhatmahCount)
        {
            return false;
        }



        foreach (KhatmahCardUI card in cards)
        {
            if (approvedKhatmahIds.ContainsKey(card)) continue;
            if (!CanDistributeKhatmah(card))
            {
                Debug.LogWarning(
                    "[Khatmah Add] BLOCKED - Card " +
                    card.KhatmahNumber +
                    " | BasicValid=" + card.IsBasicSetupValid() +
                    " | Prayers=" +
                    string.Join(",", card.GetSelectedPrayers()) +
                    " | Start=" + card.StartDay +
                    " | End=" + card.EndDay
                );

                return false;
            }
        }



        return true;
    }

    // =========================================================
    // Get Cards
    // =========================================================

    private KhatmahCardUI[] GetActiveKhatmahCards()
    {
        if (khatmahCardsContainer == null)
            return new KhatmahCardUI[0];

        var result = new List<KhatmahCardUI>();
        foreach (var card in khatmahCardsContainer.GetComponentsInChildren<KhatmahCardUI>(true))
        {
            if (approvedKhatmahIds.ContainsKey(card))
            {
                result.Add(card);
                continue;
            }

            bool active = true;
            Transform current = card.transform;
            while (current != null && current != khatmahCardsContainer)
            {
                if (!current.gameObject.activeSelf) { active = false; break; }
                current = current.parent;
            }
            if (active) result.Add(card);
        }
        return result.ToArray();
    }


    // =========================================================
    // Renumber
    // =========================================================

    private void KeepAddKhatmahButtonBelowCards()
    {
        if (scheduleInfoButton != null && scheduleInfoButton.transform.parent == khatmahCardsContainer)
            scheduleInfoButton.transform.SetAsFirstSibling();
        if (addKhatmahButton != null && addKhatmahButton.transform.parent == khatmahCardsContainer)
            addKhatmahButton.transform.SetAsLastSibling();
    }

    private void RenumberKhatmahCards()
    {
        KeepAddKhatmahButtonBelowCards();
        var cards = GetActiveKhatmahCards();
        var approvedCards = new List<KhatmahCardUI>();
        var used = new HashSet<int>();
        foreach (var card in cards)
        {
            if (!approvedKhatmahIds.ContainsKey(card))
                continue;

            approvedCards.Add(card);
            used.Add(card.KhatmahNumber);
        }

        int displayNumber = 1;
        foreach (var card in approvedCards)
            card.SetDisplayNumber(displayNumber++);

        foreach (var card in cards)
        {
            if (approvedKhatmahIds.ContainsKey(card))
                continue;

            int number = 1;
            while (used.Contains(number))
                number++;

            card.Setup(number);
            card.SetDisplayNumber(displayNumber++);
            used.Add(number);
        }
    }


    // =========================================================
    // Initialize Existing Cards
    // =========================================================

    private void InitializeExistingCards(
        int ramadanDays)
    {
        KhatmahCardUI[] cards =
            GetActiveKhatmahCards();


        for (int i = 0;
             i < cards.Length;
             i++)
        {
            if (cards[i] == null)
                continue;


            cards[i].Initialize(
                this,
                i + 1,
                ramadanDays
            );
        }
    }


    // =========================================================
    // Ramadan Days
    // =========================================================

    private int GetRamadanDayCount()
    {
        // ==========================================
        // 1) Official confirmed dates
        // ==========================================
        if (ramadanDemoEnabled)
            return ramadanDemoDays;

        if (scheduleDataManager != null &&
            scheduleDataManager.RamadanStartConfirmed &&
            scheduleDataManager.ShawwalStartConfirmed &&
            scheduleDataManager
                .ConfirmedRamadanStartDate
                .HasValue &&
            scheduleDataManager
                .ConfirmedShawwalStartDate
                .HasValue)
        {
            DateTime ramadanStart =
                scheduleDataManager
                    .ConfirmedRamadanStartDate
                    .Value
                    .Date;

            DateTime shawwalStart =
                scheduleDataManager
                    .ConfirmedShawwalStartDate
                    .Value
                    .Date;

            int officialDays =
                (shawwalStart - ramadanStart).Days;

            if (
                officialDays == 29 ||
                officialDays == 30
            )
            {
                Debug.Log(
                    "[Khatmah] Official Ramadan length = " +
                    officialDays
                );

                return officialDays;
            }

            Debug.LogWarning(
                "[Khatmah] Official Ramadan dates " +
                "returned unexpected length = " +
                officialDays +
                ". Falling back to Umm al-Qura."
            );
        }


        // ==========================================
        // 2) Fallback: Umm al-Qura
        // ==========================================

        try
        {
            UmAlQuraCalendar calendar =
                new UmAlQuraCalendar();

            int hijriYear =
                SelectedHijriYear;

            if (hijriYear <= 0)
            {
                hijriYear =
                RamadanEvaluationClock.GetYear(
    RamadanEvaluationClock.Now
);
            }

            int days =
                calendar.GetDaysInMonth(
                    hijriYear,
                    9
                );

            days =
                Mathf.Clamp(
                    days,
                    29,
                    30
                );

            Debug.Log(
                "[Khatmah] Ramadan length from " +
                "Umm al-Qura fallback = " +
                days
            );

            return days;
        }
        catch (Exception exception)
        {
            Debug.LogWarning(
                "[Khatmah] Could not determine " +
                "Ramadan length. Defaulting to 30. " +
                exception.Message
            );

            return 30;
        }
    }


    private void ApplyRamadanDayCountToCards()
    {
        int ramadanDays =
            GetRamadanDayCount();


        KhatmahCardUI[] cards =
            GetActiveKhatmahCards();


        for (int i = 0;
             i < cards.Length;
             i++)
        {
            if (cards[i] == null)
                continue;


            if (!approvedKhatmahIds.ContainsKey(cards[i]))
                cards[i].SetRamadanDayCount(ramadanDays);
        }
    }
    public void OpenKhatmahStartPointPicker(
        KhatmahCardUI targetCard)
    {
        if (targetCard == null)
            return;

        currentStartPointTarget =
            targetCard;

        if (khatmahStartPointPickerUI != null)
        {
            khatmahStartPointPickerUI.OpenForCard(
                targetCard
            );

            return;
        }

        Debug.LogWarning(
            "[Khatmah] Start Point Picker UI is not assigned."
        );
    }
    public void CloseKhatmahStartPointPicker()
    {
        currentStartPointTarget = null;

        if (khatmahStartPointPopup != null)
        {
            khatmahStartPointPopup.SetActive(
                false
            );
        }
    }
    private void TestKhatmahReadingSlots()
    {
        // Fixed dates for testing only.
        // These are not official Ramadan dates.
        DateTime testRamadanStart = new DateTime(2027, 2, 8);

        int[] testMonthLengths = { 29, 30 };

        foreach (int monthLength in testMonthLengths)
        {
            KhatmahDistributionConfig testConfig =
                new KhatmahDistributionConfig();

            testConfig.khatmahNumber = 1;
            testConfig.startDay = 1;

            testConfig.selectedPrayers =
                new List<string>
                {
                "Fajr",
                "Taraweeh",
                "Qiyam"
                };

            List<KhatmahReadingSlot> slots =
                KhatmahDistributionEngine.BuildReadingSlots(
                    testConfig,
                    monthLength,
                    testRamadanStart
                );

            Debug.Log(
                "[Khatmah Boundary Test] Ramadan Days = " +
                monthLength +
                " | Total Slots = " +
                slots.Count
            );

            foreach (KhatmahReadingSlot slot in slots)
            {
                // Focus on boundary days.
                if (slot.day != 1 &&
                    slot.day != 2 &&
                    slot.day != 20 &&
                    slot.day != 21 &&
                    slot.day < monthLength - 1)
                {
                    continue;
                }

                Debug.Log(
                    "[Khatmah Boundary Test] " +
                    "Day = " + slot.day +
                    " | Prayer = " + slot.prayerName +
                    " | Gregorian = " +
                    slot.gregorianDate.ToString("yyyy-MM-dd") +
                    " | PreRamadanNight = " +
                    slot.isPreRamadanNight
                );
            }
        }
    }


    public void SetRamadanDemoMode(bool enabled, int days = 30)
    {
        ramadanDemoEnabled = enabled;
        ramadanDemoDays = Mathf.Clamp(days, 29, 30);

        if (imamSchedulePageUI != null)
        {
            if (enabled)
                imamSchedulePageUI.SetRamadanLengthDemo(ramadanDemoDays);
            else
                imamSchedulePageUI.SetRamadanAnnouncementDemo(false);
        }

        RefreshKhatmahSetupCardVisibility();
        if (enabled && monthlySchedulePanel != null && monthlySchedulePanel.activeInHierarchy)
            RequestLoadApprovedKhatmahs();
    }


    private void RefreshKhatmahSetupCardVisibility()
    {
        if (khatmahSetupCard == null)
            return;

        bool show = ramadanDemoEnabled;

        if (!show &&
            scheduleDataManager != null &&
            scheduleDataManager.RamadanStartConfirmed &&
            scheduleDataManager.ConfirmedRamadanStartDate.HasValue)
        {
            DateTime start =
                scheduleDataManager.ConfirmedRamadanStartDate.Value.Date;

            DateTime today = RamadanEvaluationClock.Today;
            DateTime endExclusive =
                start.AddDays(30);

            if (scheduleDataManager.ShawwalStartConfirmed &&
                scheduleDataManager.ConfirmedShawwalStartDate.HasValue)
            {
                DateTime shawwal =
                    scheduleDataManager.ConfirmedShawwalStartDate.Value.Date;

                int days = (shawwal - start).Days;

                if (days == 29 || days == 30)
                    endExclusive = shawwal;
            }

            show =
                today >= start.AddDays(-1) &&
                today < endExclusive;
        }
        bool hasApprovedKhatmahs = approvedKhatmahIds.Count > 0;
        if (khatmahSetupDescriptionText != null)
            khatmahSetupDescriptionText.gameObject.SetActive(show && !hasApprovedKhatmahs);

        bool showWarning = show && editedKhatmahIds.Count > 0;
        if (editedKhatmahWarningButton != null)
            editedKhatmahWarningButton.gameObject.SetActive(showWarning);
        if (!showWarning)
            CloseEditedKhatmahWarning();

        khatmahSetupCard.SetActive(show);

        if (viewLoadedKhatmahsButton != null)
            viewLoadedKhatmahsButton.gameObject.SetActive(
                show && hasApprovedKhatmahs && deleteKhatmahsButton == null);

        if (deleteKhatmahsButton != null)
        {
            deleteKhatmahsButton.gameObject.SetActive(
                show && approvedKhatmahIds.Count > 0);
        }
        UpdateMonthlyScrollTop(show);
    }
    private void UpdateMonthlyScrollTop(bool showKhatmahCard)
    {
        if (monthlyScheduleScrollRect == null && monthlySchedulePanel != null)
            monthlyScheduleScrollRect = monthlySchedulePanel.transform.Find("Scroll View") as RectTransform;
        if (monthlyScheduleScrollRect == null || !(monthlyScheduleScrollRect.parent is RectTransform parent))
            return;

        RectTransform upperElement = showKhatmahCard
            ? khatmahSetupCard.transform as RectTransform
            : parent.Find("MonthHeader") as RectTransform;
        if (upperElement == null)
            return;

        // Measure the blocking element itself, excluding its decorative children.
        Rect bounds = upperElement.rect;
        float left = parent.InverseTransformPoint(
            upperElement.TransformPoint(new Vector3(bounds.xMin, bounds.yMin))).y;
        float right = parent.InverseTransformPoint(
            upperElement.TransformPoint(new Vector3(bounds.xMax, bounds.yMin))).y;
        float top = Mathf.Min(left, right) - calendarTopGap;
        if (showKhatmahCard)
        {
            // These optional buttons are separate scene siblings, so include their row
            // in the space reserved above the calendar.
            int count = IsExternalCalendarAction(viewLoadedKhatmahsButton, parent) ? 1 : 0;
            if (IsExternalCalendarAction(deleteKhatmahsButton, parent))
                count++;
            if (count > 0)
            {
                float width = Mathf.Min(530f, (parent.rect.width - 24f * (count + 1)) / count);
                const float height = 84f;
                float rowWidth = count * width + (count - 1) * 24f;
                float x = (parent.rect.width - rowWidth) * 0.5f;
                float inset = parent.rect.yMax - top;
                PositionCalendarAction(viewLoadedKhatmahsButton, parent, inset, width, height, ref x);
                PositionCalendarAction(deleteKhatmahsButton, parent, inset, width, height, ref x);
                top -= height + calendarTopGap;
            }
        }

        // Move only the upper edge. The scroll viewport keeps its existing bottom.
        Vector2 offset = monthlyScheduleScrollRect.offsetMax;
        offset.y = top - Mathf.Lerp(parent.rect.yMin, parent.rect.yMax, monthlyScheduleScrollRect.anchorMax.y);
        monthlyScheduleScrollRect.offsetMax = offset;
    }

    private static bool IsExternalCalendarAction(Button button, RectTransform parent) =>
        button != null && button.transform.parent == parent && button.gameObject.activeSelf;

    private static void PositionCalendarAction(
        Button button, RectTransform parent, float top, float width, float height, ref float left)
    {
        if (!IsExternalCalendarAction(button, parent) ||
            !(button.transform is RectTransform rect))
            return;

        rect.localScale = Vector3.one;
        rect.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Left, left, width);
        rect.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Top, top, height);
        left += width + 24f;
    }

    [ContextMenu("TEST - Prepare All Khatmah Plans")]
    private void TestPrepareAllKhatmahPlans()
    {
        if (khatmahSaveManager == null)
        {
            Debug.LogError("[Khatmah Prepare] Save Manager is missing.");
            return;
        }

        if (!ramadanDemoEnabled &&
            (scheduleDataManager == null ||
             !scheduleDataManager.RamadanStartConfirmed ||
             !scheduleDataManager.ConfirmedRamadanStartDate.HasValue))
        {
            Debug.LogWarning(
                "[Khatmah Prepare] Ramadan start is not confirmed.");
            return;
        }

        DateTime ramadanStartDate = ramadanDemoEnabled
            ? new DateTime(2027, 2, 8)
            : scheduleDataManager.ConfirmedRamadanStartDate.Value;

        KhatmahCardUI[] cards = GetActiveKhatmahCards();

        if (cards.Length == 0)
        {
            Debug.LogWarning("[Khatmah Prepare] No Khatmah cards.");
            return;
        }

        List<KhatmahSavePlan> plans = new List<KhatmahSavePlan>();

        foreach (KhatmahCardUI card in cards)
        {
            KhatmahSavePlan plan;
            string error;

            if (!khatmahSaveManager.TryPreparePlan(
                    card,
                    GetRamadanDayCount(),
                    ramadanStartDate,
                    out plan,
                    out error))
            {
                Debug.LogError(
                    "[Khatmah Prepare] FAILED | Khatmah=" +
                    card.KhatmahNumber + " | " + error);
                return;
            }

            plans.Add(plan);
        }


        Debug.Log(
            "[Khatmah Prepare] ALL READY | Plans=" + plans.Count
        );

        // Supabase check is optional and read-only.
        if (!testSupabaseCheck)
            return;

        if (testMosqueId <= 0 ||
            string.IsNullOrWhiteSpace(testSupabaseUrl) ||
            string.IsNullOrWhiteSpace(testPublishableKey))
        {
            Debug.LogError(
                "[Khatmah Check] Missing Supabase test settings."
            );
            return;
        }

        foreach (KhatmahSavePlan plan in plans)
        {
            KhatmahSaveBatch batch;
            string batchError;

            if (!khatmahSaveManager.TryBuildSaveBatch(
                plan,
                out batch,
                out batchError))
            {
                Debug.LogError(
                    "[Khatmah Check] Batch failed: " + batchError
                );
                return;
            }

            StartCoroutine(
                khatmahSaveManager.CheckSaveBatchCoroutine(
                    batch,
                    testMosqueId,
                    testSupabaseUrl,
                    testPublishableKey
                )
            );
        }

    }
    [ContextMenu("TEST - Khatmah Dates And Times")]
    private void TestKhatmahDatesAndTimes()
    {
        if (!Application.isPlaying)
            return;

        StartCoroutine(TestKhatmahDatesAndTimesRoutine());
    }

    private IEnumerator TestKhatmahDatesAndTimesRoutine()
    {
        if (khatmahSaveManager == null)
        {
            Debug.LogError("[Khatmah Dates] Save Manager missing.");
            yield break;
        }

        if (!ramadanDemoEnabled &&
            (scheduleDataManager == null ||
             !scheduleDataManager.RamadanStartConfirmed ||
             !scheduleDataManager.ConfirmedRamadanStartDate.HasValue))
        {
            Debug.LogError("[Khatmah Dates] Enable Ramadan demo.");
            yield break;
        }

        DateTime start = ramadanDemoEnabled
            ? new DateTime(2027, 2, 8)
            : scheduleDataManager.ConfirmedRamadanStartDate.Value;

        foreach (var card in GetActiveKhatmahCards())
        {
            KhatmahSavePlan plan;
            KhatmahSaveBatch batch;
            string error;

            if (!khatmahSaveManager.TryPreparePlan(
                    card, GetRamadanDayCount(), start,
                    out plan, out error))
            {
                Debug.LogError("[Khatmah Dates] " + error);
                yield break;
            }

            if (!khatmahSaveManager.TryBuildSaveBatch(
                    plan, out batch, out error))
            {
                Debug.LogError("[Khatmah Dates] " + error);
                yield break;
            }

            bool timesReady = false;

            yield return StartCoroutine(
                khatmahSaveManager.PrepareBatchTimesCoroutine(
                    batch, ok => timesReady = ok
                )
            );

            if (!timesReady)
            {
                Debug.LogError("[Khatmah Dates] Times preparation failed.");
                yield break;
            }

            foreach (var prayer in batch.prayers)
            {
                Debug.Log(
                    "[Khatmah Dates] " +
                    prayer.gregorianDate.ToString("yyyy-MM-dd") +
                    " | Hijri=" + prayer.targetHijriYear +
                    "/" + prayer.targetHijriMonth +
                    "/" + prayer.targetHijriDay +
                    " | RamadanDay=" + prayer.ramadanDay +
                    " | " + prayer.prayerName +
                    " | Time=" + prayer.prayerTime
                );
            }
        }

        Debug.Log("[Khatmah Dates] ALL READY - No database writes.");
    }
    private bool downloadingMonthPlan;

    public void DownloadMonthKhatmahPlans()
    {
        var drafts = new List<KhatmahCardUI>();
        foreach (var card in GetActiveKhatmahCards())
            if (!approvedKhatmahIds.ContainsKey(card)) drafts.Add(card);
        ShowDownloadConfirmation(drafts);
    }

    private IEnumerator DownloadMonthKhatmahPlansRoutine(
        List<PreparedKhatmahDownload> prepared, long mosqueId, string supabaseUrl, string publishableKey)
    {
        downloadingMonthPlan = true;
        khatmahOperationBusy = true;
        GlobalUIManager ui = GlobalUIManager.Instance;
        bool allSaved = false;
        bool anySaved = false;
        try
        {
            if (ui != null) { ui.AcquireLoading(this); ui.ShowLoading("جاري تحميل الختمات..."); }
            foreach (var item in prepared)
            {
                if (item.card == null || approvedKhatmahIds.ContainsKey(item.card)) yield break;
                yield return StartCoroutine(DownloadKhatmahRoutine(
                    item.card, item.batch, mosqueId, supabaseUrl, publishableKey));
                if (!approvedKhatmahIds.ContainsKey(item.card)) yield break;
                anySaved = true;
            }
            allSaved = true;
            CloseKhatmahSetupPopup();
            ShowKhatmahOperationMessage("تم حفظ الختمات.");
        }
        finally
        {
            downloadingMonthPlan = false;
            khatmahOperationBusy = false;
            if (ui != null) ui.ReleaseLoading(this);
            if (!allSaved)
                ShowKhatmahOperationMessage("لم يكتمل حفظ الختمات. أعد المحاولة.");
            if (!allSaved && khatmahDownloadFailedPopup != null)
            {
                khatmahDownloadFailedPopup.transform.SetAsLastSibling();
                khatmahDownloadFailedPopup.SetActive(true);
            }
            RefreshKhatmahState();
            if (anySaved)
            {
                imamSchedulePageUI?.RefreshPrayerPlanStatusesAfterSave();
                monthlyCalendarUI?.RefreshAfterPrayerPlansChanged();
            }
        }
        if (allSaved) OpenLoadedKhatmahsSummary();
    }
    public void OpenLoadedKhatmahsForView()
    {
        if (khatmahOperationBusy || downloadingMonthPlan)
        {
            ShowKhatmahOperationMessage("هناك عملية قيد التنفيذ.");
            return;
        }

        if (khatmahSaveManager != null && HasKhatmahConnection())
        {
            StartCoroutine(LoadApprovedKhatmahsRoutine(openViewAfterLoad: true));
            return;
        }

        OpenLoadedKhatmahsSummary();
    }

    public void OpenLoadedKhatmahsForDelete()
    {
        OpenLoadedKhatmahsForView();
    }

    private void SetLoadedKhatmahWarningVisible(int index, bool visible)
    {
        if (loadedKhatmahWarningButtons == null ||
            index >= loadedKhatmahWarningButtons.Length ||
            loadedKhatmahWarningButtons[index] == null)
            return;

        loadedKhatmahWarningButtons[index].gameObject.SetActive(visible);
    }

    private void OpenLoadedKhatmahsSummary(bool limitReached = false)
    {
        if (khatmahOperationBusy || downloadingMonthPlan)
        {
            ShowKhatmahOperationMessage("هناك عملية قيد التنفيذ.");
            return;
        }

        if (khatmahSummaryPopup == null)
            return;

        var savedCards = new List<KhatmahCardUI>();

        foreach (var card in GetActiveKhatmahCards())
        {
            if (card != null && approvedKhatmahIds.ContainsKey(card))
                savedCards.Add(card);
        }

        savedCards.Sort(
            (a, b) => a.DisplayNumber.CompareTo(b.DisplayNumber)
        );

        if (savedCards.Count == 0)
        {
            ShowKhatmahOperationMessage("لا توجد بطاقات ختمة.");
            return;
        }

        if (khatmahLimitMessage != null)
        {
            var messageText = khatmahLimitMessage.GetComponent<RTLTMPro.RTLTextMeshPro>();
            if (messageText != null)
                messageText.text = "بلغت الحد الأقصى للختمات (٣ ختمات)";

            khatmahLimitMessage.SetActive(limitReached);
        }
        ShowKhatmahOperationMessage("بلغت الحد الأقصى للختمات وهو ٣.");

        khatmahSummaryPopup.Begin(limitReached
            ? KhatmahSummaryPopupUI.PopupMode.ViewOnly
            : KhatmahSummaryPopupUI.PopupMode.Delete);
        for (int i = 0; i < MaxKhatmahCount; i++)
        {
            if (i >= savedCards.Count)
            {
                SetLoadedKhatmahWarningVisible(i, false);
                continue;
            }

            KhatmahCardUI selectedCard = savedCards[i];
            bool hasEditedReading = approvedKhatmahIds.TryGetValue(selectedCard, out string khatmahId) &&
                editedKhatmahIds.Contains(khatmahId);

            khatmahSummaryPopup.SetCard(
                i,
                "الختمة " + selectedCard.DisplayNumber,
                BuildKhatmahSummary(selectedCard),
                limitReached ? "" : "حذف",
                !limitReached,
                false,
                limitReached ? null : (Action)(() => RequestDeleteKhatmah(selectedCard))
            );
            SetLoadedKhatmahWarningVisible(i, hasEditedReading);
        }
    }
    private string GetSummaryPrayerNames(KhatmahCardUI card)
    {
        var names = new List<string>();

        foreach (string prayer in card.GetSelectedPrayers())
        {
            switch (prayer)
            {
                case "Fajr": names.Add("الفجر"); break;
                case "Dhuhr": names.Add("الظهر"); break;
                case "Asr": names.Add("العصر"); break;
                case "Maghrib": names.Add("المغرب"); break;
                case "Isha": names.Add("العشاء"); break;
                case "Taraweeh": names.Add("التراويح"); break;
                case "Qiyam": names.Add("القيام"); break;
                default: names.Add(prayer); break;
            }
        }

        return string.Join("، ", names);
    }


    private sealed class PreparedKhatmahDownload
    {
        public KhatmahCardUI card;
        public KhatmahSaveBatch batch;
        public string fingerprint;
        public bool heavyReading;
    }

    private string BuildKhatmahSummary(KhatmahCardUI card)
    {
        string summary =
                "الفترة المختارة: من يوم " + FormatKhatmahDay(card.StartDay) +
                " إلى يوم " + FormatKhatmahDay(card.EndDay) + " رمضان\n" +
                "بداية القراءة: " + KhatmahCardUI.FormatSurahName(card.StartSurahName) +
                "، آية " + card.StartAyahNumber + "\n" +
                "الصلوات: " +
GetSummaryPrayerNames(card);

        var selectedPrayers = card.GetSelectedPrayers();

        if (selectedPrayers.Contains("Taraweeh"))
        {
            summary += "\nتسليمات التراويح: " +
                (card.TaraweehReadingRakahs / 2);
        }

        if (selectedPrayers.Contains("Qiyam"))
        {
            summary += "\nتسليمات القيام: " +
                (card.QiyamReadingRakahs / 2);
        }
        return summary;
    }

    internal bool IsNight30Available()
    {
        if (ramadanDemoEnabled)
            return ramadanDemoDays == 30;

        return scheduleDataManager != null &&
            scheduleDataManager.RamadanStartConfirmed && scheduleDataManager.ShawwalStartConfirmed &&
            scheduleDataManager.ConfirmedRamadanStartDate is DateTime start &&
            scheduleDataManager.ConfirmedShawwalStartDate is DateTime end &&
            (end.Date - start.Date).Days == 30;
    }

    internal bool IsFirstTaraweehAvailable(KhatmahCardUI requester)
    {
        if (!KhatmahDistributionEngine.IsFirstTaraweehDateSupported(GetKhatmahDownloadContext().start))
            return false;

        KhatmahCardUI firstDraft = null;
        foreach (var card in GetActiveKhatmahCards())
        {
            if (!card.WantsFirstTaraweeh)
                continue;
            if (card.IsApproved)
                return card == requester;

            firstDraft ??= card;
        }

        return firstDraft == null || firstDraft == requester;
    }


    private void FocusInvalidKhatmah(KhatmahCardUI card)
    {
        if (card == null)
            return;

        if (khatmahSetupPopup != null)
            khatmahSetupPopup.SetActive(true);

        Canvas.ForceUpdateCanvases();
        var scroll = card.GetComponentInParent<ScrollRect>();
        if (scroll != null && scroll.content != null && scroll.viewport != null &&
            card.transform is RectTransform cardRect)
        {
            RectTransform viewport = scroll.viewport;
            Bounds content = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, scroll.content);
            Bounds target = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, cardRect);
            float hidden = content.size.y - viewport.rect.height;
            if (hidden > 0f)
            {
                scroll.StopMovement();
                scroll.verticalNormalizedPosition = Mathf.Clamp01(
                    scroll.verticalNormalizedPosition - (target.max.y - viewport.rect.yMax + 8f) / hidden);
            }
        }

        card.PulseValidationBorder();
    }

    private string KhatmahFingerprint(KhatmahCardUI card)
    {
        return Newtonsoft.Json.JsonConvert.SerializeObject(card.GetDistributionConfig()) + "|" +
            card.TaraweehReadingRakahs + "|" + card.QiyamReadingRakahs;
    }

    private bool HasHeavyReading(
        KhatmahSaveBatch batch, Dictionary<(int surah, int ayah), int> ayahPages)
    {
        var pages = new HashSet<int>();
        foreach (var prayer in batch.prayers)
        {
            foreach (var rakah in prayer.rakahs)
            {
                pages.Clear();
                foreach (var range in rakah.ranges)
                {
                    for (int ayah = range.startAyah; ayah <= range.endAyah; ayah++)
                    {
                        if (ayahPages.TryGetValue((range.surahNumber, ayah), out int page) &&
                            page > 0)
                        {
                            pages.Add(page);
                        }
                    }

                    if (pages.Count > heavyReadingPagesPerRakah)
                        return true;
                }
            }
        }

        return false;
    }

    private (long mosqueId, string supabaseUrl, string publishableKey, DateTime? start, int days,
        bool demoEnabled, bool editorTest, bool evaluationEnabled) GetKhatmahDownloadContext()
    {
        bool editorTest = CanSaveEditorKhatmahTest();
        DateTime? start = editorTest ? new DateTime(2027, 2, 8) :
            scheduleDataManager != null && scheduleDataManager.RamadanStartConfirmed
                ? scheduleDataManager.ConfirmedRamadanStartDate?.Date
                : null;
        return (testMosqueId, testSupabaseUrl, testPublishableKey, start, GetRamadanDayCount(),
            ramadanDemoEnabled, editorTest, RamadanEvaluationClock.IsEnabled);
    }

    private static string FormatKhatmahDay(int day)
    {
        var digits = day.ToString(CultureInfo.InvariantCulture).ToCharArray();
        for (int i = 0; i < digits.Length; i++)
            digits[i] = (char)('\u0660' + digits[i] - '0');
        return new string(digits);
    }

    internal static string DescribeKhatmahCompletion(KhatmahReadingSlot slot)
    {
        if (slot.prayerName == "Taraweeh" || slot.prayerName == "Qiyam")
        {
            string prayer = slot.prayerName == "Taraweeh" ? "تراويح" : "قيام";
            return slot.isPreRamadanNight
                ? "آخر قراءة في تراويح ليلة ١، ضمن آخر يوم من شعبان."
                : $"آخر قراءة في {prayer} ليلة {FormatKhatmahDay(slot.day + 1)}، ضمن يوم {FormatKhatmahDay(slot.day)} رمضان.";
        }

        string name = slot.prayerName switch
        {
            "Fajr" => "الفجر",
            "Dhuhr" => "الظهر",
            "Asr" => "العصر",
            "Maghrib" => "المغرب",
            "Isha" => "العشاء",
            _ => slot.prayerName
        };
        return $"آخر قراءة في صلاة {name} يوم {FormatKhatmahDay(slot.day)} رمضان.";
    }

    private void ShowDownloadConfirmation(List<KhatmahCardUI> drafts)
    {
        if (khatmahOperationBusy || downloadingMonthPlan)
        { ShowKhatmahOperationMessage("هناك عملية قيد التنفيذ."); return; }
        if (!gameObject.activeInHierarchy) return;
        foreach (var card in drafts)
        {
            if (card == null || card.IsBasicSetupValid())
                continue;

            card.RefreshLiveValidation();
            FocusInvalidKhatmah(card);
            return;
        }

        if (khatmahSummaryPopup == null || khatmahSaveManager == null || !HasKhatmahConnection())
        { ShowKhatmahOperationMessage("إعدادات حفظ الختمة غير مكتملة."); return; }
        var context = GetKhatmahDownloadContext();
        if (context.demoEnabled && !context.editorTest)
        { ShowKhatmahOperationMessage("لا يمكن حفظ الختمة في وضع المحاكاة."); return; }
        if (!context.start.HasValue)
        { ShowKhatmahOperationMessage("بانتظار اعتماد تاريخ بداية رمضان."); return; }
        if (drafts.Count == 0)
        { ShowKhatmahOperationMessage("لا توجد ختمات جاهزة للمعاينة."); return; }
        if (approvedKhatmahIds.Count + drafts.Count > MaxKhatmahCount)
        { ShowKhatmahOperationMessage("بلغت الحد الأقصى لعدد الختمات."); return; }

        RenumberKhatmahCards();
        var prepared = new List<PreparedKhatmahDownload>();
        var snapshots = new List<(string summary, bool hasShortReading)>();
        KhatmahQuranDistributionEngine.QuranSnapshot snapshot = null;
        foreach (var card in drafts)
        {
            if (card == null || approvedKhatmahIds.ContainsKey(card) || !CanCheckKhatmah(card))
            { FocusInvalidKhatmah(card); ShowKhatmahOperationMessage("راجع البطاقة المحددة قبل التحميل."); return; }

            snapshot = snapshot ?? KhatmahQuranDistributionEngine.ReadQuranSnapshot(khatmahQuranDatabase);
            if (snapshot == null)
            {
                const string error = "تعذّر تحميل آيات القرآن.";
                card.SetDistributionValidation(false, error);
                ShowKhatmahOperationMessage(error);
                return;
            }

            if (!khatmahSaveManager.TryPreparePlan(card, context.days, context.start.Value, out var plan, out var planError, snapshot) ||
                !khatmahSaveManager.TryBuildSaveBatch(plan, out var batch, out planError))
            {
                card.SetDistributionValidation(false, planError);
                ShowKhatmahOperationMessage(planError);
                FocusInvalidKhatmah(card);
                return;
            }
            card.SetDistributionValidation(true, "");
            prepared.Add(new PreparedKhatmahDownload
            {
                card = card,
                batch = batch,
                fingerprint = KhatmahFingerprint(card)
            });
            bool hasShortReading = plan.rakahs.Count > 0 && plan.rakahs.All(rakah =>
            {
                int ayahCount = rakah.ranges.Sum(range => range.endAyah - range.startAyah + 1);
                return ayahCount > 0 && ayahCount <= shortReadingMaxAyahsPerRakah;
            });
            snapshots.Add((BuildKhatmahSummary(card) + "\n" +
                DescribeKhatmahCompletion(plan.readings[plan.readings.Count - 1].slot), hasShortReading));
        }
        for (int i = 0; i < MaxKhatmahCount; i++)
            SetLoadedKhatmahWarningVisible(i, false);

        if (khatmahLimitMessage != null)
        {
            var messageText = khatmahLimitMessage.GetComponent<RTLTMPro.RTLTextMeshPro>(); if (messageText != null)
                messageText.text = "راجع معاينة الختمات قبل الحفظ.";

            khatmahLimitMessage.SetActive(true);
        }

        bool consumed = false;
        khatmahSummaryPopup.Begin(KhatmahSummaryPopupUI.PopupMode.ConfirmDownload, () =>
        {
            if (consumed || khatmahOperationBusy || downloadingMonthPlan) return;
            consumed = true;
            const string staleMessage = "تغيّرت بيانات الخطة. أعد عرض المعاينة قبل الحفظ.";
            if (!HasKhatmahConnection() || context != GetKhatmahDownloadContext() ||
                approvedKhatmahIds.Count + prepared.Count > MaxKhatmahCount)
            { ShowKhatmahOperationMessage(staleMessage); return; }

            var activeCards = GetActiveKhatmahCards();
            foreach (var item in prepared)
            {
                if (item.card == null || !Array.Exists(activeCards, card => card == item.card) ||
                    approvedKhatmahIds.ContainsKey(item.card) ||
                    item.fingerprint != KhatmahFingerprint(item.card) || !CanCheckKhatmah(item.card))
                { ShowKhatmahOperationMessage(staleMessage); return; }
            }
            StartCoroutine(DownloadMonthKhatmahPlansRoutine(
                prepared, context.mosqueId, context.supabaseUrl, context.publishableKey));
        });
        for (int i = 0; i < prepared.Count; i++)
        {
            var (summary, hasShortReading) = snapshots[i];
            khatmahSummaryPopup.SetCard(i, "الختمة " + prepared[i].card.DisplayNumber,
                summary, hasShortReading ? "القراءة قصيرة" : "",
                false, hasShortReading);
        }
    }
    public void ApplyRamadanEvaluation()
    {
        SetRamadanDemoMode(
            RamadanEvaluationClock.IsEnabled,
            RamadanEvaluationClock.RamadanDays
        );
    }
    public bool IsMonthlyScheduleOpen =>
        monthlySchedulePanel != null && monthlySchedulePanel.activeInHierarchy;

    public bool CanChangeRamadanEvaluation
    {
        get
        {
            string reason = null;

            if (monthlySchedulePanel == null)
                reason = "لوحة الجدول الشهري غير متاحة.";
            else if (khatmahOperationBusy)
                reason = "اختر مسجدًا قبل المتابعة.";
            else if (downloadingMonthPlan)
                reason = "تحميل خطة الشهر قيد التنفيذ.";
            else if (awaitingDeleteConfirmation != null)
                reason = "تأكيد الحذف قيد الانتظار.";
            else if (approvedDeleteConfirmationPopup != null &&
                     approvedDeleteConfirmationPopup.activeInHierarchy)
                reason = "نافذة تأكيد الحذف مفتوحة.";
            else if (khatmahSummaryPopup != null &&
               khatmahSummaryPopup.IsOpen)
                reason = "نافذة معاينة الختمة مفتوحة.";

            if (reason != null)
            {
                Debug.Log("[Ramadan Test] Blocked: " + reason);
                return false;
            }

            return true;
        }
    }
}
