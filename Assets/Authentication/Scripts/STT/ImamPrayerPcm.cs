using System;
using System.Collections;
using System.Collections.Concurrent;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

// Optional server Azure transport. Reads the existing clip; never starts another microphone.
/// <summary>
/// Implements authenticated prayer PCM transport on the existing audio-capture component.
/// Background send/receive tasks operate on bytes, credits and generation-checked diagnostics;
/// microphone extraction and Unity presentation remain on their existing main-thread paths.
/// </summary>
public partial class ImamAudioCaptureManager
{
    [SerializeField] private bool enableAzurePrayerPcm = false;
    public bool ServerAzurePrayerEnabled => enableAzurePrayerPcm;
    private ClientWebSocket prayerSocket;
    private CancellationTokenSource prayerCancel;
    private sealed class PrayerFrame { public byte[] Bytes; public long QueuedAt; }
    private BlockingCollection<PrayerFrame> prayerFrames;
    private long prayerAckedFrame;
    private readonly object prayerAckLock = new object();
    private Task prayerSender, prayerReceiver;
    private long prayerReadFrame;
    private long prayerLastQueuedQuranFrame;
    private uint prayerSequence;
    private int prayerGeneration;
    private volatile bool prayerFailed, prayerFinalized;
    private bool prayerTapEnded;

    private sealed class PrayerPcmDiagnostics
    {
        public int Generation, TransportGeneration;
        public readonly PrayerAckTrace[] AckTrace = new PrayerAckTrace[128];
        public long AckTraceCount;
        public int AckTraceEmitted;
        public string SessionId, BroadcastId, FirstFailure;
        public ClientWebSocket Socket;
        public BlockingCollection<PrayerFrame> Frames;
        public long LastAckAt, LastAckSequence, LastSentSequence, LastSentStart, LastSendAt, LastSendDuration;
        public int MicRate, MicChannels, RingCapacity;
    }
    // Immutable after publication; fixed slots avoid locks on the ACK path.
    private sealed class PrayerAckTrace
    {
        public long ordinal, tick, receiveTick, sequence, admittedSamples, creditSample, readFrame, sourceStart, peerGeneration;
        public int bytes, samples;
        public bool endOfMessage;
        public string stage;
    }

    private static long AckDiagnosticNumber(Newtonsoft.Json.Linq.JObject json, string field)
    {
        try { return long.TryParse(json[field]?.ToString(), out long value) ? value : -1; }
        catch { return -1; }
    }

    private void TracePrayerAck(PrayerPcmDiagnostics diagnostics, string stage, long received,
        int bytes = 0, bool end = false, Newtonsoft.Json.Linq.JObject json = null, PrayerFrame frame = null)
    {
        if (diagnostics == null) return;
        try
        {
            long ordinal = Interlocked.Increment(ref diagnostics.AckTraceCount);
            var row = new PrayerAckTrace { ordinal = ordinal,
                tick = System.Diagnostics.Stopwatch.GetTimestamp(), receiveTick = received,
                sequence = frame != null ? BitConverter.ToUInt32(frame.Bytes, 0) :
                    json == null ? -1 : AckDiagnosticNumber(json, "sequence"),
                sourceStart = frame == null ? -1 : (long)BitConverter.ToUInt64(frame.Bytes, 4),
                samples = frame == null ? 0 : (int)BitConverter.ToUInt32(frame.Bytes, 12),
                admittedSamples = json == null ? -1 : AckDiagnosticNumber(json, "admitted_samples"),
                peerGeneration = json == null ? -1 : AckDiagnosticNumber(json, "transport_generation"),
                creditSample = Interlocked.Read(ref prayerAckedFrame),
                readFrame = Interlocked.Read(ref prayerReadFrame), bytes = bytes,
                endOfMessage = end, stage = stage };
            Volatile.Write(ref diagnostics.AckTrace[(int)((ordinal - 1) % diagnostics.AckTrace.Length)], row);
        }
        catch { /* Observation must not change ACK processing. */ }
    }

