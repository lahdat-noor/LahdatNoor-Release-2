using Microsoft.CognitiveServices.Speech;
using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text.RegularExpressions;

/// <summary>
/// Retains the legacy client Azure recognizer and the existing realtime sending facade. Current
/// unified startup does not start client listening when backend Azure is active, but terminal
/// broadcast control still uses SendToRealtimeBroadcast.
/// </summary>
public class ImamSTT : MonoBehaviour
{
    [Header("Azure Configuration")]
    public string subscriptionKey = "YOUR_KEY";
    public string region = "YOUR_REGION";

    [Header("Supabase Realtime Broadcast")]
    public string supabaseUrl = "https://oiffeqmclxydfohpsgmj.supabase.co";
    public string apiKey = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJpc3MiOiJzdXBhYmFzZSIsInJlZiI6Im9pZmZlcW1jbHh5ZGZvaHBzZ21qIiwicm9sZSI6ImFub24iLCJpYXQiOjE3NzMyOTQ4NzIsImV4cCI6MjA4ODg3MDg3Mn0.1fz6UL7CQmse1F2HcIAhXdKoimxMBvwBOuxH6uxjWrg";
    public string mosqueId = "mosque1";

    [Header("Display Component")]
    public ArabicDisplay arabicDisplay;

    [Header("State Management")]
    public PrayerStateManager stateManager;

    [Header("Realtime WebSocket Sender")]
    public ImamRealtimeBroadcaster realtimeBroadcaster;

    [Header("Python Quran Server Connection")]
    public string pythonResetUrl = "https://lahdat-noor-team-lahdat-noor-quran-server.hf.space/reset-session";

    private SpeechRecognizer recognizer;
    private bool isListening = false;
    private bool isInitializing = false;
    private string partialText = "";

    public string CurrentPartialText => partialText;

    private string NormalizePrayerCommand(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";
        string normalized = text.Trim().Replace("أ", "ا").Replace("إ", "ا").Replace("آ", "ا").Replace("ٱ", "ا");
        normalized = Regex.Replace(normalized, @"[\u064B-\u065F\u0670]", "");
        normalized = Regex.Replace(normalized, @"[^\u0600-\u06FF\s]", " ");
        return Regex.Replace(normalized, @"\s+", " ").Trim();
    }

    public bool IsPrayerCommand(string text)
    {
        string normalized = NormalizePrayerCommand(text);
        if (string.IsNullOrWhiteSpace(normalized)) return false;

        string[] words = normalized.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        bool onlyAmin = words.Length > 0;
        foreach (string word in words)
        {
            if (word != "امين") { onlyAmin = false; break; }
        }

        return normalized == "الله اكبر" ||
               normalized.StartsWith("سمع الله لمن حمده") ||
               normalized.StartsWith("ربنا ولك الحمد") ||
               normalized.StartsWith("السلام عليكم") ||
               normalized == "استووا" ||
               normalized == "استقيموا" ||
               normalized == "اعتدلوا" ||
               onlyAmin;
    }

    /// <summary>
    /// Forwards a prepared control/fallback packet to the assigned realtime broadcaster. This path
    /// remains used for END_BROADCAST independently of client listening; invocation is not evidence
    /// that a subscriber rendered it.
    /// </summary>
    public void SendToRealtimeBroadcast(string jsonOutput)
    {
        if (realtimeBroadcaster != null)
        {
            // فحص ما إذا كان الـ Broadcaster متصلاً فعلياً قبل إرسال الرسالة
            try
            {
                realtimeBroadcaster.BroadcastPrayerPacket(jsonOutput);
                Debug.Log("[ImamSTT] Prayer packet sent via Realtime Broadcaster");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ImamSTT] Realtime Broadcast notice (Not Connected): {ex.Message}");
            }
        }
        else
        {
            Debug.LogWarning("[ImamSTT] Realtime Broadcaster is not assigned in ImamSTT");
        }
    }

    private IEnumerator ResetPythonSession()
    {
        using (UnityWebRequest request = UnityWebRequest.PostWwwForm(pythonResetUrl, ""))
        {
            request.timeout = 6;
            yield return request.SendWebRequest();
            if (request.result == UnityWebRequest.Result.Success)
            {
                Debug.Log("[ImamSTT] Python Quran session reset successfully.");
            }
        }
    }

    /// <summary>
    /// Starts the legacy client SDK path when explicitly requested by its caller. This is not the
    /// backend PCM recognizer lifecycle and must not be documented as the primary current prayer
    /// recovery implementation.
    /// </summary>
    public async void StartListening()
    {
        if (isInitializing || isListening) return;

        isInitializing = true;
        StartCoroutine(ResetPythonSession());

        if (Application.internetReachability == NetworkReachability.NotReachable)
        {
            SendToRealtimeBroadcast("{\"action\":\"SHOW_INFO\", \"text\":\"<color=red>فشل الاتصال: تأكد من شبكة الإمام</color>\", \"currentState\":\"ERROR\"}");
            isInitializing = false;
            return;
        }

        if (Microphone.devices.Length == 0)
        {
            SendToRealtimeBroadcast("{\"action\":\"SHOW_INFO\", \"text\":\"<color=red>خطأ: ميكروفون الإمام غير متصل</color>\", \"currentState\":\"ERROR\"}");
            isInitializing = false;
            return;
        }

        try
        {
            var config = SpeechConfig.FromSubscription(subscriptionKey, region);
            config.SpeechRecognitionLanguage = "ar-SA";
            recognizer = new SpeechRecognizer(config);

            recognizer.Recognizing += (s, e) =>
            {
                partialText = e.Result.Text;
                if (e.Result.Reason == ResultReason.RecognizingSpeech && stateManager != null)
                {
                    string cleanText = PrayerTextNormalizer.Clean(e.Result.Text);
                    stateManager.ProcessImamSpeech(cleanText, false);
                }
            };

            recognizer.Recognized += (s, e) =>
            {
                if (e.Result.Reason == ResultReason.RecognizedSpeech && stateManager != null)
                {
                    string cleanText = PrayerTextNormalizer.Clean(e.Result.Text);
                    stateManager.ProcessImamSpeech(cleanText, true);
                }
            };

            await recognizer.StartContinuousRecognitionAsync();
            isListening = true;
            Debug.Log("[ImamSTT] Azure Listening started successfully.");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[ImamSTT] Failed to start Azure STT: {ex.Message}");
        }

        isInitializing = false;
    }

    /// <summary>
    /// Stops the client-owned SDK recognizer. It does not substitute for draining or stopping the
    /// separately authenticated backend prayer source.
    /// </summary>
    public async void StopListening()
    {
        if (isListening && recognizer != null)
        {
            await recognizer.StopContinuousRecognitionAsync();
            isListening = false;
            Debug.Log("[ImamSTT] Azure STT Stopped.");
        }
    }

    async void OnDestroy()
    {
        if (recognizer != null)
        {
            try
            {
                if (isListening) await recognizer.StopContinuousRecognitionAsync();
                recognizer.Dispose();
            }
            catch { }
        }
    }
}