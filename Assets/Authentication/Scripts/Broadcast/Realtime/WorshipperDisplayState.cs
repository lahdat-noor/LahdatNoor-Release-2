using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Newtonsoft.Json.Linq;

// Inbound-only RC1 model. Do not extend the shared, Imam-serialized BroadcastPacket.
/// <summary>
/// Validates the admitted broadcast stream and retains canonical Quran and transcript state.
/// Transport receipt is not admission: identity, sequence, transcript and position guards
/// must pass before a change can reach the renderer. This model performs no Unity UI calls.
/// </summary>
public sealed class WorshipperDisplayState
{
    public enum Change { None, Quran, QuranPreview, Basmala, Phrase, Dua, LegacyInfo, Clear, End, VerifyEnd, SyncStatus, Speech }
    public enum BroadcastStatus { Invalid, Ambiguous, Active, Ended }

    private sealed class Verse
    {
        public int Surah;
        public long Occurrence;
        public int Ayah;
        public int Count;
        public bool Complete;
        public bool UnresolvedMetadata;
        public readonly SortedDictionary<int, string> Words = new SortedDictionary<int, string>();
    }

    private readonly Dictionary<string, Verse> verses = new Dictionary<string, Verse>();
    private readonly List<Verse> order = new List<Verse>();
    private readonly HashSet<string> messageIds = new HashSet<string>();
    private readonly Queue<string> recentIds = new Queue<string>();
    private string legacyQuran = "";
    private long activeSurah;
    private string quranPreviewId, quranPreviewText = "";
    private long quranPreviewRevision, quranPreviewOccurrence;
    private readonly HashSet<string> closedQuranPreviews = new HashSet<string>();
    public bool QuranPreviewHandoff { get; private set; }
    public bool QuranLocationPending => quranPreviewId != null;

    private void CloseQuranPreview()
    {
        if (quranPreviewId != null && closedQuranPreviews.Count < 8192) closedQuranPreviews.Add(quranPreviewId);
        quranPreviewId = null; quranPreviewText = ""; quranPreviewRevision = 0;
    }
    public string BroadcastId { get; private set; }
    public string SessionId { get; private set; }
    public long LastDisplaySequence { get; private set; }
    public bool Ended { get; private set; }
    public string TemporaryText { get; private set; }
    // Independent of canonical Quran slots and temporary phrase leases.
    public string DuaText { get; private set; } = "";
    public string DuaTranscriptId { get; private set; }
    public long DuaSegmentIndex { get; private set; } = -1;
    public bool DuaActive => DuaTranscriptId != null;
    private string duaConfirmedSnapshot = "";
    private long duaSourceEpoch = -1;
    private bool duaReplaceableSnapshots;
    private readonly HashSet<string> closedDuaTranscripts = new HashSet<string>();
    public string SpeechText { get; private set; } = "";
    public string SpeechTranscriptId { get; private set; }
    public long SpeechSegmentIndex { get; private set; } = -1;
    private string speechPhase;
    private string speechSnapshot = "";
    private int speechVisibleStart;
    private double speechExpiresAt;

    // Retain transcript/order barriers and the cumulative snapshot after hiding.
    // A later update may show its new suffix, never the expired prefix again.
    /// <summary>
    /// Hides speech after the last accepted text update while retaining stale-event barriers.
    /// The caller supplies an unscaled clock; audio activity cannot extend this deadline.
    /// </summary>
    public bool ExpireSpeech(double now)
    {
        if (SpeechText.Length == 0 || now < speechExpiresAt) return false;
        SpeechText = "";
        speechVisibleStart = speechSnapshot.Length + 1;
        return true;
    }
    private bool prePrayerSpeechClosed;
    private readonly HashSet<string> closedSpeechTranscripts = new HashSet<string>();

    private void CloseSpeech()
    {
        if (SpeechTranscriptId != null) closedSpeechTranscripts.Add(SpeechTranscriptId);
        SpeechTranscriptId = null;
        SpeechSegmentIndex = -1;
        SpeechText = "";
        speechSnapshot = "";
        speechVisibleStart = 0;
    }
    public string Diagnostic { get; private set; }
    public bool HasIncompleteQuran { get; private set; }
    public bool QuranReanchored { get; private set; }
    public bool SynchronizationUncertain { get; private set; }
    public bool QuranSynchronizationUncertain { get; private set; }
    private bool prayerSynchronizationUncertain;
    private bool pipelineSynchronizationUnavailable;
    // This recitation indicator does not expose internal posture/rakah doubt.
    // Quran and pipeline warnings still require their own accepted resolution.
    public bool RecitationSynchronizationUncertain => QuranSynchronizationUncertain
        || pipelineSynchronizationUnavailable;