    private static object PrayerAckSnapshot(PrayerPcmDiagnostics diagnostics)
    {
        long total = Interlocked.Read(ref diagnostics.AckTraceCount);
        var rows = new System.Collections.Generic.List<PrayerAckTrace>(128);
        for (long i = Math.Max(1, total - 127); i <= total; i++)
        {
            var row = Volatile.Read(ref diagnostics.AckTrace[(int)((i - 1) % 128)]);
            if (row != null && row.ordinal == i) rows.Add(row);
        }
        return new { sessionId = diagnostics.SessionId, broadcastSessionId = diagnostics.BroadcastId,
            localGeneration = diagnostics.Generation, transportGeneration = diagnostics.TransportGeneration,
            clock = "Unity_Stopwatch", frequency = System.Diagnostics.Stopwatch.Frequency,
            snapshotTick = System.Diagnostics.Stopwatch.GetTimestamp(), utc = DateTime.UtcNow.ToString("O"),
            capacity = 128, totalRecords = total, records = rows };
    }

    public string GetPrayerPcmAckDiagnosticSnapshot()
    {
        var diagnostics = prayerDiagnostics;
        return diagnostics == null ? "{}" : Newtonsoft.Json.JsonConvert.SerializeObject(PrayerAckSnapshot(diagnostics));
    }

    private static void EmitPrayerAckFailure(PrayerPcmDiagnostics diagnostics)
    {
        if (Interlocked.CompareExchange(ref diagnostics.AckTraceEmitted, 1, 0) != 0) return;
        try
        {
            object snapshot = PrayerAckSnapshot(diagnostics);
            ThreadPool.QueueUserWorkItem(_ => {
                try { Debug.LogWarning("[PrayerPCM ACK_TRACE] " + Newtonsoft.Json.JsonConvert.SerializeObject(snapshot)); }
                catch { }
            });
        }
        catch { }
    }

    private PrayerPcmDiagnostics prayerDiagnostics;

