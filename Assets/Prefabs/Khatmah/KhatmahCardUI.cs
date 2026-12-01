using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

public class KhatmahCardUI : MonoBehaviour
{
    // =========================================================
    // Owner
    // =========================================================

    [Header("Start Point")]
    [SerializeField] private Button startPointButton;


    private MonthlyScheduleUI owner;


    // =========================================================
    // Khatmah
    // =========================================================

    [Header("Khatmah")]
    [SerializeField]
    private RTLTMPro.RTLTextMeshPro khatmahTitleText;

    [SerializeField]
    private Button deleteButton;


    public int KhatmahNumber { get; private set; }
    public int DisplayNumber { get; private set; }

    [Header("Approved Khatmah Layout")]
    [SerializeField] private GameObject editableSettingsRoot;
    [SerializeField] private GameObject approvedSummaryRoot;
    [SerializeField] private RTLTMPro.RTLTextMeshPro approvedSummaryText;
    [SerializeField] private Button downloadPlanButton;
    [SerializeField] private RTLTMPro.RTLTextMeshPro overwriteWarningText;

    public bool IsApproved { get; private set; }
    public string ApprovedKhatmahId { get; private set; }
    public bool UsesAutomaticCompletion { get; private set; }

    // Called only after an authenticated save succeeds, or a saved plan is loaded.
    [ContextMenu("TEST - Start Minus")]
    private void TestStartMinus()
    {
        Debug.Log(
            $"[MinusTest] Before={startDay} " +
            $"Interactable={minusStartDayButton.interactable} " +
            $"CanInteract={minusStartDayButton.IsInteractable()}",
            gameObject
        );

        minusStartDayButton.onClick.Invoke();

        Debug.Log($"[MinusTest] After={startDay}", gameObject);
    }
    public void SetApprovedState(
        string khatmahId, JObject settings = null, bool usesAutomaticCompletion = false)
    {
        EnsureUIInitialized();
        if (string.IsNullOrWhiteSpace(khatmahId)) return;
        if (settings != null) RestoreApprovedSettings(settings);
        else savedNight30 = owner != null && owner.IsNight30Available();
        ApprovedKhatmahId = khatmahId;
        UsesAutomaticCompletion = usesAutomaticCompletion ||
            (bool?)settings?["usesAutomaticCompletion"] == true;
        IsApproved = true;
        RefreshApprovalLayout();
    }

    public void SetDraftState()
    {
        ApprovedKhatmahId = null;
        IsApproved = false;
        includeFirstTaraweeh = true;
        RefreshApprovalLayout();
        RefreshAvailability();
    }

    private void RefreshApprovalLayout()
    {
        if (editableSettingsRoot != null)
            editableSettingsRoot.SetActive(!IsApproved);
        if (approvedSummaryRoot != null)
            approvedSummaryRoot.SetActive(IsApproved);
        if (downloadPlanButton != null)
            downloadPlanButton.gameObject.SetActive(!IsApproved);
        if (overwriteWarningText != null)
            overwriteWarningText.gameObject.SetActive(!IsApproved);
        if (IsApproved && approvedSummaryText != null)
        {
            var selected = GetSelectedPrayers();
            string prayers = selected.Count == 0 ? "بلا صلوات" : string.Join("، ", selected);
            approvedSummaryText.text =
                "الختمة المحفوظة\n" +
                "الفترة: " + StartDay + "-" + EndDay + " رمضان\n" +
                "الصلوات: " + prayers + "\n" +
                "بداية القراءة: " + FormatSurahName(StartSurahName) + "، الآية " + StartAyahNumber +
                (IsPrayerSelected("Taraweeh") ? "\nتسليمات التراويح: " + taraweehTasleemCount : "") +
                (IsPrayerSelected("Qiyam") ? "\nتسليمات القيام: " + qiyamTasleemCount : "");
        }
        // Saved card must always allow the delete-confirmation flow.
        if (IsApproved) SetDeleteAvailable(true);
    }

    private void RestoreApprovedSettings(JObject settings)
    {
        JObject d = settings["distribution"] as JObject;
        if (d == null) return;
        startDay = Mathf.Clamp((int?)d["startDay"] ?? startDay, 1, 29);
        endDay = Mathf.Clamp((int?)d["endDay"] ?? endDay, startDay, 30);
        // Old saved plans included the first night without an explicit setting.
        includeFirstTaraweeh = (bool?)d["includeFirstTaraweeh"] ?? true;
        savedNight30 = (bool?)d["allowNight30"] ?? false;
        StartSurahNumber = (int?)d["startSurahNumber"] ?? StartSurahNumber;
        StartSurahName = DefaultSurahNameForSavedSelection(StartSurahNumber,
            (string)d["startSurahName"] ?? StartSurahName);
        StartAyahNumber = (int?)d["startAyahNumber"] ?? StartAyahNumber;
        selectedLightFardPages = Mathf.Clamp((int?)d["lightFardPages"] ?? selectedLightFardPages, 1, 4);
        SetPageSelectionWithoutNotify(selectedLightFardPages);
        SetToggleWithoutNotify(lightFardReadingToggle,
            (bool?)d["lightFardReadingEnabled"] ?? false);
        var selected = new HashSet<string>();
        JArray p = d["selectedPrayers"] as JArray;
        if (p != null) foreach (JToken v in p) selected.Add(v.ToString());
        foreach (string prayer in new[] { "Fajr", "Dhuhr", "Asr", "Maghrib", "Isha", "Taraweeh", "Qiyam" })
            SetToggleWithoutNotify(GetPrayerToggle(prayer), selected.Contains(prayer));
        SetToggleWithoutNotify(allFardPrayersToggle,
            selected.Contains("Fajr") && selected.Contains("Dhuhr") &&
            selected.Contains("Asr") && selected.Contains("Maghrib") && selected.Contains("Isha"));
        taraweehTasleemCount = (int?)settings["taraweehTasleemCount"] ?? taraweehTasleemCount;
        qiyamTasleemCount = (int?)settings["qiyamTasleemCount"] ?? qiyamTasleemCount;
        UpdateDayControls();
        UpdateStartPointUI();
        UpdateAllSwitchVisuals();
    }

    private void OnDownloadPlanPressed()
    {
        if (!IsApproved && owner != null) owner.RequestDownloadKhatmah(this);
    }



    // =========================================================
    // Start Day
    // =========================================================

    [Header("Start Day")]
    [SerializeField] private Button minusStartDayButton;
    [SerializeField] private Button plusStartDayButton;