    // Called only by the existing active-broadcast REST lifecycle, never by a packet.
    public bool BindBroadcast(string broadcastId)
    {
        if (Ended || string.IsNullOrEmpty(broadcastId)) return false;
        if (BroadcastId != null) return BroadcastId == broadcastId;
        BroadcastId = broadcastId;
        return true;
    }

    // Optional authoritative lifecycle anchor. Never replace a populated stream.
    public bool AdmitSession(string broadcastId, string sessionId)
    {
        if (string.IsNullOrEmpty(sessionId) || !BindBroadcast(broadcastId)) return false;
        if (SessionId != null) return SessionId == sessionId;
        SessionId = sessionId;
        legacyQuran = "";
        return true;
    }

    // Used by the real REST callback as well as deterministic lifecycle tests.
    public BroadcastStatus ObserveActiveBroadcasts(string json)
    {
        JArray active;
        try { active = JArray.Parse(json); }
        catch (Newtonsoft.Json.JsonException) { return BroadcastStatus.Invalid; }
        var ids = new HashSet<string>();
        foreach (JToken row in active)
        {
            var obj = row as JObject;
            var id = obj?["id"];
            if (id == null || (id.Type != JTokenType.String && id.Type != JTokenType.Integer)
                || string.IsNullOrWhiteSpace(id.ToString())) return BroadcastStatus.Invalid;
            ids.Add(id.ToString());
        }
        if (Ended) return BroadcastStatus.Ended;
        if (ids.Count == 0 || (BroadcastId != null && !ids.Contains(BroadcastId)))
        {
            End();
            return BroadcastStatus.Ended;
        }
        if (BroadcastId != null) return BroadcastStatus.Active;
        if (ids.Count != 1) return BroadcastStatus.Ambiguous;
        foreach (string id in ids) BindBroadcast(id);
        return BroadcastStatus.Active;
    }

    public static bool TryEnvelope(string json, string topic, out JObject packet)
    {
        packet = null;
        try
        {
            var envelope = JObject.Parse(json);
            if (String(envelope, "topic") != topic || String(envelope, "event") != "broadcast") return false;
            var payload = envelope["payload"] as JObject;
            if (payload == null || String(payload, "event") != "prayer_packet") return false;
            packet = payload["payload"] as JObject;
            return packet != null;
        }
        catch (Newtonsoft.Json.JsonException) { return false; }
    }

