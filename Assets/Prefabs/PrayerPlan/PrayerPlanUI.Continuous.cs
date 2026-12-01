using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

public partial class PrayerPlanUI
{
    private const float ContinuousLoadingDelay = 0.35f;

    private IEnumerator WithDelayedContinuousLoading(IEnumerator operation, string label, string message)
    {
        float started = Time.realtimeSinceStartup;
        int version = planLoadVersion;
        GlobalUIManager loading = null;

        IEnumerator ShowAfterDelay()
        {
            yield return new WaitForSecondsRealtime(ContinuousLoadingDelay);
            var ui = GlobalUIManager.Instance;
            if (version != planLoadVersion || !isActiveAndEnabled || ui == null ||
                !ui.TryAcquireIdleLoading(this))
                yield break;

            loading = ui;
            loading.ShowLoading(message);
        }

        var pending = StartCoroutine(ShowAfterDelay());
        try
        {
            yield return operation;
        }
        finally
        {
            StopCoroutine(pending);
            if (loading != null && version == planLoadVersion)
                loading.ReleaseLoading(this);

#if UNITY_EDITOR
            Debug.Log($"[PrayerPlan Timing] {label}: {Time.realtimeSinceStartup - started:F2}s");
#endif
        }
    }

    private bool continuousSaveRequired;
    private readonly HashSet<string> wholeKhatmahChainsToDelete = new HashSet<string>();
    private JArray manualReadingBaseline = new JArray();

    private static JArray CaptureManualReadingBaseline(ImamScheduleDataManager.RecitationRecord[] rows) =>
        new JArray((rows ?? Array.Empty<ImamScheduleDataManager.RecitationRecord>())
            .Where(row => row != null).Select(row => new JObject
            {
                ["rakah_id"] = row.rakah_id, ["recitation_id"] = row.recitation_id,
                ["surah_id"] = row.surah_id == 0 ? (int?)null : row.surah_id,
                ["start_ayah"] = row.start_ayah == 0 ? (int?)null : row.start_ayah,
                ["end_ayah"] = row.end_ayah == 0 ? (int?)null : row.end_ayah,
                ["chain_id"] = string.IsNullOrEmpty(row.chain_id) ? null : row.chain_id,
                ["chain_order"] = row.chain_order == 0 ? (int?)null : row.chain_order
            }));
    private readonly Dictionary<SurahReadingCardUI, ImamScheduleDataManager.RecitationRecord> loadedReadingRows =
        new Dictionary<SurahReadingCardUI, ImamScheduleDataManager.RecitationRecord>();
    private bool continuousCheckRunning;
    private readonly Dictionary<string, ImamScheduleDataManager.RecitationRecord[]> continuousBaselines =
        new Dictionary<string, ImamScheduleDataManager.RecitationRecord[]>();
    private readonly Dictionary<ImamScheduleDataManager.RecitationRecord, (string id, int order)> remoteChainChanges =
        new Dictionary<ImamScheduleDataManager.RecitationRecord, (string id, int order)>();

    private void ResetContinuousChanges()
    {
        continuousSaveRequired = false;
        wholeKhatmahChainsToDelete.Clear();
        continuousCheckRunning = false;
        continuousBaselines.Clear();
        remoteChainChanges.Clear();
        remoteRangeChanges.Clear();
        CancelFirstReadingDraft();
    }

    public void ConfirmSavedChainStart(ImamScheduleDataManager.RecitationRecord row, Action apply) =>
        StartCoroutine(ApplyWithEditablePrayers(new[] { row }, apply));

    public void StageSavedChainStart(ImamScheduleDataManager.RecitationRecord row, string id)
    {
        remoteChainChanges[row] = (id, 1);
        continuousSaveRequired = true;
    }

    private IEnumerator CheckContinuationDestination(DateTime date, Action<bool> completed)
    {
        bool visible = monthlyCalendarUI != null
            ? monthlyCalendarUI.CanOpenContinuationDate(imamSchedulePageUI.GetSelectedScheduleDate(), date)
            : new System.Globalization.UmAlQuraCalendar().GetMonth(imamSchedulePageUI.GetSelectedScheduleDate()) ==
              new System.Globalization.UmAlQuraCalendar().GetMonth(date);
        if (!visible)
        {
            ShowFeedback("الشهر التالي غير متاح في جدول الإمام بعد");
            completed(false);
            yield break;
        }

        bool? editable = null;
        imamSchedulePageUI.CheckPrayerPlanEditable(date, result => editable = result);
        float deadline = Time.realtimeSinceStartup + 15f;
        while (!editable.HasValue && Time.realtimeSinceStartup < deadline)
            yield return null;

        if (!ContinuousReadingRules.CanFollowDestination(visible, editable == true))
            ShowFeedback("خطة الوجهة للعرض فقط أو تعذر التحقق من صلاحية تعديلها");
        completed(editable == true);
    }