    [Header("Reading Distribution")]
    [SerializeField]
    private Toggle lightFardReadingToggle;

    public bool LightFardReadingEnabled =>
        lightFardReadingToggle != null &&
        lightFardReadingToggle.isOn;

    // ?
    // ?
    // ?
    [SerializeField]
    private TMP_Text startDayValueText;
    [SerializeField] private RTLTMPro.RTLTextMeshPro startDayTitleText;

    private int startDay = 1;
    private int maxRamadanDay = 30;

    public int StartDay => startDay;

    [Header("End Day")]
    [SerializeField] private Button minusEndDayButton;
    [SerializeField] private Button plusEndDayButton;
    [SerializeField] private TMP_Text endDayValueText;
    [SerializeField] private RTLTMPro.RTLTextMeshPro endDayTitleText;

    [Header("First Taraweeh Option")]
    [SerializeField] private GameObject firstTaraweehOptionRoot;
    [SerializeField] private Toggle includeFirstTaraweehToggle;
    private bool includeFirstTaraweeh = true;
    private bool savedNight30;
    internal bool WantsFirstTaraweeh => includeFirstTaraweeh && StartDay == 1 && IsPrayerSelected("Taraweeh");
    private CanvasGroup firstTaraweehOptionAppearance;

    private int endDay = 29;

    public int EndDay => endDay;


    private bool hasDistributionValidation = false;
    private bool distributionIsValid = false;

    private string distributionValidationMessage = "";


    // =========================================================
    // Fard
    // =========================================================

    [Header("Fard")]
    [SerializeField]
    private Toggle allFardPrayersToggle;

    [SerializeField] private Toggle fajrToggle;
    [SerializeField] private Toggle dhuhrToggle;
    [SerializeField] private Toggle asrToggle;
    [SerializeField] private Toggle maghribToggle;
    [SerializeField] private Toggle ishaToggle;


    // =========================================================
    // Night
    // =========================================================

    [Header("Night")]
    [SerializeField]
    private Toggle taraweehToggle;

    [SerializeField]
    private Toggle qiyamToggle;


    // =========================================================
    // Labels
    // =========================================================

    [Header("Labels")]
    [SerializeField]
    private RTLTMPro.RTLTextMeshPro allFardPrayersLabel;

    [SerializeField]
    private RTLTMPro.RTLTextMeshPro fajrLabel;

    [SerializeField]
    private RTLTMPro.RTLTextMeshPro dhuhrLabel;

    [SerializeField]
    private RTLTMPro.RTLTextMeshPro asrLabel;

    [SerializeField]
    private RTLTMPro.RTLTextMeshPro maghribLabel;

    [SerializeField]
    private RTLTMPro.RTLTextMeshPro ishaLabel;

    [SerializeField]
    private RTLTMPro.RTLTextMeshPro taraweehLabel;

    [SerializeField]
    private RTLTMPro.RTLTextMeshPro qiyamLabel;


    // =========================================================
    // Switch Handles
    // =========================================================

    [Header("Switch Handles")]
    [SerializeField]
    private RectTransform fardToggleHandle;

    [SerializeField]
    private RectTransform taraweehToggleHandle;

    [SerializeField]
    private RectTransform qiyamToggleHandle;


    [Header("Switch Handle Images")]
    [SerializeField]
    private Image fardToggleHandleImage;

    [SerializeField]
    private Image taraweehToggleHandleImage;

    [SerializeField]
    private Image qiyamToggleHandleImage;


    [Header("Switch Positions")]
    [SerializeField]
    private float toggleOffX = -14f;

    [SerializeField]
    private float toggleOnX = 14f;


    // =========================================================
    // Switch Backgrounds
    // =========================================================

    [Header("Switch Backgrounds")]
    [SerializeField]
    private Image fardToggleBackground;

    [SerializeField]
    private Image taraweehToggleBackground;

    [SerializeField]
    private Image qiyamToggleBackground;


    [Header("Light Fard Reading Pages - Toggle Options")]
    [SerializeField] private GameObject lightFardPagesContainer;
    [SerializeField] private Toggle onePageToggle;
    [SerializeField] private Toggle twoPagesToggle;
    [SerializeField] private Toggle threePagesToggle;
    [SerializeField] private Toggle fourPagesToggle;

    [Header("Page Options - Whole Rows (includes labels)")]
    [SerializeField] private GameObject onePageRow;
    [SerializeField] private GameObject twoPagesRow;
    [SerializeField] private GameObject threePagesRow;
    [SerializeField] private GameObject fourPagesRow;
    [SerializeField] private GameObject lightFardPagesTitle;


    [Header("Khatmah Live Feedback")]
    [SerializeField] private GameObject dayFeedbackObject;
    [SerializeField] private TMP_Text dayFeedbackText;
    [SerializeField] private GameObject prayerFeedbackObject;
    [SerializeField] private TMP_Text prayerFeedbackText;
    [Header("Card Validation Border (Optional)")]
    [SerializeField] private Outline validationBorder;

    [SerializeField]
    private Color validBorderColor =
        new Color(0.20f, 0.55f, 0.38f, 1f);

    [Header("Khatmah Tasleem Settings")]
    [SerializeField] private KhatmahPopupManager khatmahPopupManager;

    private int taraweehTasleemCount = 5;
    private int qiyamTasleemCount = 5;

    public int TaraweehReadingRakahs => taraweehTasleemCount * 2;
    public int QiyamReadingRakahs => qiyamTasleemCount * 2;


    public void SetDistributionValidation(bool valid, string message)
    {
        hasDistributionValidation = true;
        distributionIsValid = valid;
        distributionValidationMessage = message ?? "";

        SetFeedback(
            prayerFeedbackObject,
            prayerFeedbackText,
            valid ? "" : message
        );

        if (validationBorder != null)
        {
            validationBorder.enabled = true;
            validationBorder.effectColor =
                valid ? validBorderColor : invalidBorderColor;
        }
    }


    [SerializeField] private Color invalidBorderColor = new Color(0.78f, 0.19f, 0.22f, 1f);
    [SerializeField] private Color pendingBorderColor = new Color(0.75f, 0.54f, 0.22f, 1f);

    // This is a conservative precheck, NOT permission to save the full plan.
    private KhatmahFeasibilityValidator.Result CheckCurrentFeasibility()
    {
        int? verifiedStartPage = null;
        // Only known exact start-of-surah positions; do not infer pages for arbitrary ayahs.
        if (StartSurahNumber == 1 && StartAyahNumber == 1)
            verifiedStartPage = 1;
        else if (StartSurahNumber == 2 && StartAyahNumber == 1)
            verifiedStartPage = 2;

        return KhatmahFeasibilityValidator.Check(
            GetDistributionConfig(), maxRamadanDay, verifiedStartPage);
    }