    /// <summary>
    /// Validates a packet and returns the presentation change the receiver may apply.
    /// Quran, prayer-only doubt, pipeline warnings and transcript lifetime are independent.
    /// A matching content-free DUA END closes its transcript without synthesizing text;
    /// renderer lease ownership separately protects any newer overlay.
    /// </summary>
    public Change Apply(JObject packet, double now = 0)
    {
        Diagnostic = null;
        QuranReanchored = false;
        QuranPreviewHandoff = false;
        if (Ended || packet == null) return Change.None;
        string action = String(packet, "action");
        string type = String(packet, "displayType");
        string text = String(packet, "text");
        if (DuaActive && action == "SHOW_QURAN")
            return Reject("Quran output requires an admitted DUA exit first.");
        bool control = action == "CLEAR_SCREEN" || action == "END_BROADCAST";
        bool scoped = packet["sessionId"] != null || packet["broadcastSessionId"] != null;

        // The real legacy END has no identity. Verify the bound broadcast in REST.
        if (action == "END_BROADCAST" && !scoped) return Change.VerifyEnd;

        if (control)
        {
            if (!AcceptIdentity(packet, scoped, true)) return Change.None;
            CloseQuranPreview();
            ClearQuran();
            CloseDua();
            CloseSpeech();
            TemporaryText = "";
            if (action == "END_BROADCAST")
            {
                ClearSynchronizationWarnings();
                Ended = true;
                return Change.End;
            }
            return Change.Clear;
        }

        Change change;
        string[] words = null;
        long start = 0, end = 0, count = 0, surah = 0, ayah = 0, occurrence = 0;
        bool complete = false;
        long previewVersion = 0, previewRevision = 0, previewStart = 0, previewEnd = 0;
        string previewId = String(packet, "quranPreviewId"), previewPhase = String(packet, "quranPreviewPhase");
        if (action == "UPDATE_SYNC_STATUS" && type == "SYNC_STATUS")
        {
            long version;
            string status = String(packet, "syncStatus");
            var dimensions = packet["dimensions"] as JObject;
            if (!Integer(packet, "contractVersion", out version) || version != 2 || dimensions == null || dimensions.Count != 3
                || (status != "SYNCED" && status != "UNCERTAIN" && status != "AUDIO_UNAVAILABLE")
                || packet["reason"]?.Type != JTokenType.String || !string.IsNullOrEmpty(text)
                || packet["surah"] != null || packet["ayah"] != null || packet["durationMs"] != null)
                return Reject("Invalid synchronization-status contract.");
            foreach (string dimension in new[] { "quran", "prayer", "pipeline" })
            {
                string value = String(dimensions, dimension);
                if (value != "UNKNOWN" && value != "SUPPORTED" && value != "UNCERTAIN" && value != "UNAVAILABLE" && value != "NOT_APPLICABLE")
                    return Reject("Invalid synchronization dimension.");
            }
            change = Change.SyncStatus;
        }
        else if (action == "SHOW_QURAN" && type == "QURAN_PREVIEW")
        {
            long version;
            if (!Integer(packet, "contractVersion", out version) || version != 2
                || !Integer(packet, "quranPreviewVersion", out previewVersion) || previewVersion != 1
                || !Integer(packet, "quranPreviewRevision", out previewRevision) || previewRevision < 1
                || previewRevision > 8192 || string.IsNullOrEmpty(previewId) || previewId.Length > 256
                || !Integer(packet, "recitationOccurrenceId", out occurrence) || occurrence < 0
                || String(packet, "quranLocationStatus") != "PENDING"
                || String(packet, "captionEvidence") != "PRIMARY_ASR_CANONICAL_CONSENSUS"
                || (packet["surah"] != null && packet["surah"].Type != JTokenType.Null)
                || (packet["ayah"] != null && packet["ayah"].Type != JTokenType.Null)
                || packet["wordStart"] != null || packet["wordEnd"] != null || packet["ayahComplete"] != null
                || (previewPhase != "UPDATE" && previewPhase != "CANCEL")
                || (previewPhase == "UPDATE" && (string.IsNullOrWhiteSpace(text) || SplitWords(text).Length > 64))
                || (previewPhase == "CANCEL" && text != "")
                || (previewPhase == "UPDATE" && (closedQuranPreviews.Contains(previewId) || closedQuranPreviews.Count >= 8192))
                || (quranPreviewId == previewId && (occurrence != quranPreviewOccurrence || previewRevision <= quranPreviewRevision))
                || (previewPhase == "UPDATE" && quranPreviewId != null && quranPreviewId != previewId))
                return Reject("Invalid, stale or conflicting Quran preview.");
            change = Change.QuranPreview;
        }
        else if (action == "SHOW_QURAN" && type == "QURAN")
        {
            if (!Integer(packet, "surah", out surah) || surah < 1 || surah > 114
                || !Integer(packet, "ayah", out ayah) || ayah < 1 || ayah > 286
                || !Integer(packet, "wordStart", out start) || !Integer(packet, "wordEnd", out end)
                || !Integer(packet, "canonicalWordCount", out count) || count < 1 || count > 10000
                || start < 0 || start >= end || end > count
                || !Integer(packet, "recitationOccurrenceId", out occurrence) || occurrence < 0
                || packet["ayahComplete"] == null || packet["ayahComplete"].Type != JTokenType.Boolean)
                return Reject("Invalid or absent canonical Quran range/completion fields.");
            words = SplitWords(text);
            // Sparse/recovery text must have unambiguous positions. Never align by
            // searching canonical_text, normalizing words, or guessing skipped slots.
            if (words.Length != end - start)
                return Reject("Observed text does not map one-to-one to its canonical range; retain Quran and request explicit observed spans.");
            complete = (bool)packet["ayahComplete"];
            if (complete && end != count) return Reject("Completion evidence must include the final canonical word.");
            string existingKey = occurrence.ToString(CultureInfo.InvariantCulture) + ":" + surah + ":" + ayah;
            Verse existing;
            if (activeSurah == surah && verses.TryGetValue(existingKey, out existing) && existing.Count != count)
                return Reject("Conflicting canonicalWordCount for the same occurrence.");
            long previewOccurrence;
            if (previewPhase != null && (previewPhase != "RESOLVE"
                || !Integer(packet, "quranPreviewVersion", out previewVersion) || previewVersion != 1
                || string.IsNullOrEmpty(previewId) || previewId.Length > 256
                || !Integer(packet, "quranPreviewRevision", out previewRevision) || previewRevision < 1
                || String(packet, "quranLocationStatus") != "CONFIRMED"
                || !Integer(packet, "quranPreviewStartWord", out previewStart)
                || !Integer(packet, "quranPreviewEndWord", out previewEnd)
                || !Integer(packet, "quranPreviewOccurrenceId", out previewOccurrence)
                || previewStart < 0 || previewStart >= previewEnd || previewEnd > count
                || (quranPreviewId == previewId && (previewOccurrence != quranPreviewOccurrence || previewRevision <= quranPreviewRevision))))
                return Reject("Invalid Quran preview resolution.");
            change = Change.Quran;
        }
        else if (action == "SHOW_QURAN" && type == "STANDALONE" && String(packet, "standaloneType") == "BASMALA")
        {
            if (string.IsNullOrWhiteSpace(text)) return Change.None;
            change = Change.Basmala;
        }
        else if (action == "SHOW_INFO" && type == "GENERAL_SPEECH")
        {
            long version, segment, duration;
            string transcript = String(packet, "speechTranscriptId");
            string phase = String(packet, "speechPhase");
            string update = String(packet, "speechTranscriptPhase");
            if (!Integer(packet, "contractVersion", out version) || version != 2
                || String(packet, "eventType") != "SHOW_INFO"
                || String(packet, "presentationLayer") != "GENERAL_SPEECH_TRANSCRIPT"
                || String(packet, "clearPolicy") != "CONFIRMED_SPEECH_EXIT"
                || !Integer(packet, "durationMs", out duration) || duration != 0
                || packet["surah"] != null || packet["ayah"] != null || packet["duaTranscriptId"] != null
                || packet["wordStart"] != null || packet["wordEnd"] != null || packet["recitationOccurrenceId"] != null
                || packet["duaSegmentIndex"] != null || packet["duaTranscriptPhase"] != null
                || (phase != "PRE_PRAYER" && phase != "POST_PRAYER")
                || (phase == "PRE_PRAYER" && prePrayerSpeechClosed) || DuaActive
                || !Integer(packet, "speechSegmentIndex", out segment) || segment < 0 || segment > 8191
                || string.IsNullOrEmpty(transcript) || transcript.Length > 256
                || string.IsNullOrWhiteSpace(text) || text.Length > 65536
                || (update != "START" && update != "UPDATE") || (update == "START" && segment != 0)
                || (update == "UPDATE" && segment == 0) || closedSpeechTranscripts.Contains(transcript)
                || (SpeechTranscriptId == transcript && (phase != speechPhase || segment <= SpeechSegmentIndex
                    || !text.StartsWith(speechSnapshot + " ", StringComparison.Ordinal))))
                return Reject("Invalid, stale or conflicting GENERAL_SPEECH snapshot.");
            change = Change.Speech;
        }
        else if (action == "SHOW_INFO" && type == "PRAYER_EVENT")
        {
            // Verified recitation may end DUA without a publishable Quran
            // replacement. This closes only the named transcript, never content.
            if (text == "" && String(packet, "duaTranscriptPhase") == "END")
            {
                long endVersion, endDuration, endSegment;
                string transcript = String(packet, "duaTranscriptId");
                if (!Integer(packet, "contractVersion", out endVersion) || endVersion != 2
                    || String(packet, "eventType") != "DUA"
                    || String(packet, "previousState") != "DUA"
                    || (String(packet, "currentState") != "STANDING_RECITATION" &&
                        !(packet["duaAdmissionRevoked"]?.Type == JTokenType.Boolean && (bool)packet["duaAdmissionRevoked"] && duaReplaceableSnapshots &&
                          duaConfirmedSnapshot.Length == 0 &&
                          (String(packet, "currentState") == "STANDING_UP" || String(packet, "currentState") == "BOWING")))
                    || String(packet, "presentationLayer") != "DUA_TRANSCRIPT"
                    || String(packet, "clearPolicy") != "CONFIRMED_DUA_EXIT"
                    || !Integer(packet, "durationMs", out endDuration) || endDuration != 0
                    || packet["surah"] != null || packet["ayah"] != null
                    || packet["wordStart"] != null || packet["wordEnd"] != null
                    || string.IsNullOrEmpty(transcript) || transcript.Length > 256
                    || !Integer(packet, "duaSegmentIndex", out endSegment) || endSegment < 0 || endSegment > 8191
                    || (DuaActive && transcript == DuaTranscriptId && endSegment < DuaSegmentIndex)
                    || (DuaActive && transcript != DuaTranscriptId && !closedDuaTranscripts.Contains(transcript)))
                    return Reject("Invalid, stale or conflicting DUA END.");
                if (!AcceptIdentity(packet, true, false)) return Change.None;
                bool matched = DuaActive && transcript == DuaTranscriptId;
                if (matched) CloseDua();
                else closedDuaTranscripts.Add(transcript); // Also reject a delayed START whose END arrived first.
                return matched ? Change.Dua : Change.None;
            }
            // Empty state-only/completion events are diagnostics, never UI labels.
            bool provisionalInvalidation = packet["duaProvisionalInvalidated"]?.Type == JTokenType.Boolean
                && (bool)packet["duaProvisionalInvalidated"];
            if (string.IsNullOrWhiteSpace(text) && !provisionalInvalidation) return Change.None;
            if (provisionalInvalidation && (text != "" && string.IsNullOrWhiteSpace(text)
                || !DuaActive || String(packet, "presentationLayer") != "DUA_TRANSCRIPT"
                || String(packet, "duaTranscriptId") != DuaTranscriptId
                || String(packet, "duaTranscriptPhase") != "UPDATE"
                || packet["duaSnapshotVersion"] == null || String(packet, "duaProvisionalText") != ""))
                return Reject("Invalid provisional DUA invalidation.");
            string eventType = String(packet, "eventType");
            long version, duration;
            string duaPhase = String(packet, "duaTranscriptPhase");
            bool progressiveDua = String(packet, "presentationLayer") == "DUA_TRANSCRIPT";
            if (progressiveDua)
            {
                long segment;
                string transcript = String(packet, "duaTranscriptId");
                bool replaceable = packet["duaSnapshotVersion"] != null;
                string confirmed = String(packet, "duaConfirmedText");
                string provisional = String(packet, "duaProvisionalText");
                long snapshotVersion, sourceEpoch;
                if (replaceable && (!Integer(packet, "duaSnapshotVersion", out snapshotVersion) || snapshotVersion != 1
                    || confirmed == null || provisional == null
                    || !Integer(packet, "duaSourceEpoch", out sourceEpoch) || sourceEpoch < 0
                    || text != (confirmed + " " + provisional).Trim()
                    || (DuaActive && transcript == DuaTranscriptId &&
                        (!duaReplaceableSnapshots || sourceEpoch < duaSourceEpoch ||
                         (confirmed != duaConfirmedSnapshot && duaConfirmedSnapshot.Length > 0 &&
                          !confirmed.StartsWith(duaConfirmedSnapshot + " ", StringComparison.Ordinal))))))
                    return Reject("Invalid replaceable DUA snapshot.");
                if (!replaceable && DuaActive && transcript == DuaTranscriptId && duaReplaceableSnapshots)
                    return Reject("DUA snapshot contract cannot downgrade within a transcript.");
                if (!Integer(packet, "contractVersion", out version) || version != 2 || eventType != "DUA"
                    || String(packet, "currentState") != "DUA" || packet["surah"] != null || packet["ayah"] != null
                    || String(packet, "clearPolicy") != "CONFIRMED_DUA_EXIT"
                    || !Integer(packet, "durationMs", out duration) || duration != 0
                    || !Integer(packet, "duaSegmentIndex", out segment) || segment < 0 || segment > 8191
                    || string.IsNullOrEmpty(transcript) || transcript.Length > 256 || text.Length > 65536
                    || (duaPhase != "START" && duaPhase != "UPDATE") || (duaPhase == "START" && segment != 0)
                    || (duaPhase == "UPDATE" && segment == 0) || closedDuaTranscripts.Contains(transcript)
                    || (DuaActive && transcript == DuaTranscriptId && (segment <= DuaSegmentIndex
                        || (!replaceable && !text.StartsWith(DuaText + " ", StringComparison.Ordinal)))))
                    return Reject("Invalid, stale or conflicting DUA transcript snapshot.");
                change = Change.Dua;
            }
            else
            {
            if (duaPhase != null && duaPhase != "END") return Reject("Invalid DUA phase on phrase.");
            if (duaPhase == "END" && (String(packet, "currentState") == "DUA"
                || string.IsNullOrEmpty(String(packet, "duaTranscriptId"))
                || (DuaActive && String(packet, "duaTranscriptId") != DuaTranscriptId))) return Reject("Unconfirmed or stale DUA exit.");
            if (!Integer(packet, "contractVersion", out version) || version != 2
                || (eventType != "MOVEMENT" && eventType != "TILAWAH" && eventType != "DUA" && eventType != "COMPLETION" && eventType != "SPOKEN_PHRASE")
                || String(packet, "presentationLayer") != "TEMPORARY_PHRASE"
                || String(packet, "clearPolicy") != "LOCAL_MESSAGE_TOKEN"
                || !Integer(packet, "durationMs", out duration) || duration != 3500)
                return Reject("Unsupported PRAYER_EVENT presentation contract.");
            change = Change.Phrase;
            }
        }
        else if (string.IsNullOrEmpty(type))
        {
            if (action == "SHOW_QURAN" && !string.IsNullOrWhiteSpace(text)) change = Change.Quran;
            else if (action == "SHOW_INFO" || action == "START_PRAYER") change = Change.LegacyInfo;
            else return Change.None; // Includes state labels and completion commands.
        }
        else return Change.None;

        bool modern = !string.IsNullOrEmpty(type);
        if (!AcceptIdentity(packet, scoped || modern, false)) return Change.None;

        if (change == Change.QuranPreview)
        {
            if (previewPhase == "CANCEL")
            {
                if (closedQuranPreviews.Count < 8192) closedQuranPreviews.Add(previewId);
                if (quranPreviewId != previewId) return Change.None;
                CloseQuranPreview();
            }
            else
            {
                CloseSpeech(); prePrayerSpeechClosed = true;
                quranPreviewId = previewId; quranPreviewText = text;
                quranPreviewRevision = previewRevision; quranPreviewOccurrence = occurrence;
                // This accepted contract proves usable canonical TEXT, not a
                // location or a healthy connection. Resolve only Quran doubt;
                // a separately delivered status may arrive out of order.
                QuranSynchronizationUncertain = false;
                SynchronizationUncertain = prayerSynchronizationUncertain || pipelineSynchronizationUnavailable;
            }
            return change;
        }

        if (change == Change.SyncStatus)
        {
            // Each accepted dimension resolves only its own warning. UNKNOWN
            // is not recovery evidence; Quran progress cannot repair an audio fault.
            var dimensions = (JObject)packet["dimensions"];
            QuranSynchronizationUncertain = UpdateWarning(QuranSynchronizationUncertain,
                String(dimensions, "quran"), true);
            prayerSynchronizationUncertain = UpdateWarning(prayerSynchronizationUncertain,
                String(dimensions, "prayer"), true);
            pipelineSynchronizationUnavailable = UpdateWarning(pipelineSynchronizationUnavailable,
                String(dimensions, "pipeline"), false);
            if (String(packet, "syncStatus") == "AUDIO_UNAVAILABLE")
                pipelineSynchronizationUnavailable = true;
            SynchronizationUncertain = QuranSynchronizationUncertain
                || prayerSynchronizationUncertain || pipelineSynchronizationUnavailable;
            return change; // Never replace Quran/phrase content or their timers.
        }

        if (change == Change.Speech)
        {
            string transcript = String(packet, "speechTranscriptId");
            if (SpeechTranscriptId != transcript) CloseSpeech();
            SpeechTranscriptId = transcript;
            SpeechSegmentIndex = (long)packet["speechSegmentIndex"];
            speechSnapshot = text;
            SpeechText = text.Substring(speechVisibleStart);
            speechExpiresAt = now + 3.5;
            speechPhase = String(packet, "speechPhase");
            if (speechPhase == "POST_PRAYER") prePrayerSpeechClosed = true;
            return change;
        }
        if (change == Change.Quran || change == Change.Basmala || change == Change.Phrase || change == Change.Dua)
        {
            if (change != Change.Quran) CloseQuranPreview();
            CloseSpeech();
            prePrayerSpeechClosed = true;
        }
        if (change == Change.Dua)
        {
            string transcript = String(packet, "duaTranscriptId");
            if (DuaActive && DuaTranscriptId != transcript) CloseDua();
            DuaTranscriptId = transcript;
            DuaSegmentIndex = (long)packet["duaSegmentIndex"];
            DuaText = text; // Authoritative cumulative snapshot, never append a packet twice.
            duaReplaceableSnapshots = packet["duaSnapshotVersion"] != null;
            duaConfirmedSnapshot = duaReplaceableSnapshots ? String(packet, "duaConfirmedText") : text;
            duaSourceEpoch = duaReplaceableSnapshots ? (long)packet["duaSourceEpoch"] : -1;
            return change;
        }
        if (change == Change.Quran || change == Change.Basmala
            || (change == Change.Phrase && String(packet, "duaTranscriptPhase") == "END")) CloseDua();

        if (change == Change.Quran && words != null)
        {
            // Only accepted content may start a segment. Retain session/order
            // barriers, but never reuse an earlier surah's words on a revisit.
            if (activeSurah != surah || IsDisconnectedPosition(occurrence, ayah, start))
            {
                QuranPreviewHandoff = quranPreviewId != null && previewPhase == "RESOLVE" && quranPreviewId == previewId;
                ClearQuran(); // Local reanchor only: keep session/order/dedup barriers.
                QuranReanchored = true;
            }
            activeSurah = surah;
            string key = occurrence.ToString(CultureInfo.InvariantCulture) + ":" + surah + ":" + ayah;
            Verse verse;
            if (!verses.TryGetValue(key, out verse))
            {
                verse = new Verse { Surah = (int)surah, Occurrence = occurrence, Ayah = (int)ayah, Count = (int)count };
                verses.Add(key, verse);
                order.Add(verse); // Recitation order, not numeric surah order.
            }
            for (int i = 0; i < words.Length; i++) verse.Words[(int)start + i] = words[i];
            // A newer accepted overlap is an authoritative revision of those slots.
            // A middle/prefix recovery cannot revoke previously observed final-
            // word evidence; a revision including the final word can.
            if (end == count) verse.Complete = complete;
            // A full observed replacement with explicit completion resolves prior
            // opaque gap metadata. Partial fragments never erase that evidence.
            if (start == 0 && end == count && complete) verse.UnresolvedMetadata = false;
            foreach (var target in order)
                if (MetadataApplies(packet["unobservedQuranGaps"], target, target == verse)
                    || MetadataApplies(packet["missingWordIndices"], target, target == verse))
                    target.UnresolvedMetadata = true;
            int verseIndex = order.IndexOf(verse);
            JToken previous = packet["previousAyahIncomplete"];
            foreach (var target in order)
            {
                bool preceding = verseIndex > 0 && target == order[verseIndex - 1];
                if (MetadataApplies(previous, target, preceding)) target.Complete = false;
            }
            if (previewPhase == "RESOLVE")
            {
                bool covered = true;
                for (long i = previewStart; i < previewEnd; i++)
                    if (!verse.Words.ContainsKey((int)i)) covered = false;
                if (covered)
                {
                    if (quranPreviewId == previewId) { QuranPreviewHandoff = true; CloseQuranPreview(); }
                    if (closedQuranPreviews.Count < 8192) closedQuranPreviews.Add(previewId);
                }
            }
            else CloseQuranPreview();
        }
        else if (change == Change.Quran)
            legacyQuran = (legacyQuran + " " + text).Trim();
        else TemporaryText = text;
        return change;
    }