    private IEnumerator CheckAffectedPrayerDates(
        IEnumerable<ImamScheduleDataManager.RecitationRecord> changes, Action<bool> completed, bool showFailure = true)
    {
        int version = planLoadVersion;
        var days = changes.Where(row => row != null).Select(row => (row.schedule_id, row.day_id)).Distinct().ToList();
        DateTime source = imamSchedulePageUI.GetSelectedScheduleDate();
        bool? editable = null;
        imamSchedulePageUI.CheckPrayerPlanEditable(source, allowed => editable = allowed);
        float deadline = Time.realtimeSinceStartup + 15f;
        while (!editable.HasValue && Time.realtimeSinceStartup < deadline)
            yield return null;

        foreach (var day in days)
        {
            if (editable != true || version != planLoadVersion)
                break;

            DateTime? date = null;
            yield return scheduleDataManager.ReadContinuousDestinationDate(day.schedule_id, day.day_id, value => date = value);
            if (!date.HasValue)
            {
                editable = false;
                break;
            }

            editable = null;
            imamSchedulePageUI.CheckPrayerPlanEditable(date.Value, allowed => editable = allowed);
            deadline = Time.realtimeSinceStartup + 15f;
            while (!editable.HasValue && Time.realtimeSinceStartup < deadline)
                yield return null;
        }

        bool allowedAll = editable == true && version == planLoadVersion && !IsReadOnly;
        if (showFailure && !allowedAll && version == planLoadVersion)
            ShowFeedback("إحدى خطط القراءة للعرض فقط أو تعذر التحقق من صلاحية تعديلها");
        completed(allowedAll);
    }

    private IEnumerator ApplyWithEditablePrayers(
        IEnumerable<ImamScheduleDataManager.RecitationRecord> rows, Action apply, Action onRejected = null)
    {
        if (continuousCheckRunning || isPlanSaving)
            yield break;
        continuousCheckRunning = true;
        bool allowed = false;
        yield return WithDelayedContinuousLoading(CheckAffectedPrayerDates(rows, result => allowed = result),
            "Check affected plans", "جاري التحقق من خطط الصلاة...");
        continuousCheckRunning = false;
        if (allowed && !isPlanSaving)
            apply();
        else
            onRejected?.Invoke();
    }

    private bool IsCurrentPrayer(ImamScheduleDataManager.RecitationRecord row) =>
        row.schedule_id == scheduleDataManager.CurrentScheduleId &&
        row.day_id == scheduleDataManager.CurrentDayId &&
        row.prayer_id == scheduleDataManager.GetCurrentPrayerId(imamSchedulePageUI.SelectedPrayerName);

    private IEnumerator ReadChainForChange(string id, Action<bool> done)
    {
        if ((continuousSaveRequired && continuousBaselines.ContainsKey(id)) ||
            remoteChainChanges.Values.Any(change => change.id == id))
        {
            done(true);
            yield break;
        }

        ImamScheduleDataManager.RecitationRecord[] rows = null;
        yield return scheduleDataManager.ReadContinuousChain(id, result => rows = result);
        if (rows == null || rows.Any(row => row == null || row.chain_order <= 0) ||
            rows.GroupBy(row => row.chain_order).Any(group => group.Count() > 1))
        {
            done(false);
            yield break;
        }

        continuousBaselines[id] = rows;
        done(true);
    }

    private sealed class ChainMember
    {
        public SurahReadingCardUI Card;
        public ImamScheduleDataManager.RecitationRecord Row;
        public int Order;
        public (int surah, int start, int end)? RemoteRange;
        public int Surah => Card != null ? Card.SurahNumber : RemoteRange?.surah ?? Row.surah_id;
        public int Start => Card != null ? Card.StartAyah : RemoteRange?.start ?? Row.start_ayah;
        public int End => Card != null ? Card.EndAyah : RemoteRange?.end ?? Row.end_ayah;
    }

    private SurahReadingCardUI[] GetVisiblePlanReadings()
    {
        string prayer = imamSchedulePageUI.SelectedPrayerName;
        bool nightPrayer = prayer == "Taraweeh" || prayer == "Qiyam";
        Transform root = nightPrayer ? tasleemCardsContainer : rakahCardsContainer;
        IEnumerable<SurahReadingCardUI> cards = root.GetComponentsInChildren<SurahReadingCardUI>(true);
        if (nightPrayer && shafWitrContainer != null && shafWitrContainer.gameObject.activeSelf)
            cards = cards.Concat(shafWitrContainer.GetComponentsInChildren<SurahReadingCardUI>(true));

        return cards.Where(card => card.gameObject.activeSelf).ToArray();
    }

    private List<ChainMember> GetChainMembers(string id, SurahReadingCardUI[] cards)
    {
        var members = cards
            .Where(card => card.ChainId == id && card.ChainOrder.HasValue)
            .Select(card => new ChainMember { Card = card, Order = card.ChainOrder.Value }).ToList();

        foreach (var row in continuousBaselines.Values.SelectMany(rows => rows).Concat(remoteChainChanges.Keys).Distinct())
        {
            if (IsCurrentPrayer(row))
                continue;

            var membership = remoteChainChanges.TryGetValue(row, out var change)
                ? change : (id: row.Membership, order: row.chain_order);
            if (membership.id == id)
                members.Add(new ChainMember
                {
                    Row = row,
                    Order = membership.order,
                    RemoteRange = remoteRangeChanges.TryGetValue(row, out var range)
                        ? range : ((int surah, int start, int end)?)null
                });
        }

        return members.OrderBy(member => member.Order).ToList();
    }