    private int selectedLightFardPages = 2;

    private int GetLightFardPages()
    {
        return Mathf.Clamp(selectedLightFardPages, 1, 4);
    }

    private void RegisterPageToggle(Toggle toggle, int pages)
    {
        if (toggle == null) return;
        toggle.onValueChanged.AddListener(isOn =>
        {
            if (!isOn) return;
            selectedLightFardPages = pages;
            SetPageSelectionWithoutNotify(pages);
            RefreshLiveValidation();
            NotifyOwnerChanged();
        });
    }

    private void SetPageSelectionWithoutNotify(int pages)
    {
        selectedLightFardPages = Mathf.Clamp(pages, 1, 4);
        if (onePageToggle != null)
            onePageToggle.SetIsOnWithoutNotify(pages == 1);
        if (twoPagesToggle != null)
            twoPagesToggle.SetIsOnWithoutNotify(pages == 2);
        if (threePagesToggle != null)
            threePagesToggle.SetIsOnWithoutNotify(pages == 3);
        if (fourPagesToggle != null)
            fourPagesToggle.SetIsOnWithoutNotify(pages == 4);
    }

    public void RefreshLightFardPagesVisibility()
    {
        bool visible = LightFardReadingEnabled && HasAnyFardPrayerSelected();

        // Title and every entire page option row must hide, including its text label.
        if (lightFardPagesTitle != null)
            lightFardPagesTitle.SetActive(visible);

        if (lightFardPagesContainer != null)
            lightFardPagesContainer.SetActive(visible);

        SetPageRowVisible(onePageRow, onePageToggle, visible);
        SetPageRowVisible(twoPagesRow, twoPagesToggle, visible);
        SetPageRowVisible(threePagesRow, threePagesToggle, visible);
        SetPageRowVisible(fourPagesRow, fourPagesToggle, visible);
    }

    private static void SetPageRowVisible(GameObject row, Toggle toggle, bool visible)
    {
        if (row != null)
        {
            row.SetActive(visible);
            return;
        }

        if (toggle == null) return;

        // Fallback for the existing hierarchy: 1/Toggle and 1/LabelText.
        Transform parent = toggle.transform.parent;
        bool parentIsOption = parent != null &&
            (parent.name == "1" || parent.name == "2" ||
             parent.name == "3" || parent.name == "4");

        if (parentIsOption) parent.gameObject.SetActive(visible);
        else toggle.gameObject.SetActive(visible);
    }

    // Basic, synchronous UI validation only.
    // Full Quran feasibility must be checked by the distribution engine.
    public bool IsBasicSetupValid()
    {
        if (!KhatmahDistributionEngine.IsValidDateRange(GetDistributionConfig(), maxRamadanDay))
            return false;

        if (!HasAnySelectedPrayer())
            return false;

        if (StartSurahNumber < 1 ||
            StartSurahNumber > 114 ||
            StartAyahNumber < 1)
        {
            return false;
        }

        if (LightFardReadingEnabled &&
            !HasAnyFardPrayerSelected())
        {
            return false;
        }

        if (LightFardReadingEnabled &&
            (GetLightFardPages() < 1 ||
             GetLightFardPages() > 4))
        {
            return false;
        }

        return CheckCurrentFeasibility().verdict !=
            KhatmahFeasibilityValidator.Verdict.Invalid;
    }

    public void RefreshLiveValidation()
    {
        RefreshLightFardPagesVisibility();
        string dayMessage = "";
        string prayerMessage = "";
        var config = GetDistributionConfig();
        if (!KhatmahDistributionEngine.IsValidDateRange(config, maxRamadanDay))
        {
            dayMessage = KhatmahDistributionEngine.IsQiyamOnly(config)
                ? "اختر فترة قيام لا تقل عن ٧ أيام ضمن الأيام المتاحة."
                : "اختر فترة لا تقل عن ٧ أيام ضمن المدة المتاحة.";
        }

        // Reuse the two existing error rows rather than creating new UI.
        KhatmahFeasibilityValidator.Result result = CheckCurrentFeasibility();
        if (!HasAnySelectedPrayer())
            prayerMessage = "اختر صلاة واحدة على الأقل لهذه الختمة.";
        else if (result.verdict == KhatmahFeasibilityValidator.Verdict.Invalid)
            prayerMessage = result.message;
        else if (LightFardReadingEnabled && !result.requiredPages.HasValue &&
                 result.nightSlots == 0)
            prayerMessage = result.message;
        else
            prayerMessage = "يتم التحقق من إمكانية التوزيع عند عرض المعاينة.";

        SetFeedback(dayFeedbackObject, dayFeedbackText, dayMessage);
        SetFeedback(prayerFeedbackObject, prayerFeedbackText, prayerMessage);

        if (validationBorder != null)
        {
            validationBorder.enabled = true;
            validationBorder.effectColor =
                result.verdict == KhatmahFeasibilityValidator.Verdict.Invalid
                ? invalidBorderColor : pendingBorderColor;
        }


        if (hasDistributionValidation)
        {
            SetFeedback(
                prayerFeedbackObject,
                prayerFeedbackText,
                distributionIsValid
                    ? ""
                    : distributionValidationMessage
            );

            if (validationBorder != null)
            {
                validationBorder.effectColor =
                    distributionIsValid
                        ? validBorderColor
                        : invalidBorderColor;
            }
        }


    }

    private static void SetFeedback(
      GameObject row,
      TMP_Text label,
      string message)
    {
        bool hasMessage = !string.IsNullOrWhiteSpace(message);

        if (label != null)
        {
            label.isRightToLeftText = false;

            if (hasMessage)
            {
                var output = new RTLTMPro.FastStringBuilder(
                    RTLTMPro.RTLSupport.DefaultBufferSize
                );

                RTLTMPro.RTLSupport.FixRTL(
                    message,
                    output,
                    farsi: false,
                    fixTextTags: true,
preserveNumbers: false);

                label.text = output.ToString();
            }
            else
            {
                label.text = "";
            }
        }

        if (row != null)
            row.SetActive(hasMessage);
    }
    // =========================================================
    // Colors
    // =========================================================

    [Header("Switch Colors")]