    private bool IsDisconnectedPosition(long occurrence, long ayah, long start)
    {
        if (order.Count == 0) return false;
        Verse latest = order[order.Count - 1];
        if (latest.Occurrence != occurrence) return true;
        foreach (Verse verse in order)
        {
            if (verse.Occurrence != occurrence || verse.Ayah != ayah) continue;
            int lastWord = -1;
            foreach (int index in verse.Words.Keys) lastWord = Math.Max(lastWord, index);
            // Overlaps/prefix repairs and the next word retain existing progress.
            return start > lastWord + 1;
        }
        // Ordinary adjacent ayahs accumulate; an accepted disconnected anchor
        // replaces the old segment rather than replaying stale text beside it.
        return ayah != latest.Ayah + 1 || start != 0;
    }

    // Commit admission only after payload validation. Sequence gaps do not authorize
    // filling Quran words, and a packet cannot rebind the authoritative broadcast.
    private bool AcceptIdentity(JObject packet, bool scoped, bool control)
    {
        if (!scoped)
        {
            // Do not let the identity-free fallback contaminate an admitted RC1 stream.
            if (SessionId != null) { Diagnostic = "Unscoped packet rejected after RC1 admission."; return false; }
            return true;
        }
        string broadcast = String(packet, "broadcastSessionId"), session = String(packet, "sessionId");
        string id = String(packet, "messageId");
        long sequence;
        if (BroadcastId == null || broadcast != BroadcastId || string.IsNullOrEmpty(session)
            || (SessionId != null && SessionId != session) || string.IsNullOrEmpty(id)
            || !Integer(packet, "displaySequence", out sequence) || sequence < 1)
        { Diagnostic = "Packet does not match the admitted broadcast/session or lacks ordering identity."; return false; }
        if (control && SessionId == null) { Diagnostic = "Control cannot admit a recognition stream."; return false; }
        if (messageIds.Contains(id)) return false;
        if (sequence <= LastDisplaySequence)
        {
            Diagnostic = sequence == LastDisplaySequence
                ? "Conflicting displaySequence rejected; retained the first accepted message."
                : "Delayed lower displaySequence rejected under RC1 monotonic ordering; unseen words remain unconfirmed.";
            return false;
        }
        if (SessionId == null)
        {
            // Initial pin only, after REST has established the broadcast. RC1 has
            // no authoritative session-start packet; never replace this pin.
            SessionId = session;
            legacyQuran = "";
            Diagnostic = "Recognition session initially pinned from the verified broadcast; no authoritative start anchor is available.";
        }
        else if (sequence > LastDisplaySequence + 1)
            Diagnostic = "Sparse displaySequence accepted; missing Quran positions remain unconfirmed.";
        LastDisplaySequence = sequence; // RC1 explicitly allows ordinal gaps.
        messageIds.Add(id);
        recentIds.Enqueue(id);
        if (recentIds.Count > 8192) messageIds.Remove(recentIds.Dequeue());
        return true;
    }

