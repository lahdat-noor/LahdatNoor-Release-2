using NativeWebSocket;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;


/// <summary>
/// Receives verified Quran Verse Events from the external Python Quran Engine
/// through a dedicated Supabase Realtime channel.
///
/// This component does not display Quran text directly.
/// It forwards verified verses to PrayerStateManager, which validates the
/// current prayer state before broadcasting the canonical text to worshippers.
/// </summary>
public class QuranEngineRealtimeReceiver : MonoBehaviour
{
    [Header("Prayer State Integration")]
    [Tooltip("PrayerStateManager that validates and broadcasts verified Quran verses.")]
    [SerializeField] private PrayerStateManager prayerStateManager;

    [Header("Supabase Engine Channel")]
    [Tooltip("Supabase Realtime WebSocket base URL.")]
    [SerializeField] private string supabaseUrl =
        "wss://oiffeqmclxydfohpsgmj.supabase.co/realtime/v1/websocket";

    [Tooltip("Use the same Supabase anon key used by the existing broadcaster.")]
    [SerializeField] private string anonKey = "";

    [Tooltip("Internal channel used only between Python Quran Engine and Imam Unity.")]
    [SerializeField] private string engineChannelName =
        "mosque-mosque1-engine";

    private WebSocket websocket;

    // The Python Quran Engine must send this as the Supabase Broadcast event name.
    private const string EngineBroadcastEvent = "quran_engine_event";

    private static readonly Regex EngineEventRegex =
        new Regex(
            "\"event\"\\s*:\\s*\"quran_engine_event\"",
            RegexOptions.Compiled
        );

    private static readonly Regex PayloadKeyRegex =
        new Regex(
            "\"payload\"\\s*:",
            RegexOptions.Compiled
        );

    /// <summary>
    /// Matches the verified Verse Event contract produced by the Python Quran Engine.
    /// Field names must remain aligned with the Python event generator.
    /// </summary>
    [System.Serializable]
    private class VerifiedVerseEvent
    {
        public string action;
        public string event_type;

public string safety;
public string decision;

        public int surah;
        public string surah_name;
        public int ayah;

        public string canonical_text;
        public string text;

        // This is a verse-match score, not raw ASR confidence.
        public float verse_match_score;

        public string matched_phrase;
        public int chunk_number;
        public float chunk_start_seconds;
        public string source;
    }

    private async void Start()
    {
        // The component is intended to be attached to the same GameObject
        // as PrayerStateManager. Auto-assign it when possible.
        if (prayerStateManager == null)
        {
            prayerStateManager = GetComponent<PrayerStateManager>();
        }

        if (prayerStateManager == null)
        {
            Debug.LogError(
                "QuranEngineRealtimeReceiver requires a PrayerStateManager reference."
            );
            return;
        }

        if (string.IsNullOrWhiteSpace(anonKey))
        {
            Debug.LogError(
                "QuranEngineRealtimeReceiver has no Supabase anon key. " +
                "Add it in the Unity Inspector."
            );
            return;
        }

        string fullUrl =
            supabaseUrl + "?apikey=" + anonKey + "&vsn=1.0.0";

        websocket = new WebSocket(fullUrl);

        websocket.OnOpen += async () =>
        {
            Debug.Log("Quran Engine WebSocket Connected.");

            string joinMessage =
                "{"
                + "\"topic\":\"realtime:" + engineChannelName + "\","
                + "\"event\":\"phx_join\","
                + "\"payload\":{"
                + "\"config\":{"
                + "\"broadcast\":{\"self\":false},"
                + "\"presence\":{},"
                + "\"postgres_changes\":[]"
                + "}"
                + "},"
                + "\"ref\":\"1\""
                + "}";

            await websocket.SendText(joinMessage);

            Debug.Log(
                "Joined Quran Engine channel: realtime:" + engineChannelName
            );
        };

        websocket.OnMessage += bytes =>
        {
            string incomingMessage = Encoding.UTF8.GetString(bytes);

            ProcessIncomingEngineMessage(incomingMessage);
        };

        websocket.OnError += error =>
        {
            Debug.LogError("Quran Engine WebSocket Error: " + error);
        };

        websocket.OnClose += closeCode =>
        {
            Debug.Log("Quran Engine WebSocket Closed: " + closeCode);
        };

        await websocket.Connect();
    }

    private void Update()
    {
        // Required by NativeWebSocket so received messages are processed
        // on Unity's main thread.
#if !UNITY_WEBGL || UNITY_EDITOR
        if (websocket != null)
        {
            websocket.DispatchMessageQueue();
        }
#endif
    }