    public void RequestContinuousEdit(
        SurahReadingCardUI card, int surah, int start, int end, Func<bool> isCurrent, Action apply, Action close)
    {
        if (IsReadOnly || isPlanLoading || isPlanSaving || planLoadFailed ||
            continuousCheckRunning || card == null)
            return;

        if (firstReadingDraft == null && currentPlanHasKhatmahChain && !OwnsLoadedKhatmahReading(card))
        {
            ShowFeedback("تعديل القراءات الأخرى غير متاح أثناء تحرير خطة الختمة");
            return;
        }

        if (firstReadingDraft != null)
        {
            ConfirmFirstReadingDraft(card, (surah, start, end), isCurrent, close);
            return;
        }

        if (string.IsNullOrWhiteSpace(card.ChainId) || !card.ChainOrder.HasValue)
        {
            apply();
            MarkPlanAsChanged();
            ShowFeedback("تم تعديل القراءة");
            return;
        }

        StartCoroutine(CheckContinuousEdit(card, surah, start, end, isCurrent, apply, close));
    }

    private IEnumerator CheckContinuousEdit(
        SurahReadingCardUI card, int surah, int start, int end, Func<bool> isCurrent, Action apply, Action close)
    {
        continuousCheckRunning = true;
        bool loaded = false;
        string id = card.ChainId;
        int version = planLoadVersion;
        yield return WithDelayedContinuousLoading(ReadChainForChange(id, result => loaded = result),
            "Read chain for edit", "جاري تحميل القراءات المتسلسلة...");
        continuousCheckRunning = false;
        if (version != planLoadVersion || IsReadOnly || isPlanSaving || !isCurrent())
            yield break;

        var database = FindFirstObjectByType<DatabaseManager>();
        var cards = GetVisiblePlanReadings();
        var members = loaded ? GetChainMembers(id, cards) : new List<ChainMember>();
        int index = members.FindIndex(member => member.Card == card);
        if (database == null || database.GetAyahCount(surah) < end || index < 0 ||
            members.GroupBy(member => member.Order).Any(group => group.Count() > 1))
        {
            ShowRangeProblem("تعذر التحقق من أعضاء السلسلة أو نطاق الآيات.");
            yield break;
        }

        ChainMember previous = index > 0 ? members[index - 1] : null;
        ChainMember next = index + 1 < members.Count ? members[index + 1] : null;
        bool startsEditablePart = previous == null;
        if (previous?.Row != null)
        {
            bool previousEditable = false;
            continuousCheckRunning = true;
            yield return CheckAffectedPrayerDates(new[] { previous.Row }, result => previousEditable = result,
                showFailure: false);
            continuousCheckRunning = false;
            if (version != planLoadVersion || IsReadOnly || isPlanSaving || !isCurrent())
                yield break;
            startsEditablePart = !previousEditable;
        }

        bool before = previous == null || AreAdjacent(database, previous.Surah, previous.End, surah, start);
        bool after = next == null || AreAdjacent(database, surah, end, next.Surah, next.Start);

        void StartDraft(bool continueEditing)
        {
            if (version != planLoadVersion || IsReadOnly || isPlanSaving || !isCurrent())
                return;
            var draft = new FirstReadingDraft(id, members, index, !before);
            firstReadingDraft = draft;
            draft.Ranges[index] = (surah, start, end);
            close();
            if (continueEditing)
                StartCoroutine(OpenNextDraftMember(draft));
            else
                FinishFirstReadingDraft(draft);
        }

        void CommitIndependent()
        {
            if (version != planLoadVersion || IsReadOnly || isPlanSaving || !isCurrent())
                return;
            if (index == 0)
                PromoteRemainingMembers(members, id);
            else
                SplitSurvivingMembers(members, position => position == index);
            card.SetContinuousChain(null, null);
            continuousSaveRequired = true;
            apply();
            MarkPlanAsChanged();
            ShowFeedback("تم تعديل القراءة");
        }

        if (next != null && (before || startsEditablePart))
        {
            ShowContinuousActionPopup("تعديل القراءة المتسلسلة", "هل تريد تعديل القراءة التالية؟",
                "تعديل التالية", "إنهاء", () => StartDraft(true), () => StartDraft(false),
                showClose: true);
        }
        else if (before && after || startsEditablePart)
        {
            StartDraft(false);
        }
        else
        {
            ShowContinuousActionPopup("تعديل نطاق القراءة",
                "النطاق الجديد يقطع تسلسل القراءة. يمكنك اعتماد هذه القراءة مستقلة.",
                "اعتمادها كقراءة مستقلة", "رجوع",
                () => StartCoroutine(ApplyWithEditablePrayers(
                    members.Skip(index + 1).Select(member => member.Row), CommitIndependent)),
                null);
        }
    }