    [SerializeField]
    private Color switchOnColor =
        new Color(
            0.45f,
            0.18f,
            0.22f,
            1f
        );

    [SerializeField]
    private Color switchOffColor =
        new Color(
            0.72f,
            0.69f,
            0.67f,
            1f
        );

    [SerializeField]
    private Color switchDisabledColor =
        new Color(
            0.82f,
            0.82f,
            0.82f,
            1f
        );


    [Header("Handle Colors")]

    [SerializeField]
    private Color handleNormalColor =
        Color.white;

    [SerializeField]
    private Color handleDisabledColor =
        new Color(
            0.60f,
            0.60f,
            0.60f,
            1f
        );


    [Header("Prayer Colors")]

    [SerializeField]
    private Color prayerNormalColor =
        new Color(
            0.35f,
            0.15f,
            0.18f,
            1f
        );

    [SerializeField]
    private Color prayerDisabledColor =
        new Color(
            0.62f,
            0.62f,
            0.62f,
            1f
        );

    [SerializeField]
    private Color checkboxNormalColor =
        Color.white;

    [SerializeField]
    private Color checkboxDisabledColor =
        new Color(
            0.82f,
            0.82f,
            0.82f,
            1f
        );
    [Header("Start Point")]
    [SerializeField]
    private RTLTMPro.RTLTextMeshPro startPointLabelText;

    [SerializeField]
    private TMP_Text startPointValueText;
    public int StartSurahNumber
    {
        get;
        private set;
    } = 2;

    public string StartSurahName
    {
        get;
        private set;
    } = "البقرة";

    private static string DefaultSurahNameForSavedSelection(int surah, string name) => surah switch
    {
        1 => "الفاتحة",
        2 => "البقرة",
        _ => name
    };

    public int StartAyahNumber
    {
        get;
        private set;
    } = 1;

    // =========================================================
    // Awake
    // =========================================================

    private bool uiInitialized;

    private void Awake()
    {
        EnsureUIInitialized();
    }

    private void EnsureUIInitialized()
    {
        if (uiInitialized) return;
        uiInitialized = true;

        if (downloadPlanButton != null)
            downloadPlanButton.onClick.AddListener(OnDownloadPlanPressed);
        includeFirstTaraweehToggle?.onValueChanged.AddListener(OnIncludeFirstTaraweehChanged);
        if (overwriteWarningText != null)
            overwriteWarningText.text = "تتداخل فترة الختمة المختارة مع قراءة موجودة في الجدول. راجع الصلوات والفترة قبل المتابعة.";
        RefreshApprovalLayout();
        TraceDayButton(plusStartDayButton, "START +");
        TraceDayButton(minusStartDayButton, "START -");
        TraceDayButton(plusEndDayButton, "END +");
        TraceDayButton(minusEndDayButton, "END -");

        // ---------------------------------
        // Start Day
        // ---------------------------------


        if (minusStartDayButton != null)
        {
            minusStartDayButton.onClick.AddListener(
                DecreaseStartDay
            );
        }

        if (plusStartDayButton != null)
        {
            plusStartDayButton.onClick.AddListener(
                IncreaseStartDay
            );
        }

        if (minusEndDayButton != null)
        {
            minusEndDayButton.onClick.AddListener(
                DecreaseEndDay
            );
        }

        if (plusEndDayButton != null)
        {
            plusEndDayButton.onClick.AddListener(
                IncreaseEndDay
            );
        }


        if (startPointButton != null)
        {
            startPointButton.onClick.AddListener(
                OpenStartPointPicker
            );
        }
        // ---------------------------------
        // Delete
        // ---------------------------------

        if (deleteButton != null)
        {
            deleteButton.onClick.AddListener(
                OnDeletePressed
            );
        }


        // ---------------------------------
        // Master Fard Shortcut
        // ---------------------------------

        if (allFardPrayersToggle != null)
        {
            allFardPrayersToggle
                .onValueChanged.AddListener(
                    OnAllFardPrayersChanged
                );
        }


        // ---------------------------------
        // Fard
        // ---------------------------------

        AddPrayerListener(
            fajrToggle,
            "Fajr"
        );

        AddPrayerListener(
            dhuhrToggle,
            "Dhuhr"
        );

        AddPrayerListener(
            asrToggle,
            "Asr"
        );

        AddPrayerListener(
            maghribToggle,
            "Maghrib"
        );

        AddPrayerListener(
            ishaToggle,
            "Isha"
        );


        // ---------------------------------
        // Night
        // ---------------------------------

        AddPrayerListener(
            taraweehToggle,
            "Taraweeh"
        );

        AddPrayerListener(
            qiyamToggle,
            "Qiyam"
        );


        SetInitialState();

        RegisterPageToggle(onePageToggle, 1);
        RegisterPageToggle(twoPagesToggle, 2);
        RegisterPageToggle(threePagesToggle, 3);
        RegisterPageToggle(fourPagesToggle, 4);
        SetPageSelectionWithoutNotify(2);
        if (lightFardReadingToggle != null)
            lightFardReadingToggle.onValueChanged.AddListener(isOn =>
            {
                RefreshLiveValidation();
                NotifyOwnerChanged();
            });

        UpdateStartDayUI();
        UpdateAllSwitchVisuals();

        UpdateStartPointUI();
        RefreshLiveValidation();
        FixDayButtonGraphic(minusStartDayButton);
        FixDayButtonGraphic(plusStartDayButton);
        FixDayButtonGraphic(minusEndDayButton);
        FixDayButtonGraphic(plusEndDayButton);

    }
    private void FixDayButtonGraphic(Button button)
    {
        if (button == null)
            return;

        Image ownImage = button.GetComponent<Image>();

        if (ownImage != null)
            button.targetGraphic = ownImage;
    }


    // =========================================================
    // Initialize
    // =========================================================

    public void Initialize(
        MonthlyScheduleUI monthlyOwner,
        int number,
        int ramadanDayCount)
    {
        EnsureUIInitialized();
        owner = monthlyOwner;

        Setup(number);

        SetRamadanDayCount(
            ramadanDayCount
        );

        RefreshAvailability();
        RefreshLiveValidation();
    }


    // =========================================================
    // Setup Number
    // =========================================================

    public void Setup(int number)
    {
        KhatmahNumber = number;
        gameObject.name = "KhatmahCard_" + number;
        SetDisplayNumber(number);
    }

    public void SetDisplayNumber(int number)
    {
        DisplayNumber = number;
        if (khatmahTitleText != null)
            khatmahTitleText.text = "الختمة " + ToArabicDigits(number.ToString());
    }