    /// <summary>
    /// Filters incoming Supabase messages and forwards only verified Verse Events.
    /// </summary>
    private void ProcessIncomingEngineMessage(string incomingMessage)
    {
        if (!EngineEventRegex.IsMatch(incomingMessage))
        {
            return;
        }

        if (
            !TryExtractEnginePayload(
                incomingMessage,
                out string verseEventJson
            )
        )
        {
            Debug.LogWarning(
                "Quran Engine event received, but payload could not be extracted."
            );
            return;
        }

        VerifiedVerseEvent verseEvent =
            JsonUtility.FromJson<VerifiedVerseEvent>(verseEventJson);

        if (verseEvent == null)
        {
            Debug.LogWarning(
                "Quran Engine event payload could not be parsed."
            );
            return;
        }

        if (
            verseEvent.event_type != "VERSE_EVENT" ||
            verseEvent.action != "SHOW_QURAN"
        )
        {
            Debug.LogWarning(
                "Unsupported Quran Engine event received."
            );
            return;
        }
        if (verseEvent.safety != "SAFE_TO_DISPLAY")
{
    Debug.Log(
        "Quran Engine event ignored because it is not safe to display."
    );
    return;
}

        if (verseEvent.surah <= 0 || verseEvent.ayah <= 0)
        {
            Debug.LogWarning(
                "Verified Verse Event has invalid surah or ayah number."
            );
            return;
        }

        // Prefer canonical_text. text remains a compatibility fallback.
        string canonicalText =
            !string.IsNullOrWhiteSpace(verseEvent.canonical_text)
            ? verseEvent.canonical_text
            : verseEvent.text;

        if (string.IsNullOrWhiteSpace(canonicalText))
        {
            Debug.LogWarning(
                "Verified Verse Event has no canonical Quran text."
            );
            return;
        }

        Debug.Log(
            $"<color=green>[QURAN ENGINE EVENT]</color> " +
            $"Surah {verseEvent.surah}, Ayah {verseEvent.ayah}, " +
            $"Score {verseEvent.verse_match_score}"
        );

        prayerStateManager.ProcessVerifiedVerse(
            verseEvent.surah,
            verseEvent.ayah,
            canonicalText,
            verseEvent.verse_match_score
        );
    }

    /// <summary>
    /// Extracts the nested payload that follows:
    /// "event": "quran_engine_event"
    ///
    /// Supabase wraps custom broadcast payloads inside another JSON envelope.
    /// </summary>
    private bool TryExtractEnginePayload(
        string incomingMessage,
        out string payloadJson
    )
    {
        payloadJson = "";

        Match engineEventMatch = EngineEventRegex.Match(incomingMessage);

        if (!engineEventMatch.Success)
        {
            return false;
        }

        Match payloadKeyMatch = PayloadKeyRegex.Match(
            incomingMessage,
            engineEventMatch.Index + engineEventMatch.Length
        );

        if (!payloadKeyMatch.Success)
        {
            return false;
        }

        int objectStart =
            incomingMessage.IndexOf(
                '{',
                payloadKeyMatch.Index + payloadKeyMatch.Length
            );

        if (objectStart == -1)
        {
            return false;
        }

        return TryExtractBalancedJsonObject(
            incomingMessage,
            objectStart,
            out payloadJson
        );
    }

    /// <summary>
    /// Extracts one complete JSON object while respecting quoted text.
    /// This prevents Quran text from breaking extraction when it contains
    /// punctuation or escaped characters.
    /// </summary>
    private bool TryExtractBalancedJsonObject(
        string source,
        int objectStart,
        out string jsonObject
    )
    {
        jsonObject = "";

        int depth = 0;
        bool insideString = false;
        bool escapedCharacter = false;

        for (int index = objectStart; index < source.Length; index++)
        {
            char currentCharacter = source[index];

            if (insideString)
            {
                if (escapedCharacter)
                {
                    escapedCharacter = false;
                    continue;
                }

                if (currentCharacter == '\\')
                {
                    escapedCharacter = true;
                    continue;
                }

                if (currentCharacter == '"')
                {
                    insideString = false;
                }

                continue;
            }

            if (currentCharacter == '"')
            {
                insideString = true;
                continue;
            }

            if (currentCharacter == '{')
            {
                depth++;
            }
            else if (currentCharacter == '}')
            {
                depth--;

                if (depth == 0)
                {
                    jsonObject = source.Substring(
                        objectStart,
                        index - objectStart + 1
                    );

                    return true;
                }
            }
        }

        return false;
    }

    private async void OnApplicationQuit()
    {
        if (websocket != null)
        {
            await websocket.Close();
        }
    }
}