    private sealed class FirstReadingDraft
    {
        public readonly string Id;
        public readonly List<ChainMember> Members;
        public readonly Dictionary<int, (int surah, int start, int end)> Ranges =
            new Dictionary<int, (int surah, int start, int end)>();
        public int Position;
        public SurahReadingCardUI EditorCard;

        public readonly int FirstPosition;
        public readonly bool SplitBefore;

        public FirstReadingDraft(string id, List<ChainMember> members, int position, bool splitBefore)
        {
            Id = id;
            Members = members;
            Position = position;
            FirstPosition = position;
            SplitBefore = splitBefore;
        }
    }

    private FirstReadingDraft firstReadingDraft;
    private readonly Dictionary<ImamScheduleDataManager.RecitationRecord, (int surah, int start, int end)> remoteRangeChanges =
        new Dictionary<ImamScheduleDataManager.RecitationRecord, (int surah, int start, int end)>();

    public void CancelFirstReadingDraft()
    {
        if (firstReadingDraft == null)
            return;
        if (firstReadingDraft.EditorCard != null)
            Destroy(firstReadingDraft.EditorCard.gameObject);
        firstReadingDraft = null;
    }

    private IEnumerator OpenNextDraftMember(FirstReadingDraft draft)
    {
        if (draft != firstReadingDraft || continuousCheckRunning || isPlanSaving)
            yield break;

        int position = draft.Position + 1;
        ChainMember member = draft.Members[position];
        var previous = draft.Ranges[position - 1];
        if (!TryGetNextContinuousPosition(previous.surah, previous.end, out int surah,
                out string surahName, out int start))
        {
            FinishFirstReadingDraft(draft);
            yield break;
        }

        if (member.Row != null)
        {
            DateTime? date = null;
            bool allowed = false;
            continuousCheckRunning = true;
            yield return WithDelayedContinuousLoading(scheduleDataManager.ReadContinuousDestinationDate(
                member.Row.schedule_id, member.Row.day_id, value => date = value),
                "Resolve next edit destination", "جاري تحديد موعد القراءة التالية...");
            if (date.HasValue && draft == firstReadingDraft)
                yield return CheckContinuationDestination(date.Value, value => allowed = value);
            continuousCheckRunning = false;
            if (draft != firstReadingDraft)
                yield break;
            if (!allowed)
            {
                OfferNextDraftEdit(draft);
                yield break;
            }
        }

        if (draft.EditorCard != null)
            Destroy(draft.EditorCard.gameObject);

        var editorCard = new GameObject("Continuous reading draft").AddComponent<SurahReadingCardUI>();
        editorCard.transform.SetParent(transform, false);
        editorCard.Setup(surah, surahName, start, start, false);
        editorCard.SetContinuousChain(draft.Id, member.Order);
        draft.Position = position;
        draft.EditorCard = editorCard;
        surahPickerUI.OpenChainEditForReading(editorCard, clearEndAyah: true);
    }

    private void ConfirmFirstReadingDraft(SurahReadingCardUI card, (int surah, int start, int end) range,
        Func<bool> isCurrent, Action close)
    {
        var draft = firstReadingDraft;
        var database = FindFirstObjectByType<DatabaseManager>();
        if (draft.EditorCard != card || !isCurrent() || database == null ||
            range.end > database.GetAyahCount(range.surah))
            return;

        int position = draft.Position;
        var previous = draft.Ranges[position - 1];
        if (!AreAdjacent(database, previous.surah, previous.end, range.surah, range.start))
        {
            ShowRangeProblem("ابدأ من الآية التالية للقراءة السابقة لإكمال السلسلة.");
            return;
        }

        draft.Ranges[position] = range;
        close();
        OfferNextDraftEdit(draft);
    }

    private void OfferNextDraftEdit(FirstReadingDraft draft)
    {
        var range = draft.Ranges[draft.Position];
        if (draft.Position + 1 >= draft.Members.Count ||
            !TryGetNextContinuousPosition(range.surah, range.end, out _, out _, out _))
        {
            FinishFirstReadingDraft(draft);
            return;
        }

        ShowContinuousActionPopup("تعديل القراءة المتسلسلة", "هل تريد تعديل القراءة التالية؟",
            "تعديل التالية", "إنهاء",
            () => StartCoroutine(OpenNextDraftMember(draft)),
            () => FinishFirstReadingDraft(draft),
            showClose: true, cancelAction: CancelFirstReadingDraft);
    }