    // =========================================================
    // Initial State
    // =========================================================
    private void SetInitialState()
    {
        SetToggleWithoutNotify(
            allFardPrayersToggle,
            false
        );

        SetToggleWithoutNotify(
            fajrToggle,
            false
        );

        SetToggleWithoutNotify(
            dhuhrToggle,
            false
        );

        SetToggleWithoutNotify(
            asrToggle,
            false
        );

        SetToggleWithoutNotify(
            maghribToggle,
            false
        );

        SetToggleWithoutNotify(
            ishaToggle,
            false
        );

        SetToggleWithoutNotify(
            taraweehToggle,
            false
        );

        SetToggleWithoutNotify(
            qiyamToggle,
            false
        );

        SetToggleWithoutNotify(
            lightFardReadingToggle,
            false
        );
    }

    // =========================================================
    // Start Day
    // =========================================================

    public void SetRamadanDayCount(int dayCount)
    {
        maxRamadanDay = Mathf.Clamp(dayCount, 29, 30);
        NormalizeDraftDays();
        UpdateDayControls();
    }

    private void NormalizeDraftDays()
    {
        if (IsApproved) return;

        var config = GetDistributionConfig();
        bool qiyamOnly = KhatmahDistributionEngine.IsQiyamOnly(config);
        if (qiyamOnly != draftWasQiyamOnly)
        {
            if (draftWasQiyamOnly)
                qiyamDraftPeriod = (startDay, endDay);
            else
                generalDraftPeriod = (startDay, endDay);
        }
        ApplyDraftPeriod(config, maxRamadanDay);
        draftWasQiyamOnly = qiyamOnly;
        startDay = config.startDay;
        endDay = config.endDay;
    }

    private bool draftWasQiyamOnly;
    private (int start, int end)? generalDraftPeriod;
    private (int start, int end)? qiyamDraftPeriod;

    internal void ApplyDraftPeriod(KhatmahDistributionConfig config, int ramadanDays)
    {
        bool qiyamOnly = KhatmahDistributionEngine.IsQiyamOnly(config);
        var previous = qiyamOnly ? qiyamDraftPeriod : generalDraftPeriod;
        if (qiyamOnly != draftWasQiyamOnly && previous.HasValue)
        {
            var period = previous.Value;
            var limits = KhatmahDistributionEngine.GetDayLimits(config, ramadanDays);
            if (period.start >= limits.firstDay && period.end >= limits.firstEndDay &&
                period.end <= limits.lastDay && period.end - period.start + 1 >= limits.minimumDays)
            {
                config.startDay = period.start;
                config.endDay = period.end;
            }
        }

        KhatmahDistributionEngine.NormalizeDraftDays(config, ramadanDays);
    }

    private void IncreaseStartDay()
    {
        var limits = KhatmahDistributionEngine.GetDayLimits(GetDistributionConfig(), maxRamadanDay);
        if (startDay + limits.minimumDays - 1 >= endDay) return;
        startDay++;
        NotifyOwnerChanged();
    }

    private void DecreaseStartDay()
    {
        var limits = KhatmahDistributionEngine.GetDayLimits(GetDistributionConfig(), maxRamadanDay);
        if (startDay <= limits.firstDay) return;
        startDay--;
        NotifyOwnerChanged();
    }

    private void IncreaseEndDay()
    {
        var limits = KhatmahDistributionEngine.GetDayLimits(GetDistributionConfig(), maxRamadanDay);
        if (endDay >= limits.lastDay) return;
        endDay++;
        NotifyOwnerChanged();
    }

    private void DecreaseEndDay()
    {
        var limits = KhatmahDistributionEngine.GetDayLimits(GetDistributionConfig(), maxRamadanDay);
        if (endDay <= limits.firstEndDay || endDay - startDay < limits.minimumDays) return;
        endDay--;
        NotifyOwnerChanged();
    }

    private void UpdateStartDayUI() { UpdateDayControls(); }

    private void UpdateDayControls()
    {
        var config = GetDistributionConfig();
        var limits = KhatmahDistributionEngine.GetDayLimits(config, maxRamadanDay);
        if (startDayTitleText != null)
            startDayTitleText.text = "يوم البداية";
        if (endDayTitleText != null)
            endDayTitleText.text = "يوم النهاية";

        if (startDayValueText != null)
            startDayValueText.text = ToArabicDigits(startDay.ToString());
        if (endDayValueText != null)
            endDayValueText.text = ToArabicDigits(endDay.ToString());
        RefreshFirstTaraweehOption();

        if (minusStartDayButton != null)
            minusStartDayButton.interactable = startDay > limits.firstDay;
        if (plusStartDayButton != null)
            plusStartDayButton.interactable = startDay + limits.minimumDays - 1 < endDay;
        if (minusEndDayButton != null)
            minusEndDayButton.interactable = endDay > limits.firstEndDay && endDay - startDay >= limits.minimumDays;
        if (plusEndDayButton != null)
            plusEndDayButton.interactable = endDay < limits.lastDay;

        RefreshLiveValidation();
        Debug.Log(
    $"[DayState] Card={name} ID={GetInstanceID()} " +
    $"Start={startDay} End={endDay}\n" +
    $"StartMinus={minusStartDayButton?.name} " +
    $"Enabled={minusStartDayButton?.interactable} " +
    $"ID={minusStartDayButton?.GetInstanceID()}\n" +
    $"StartPlus={plusStartDayButton?.name} " +
    $"Enabled={plusStartDayButton?.interactable} " +
    $"ID={plusStartDayButton?.GetInstanceID()}\n" +
    $"EndMinus={minusEndDayButton?.name} " +
    $"Enabled={minusEndDayButton?.interactable} " +
    $"ID={minusEndDayButton?.GetInstanceID()}\n" +
    $"EndPlus={plusEndDayButton?.name} " +
    $"Enabled={plusEndDayButton?.interactable} " +
    $"ID={plusEndDayButton?.GetInstanceID()}",
    gameObject
);

    }

    // =========================================================
    // Delete
    // =========================================================

    private void OnDeletePressed()
    {
        if (owner == null)
            return;

        owner.RequestDeleteKhatmah(
            this
        );
    }


    public void SetDeleteAvailable(
        bool available)
    {
        if (deleteButton == null)
            return;

        deleteButton.gameObject.SetActive(available || IsApproved);
    }


    // =========================================================
    // Prayer Listener
    // =========================================================