    // Diagnostics must never alter transport decisions or expose exception messages/credentials.
    // The per-generation CAS preserves the first cause against sender/receiver/shutdown races.
    /// <summary>
    /// Preserves the first source/transport failure with generation-scoped diagnostics. Concurrent
    /// stale workers must not mark a newer socket failed. Diagnostic formatting does not justify
    /// altering admission or recovery policy.
    /// </summary>
    private void RecordPrayerPcmFailure(PrayerPcmDiagnostics diagnostics, string reason,
        PrayerFrame frame = null, long sequence = 0, long start = -1,
        Exception exception = null, int closeCode = 0, bool markFailed = true)
    {
        if (diagnostics == null || diagnostics.Generation != prayerGeneration) return;
        try
        {
            if (Interlocked.CompareExchange(ref diagnostics.FirstFailure, reason, null) != null) return;
            if (frame != null)
            {
                sequence = BitConverter.ToUInt32(frame.Bytes, 0);
                start = (long)BitConverter.ToUInt64(frame.Bytes, 4);
            }
            long now = System.Diagnostics.Stopwatch.GetTimestamp();
            double ticksPerMs = System.Diagnostics.Stopwatch.Frequency / 1000.0;
            long ack = Interlocked.Read(ref prayerAckedFrame);
            long ackAt = Interlocked.Read(ref diagnostics.LastAckAt);
            long sendAt = Interlocked.Read(ref diagnostics.LastSendAt);
            string socketState = "unavailable";
            try { socketState = diagnostics.Socket?.State.ToString() ?? "null"; } catch { }
            string detail = string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "reason={0} utc={1} generation={2} session={3} broadcast={4} sequence={5} startSample={6} " +
                "ackedSample={7} outstandingSamples={8} ackSequence={9} ackAgeMs={10:F1} " +
                "frameAgeMs={11:F1} queueCount={12} queueCapacity={13} capturedSamples={14} " +
                "queuedPcmEnd={15} queuedQuranEnd={16} lastSentSequence={17} lastSentStart={18} " +
                "lastSendAgeMs={19:F1} lastSendDurationMs={20:F1} socket={21} closeCode={22} exceptionType={23} socketError={24} " +
                "micRate={25} micChannels={26} ringCapacitySamples={27}",
                reason, DateTime.UtcNow.ToString("O"), diagnostics.Generation, diagnostics.SessionId,
                diagnostics.BroadcastId, sequence, start, ack, start < 0 ? -1 : start - ack,
                Interlocked.Read(ref diagnostics.LastAckSequence), ackAt == 0 ? -1 : (now - ackAt) / ticksPerMs,
                frame == null ? -1 : (now - frame.QueuedAt) / ticksPerMs,
                diagnostics.Frames?.Count ?? -1, diagnostics.Frames?.BoundedCapacity ?? -1,
                Interlocked.Read(ref totalRecordedFrames), Interlocked.Read(ref prayerReadFrame),
                Interlocked.Read(ref prayerLastQueuedQuranFrame), Interlocked.Read(ref diagnostics.LastSentSequence),
                Interlocked.Read(ref diagnostics.LastSentStart), sendAt == 0 ? -1 : (now - sendAt) / ticksPerMs,
                Interlocked.Read(ref diagnostics.LastSendDuration) / ticksPerMs, socketState, closeCode,
                exception?.GetType().Name ?? "none",
                exception is WebSocketException socketException ? socketException.WebSocketErrorCode.ToString() : "none",
                diagnostics.MicRate, diagnostics.MicChannels, diagnostics.RingCapacity);
            Interlocked.Exchange(ref diagnostics.FirstFailure, detail);
            TracePrayerAck(diagnostics, "FAILURE_" + reason, now);
            Debug.LogError("[PrayerPCM] FIRST_FAILURE " + detail);
            EmitPrayerAckFailure(diagnostics);
        }
        catch
        {
            // Even diagnostic formatting failure must retain the original guard category.
            Interlocked.CompareExchange(ref diagnostics.FirstFailure, reason, null);
        }
        finally
        {
            lock (prayerAckLock)
                if (markFailed && diagnostics.Generation == prayerGeneration) prayerFailed = true;
        }
    }

    /// <summary>
    /// Connects the registered audio/broadcast to the backend source ledger and owns bounded
    /// sender/receiver workers. Local socket generation invalidates stale tasks; backend transport
    /// generation binds admitted audio history. ACK credit is checked against captured/queued bounds
    /// and is not itself Quran recognition or device rendering.
    /// </summary>
    private IEnumerator ConnectPrayerPcm(Action<bool> done, bool recovering = false)
    {
        if (!enableAzurePrayerPcm) { done(true); yield break; }
        // A new run starts at generation zero; recovery retains the server-issued replacement generation.
        if (!recovering) { prayerTransportGeneration = 0; prayerSourceOrigin = 0; }
        int generation;
        // A separate local generation invalidates workers and callbacks from the previous socket.
        lock (prayerAckLock) generation = ++prayerGeneration;
        prayerCancel = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        prayerSocket = new ClientWebSocket();
        var diagnostics = new PrayerPcmDiagnostics { Generation = generation, TransportGeneration = prayerTransportGeneration,
            SessionId = publishingAudioSessionId, BroadcastId = publishingBroadcastSessionId, Socket = prayerSocket };
        prayerDiagnostics = diagnostics;
        // Authenticate this socket with the same broadcast session capability used by Quran uploads.
        prayerSocket.Options.SetRequestHeader("Authorization", publishingAuthorization);
        prayerSocket.Options.SetRequestHeader("X-Quran-Session", publishingCapability);
        string address = serverBaseUrl.Trim().TrimEnd('/');
        var uri = new Uri(address.Replace("https://", "wss://").Replace("http://", "ws://") +
            "/prayer-pcm?session_id=" + Uri.EscapeDataString(publishingAudioSessionId) +
            "&broadcast_id=" + Uri.EscapeDataString(publishingBroadcastSessionId) +
            "&transport_generation=" + prayerTransportGeneration);
        Task connection = prayerSocket.ConnectAsync(uri, prayerCancel.Token);
        while (!connection.IsCompleted)
        {
            if (generation != prayerGeneration || publishingRegistrationCancelled)
            {
                if (generation == prayerGeneration) DisposePrayerPcm();
                done(false); yield break;
            }
            yield return null;
        }
        if (connection.IsFaulted || connection.IsCanceled || publishingRegistrationCancelled)
        {
            RecordPrayerPcmFailure(diagnostics, connection.IsFaulted ? "CONNECT_FAULTED" :
                connection.IsCanceled ? "CONNECT_CANCELLED" : "REGISTRATION_CANCELLED",
                exception: connection.Exception?.GetBaseException(), markFailed: false);
            DisposePrayerPcm(); done(false); yield break;
        }
        // After recovery, bind the current absolute capture position before admitting replacement PCM frames.
        if (recovering)
        {
            prayerSourceOrigin = totalRecordedFrames;
            Task<bool> binding = BindPrayerSource(prayerSocket, prayerSourceOrigin, prayerTransportGeneration, prayerCancel.Token);
            while (!binding.IsCompleted) { if (!isRecording || publishingRegistrationCancelled) { DisposePrayerPcm(); done(false); yield break; } yield return null; }
            if (binding.IsFaulted || binding.IsCanceled || !binding.Result) { DisposePrayerPcm(); done(false); yield break; }
        }
        prayerCancel.CancelAfter(Timeout.Infinite);
        prayerFrames = new BlockingCollection<PrayerFrame>(8);
        diagnostics.Frames = prayerFrames;
        prayerReadFrame = prayerSourceOrigin; prayerSequence = 1; prayerAckedFrame = prayerSourceOrigin; prayerLastQueuedQuranFrame = prayerSourceOrigin;
        prayerFailed = prayerFinalized = prayerTapEnded = false;
        var socket = prayerSocket; var frames = prayerFrames; var token = prayerCancel.Token;
        prayerSender = Task.Run(async () => {
            PrayerFrame currentFrame = null;
            string failureReason = "SENDER_QUEUE_EXCEPTION";
            try
            {
                foreach (PrayerFrame frame in frames.GetConsumingEnumerable(token))
                {
                    // A retired sender must not write another frame through its captured socket.
                    if (generation != prayerGeneration) return;
                    currentFrame = frame;
                    failureReason = "ACK_CREDIT_EXCEPTION";
                    // Temporary experiment: original fixed limit was 500 ms in both checks.
                    // Reset per frame; extensions never restart its original enqueue clock.
                    int frameWaitLimitMs = 500;
                    bool FrameWaitExpired()
                    {
                        double ageMs = (System.Diagnostics.Stopwatch.GetTimestamp() - frame.QueuedAt) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
                        while (ageMs > frameWaitLimitMs && frameWaitLimitMs < 1000)
                            frameWaitLimitMs += 100;
                        return ageMs > frameWaitLimitMs;
                    }
                    // Limit unacknowledged audio to 8000 samples so a stalled receiver cannot accumulate unlimited lag.
                    while ((long)BitConverter.ToUInt64(frame.Bytes, 4) - Interlocked.Read(ref prayerAckedFrame) >= 8000)
                    {
                        if (FrameWaitExpired())
                        { failureReason = "ACK_CREDIT_TIMEOUT"; throw new TimeoutException(); }
                        await Task.Delay(5, token);
                    }
                    // The same enqueue-age limit applies even when acknowledgment credit is available.
                    if (FrameWaitExpired())
                    { failureReason = "FRAME_QUEUE_AGE_TIMEOUT"; throw new TimeoutException(); }
                    failureReason = "FRAME_SEND_EXCEPTION";
                    TracePrayerAck(diagnostics, "FRAME_SEND_BEGIN", 0, frame: frame);
                    long sendStarted = System.Diagnostics.Stopwatch.GetTimestamp();
                    Interlocked.Exchange(ref diagnostics.LastSendAt, sendStarted);
                    Task sending = socket.SendAsync(new ArraySegment<byte>(frame.Bytes), WebSocketMessageType.Binary, true, token);
                    // A socket write also has a deadline; queue admission does not guarantee transmission.
                    if (await Task.WhenAny(sending, Task.Delay(2000, token)) != sending)
                    { failureReason = "FRAME_SEND_TIMEOUT"; throw new TimeoutException(); }
                    await sending;
                    Interlocked.Exchange(ref diagnostics.LastSendDuration, System.Diagnostics.Stopwatch.GetTimestamp() - sendStarted);
                    Interlocked.Exchange(ref diagnostics.LastSentSequence, BitConverter.ToUInt32(frame.Bytes, 0));
                    Interlocked.Exchange(ref diagnostics.LastSentStart, (long)BitConverter.ToUInt64(frame.Bytes, 4));
                    TracePrayerAck(diagnostics, "FRAME_SEND_END", 0, frame: frame);
                    currentFrame = null; failureReason = "SENDER_QUEUE_EXCEPTION";
                }
                failureReason = "EOF_SEND_EXCEPTION";
                byte[] eof = Encoding.UTF8.GetBytes("EOF:" + Interlocked.Read(ref prayerLastQueuedQuranFrame).ToString(System.Globalization.CultureInfo.InvariantCulture));
                await socket.SendAsync(new ArraySegment<byte>(eof), WebSocketMessageType.Text, true, token);
            }
            catch (Exception exception) { RecordPrayerPcmFailure(diagnostics, failureReason, currentFrame, exception: exception); }
        });
        prayerReceiver = Task.Run(async () => {
            byte[] buffer = new byte[4096];
            string failureReason = "SOCKET_NOT_OPEN";
            try
            {
                while (socket.State == WebSocketState.Open)
                {
                    failureReason = "SOCKET_RECEIVE_EXCEPTION";
                    var reply = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), token);
                    long ackReceived = System.Diagnostics.Stopwatch.GetTimestamp();
                    TracePrayerAck(diagnostics, reply.MessageType == WebSocketMessageType.Text ? "RAW_ACK_RECEIVE" :
                        reply.MessageType == WebSocketMessageType.Close ? "RAW_CLOSE_RECEIVE" : "RAW_BINARY_RECEIVE",
                        ackReceived, reply.Count, reply.EndOfMessage);
                    if (generation != prayerGeneration)
                    { TracePrayerAck(diagnostics, "REJECT_LOCAL_GENERATION", ackReceived); return; }
                    if (reply.MessageType == WebSocketMessageType.Close)
                    {
                        failureReason = "SOCKET_CLOSED_BEFORE_FINALIZATION";
                        RecordPrayerPcmFailure(diagnostics, failureReason, closeCode: (int?)reply.CloseStatus ?? 0, markFailed: false);
                        break;
                    }
                    // Server acknowledgments are small complete JSON messages.
                    if (!reply.EndOfMessage) { TracePrayerAck(diagnostics, "REJECT_FRAGMENTED", ackReceived); RecordPrayerPcmFailure(diagnostics, "ACK_FRAGMENTED"); break; }
                    failureReason = "ACK_JSON_EXCEPTION";
                    Newtonsoft.Json.Linq.JObject json;
                    try { json = Newtonsoft.Json.Linq.JObject.Parse(Encoding.UTF8.GetString(buffer, 0, reply.Count)); }
                    catch { TracePrayerAck(diagnostics, "REJECT_JSON", ackReceived); throw; }
                    lock (prayerAckLock)
                    {
                        // Reject old local workers again after acquiring the shared acknowledgment lock.
                        if (generation != prayerGeneration)
                        { TracePrayerAck(diagnostics, "REJECT_LOCAL_GENERATION", ackReceived, json: json); return; }
                    // Require the backend transport generation; only the initial generation accepts legacy missing metadata.
                    if ((int?)json["transport_generation"] != prayerTransportGeneration && !(prayerTransportGeneration == 0 && json["transport_generation"] == null))
                    { TracePrayerAck(diagnostics, "REJECT_TRANSPORT_GENERATION", ackReceived, json: json); continue; }
                    if (json["admitted_samples"] != null)
                    {
                        long ack = (long)json["admitted_samples"];
                        // ACK credit must advance monotonically and cannot extend beyond audio queued for this source.
                        if (ack < Interlocked.Read(ref prayerAckedFrame) || ack > Interlocked.Read(ref prayerReadFrame))
                        {
                            TracePrayerAck(diagnostics, ack < Interlocked.Read(ref prayerAckedFrame) ?
                                "REJECT_CREDIT_REGRESSION" : "REJECT_CREDIT_AHEAD_OF_CAPTURE", ackReceived, json: json);
                            continue;
                        }
                        TracePrayerAck(diagnostics, "CREDIT_ACCEPT_BEGIN", ackReceived, json: json);
                        // Only explicit backend recovery proof clears the retry budget; a binding ACK is insufficient.
                        if ((bool?)json["recovered"] == true)
                        { prayerRecoveryAwaitingProof = false; prayerRecoveryAttempts = 0; }
                        Interlocked.Exchange(ref prayerAckedFrame, ack);
                        Interlocked.Exchange(ref diagnostics.LastAckAt, System.Diagnostics.Stopwatch.GetTimestamp());
                        if (long.TryParse(json["sequence"]?.ToString(), out long ackSequence))
                            Interlocked.Exchange(ref diagnostics.LastAckSequence, ackSequence);
                        TracePrayerAck(diagnostics, "CREDIT_ACCEPT_END", ackReceived, json: json);
                    }
                    else TracePrayerAck(diagnostics, "NO_CREDIT_FIELD", ackReceived, json: json);
                    // Finalization acknowledgment is distinct from ordinary admitted-audio credit.
                    if ((bool?)json["azure_finalized"] == true)
                    {
                        prayerFinalized = (bool?)json["success"] == true;
                        if (generation == prayerGeneration && !prayerFinalized) RecordPrayerPcmFailure(diagnostics, "SERVER_FINALIZATION_REJECTED");
                        break;
                    }
                    }
                    failureReason = "SOCKET_NOT_OPEN";
                }
                if (generation == prayerGeneration && !prayerFinalized) RecordPrayerPcmFailure(diagnostics, failureReason);
            }
            catch (Exception exception) { RecordPrayerPcmFailure(diagnostics, failureReason, exception: exception); }
        });
        done(true);
    }

    /// <summary>
    /// Queues fresh ring-buffer samples in the established binary framing and bounded sender queue.
    /// Source coordinates, actual format and ring availability must remain valid; backpressure or lost
    /// audio is surfaced as failure rather than silently splicing a continuous history.
    /// </summary>
    private void PumpPrayerPcm(bool tail = false, long limit = long.MaxValue)
    {
        if (!enableAzurePrayerPcm || prayerFrames == null || prayerTapEnded || micClip == null) return;
        if (prayerDiagnostics != null)
        {
            prayerDiagnostics.MicRate = micClip.frequency;
            prayerDiagnostics.MicChannels = micClip.channels;
            prayerDiagnostics.RingCapacity = micClip.samples;
        }
        if (prayerFailed || prayerRecoveryInProgress || prayerRecoveryBlocked) return;
        // Reject incompatible capture formats rather than resample only one of the parallel audio paths.
        if (micClip.frequency != 16000 || micClip.channels != 1)
        { RecordPrayerPcmFailure(prayerDiagnostics, "MIC_FORMAT_GUARD", sequence: prayerSequence, start: prayerReadFrame); return; }
        // Fail if the microphone ring has overwritten unsent samples; never splice over the lost audio.
        if (totalRecordedFrames - prayerReadFrame > micClip.samples)
        { RecordPrayerPcmFailure(prayerDiagnostics, "MIC_RING_OVERRUN", sequence: prayerSequence, start: prayerReadFrame); return; }
        long available = Math.Min(totalRecordedFrames, limit);
        while (available - prayerReadFrame >= (tail ? 1 : 1600))
        {
            int count = (int)Math.Min(1600L, available - prayerReadFrame);
            float[] samples = ReadCircularAudio((int)(prayerReadFrame % micClip.samples), count, 1);
            if (samples == null) { RecordPrayerPcmFailure(prayerDiagnostics, "MIC_READ_NULL", sequence: prayerSequence, start: prayerReadFrame); return; }
            byte[] wav = CreatePcm16Wav(samples, 16000, 1);
            byte[] frame = new byte[16 + count * 2];
            using (var stream = new MemoryStream(frame)) using (var writer = new BinaryWriter(stream))
            {
                // Encode sequence, absolute sample start and count before the raw PCM16 payload.
                writer.Write(prayerSequence); writer.Write((ulong)prayerReadFrame); writer.Write((uint)count);
                writer.Write(wav, 44, count * 2);
            }
            var queuedFrame = new PrayerFrame { Bytes = frame, QueuedAt = System.Diagnostics.Stopwatch.GetTimestamp() };
            // Queue overflow breaks source continuity and triggers the existing failure path.
            if (!prayerFrames.TryAdd(queuedFrame)) { RecordPrayerPcmFailure(prayerDiagnostics, "PCM_QUEUE_OVERFLOW", queuedFrame); return; }
            prayerReadFrame += count; prayerSequence++;
        }
    }

    /// <summary>
    /// Binds START to a fresh absolute microphone origin and validates its acknowledgement before
    /// ordinary PCM is sent. The same transport generation must agree; successful binding establishes
    /// source coordinates, not reconstructed movements.
    /// </summary>
    private static async Task<bool> BindPrayerSource(ClientWebSocket socket, long origin, int transportGeneration, CancellationToken token)
    {
        byte[] start = Encoding.UTF8.GetBytes("START:" + origin.ToString(System.Globalization.CultureInfo.InvariantCulture));
        await socket.SendAsync(new ArraySegment<byte>(start), WebSocketMessageType.Text, true, token);
        byte[] buffer = new byte[4096];
        var reply = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), token);
        if (!reply.EndOfMessage || reply.MessageType != WebSocketMessageType.Text) return false;
        var json = Newtonsoft.Json.Linq.JObject.Parse(Encoding.UTF8.GetString(buffer, 0, reply.Count));
        // Accept binding only for the requested origin and transport generation, not restored recognition.
        return (bool?)json["source_bound"] == true && (int?)json["transport_generation"] == transportGeneration && (long?)json["source_origin"] == origin;
    }

    private void EndPrayerPcm()
    {
        if (!enableAzurePrayerPcm || prayerFrames == null || prayerTapEnded) return;
        prayerLastQueuedQuranFrame = Math.Max(prayerLastQueuedQuranFrame, latencyLastExtractedEndFrame);
        PumpPrayerPcm(true, totalRecordedFrames);
        prayerTapEnded = true; prayerFrames.CompleteAdding();
    }

    /// <summary>
    /// Waits for bounded worker/finalization completion after the final source boundary. A successful
    /// socket write is distinct from backend finalization; failure remains visible to the enclosing
    /// broadcast drain.
    /// </summary>
    private IEnumerator DrainPrayerPcm()
    {
        if (!enableAzurePrayerPcm || prayerFrames == null) yield break;
        // StopCapture finishes capture/tail synchronously before this resumes.
        while (isRecording || isStarting) yield return null;
        EndPrayerPcm();
        float deadline = Time.realtimeSinceStartup + 70f;
        while ((!prayerFinalized || isDrainingUploadQueue) && !prayerFailed && Time.realtimeSinceStartup < deadline)
            yield return null;
        if (!prayerFinalized || isDrainingUploadQueue) RecordPrayerPcmFailure(prayerDiagnostics, "DRAIN_TIMEOUT_OR_INCOMPLETE");
        DisposePrayerPcm();
    }

    /// <summary>
    /// Invalidates this local socket generation and disposes its cancellation, queue and socket
    /// resources. Old ACK/error callbacks cannot mutate a replacement generation; this operation alone
    /// does not reset the prayer or broadcast identity.
    /// </summary>
    private void DisposePrayerPcm()
    {
        lock (prayerAckLock) prayerGeneration++;
        try { prayerCancel?.Cancel(); } catch { }
        try { prayerSocket?.Dispose(); } catch { }
        prayerSocket = null;
        // Queued worker tasks retain their own collection until cancellation;
        // never dispose it while they may still be reading it.
    }
}