    private void FinishFirstReadingDraft(FirstReadingDraft draft)
    {
        if (draft != firstReadingDraft || IsReadOnly || isPlanSaving)
            return;

        var database = FindFirstObjectByType<DatabaseManager>();
        if (database == null)
        {
            CancelFirstReadingDraft();
            ShowFeedback("تعذر التحقق من تسلسل القراءة");
            return;
        }

        int tail = draft.Position + 1;
        bool hasRemainingMembers = tail < draft.Members.Count;
        int firstAffected = draft.FirstPosition;

        void ApplyDraft()
        {
            if (draft != firstReadingDraft || IsReadOnly || isPlanSaving)
                return;

            string editedId = draft.SplitBefore ? NewChainSegment(draft.Id) : draft.Id;
            string remainingId = hasRemainingMembers ? NewChainSegment(draft.Id) : null;
            for (int i = firstAffected; i < draft.Members.Count; i++)
            {
                var member = draft.Members[i];
                string id = i >= tail ? remainingId : editedId;
                int order = i >= tail ? i - tail + 1 :
                    draft.SplitBefore ? i - firstAffected + 1 : member.Order;

                if (i >= tail || draft.SplitBefore || member.Row != null)
                    ChangeMembership(member, id, order);
                if (!draft.Ranges.TryGetValue(i, out var edited))
                    continue;
                if (member.Card != null)
                    member.Card.Setup(edited.surah, GetSurahNameFromDatabase(edited.surah), edited.start, edited.end,
                        edited.start == 1 && edited.end == database.GetAyahCount(edited.surah));
                else
                    remoteRangeChanges[member.Row] = edited;
            }

            continuousSaveRequired = true;
            CancelFirstReadingDraft();
            MarkPlanAsChanged();
            ShowFeedback("تم تعديل القراءة");
        }

        StartCoroutine(ApplyWithEditablePrayers(draft.Members.Skip(firstAffected).Select(member => member.Row),
            ApplyDraft, CancelFirstReadingDraft));
    }

    private void PromoteRemainingMembers(List<ChainMember> members, string id)
    {
        for (int i = 1; i < members.Count; i++)
            ChangeMembership(members[i], id, i);
    }

    private static bool AreAdjacent(DatabaseManager database, int leftSurah, int end, int rightSurah, int start) =>
        ContinuousReadingRules.AreAdjacent(leftSurah, end, database.GetAyahCount(leftSurah), rightSurah, start);


    private void ShowRangeProblem(string description) =>
        ShowContinuousActionPopup("تحقق من نطاق القراءة", description,
            null, "رجوع لتعديل النطاق", null, null, "×");

    private void ChangeMembership(ChainMember member, string id, int order)
    {
        if (member.Card != null)
            member.Card.SetContinuousChain(id, order);
        else
            remoteChainChanges[member.Row] = (id, order);
    }

    public bool OwnsLoadedKhatmahReading(SurahReadingCardUI card) =>
        card != null && loadedReadingRows.TryGetValue(card, out var row) && row.KhatmahOwner != null;

    public bool CanRemoveReading(SurahReadingCardUI card) =>
        card != null && !IsReadOnly && HasCurrentPlanContext && !isPlanSaving &&
        firstReadingDraft == null && (!currentPlanHasKhatmahChain || OwnsLoadedKhatmahReading(card));

    private static string NewChainSegment(string current)
    {
        string part = Guid.NewGuid().ToString("N");
        string owner = ContinuousReadingRules.GetKhatmahOwnerChain(current);
        return owner == null ? part : owner + "/" + part;
    }

    public void ShowDeleteContinuousReadingPopup(
        SurahReadingCardUI card, Func<bool> isCurrent, Action deleteOnly, Action deleteWholeChain)
    {
        if (!CanRemoveReading(card) || continuousCheckRunning || card == null)
            return;

        StartCoroutine(PreviewContinuousDelete(card, isCurrent, deleteOnly, deleteWholeChain));
    }

    private IEnumerator PreviewContinuousDelete(
        SurahReadingCardUI card, Func<bool> isCurrent, Action deleteOnly, Action deleteWholeChain)
    {
        int version = planLoadVersion;
        string id = card.ChainId;
        bool loaded = false;
        continuousCheckRunning = true;
        yield return WithDelayedContinuousLoading(ReadChainForChange(id, result => loaded = result),
            "Open chain deletion confirmation", "جاري تحميل القراءات المتسلسلة...");
        continuousCheckRunning = false;

        if (version != planLoadVersion || !CanRemoveReading(card) || !isCurrent() || card.ChainId != id)
            yield break;

        var members = loaded ? GetChainMembers(id, GetVisiblePlanReadings()) : new List<ChainMember>();
        int index = members.FindIndex(member => member.Card == card);
        if (index < 0 || members.GroupBy(member => member.Order).Any(group => group.Count() > 1))
        {
            ShowFeedback("تعذر التحقق من السلسلة قبل الحذف");
            yield break;
        }

        bool splits = index > 0 && index < members.Count - 1;
        if (members.Count == 1)
        {
            ConfirmIndependentReadingDelete(card, () => { if (isCurrent()) deleteOnly(); });
            yield break;
        }

        string description = "هل تريد حذف هذه القراءة فقط، أم حذف جميع قراءات السلسلة؟";
        if (splits)
            description += "\nحذف هذه القراءة فقط يفصل السلسلة إلى جزأين.";

        ShowContinuousActionPopup(
            "حذف قراءة متسلسلة", description,
            "حذف هذه القراءة فقط",
            "حذف السلسلة كاملة",
            () => { if (isCurrent()) deleteOnly(); },
            () => { if (isCurrent()) deleteWholeChain(); },
            showClose: true);
    }