    private void AddPrayerListener(
        Toggle toggle,
        string prayerName)
    {
        if (toggle == null)
            return;

        toggle.onValueChanged.AddListener(
            isOn =>
            {
                OnPrayerChanged(
                    prayerName,
                    isOn
                );
            }
        );
    }


    // =========================================================
    // Master 5 Fard Shortcut
    // =========================================================

    private void OnAllFardPrayersChanged(
        bool isOn)
    {
        if (isOn)
        {
            if (!AreAllFardAvailable())
            {
                allFardPrayersToggle
                    .SetIsOnWithoutNotify(
                        false
                    );

                UpdateFardSwitchVisual();

                return;
            }

            SetToggleWithoutNotify(
                fajrToggle,
                true
            );

            SetToggleWithoutNotify(
                dhuhrToggle,
                true
            );

            SetToggleWithoutNotify(
                asrToggle,
                true
            );

            SetToggleWithoutNotify(
                maghribToggle,
                true
            );

            SetToggleWithoutNotify(
                ishaToggle,
                true
            );
        }
        else
        {
            SetToggleWithoutNotify(
                fajrToggle,
                false
            );

            SetToggleWithoutNotify(
                dhuhrToggle,
                false
            );

            SetToggleWithoutNotify(
                asrToggle,
                false
            );

            SetToggleWithoutNotify(
                maghribToggle,
                false
            );

            SetToggleWithoutNotify(
                ishaToggle,
                false
            );
        }

        UpdateFardSwitchVisual();
        RefreshLiveValidation();
        NotifyOwnerChanged();
    }


    // =========================================================
    // Individual Prayer
    // =========================================================


    private void OnPrayerChanged(string prayerName, bool isOn)
    {
        Toggle toggle = GetPrayerToggle(prayerName);

        if (toggle == null)
            return;

        if (isOn && owner != null)
        {
            toggle.SetIsOnWithoutNotify(false);
            bool available = !owner.IsPrayerUsedByAnotherKhatmah(this, prayerName);
            toggle.SetIsOnWithoutNotify(available);
            if (!available)
            {
                UpdateSwitchVisualForPrayer(prayerName);
                NotifyOwnerChanged();
                return;
            }
        }

        if (isOn &&
            (prayerName == "Taraweeh" || prayerName == "Qiyam"))
        {
            if (khatmahPopupManager == null)
            {
                khatmahPopupManager =
                    FindFirstObjectByType<KhatmahPopupManager>();
            }

            toggle.SetIsOnWithoutNotify(false);
            UpdateSwitchVisualForPrayer(prayerName);

            if (khatmahPopupManager == null)
            {
                Debug.LogError("[Khatmah] KhatmahPopupManager not found.");
                NotifyOwnerChanged();
                return;
            }

            int initialCount = prayerName == "Taraweeh"
                ? taraweehTasleemCount
                : qiyamTasleemCount;

            khatmahPopupManager.OpenTasleemPopup(
                prayerName,
                initialCount,

                confirmedCount =>
                {
                    bool available =
                        owner == null ||
                        !owner.IsPrayerUsedByAnotherKhatmah(
                            this, prayerName);

                    if (available)
                    {
                        if (prayerName == "Taraweeh")
                            taraweehTasleemCount = confirmedCount;
                        else
                            qiyamTasleemCount = confirmedCount;
                    }

                    toggle.SetIsOnWithoutNotify(available);
                    UpdateSwitchVisualForPrayer(prayerName);
                    NotifyOwnerChanged();
                },

                () =>
                {
                    toggle.SetIsOnWithoutNotify(false);
                    UpdateSwitchVisualForPrayer(prayerName);
                    NotifyOwnerChanged();
                }
            );

            return;
        }

        UpdateSwitchVisualForPrayer(prayerName);
        RefreshLiveValidation();
        NotifyOwnerChanged();
    }


    // =========================================================
    // Notify Manager
    // =========================================================

    private void NotifyOwnerChanged()
    {
        ResetDistributionValidation();
        NormalizeDraftDays();
        UpdateDayControls();
        if (owner == null)
        {
            RefreshAvailability();
            return;
        }

        owner.RefreshKhatmahState();
    }


    // =========================================================
    // Availability
    // =========================================================

    public void RefreshAvailability()
    {
        RefreshPrayer(
            "Fajr",
            fajrToggle,
            fajrLabel
        );

        RefreshPrayer(
            "Dhuhr",
            dhuhrToggle,
            dhuhrLabel
        );

        RefreshPrayer(
            "Asr",
            asrToggle,
            asrLabel
        );

        RefreshPrayer(
            "Maghrib",
            maghribToggle,
            maghribLabel
        );

        RefreshPrayer(
            "Isha",
            ishaToggle,
            ishaLabel
        );

        RefreshPrayer(
            "Taraweeh",
            taraweehToggle,
            taraweehLabel
        );

        RefreshPrayer(
            "Qiyam",
            qiyamToggle,
            qiyamLabel
        );


        // ---------------------------------
        // Master Fard Shortcut
        // ---------------------------------

        if (allFardPrayersToggle != null)
        {
            bool masterIsOn =
                allFardPrayersToggle.isOn;

            //
            bool available =
                masterIsOn ||
                AreAllFardAvailable();

            allFardPrayersToggle.interactable =
                available;


            if (allFardPrayersLabel != null)
            {
                allFardPrayersLabel.color =
                    available
                        ? prayerNormalColor
                        : prayerDisabledColor;
            }
        }

        if (downloadPlanButton != null && owner != null && !IsApproved)
            downloadPlanButton.interactable = HasAnySelectedPrayer() ||
                System.Array.Exists(PrayerNames, prayer => !owner.IsPrayerUsedByAnotherKhatmah(this, prayer));
        RefreshLightFardReadingAvailability();
        RefreshFirstTaraweehOption();
        UpdateAllSwitchVisuals();
        RefreshLiveValidation();
    }


    private static readonly string[] PrayerNames =
        { "Fajr", "Dhuhr", "Asr", "Maghrib", "Isha", "Taraweeh", "Qiyam" };

