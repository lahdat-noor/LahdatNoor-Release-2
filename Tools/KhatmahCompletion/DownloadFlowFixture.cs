using System;
using System.Collections.Generic;
using System.Reflection;

namespace RTLTMPro
{
    public class RTLTextMeshPro { public string text; }
}

public partial class ConflictFixture
{
    public sealed class ScheduleFixture
    {
        public bool RamadanStartConfirmed => true;
        public DateTime? ConfirmedRamadanStartDate { get; set; }
    }

    private sealed class ActiveObject
    {
        public bool activeInHierarchy => true;
        public T GetComponent<T>() where T : class => null;
        public void SetActive(bool active) {}
    }
    private sealed class KhatmahSummaryPopupUI
    {
        public enum PopupMode { ConfirmDownload }
        public Action Confirm { get; private set; }
        public string Summary { get; private set; }
        public void Begin(PopupMode mode, Action confirm) => Confirm = confirm;
        public void SetCard(int index, string title, string summary, string label, bool first, bool second) => Summary = summary;
    }

    private readonly ActiveObject gameObject = new ActiveObject();
    private readonly Dictionary<KhatmahCardUI, string> approvedKhatmahIds = new Dictionary<KhatmahCardUI, string>();
    private readonly KhatmahSummaryPopupUI khatmahSummaryPopup = new KhatmahSummaryPopupUI();
    private readonly ActiveObject khatmahLimitMessage = null;
    private readonly bool khatmahOperationBusy = false, downloadingMonthPlan = false;
    public bool ramadanDemoEnabled;
    public long testMosqueId = 29;
    private readonly string testSupabaseUrl = "test", testPublishableKey = "test";
    private const int MaxKhatmahCount = 3;
    public DatabaseManager khatmahQuranDatabase;
    public KhatmahScheduleSaveManager khatmahSaveManager;
    public ScheduleFixture scheduleDataManager;
    public string OperationMessage { get; private set; }
    public List<KhatmahSaveBatch> BatchesAtHandoff { get; } = new List<KhatmahSaveBatch>();
    public Action Confirmation => khatmahSummaryPopup.Confirm;
    public string PreviewSummary => khatmahSummaryPopup.Summary;
    public KhatmahSaveBatch PreviewedBatch
    {
        get
        {
            var target = Confirmation?.Target;
            if (target == null) return null;
            foreach (var field in target.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                if (field.GetValue(target) is List<PreparedKhatmahDownload> drafts && drafts.Count == 1)
                    return drafts[0].batch;
            }
            return null;
        }
    }
    private bool HasKhatmahConnection() => true;
    private bool CanSaveEditorKhatmahTest() => false;
    private void RenumberKhatmahCards() {}
    private string BuildKhatmahSummary(KhatmahCardUI card) => "";
    private void SetLoadedKhatmahWarningVisible(int index, bool visible) {}
    private void ShowKhatmahOperationMessage(string message) => OperationMessage = message;

    private List<PreparedKhatmahDownload> DownloadMonthKhatmahPlansRoutine(
        List<PreparedKhatmahDownload> prepared, long mosqueId, string supabaseUrl, string publishableKey) => prepared;
    private void StartCoroutine(List<PreparedKhatmahDownload> prepared)
    {
        foreach (var item in prepared)
            BatchesAtHandoff.Add(item.batch);
    }

    public bool Preflight(KhatmahCardUI card) => CanDistributeKhatmah(card);
    private void FocusInvalidKhatmah(KhatmahCardUI card) {}

    public void OpenPreview(List<KhatmahCardUI> drafts)
    {
        OperationMessage = null;
        ShowDownloadConfirmation(drafts);
    }
}