    public void RequestContinuousDelete(SurahReadingCardUI card, bool wholeChain, Action apply)
    {
        if (IsReadOnly || isPlanLoading || isPlanSaving || planLoadFailed ||
            continuousCheckRunning || card == null)
            return;

        if (!CanRemoveReading(card) || string.IsNullOrWhiteSpace(card.ChainId))
            return;

        StartCoroutine(WithDelayedContinuousLoading(PrepareContinuousDelete(card, wholeChain, apply),
            wholeChain ? "Prepare whole chain deletion" : "Prepare single chain reading deletion",
            "جاري التحقق من القراءات قبل الحذف..."));
    }

    private IEnumerator PrepareContinuousDelete(SurahReadingCardUI card, bool wholeChain, Action apply)
    {
        continuousCheckRunning = true;
        bool loaded = false;
        int version = planLoadVersion;
        string id = card.ChainId;
        yield return ReadChainForChange(id, result => loaded = result);
        continuousCheckRunning = false;
        if (version != planLoadVersion || card == null || IsReadOnly || isPlanSaving)
            yield break;

        var members = loaded ? GetChainMembers(id, GetVisiblePlanReadings()) : new List<ChainMember>();
        int first = members.FindIndex(member => member.Card == card);
        if (first < 0 || members.GroupBy(member => member.Order).Any(group => group.Count() > 1))
        {
            ShowFeedback("تعذر التحقق من السلسلة قبل الحذف");
            yield break;
        }

        bool allowed = false;
        yield return CheckAffectedPrayerDates(
            members.Where((member, index) => wholeChain || index > first).Select(member => member.Row),
            result => allowed = result);
        if (!allowed || card == null || isPlanSaving)
            yield break;

        if (wholeChain)
        {
            if (id == ContinuousReadingRules.GetKhatmahOwnerChain(id))
                wholeKhatmahChainsToDelete.Add(id);

            foreach (var member in members)
            {
                if (member.Row == null)
                    continue;
                if (string.IsNullOrWhiteSpace(member.Row.chain_id))
                    remoteChainChanges.Remove(member.Row);
                else
                    remoteChainChanges[member.Row] = (null, 0);
            }
        }
        else if (members.Count == 2 && ContinuousReadingRules.GetKhatmahOwnerChain(id) == null &&
                 members[1 - first].Card != null)
        {
            members[1 - first].Card.SetContinuousChain(null, null);
        }
        else if (first == 0)
        {
            PromoteRemainingMembers(members, id);
        }
        else
        {
            SplitSurvivingMembers(members, index => index == first);
        }
        continuousSaveRequired = true;
        apply();
    }