    private void RefreshPrayer(
        string prayerName,
        Toggle toggle,
        RTLTMPro.RTLTextMeshPro label)
    {
        if (toggle == null)
            return;

        bool usedElsewhere =
            owner != null &&
            owner.IsPrayerUsedByAnotherKhatmah(
                this,
                prayerName
            );

        bool available =
            toggle.isOn ||
            !usedElsewhere;

        toggle.interactable =
            available;


        // ---------------------------------
        // Label
        // ---------------------------------

        if (label != null)
        {
            label.color =
                available
                    ? prayerNormalColor
                    : prayerDisabledColor;
        }


        // ---------------------------------
        // Checkbox background
        // ---------------------------------

        if (IsFardPrayer(prayerName) &&
            toggle.targetGraphic != null)
        {
            toggle.targetGraphic.color =
                available
                    ? checkboxNormalColor
                    : checkboxDisabledColor;
        }


        // ---------------------------------
        // Night switches
        // ---------------------------------

        if (prayerName == "Taraweeh" ||
            prayerName == "Qiyam")
        {
            UpdateSwitchVisualForPrayer(
                prayerName
            );
        }
    }


    // =========================================================
    // All Fard Available
    // =========================================================

    private bool AreAllFardAvailable()
    {
        return
            IsPrayerAvailable("Fajr") &&
            IsPrayerAvailable("Dhuhr") &&
            IsPrayerAvailable("Asr") &&
            IsPrayerAvailable("Maghrib") &&
            IsPrayerAvailable("Isha");
    }


    private bool IsPrayerAvailable(
        string prayerName)
    {
        Toggle local =
            GetPrayerToggle(
                prayerName
            );

        if (local != null &&
            local.isOn)
        {
            return true;
        }

        if (owner == null)
            return true;

        return
            !owner.IsPrayerUsedByAnotherKhatmah(
                this,
                prayerName
            );
    }


    // =========================================================
    // Used by MonthlyScheduleUI
    // =========================================================

    public bool IsPrayerSelected(
        string prayerName)
    {
        Toggle toggle =
            GetPrayerToggle(
                prayerName
            );

        return
            toggle != null &&
            toggle.isOn;
    }


    // =========================================================
    // Prayer Lookup
    // =========================================================

    private Toggle GetPrayerToggle(
        string prayerName)
    {
        switch (prayerName)
        {
            case "Fajr":
                return fajrToggle;

            case "Dhuhr":
                return dhuhrToggle;

            case "Asr":
                return asrToggle;

            case "Maghrib":
                return maghribToggle;

            case "Isha":
                return ishaToggle;

            case "Taraweeh":
                return taraweehToggle;

            case "Qiyam":
                return qiyamToggle;

            default:
                return null;
        }
    }


    private bool IsFardPrayer(
        string prayerName)
    {
        return
            prayerName == "Fajr" ||
            prayerName == "Dhuhr" ||
            prayerName == "Asr" ||
            prayerName == "Maghrib" ||
            prayerName == "Isha";
    }


    // =========================================================
    // Switch Visuals
    // =========================================================

    private void UpdateAllSwitchVisuals()
    {
        UpdateFardSwitchVisual();

        UpdateSwitchVisual(
            taraweehToggle,
            taraweehToggleHandle,
            taraweehToggleHandleImage,
            taraweehToggleBackground
        );

        UpdateSwitchVisual(
            qiyamToggle,
            qiyamToggleHandle,
            qiyamToggleHandleImage,
            qiyamToggleBackground
        );
    }


    private void UpdateFardSwitchVisual()
    {
        UpdateSwitchVisual(
            allFardPrayersToggle,
            fardToggleHandle,
            fardToggleHandleImage,
            fardToggleBackground
        );
    }


    private void UpdateSwitchVisualForPrayer(
        string prayerName)
    {
        if (prayerName == "Taraweeh")
        {
            UpdateSwitchVisual(
                taraweehToggle,
                taraweehToggleHandle,
                taraweehToggleHandleImage,
                taraweehToggleBackground
            );

            return;
        }

        if (prayerName == "Qiyam")
        {
            UpdateSwitchVisual(
                qiyamToggle,
                qiyamToggleHandle,
                qiyamToggleHandleImage,
                qiyamToggleBackground
            );
        }
    }


    private void UpdateSwitchVisual(
        Toggle toggle,
        RectTransform handle,
        Image handleImage,
        Image background)
    {
        if (toggle == null)
            return;


        // ---------------------------------
        // Handle Position
        // ---------------------------------

        if (handle != null)
        {
            Vector2 position =
                handle.anchoredPosition;

            position.x =
                toggle.isOn
                    ? toggleOnX
                    : toggleOffX;

            handle.anchoredPosition =
                position;
        }


        // ---------------------------------
        // Disabled
        // ---------------------------------

        if (!toggle.interactable)
        {
            if (background != null)
            {
                background.color =
                    switchDisabledColor;
            }

            if (handleImage != null)
            {
                handleImage.color =
                    handleDisabledColor;
            }

            return;
        }


        // ---------------------------------
        // Enabled Background
        // ---------------------------------

        if (background != null)
        {
            background.color =
                toggle.isOn
                    ? switchOnColor
                    : switchOffColor;
        }


        // ---------------------------------
        // Enabled Handle
        // ---------------------------------

        if (handleImage != null)
        {
            handleImage.color =
                handleNormalColor;
        }
    }



    // =========================================================
    // Helpers
    // =========================================================

    private void SetToggleWithoutNotify(
        Toggle toggle,
        bool value)
    {
        if (toggle == null)
            return;

        toggle.SetIsOnWithoutNotify(
            value
        );
    }


    private string ToArabicDigits(
        string value)
    {
        if (string.IsNullOrEmpty(value))
            return value;

        return value
            .Replace('0', '\u0660')
            .Replace('1', '\u0661')
            .Replace('2', '\u0662')
            .Replace('3', '\u0663')
            .Replace('4', '\u0664')
            .Replace('5', '\u0665')
            .Replace('6', '\u0666')
            .Replace('7', '\u0667')
            .Replace('8', '\u0668')
            .Replace('9', '\u0669');
    }


    private void OpenStartPointPicker()
    {
        if (owner == null)
            return;

        owner.OpenKhatmahStartPointPicker(
            this
        );
    }

    public void SetStartPoint(
     int surahNumber,
     string surahName,
     int ayahNumber)
    {
        StartSurahNumber = surahNumber;
        StartSurahName = surahName;
        StartAyahNumber = ayahNumber;

        UpdateStartPointUI();
        RefreshLiveValidation();
        NotifyOwnerChanged();
    }
    internal static string FormatSurahName(string name)
    {
        return System.Text.RegularExpressions.Regex.Replace(name ?? "", @"[\u0610-\u061A\u064B-\u065F\u0670\u06D6-\u06ED]", "");
    }