    public string QuranText
    {
        get
        {
            if (quranPreviewId != null) return quranPreviewText;
            var result = new StringBuilder(legacyQuran);
            HasIncompleteQuran = false;
            foreach (var verse in order)
            {
                if (result.Length > 0) result.Append(' '); // Experiment: continuous inter-ayah presentation.
                int previousIndex = -1;
                foreach (var word in verse.Words)
                {
                    if (previousIndex >= 0) result.Append(word.Key == previousIndex + 1 ? ' ' : '\n');
                    result.Append(word.Value);
                    previousIndex = word.Key;
                }
                bool full = verse.Words.Count == verse.Count && verse.Complete && !verse.UnresolvedMetadata;
                // RTLTMPro consumes ZWNJ to keep the closing bracket outside its numeric run.
                if (full) result.Append('\u00a0').Append('﴿').Append(ArabicNumber(verse.Ayah)).Append('\u200c').Append('﴾');
                else HasIncompleteQuran = true;
            }
            return result.ToString();
        }
    }

    public void End()
    {
        Ended = true;
        CloseDua();
        CloseSpeech();
        CloseQuranPreview();
        ClearSynchronizationWarnings();
        ClearQuran();
        TemporaryText = "";
    }

    private void CloseDua()
    {
        if (DuaTranscriptId != null) closedDuaTranscripts.Add(DuaTranscriptId);
        DuaTranscriptId = null;
        DuaSegmentIndex = -1;
        DuaText = "";
        duaConfirmedSnapshot = "";
        duaSourceEpoch = -1;
        duaReplaceableSnapshots = false;
    }