    private void SplitSurvivingMembers(List<ChainMember> members, Func<int, bool> removed)
    {
        int[] parts = ContinuousReadingRules.GetSurvivingParts(
            Enumerable.Range(0, members.Count).Select(removed).ToArray());
        var segmentIds = new Dictionary<int, string>();
        var segmentOrders = new Dictionary<int, int>();
        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i] <= 0)
                continue;

            if (!segmentIds.TryGetValue(parts[i], out string segment))
            {
                segment = NewChainSegment(members[0].Card != null ? members[0].Card.ChainId : members[0].Row.Membership);
                segmentIds.Add(parts[i], segment);
            }

            segmentOrders.TryGetValue(parts[i], out int order);
            segmentOrders[parts[i]] = ++order;
            ChangeMembership(members[i], segment, order);
        }


    }

    public void ConfirmIndependentReadingDelete(SurahReadingCardUI card, Action delete)
    {
        if (!CanRemoveReading(card))
            return;

        ShowContinuousActionPopup("حذف قراءة", "هل تريد حذف هذه القراءة؟",
            "حذف هذه القراءة", null,
            () => { if (CanRemoveReading(card)) delete(); }, null, showClose: true);
    }

    public bool CanAddIndependentReadingToKhatmahRakah(RakahCardUI rakah) =>
        rakah != null && loadedKhatmahRakahIds.ContainsKey(rakah) &&
        !IsReadOnly && !isPlanLoading && !isPlanSaving && firstReadingDraft == null;

    public void ClearOpenPrayerReadingCards()
    {
        foreach (var card in GetVisiblePlanReadings())
        {
            var rakah = card.GetComponentInParent<RakahCardUI>();
            card.gameObject.SetActive(false);
            card.transform.SetParent(null, false);
            Destroy(card.gameObject);
            if (rakah != null && rakah.NoReadingText != null)
                rakah.NoReadingText.SetActive(true);
        }
    }

    private IEnumerator SaveClearedPrayerReadings(string prayerName)
    {
        scheduleDataManager.MarkLastOperationFailed();
        if (GetVisiblePlanReadings().Length != 0)
            yield break;

        var body = new JObject
        {
            ["schedule_id"] = scheduleDataManager.CurrentScheduleId,
            ["day_id"] = scheduleDataManager.CurrentDayId,
            ["prayer_id"] = scheduleDataManager.GetCurrentPrayerId(prayerName),
            ["expected_readings"] = manualReadingBaseline
        };

        yield return scheduleDataManager.SaveContinuousPrayerPlan(
            new JObject { ["p_plan"] = body }.ToString(Newtonsoft.Json.Formatting.None),
            clearPrayerReadings: true);
        if (scheduleDataManager.LastOperationSucceeded)
        {
            manualReadingBaseline = new JArray();
            loadedReadingRows.Clear();
            ResetContinuousChanges();
        }
    }

    private IEnumerator SaveLoadedKhatmahChanges()
    {
        var changes = new JArray();
        var applied = new List<(ImamScheduleDataManager.RecitationRecord row, string id, int order,
            (int surah, int start, int end) range, bool delete)>();

        void AddChange(ImamScheduleDataManager.RecitationRecord row, string id, int order,
            (int surah, int start, int end) range, bool delete)
        {
            string part = id != null && id.Contains("/") ? id.Substring(id.IndexOf('/') + 1) : null;
            changes.Add(new JObject
            {
                ["row"] = JObject.FromObject(row), ["delete"] = delete,
                ["part"] = part, ["order"] = order == 0 ? (int?)null : order,
                ["surah"] = range.surah, ["start"] = range.start, ["end"] = range.end
            });
            applied.Add((row, id, order, range, delete));
        }

        foreach (var pair in loadedReadingRows)
        {
            var card = pair.Key;
            var row = pair.Value;
            if (row.KhatmahOwner == null)
                continue;

            if (card == null || !card.gameObject.activeSelf)
                AddChange(row, null, 0, (row.surah_id, row.start_ayah, row.end_ayah), true);
            else if (card.ChainId != row.Membership || (card.ChainOrder ?? 0) != row.chain_order ||
                     card.SurahNumber != row.surah_id || card.StartAyah != row.start_ayah || card.EndAyah != row.end_ayah)
                AddChange(row, card.ChainId, card.ChainOrder ?? 0,
                    (card.SurahNumber, card.StartAyah, card.EndAyah), false);
        }

        foreach (var pair in remoteChainChanges)
        {
            var row = pair.Key;
            if (row.KhatmahOwner == null)
            {
                scheduleDataManager.MarkLastOperationFailed();
                yield break;
            }

            var range = remoteRangeChanges.TryGetValue(row, out var changed)
                ? changed : (row.surah_id, row.start_ayah, row.end_ayah);
            AddChange(row, pair.Value.id, pair.Value.order, range, pair.Value.id == null);
        }

        var additions = new List<(SurahReadingCardUI card, ImamScheduleDataManager.RecitationRecord row)>();
        foreach (var pair in loadedKhatmahRakahIds)
        {
            int nextId = loadedReadingRows.Values.Where(row => row.rakah_id == pair.Value)
                .Select(row => row.recitation_id).DefaultIfEmpty().Max();
            foreach (var card in pair.Key.GetReadingCards())
            {
                if (loadedReadingRows.ContainsKey(card))
                    continue;

                additions.Add((card, new ImamScheduleDataManager.RecitationRecord
                {
                    schedule_id = scheduleDataManager.CurrentScheduleId,
                    day_id = (int)scheduleDataManager.CurrentDayId,
                    prayer_id = scheduleDataManager.GetCurrentPrayerId(imamSchedulePageUI.SelectedPrayerName),
                    rakah_id = pair.Value,
                    recitation_id = ++nextId,
                    surah_id = card.SurahNumber,
                    start_ayah = card.StartAyah,
                    end_ayah = card.EndAyah
                }));
            }
        }

        if (changes.Count == 0 && additions.Count == 0)
        {
            scheduleDataManager.MarkLastOperationSuccessful();
            yield break;
        }

        yield return scheduleDataManager.SaveContinuousPrayerPlan(
            new JObject { ["p_plan"] = new JObject
            {
                ["schedule_id"] = scheduleDataManager.CurrentScheduleId,
                ["changes"] = changes,
            ["whole_khatmah_chains_to_delete"] = JArray.FromObject(wholeKhatmahChainsToDelete),
                ["independent_additions"] = JArray.FromObject(additions.Select(item => item.row)),
                ["baselines"] = new JObject(continuousBaselines
                    .Where(pair => ContinuousReadingRules.GetKhatmahOwnerChain(pair.Key) != null)
                    .Select(pair => new JProperty(pair.Key, JArray.FromObject(pair.Value))))
            } }.ToString(Newtonsoft.Json.Formatting.None), khatmahChanges: true,
            hasIndependentAdditions: additions.Count > 0);

        if (!scheduleDataManager.LastOperationSucceeded)
            yield break;

        foreach (var addition in additions)
            loadedReadingRows.Add(addition.card, addition.row);

        foreach (var operation in applied)
        {
            if (operation.delete)
                continue;
            var row = operation.row;
            row.chain_order = operation.order;
            row.khatmah_chain_part = operation.id != null && operation.id.Contains("/")
                ? operation.id.Substring(operation.id.IndexOf('/') + 1) : null;
            (row.surah_id, row.start_ayah, row.end_ayah) = operation.range;
        }

        foreach (var key in loadedReadingRows.Keys.Where(card => card == null || !card.gameObject.activeSelf).ToArray())
            loadedReadingRows.Remove(key);
        ResetContinuousChanges();
    }

    private IEnumerator SaveManualChainChanges(string prayerName, string time, string iqama,
        int completion, int? tasleemCount)
    {
        var rakahs = new JArray();
        var readings = new JArray();
        var savedCards = new Dictionary<SurahReadingCardUI, ImamScheduleDataManager.RecitationRecord>();

        void AddRakah(RakahCardUI rakah, int? tasleem, string section)
        {
            int rakahId = rakahs.Count + 1;
            rakahs.Add(new JObject
            {
                ["rakah_id"] = rakahId, ["rakah_number"] = rakah.RakahNumber,
                ["tasleem_number"] = tasleem, ["rakah_section"] = section
            });
            int index = 0;
            foreach (var card in rakah.GetReadingCards())
            {
                savedCards[card] = new ImamScheduleDataManager.RecitationRecord
                {
                    schedule_id = scheduleDataManager.CurrentScheduleId, day_id = (int)scheduleDataManager.CurrentDayId,
                    prayer_id = scheduleDataManager.GetCurrentPrayerId(prayerName), rakah_id = rakahId,
                    recitation_id = index + 1, surah_id = card.SurahNumber, start_ayah = card.StartAyah,
                    end_ayah = card.EndAyah, chain_id = card.ChainId, chain_order = card.ChainOrder ?? 0
                };
                readings.Add(new JObject
                {
                    ["rakah_id"] = rakahId, ["recitation_id"] = ++index,
                    ["surah_id"] = card.SurahNumber, ["start_ayah"] = card.StartAyah,
                    ["end_ayah"] = card.EndAyah, ["chain_id"] = card.ChainId,
                    ["chain_order"] = card.ChainOrder
                });
            }
        }

        if (!tasleemCount.HasValue)
        {
            foreach (var rakah in rakahCardsContainer.GetComponentsInChildren<RakahCardUI>(true))
                AddRakah(rakah, null, "main");
        }
        else
        {
            foreach (var tasleem in tasleemCardsContainer.GetComponentsInChildren<TasleemCardUI>(true))
                foreach (var rakah in tasleem.GetRakahCards())
                    AddRakah(rakah, tasleem.TasleemNumber, "main");

            if (shafWitrContainer != null && shafWitrContainer.gameObject.activeInHierarchy)
                foreach (var special in shafWitrContainer.GetComponentsInChildren<TasleemCardUI>(true))
                    foreach (var rakah in special.GetRakahCards())
                        AddRakah(rakah, null, special.Section);
        }

        var baselines = new JObject();
        foreach (var baseline in continuousBaselines.Where(pair => !pair.Key.StartsWith("khatmah:", StringComparison.Ordinal)))
            baselines[baseline.Key] = JArray.FromObject(baseline.Value);

        var changes = new JArray();
        foreach (var pair in remoteChainChanges)
            changes.Add(new JObject
            {
                ["row"] = JObject.FromObject(pair.Key), ["chain_id"] = pair.Value.id,
                ["chain_order"] = pair.Value.order,
                ["delete"] = pair.Value.id == null,
                ["start_chain"] = string.IsNullOrWhiteSpace(pair.Key.chain_id),
                ["range"] = remoteRangeChanges.TryGetValue(pair.Key, out var range)
                    ? new JObject { ["surah_id"] = range.surah, ["start_ayah"] = range.start, ["end_ayah"] = range.end }
                    : null
            });

        var body = new JObject
        {
            ["schedule_id"] = scheduleDataManager.CurrentScheduleId,
            ["day_id"] = scheduleDataManager.CurrentDayId,
            ["prayer_id"] = scheduleDataManager.GetCurrentPrayerId(prayerName),
            ["prayer_type"] = prayerName, ["prayer_time"] = time,
            ["update_night_prayer_time"] = nightPrayerTimeEdited,
            ["iqama_time"] = string.IsNullOrEmpty(iqama) ? null : iqama,
            ["completion_percentage"] = completion, ["tasleem_count"] = tasleemCount,
            ["rakahs"] = rakahs, ["readings"] = readings,
            ["baselines"] = baselines, ["remote_changes"] = changes,
            ["expected_readings"] = manualReadingBaseline
        };
        yield return scheduleDataManager.SaveContinuousPrayerPlan(
            new JObject { ["p_plan"] = body }.ToString(Newtonsoft.Json.Formatting.None),
            true);

        if (scheduleDataManager.LastOperationSucceeded)
        {
            manualReadingBaseline = (JArray)readings.DeepClone();
            loadedReadingRows.Clear();
            foreach (var pair in savedCards)
                loadedReadingRows.Add(pair.Key, pair.Value);
            ResetContinuousChanges();
        }
    }
}
