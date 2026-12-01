using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RamadanTestManager : MonoBehaviour
{
    [Header("Button")]
    [SerializeField] private Button ramadanButton;
    [SerializeField] private TMP_Text ramadanButtonText;

    [Header("Existing Pages")]
    [SerializeField] private MonthlyCalendarTestUI calendar;
    [SerializeField] private MonthlyScheduleUI monthlySchedule;
    [SerializeField] private ImamSchedulePageUI imamSchedule;
    [SerializeField] private ImamScheduleDataManager scheduleDataManager;
    [SerializeField] private KhatmahScheduleSaveManager saveManager;

    [Header("Optional Status")]
    [SerializeField] private TMP_Text statusText;

    private bool changing;
    private bool displayedEnabled;

    private void Awake()
    {
        if (ramadanButton != null)
            ramadanButton.onClick.AddListener(ToggleRamadan);

        RefreshButton();
    }

    private void Update()
    {
        if (displayedEnabled != RamadanEvaluationClock.IsEnabled)
            RefreshButton();
    }

    public void ToggleRamadan()
    {
        if (changing)
            return;

        if (calendar == null || monthlySchedule == null || imamSchedule == null ||
            scheduleDataManager == null || saveManager == null)
        {
            ShowStatus("أكملي ربط مراجع اختبار رمضان.");
            return;
        }

        if (!monthlySchedule.CanChangeRamadanEvaluation || saveManager.IsKhatmahOperationBusy)
        {
            ShowStatus("أغلقي نوافذ الختمة وانتظري انتهاء العمليات.");
            return;
        }

        if (scheduleDataManager.HasSelectedDate && !scheduleDataManager.IsSelectedDateReady)
        {
            ShowStatus("انتظري انتهاء تحميل اليوم.");
            return;
        }

        if (RamadanEvaluationClock.IsEnabled)
        {
            RamadanEvaluationClock.End();
        }
        else if (!RamadanEvaluationClock.Begin(30))
        {
            ShowStatus("سجّلي الدخول بحساب الاختبار المرتبط بالمسجد ٢٩.");
            return;
        }

        changing = true;
        RefreshButton();
        StartCoroutine(ApplyMode());
    }

    private IEnumerator ApplyMode()
    {
        try
        {
            var expectedDate = RamadanEvaluationClock.Today;
            monthlySchedule.ApplyRamadanEvaluation();
            imamSchedule.ApplyRamadanEvaluation();
            calendar.ApplyRamadanEvaluation();

            // The home preview reads the shared clock and loads its own times.
            // Only wait for the selected day if the monthly page is loading it.
            if (monthlySchedule.IsMonthlyScheduleOpen &&
                scheduleDataManager.HasSelectedDate &&
                scheduleDataManager.SelectedGregorianDate.Date == expectedDate)
            {
                float deadline = Time.realtimeSinceStartup + 30f;
                while (!scheduleDataManager.IsSelectedDateReady &&
                       scheduleDataManager.SelectedGregorianDate.Date == expectedDate)
                {
                    if (Time.realtimeSinceStartup >= deadline)
                    {
                        ShowStatus("لم يكتمل تحميل اليوم. راجعي الاتصال ورسائل Console.");
                        yield break;
                    }

                    yield return null;
                }
            }

            ShowStatus(
                RamadanEvaluationClock.IsEnabled
                    ? "اختبار رمضان مفعّل. تبدأ المحاكاة من آخر يوم من شعبان."
                    : "اختبار رمضان متوقف. عاد التاريخ الحقيقي.");
        }
        finally
        {
            changing = false;
            RefreshButton();
        }
    }

    private void RefreshButton()
    {
        displayedEnabled = RamadanEvaluationClock.IsEnabled;
        WriteText(ramadanButtonText,
            displayedEnabled ? "إيقاف اختبار رمضان" : "تشغيل اختبار رمضان");

        if (ramadanButton != null)
            ramadanButton.interactable = !changing;
    }

    private void ShowStatus(string message)
    {
        WriteText(statusText, message);
        Debug.Log("[Ramadan Test] " + message);
    }

    private static void WriteText(TMP_Text target, string value)
    {
        if (target == null)
            return;

        if (target is RTLTMPro.RTLTextMeshPro rtl)
        {
            rtl.text = value;
        }
        else
        {
            target.isRightToLeftText = false;
            target.text = ArabicSupport.Fix(value, false, true);
        }
    }

    private void OnDestroy()
    {
        if (ramadanButton != null)
            ramadanButton.onClick.RemoveListener(ToggleRamadan);
    }
}