    private static bool UpdateWarning(bool active, string status, bool allowNotApplicable)
    {
        if (status == "UNCERTAIN" || status == "UNAVAILABLE") return true;
        if (status == "SUPPORTED" || (allowNotApplicable && status == "NOT_APPLICABLE")) return false;
        return active;
    }

    private void ClearSynchronizationWarnings()
    {
        SynchronizationUncertain = false;
        QuranSynchronizationUncertain = false;
        prayerSynchronizationUncertain = false;
        pipelineSynchronizationUnavailable = false;
    }

    private void ClearQuran() { verses.Clear(); order.Clear(); legacyQuran = ""; activeSurah = 0; HasIncompleteQuran = false; }
    private Change Reject(string reason) { Diagnostic = reason; return Change.None; }
    // Explicit identity narrows evidence; opaque legacy metadata stays local to
    // its original target. Never interpret metadata as replacement Quran text.
    private static bool MetadataApplies(JToken metadata, Verse verse, bool opaqueTarget)
    {
        if (!HasMetadata(metadata)) return false;
        var entries = metadata as JArray;
        if (entries != null)
        {
            foreach (var entry in entries)
                if (MetadataApplies(entry, verse, opaqueTarget)) return true;
            return false;
        }
        var obj = metadata as JObject;
        if (obj == null) return opaqueTarget;
        bool identified = false;
        foreach (string field in new[] { "surah", "ayah", "recitationOccurrenceId" })
        {
            if (obj[field] == null || obj[field].Type == JTokenType.Null) continue;
            long value;
            if (!Integer(obj, field, out value)) return opaqueTarget;
            identified = true;
            long expected = field == "surah" ? verse.Surah : field == "ayah" ? verse.Ayah : verse.Occurrence;
            if (value != expected) return false;
        }
        return identified || opaqueTarget;
    }
    private static bool HasMetadata(JToken value)
    {
        if (value == null || value.Type == JTokenType.Null) return false;
        if (value.Type == JTokenType.Boolean) return (bool)value;
        if (value is JContainer) return value.HasValues;
        return true; // Unknown metadata is conservative evidence, never replacement text.
    }
    private static string[] SplitWords(string text) { return (text ?? "").Split((char[])null, StringSplitOptions.RemoveEmptyEntries); }
    private static string ArabicNumber(int value)
    {
        var chars = value.ToString(CultureInfo.InvariantCulture).ToCharArray();
        for (int i = 0; i < chars.Length; i++) chars[i] = (char)('٠' + chars[i] - '0');
        return new string(chars);
    }
    private static string String(JObject obj, string name) { return obj[name]?.Type == JTokenType.String ? (string)obj[name] : null; }
    private static bool Integer(JObject obj, string name, out long value)
    {
        value = 0;
        return obj[name]?.Type == JTokenType.Integer && long.TryParse(obj[name].ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
    }
}

// Single local lease, shared by the real overlay and deterministic timer tests.
/// <summary>
/// Gives each transient presentation a token so an older expiry or END cannot hide its successor.
/// DUA/speech lifetime is controlled by accepted events; movement phrases use a timed lease.
/// </summary>
public sealed class WorshipperPhraseLease
{
    public long Token { get; private set; }
    public bool Active { get; private set; }
    public bool Timed { get; private set; }
    private double expiresAt;
    public long Show(double now, bool timed)
    {
        Token++;
        Active = true;
        Timed = timed;
        expiresAt = now + 3.5;
        return Token;
    }
    public bool Expire(long token, double now)
    {
        if (!Active || !Timed || token != Token || now < expiresAt) return false;
        Clear();
        return true;
    }
    public void Clear() { Token++; Active = false; Timed = false; }
}