    private void UpdateStartPointUI()
    {
        if (startPointLabelText != null)
        {
            startPointLabelText.text =
                "سورة " + FormatSurahName(StartSurahName) +
                " - الآية";
        }

        if (startPointValueText != null)
        {
            startPointValueText.text =
                ToArabicDigits(
                    StartAyahNumber.ToString()
                );
        }
    }
    public bool HasAnySelectedPrayer()
    {
        return
            IsPrayerSelected("Fajr") ||
            IsPrayerSelected("Dhuhr") ||
            IsPrayerSelected("Asr") ||
            IsPrayerSelected("Maghrib") ||
            IsPrayerSelected("Isha") ||
            IsPrayerSelected("Taraweeh") ||
            IsPrayerSelected("Qiyam");
    }
    private bool HasAnyFardPrayerSelected()
    {
        return
            (fajrToggle != null && fajrToggle.isOn) ||
            (dhuhrToggle != null && dhuhrToggle.isOn) ||
            (asrToggle != null && asrToggle.isOn) ||
            (maghribToggle != null && maghribToggle.isOn) ||
            (ishaToggle != null && ishaToggle.isOn);
    }
    private void RefreshLightFardReadingAvailability()
    {
        if (lightFardReadingToggle == null)
            return;

        bool hasFard =
            HasAnyFardPrayerSelected();

        if (!hasFard)
        {
            lightFardReadingToggle
                .SetIsOnWithoutNotify(false);
        }

        lightFardReadingToggle.interactable =
            hasFard;
    }


    public List<string> GetSelectedPrayers()
    {
        List<string> selectedPrayers =
            new List<string>();

        if (IsPrayerSelected("Fajr"))
            selectedPrayers.Add("Fajr");

        if (IsPrayerSelected("Dhuhr"))
            selectedPrayers.Add("Dhuhr");

        if (IsPrayerSelected("Asr"))
            selectedPrayers.Add("Asr");

        if (IsPrayerSelected("Maghrib"))
            selectedPrayers.Add("Maghrib");

        if (IsPrayerSelected("Isha"))
            selectedPrayers.Add("Isha");

        if (IsPrayerSelected("Taraweeh"))
            selectedPrayers.Add("Taraweeh");

        if (IsPrayerSelected("Qiyam"))
            selectedPrayers.Add("Qiyam");

        return selectedPrayers;
    }
    public KhatmahDistributionConfig GetDistributionConfig()
    {
        KhatmahDistributionConfig config =
            new KhatmahDistributionConfig();

        config.khatmahNumber =
            KhatmahNumber;

        config.startDay =
            StartDay;
        config.endDay = EndDay;

        config.startSurahNumber =
            StartSurahNumber;

        config.startSurahName =
            StartSurahName;

        config.startAyahNumber =
            StartAyahNumber;

        config.selectedPrayers =
            GetSelectedPrayers();
        config.allowNight30 = IsApproved ? savedNight30 : owner != null && owner.IsNight30Available();
        ApplyFirstTaraweehSetting(config);

        config.lightFardReadingEnabled =
            LightFardReadingEnabled;

        config.lightFardPages = GetLightFardPages();

        return config;
    }

    private bool CanIncludeFirstTaraweeh() =>
        startDay == 1 && IsPrayerSelected("Taraweeh") && owner != null && owner.IsFirstTaraweehAvailable(this);

    internal void ApplyFirstTaraweehSetting(KhatmahDistributionConfig config)
    {
        config.includeFirstTaraweeh = includeFirstTaraweeh &&
            (IsApproved || (config.startDay == 1 && config.selectedPrayers.Contains("Taraweeh") &&
                owner != null && owner.IsFirstTaraweehAvailable(this)));
    }

    private Coroutine validationPulse;

    public void PulseValidationBorder()
    {
        if (validationBorder == null || !isActiveAndEnabled)
            return;
        if (validationPulse != null)
        {
            StopCoroutine(validationPulse);
            validationBorder.effectDistance = validationPulseDistance;
        }
        validationPulse = StartCoroutine(AnimateValidationBorder());
    }

    private void OnDisable()
    {
        if (validationPulse == null)
            return;

        StopCoroutine(validationPulse);
        if (validationBorder != null)
            validationBorder.effectDistance = validationPulseDistance;
        validationPulse = null;
    }

    private Vector2 validationPulseDistance;

    private System.Collections.IEnumerator AnimateValidationBorder()
    {
        validationPulseDistance = validationBorder.effectDistance;
        validationBorder.enabled = true;
        validationBorder.effectColor = invalidBorderColor;
        const float duration = 0.45f;
        for (float elapsed = 0; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            validationBorder.effectDistance = validationPulseDistance *
                (1f + 2f * Mathf.Sin(Mathf.PI * elapsed / duration));
            yield return null;
        }
        validationBorder.effectDistance = validationPulseDistance;
        validationPulse = null;
    }

    private void RefreshFirstTaraweehOption()
    {
        bool available = !IsApproved && CanIncludeFirstTaraweeh();
        if (includeFirstTaraweehToggle == null)
            return;

        GameObject row = firstTaraweehOptionRoot != null
            ? firstTaraweehOptionRoot : includeFirstTaraweehToggle.gameObject;
        row.SetActive(true);
        includeFirstTaraweehToggle.interactable = available;
        includeFirstTaraweehToggle.toggleTransition = Toggle.ToggleTransition.None;
        includeFirstTaraweehToggle.SetIsOnWithoutNotify(
            (available || IsApproved) && includeFirstTaraweeh);

        if (firstTaraweehOptionAppearance == null &&
            !row.TryGetComponent(out firstTaraweehOptionAppearance))
            firstTaraweehOptionAppearance = row.AddComponent<CanvasGroup>();
        firstTaraweehOptionAppearance.alpha = available ? 1f : 0.55f;
    }

    public void OnIncludeFirstTaraweehChanged(bool enabled)
    {
        if (IsApproved || !CanIncludeFirstTaraweeh() || includeFirstTaraweeh == enabled)
            return;
        includeFirstTaraweeh = enabled;
        NotifyOwnerChanged();
    }

    public void ResetDistributionValidation()
    {
        hasDistributionValidation = false;
        distributionIsValid = false;
        distributionValidationMessage = "";
    }
    private void TraceDayButton(Button button, string action)
    {
        if (button == null)
            return;

        button.onClick.AddListener(() =>
        {
            Debug.Log(
                $"[DayButton] {action} | " +
                $"Button={button.name} | " +
                $"Card={name} | " +
                $"Start={startDay} | End={endDay}",
                button.gameObject
            );
        });
    }

}
