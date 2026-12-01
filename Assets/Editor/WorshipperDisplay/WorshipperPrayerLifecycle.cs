#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace LahdatNoor.EditorTesting
{
    // Local receiver integration only. No audio, server, or network is exercised.
    public static class WorshipperPrayerLifecycle
    {
        private static readonly List<string> rows = new List<string>();
        private static int failed;
        private static void Check(string stage, string expected, Action action)
        {
            try { action(); rows.Add("| " + stage + " | " + expected + " | PASS | matched assertions |"); }
            catch (Exception e) { failed++; rows.Add("| " + stage + " | " + expected + " | FAIL | " + e.GetBaseException().Message.Replace("|", "/") + " |"); }
        }
        private static void Require(bool ok, string reason) { if (!ok) throw new Exception(reason); }
        [MenuItem("Tools/Lahdat Noor/Run Worshipper Prayer Lifecycle (Edit Mode)")]
        public static void RunMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Leave Play Mode before running the Worshipper prayer lifecycle replay.");
                return;
            }
            try { RunAndReport(); }
            catch (Exception e) { Debug.LogException(e); }
        }
        public static void RunBatch()
        {
            // An interactive invocation must never close the user's Editor.
            if (!Application.isBatchMode) { RunMenu(); return; }
            try { RunAndReport(); EditorApplication.Exit(failed == 0 ? 0 : 1); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }
        private static void RunAndReport()
        {
            rows.Clear(); failed = 0;
            try { Run(); }
            catch (Exception e) { failed++; rows.Add("| Harness | initialize | FAIL | " + e + " |"); }
            var dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Tests/Results/PrayerLifecycle");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, "timeline.md");
            string summary = "Worshipper prayer lifecycle: " + (rows.Count - failed) + " passed, " + failed + " failed, 0 skipped.";
            File.WriteAllText(path, "# Local prayer receiver validation\n\nExecuted in Unity " + Application.unityVersion + " at " + DateTime.UtcNow.ToString("O") + " (UTC).\n\nHistorical replay and synthetic inputs; NOT live Imam/ASR/server integration.\n\n| Stage/input | Expected | Status | Actual |\n|---|---|---|---|\n" + string.Join("\n", rows) + "\n\nRESULT: " + summary + "\n");
            foreach (string row in rows.Where(row => row.Contains("| FAIL |"))) Debug.LogWarning(row);
            if (failed > 0) Debug.LogWarning(summary + " Report: " + path);
            else Debug.Log(summary + " Report: " + path);
        }
        private static void Run()
        {
            var template = WorshipperPreviewTemplate.Read();
            JArray historical;
            using (var zip = ZipFile.OpenRead(Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Docs/DisplayContract/Marah_Display_Contract_v1_Handoff_20261027_Updated.zip")))
            using (var reader = new StreamReader(zip.GetEntry("LIVE_INCOMING_PRAYER_PACKETS.json").Open()))
                historical = (JArray)JObject.Parse(reader.ReadToEnd())["packets"];
            using (var s = new WorshipperSimulation(template, "mosque-14", "[{\"id\":\"186\"}]"))
            {
                for (int i = 0; i < historical.Count; i++)
                {
                    int index = i;
                    Check("Historical unchanged envelope " + i, i == 8 ? "unscoped END retains active broadcast pending authoritative status" : "accept historical display ordinal and preserve canonical text", () => {
                        s.InjectRaw(historical[index].ToString());
                        var state = s.Receiver.EditorSimulationState;
                        Require(!state.Ended, "Unexpected termination");
                        Require(state.LastDisplaySequence == Math.Min(index + 1, 8), "Historical ordinal rejected");
                        if (index == 0) Require(s.Quran == "" && s.Overlay.enabled, "Basmala appended or hidden");
                        if (index == 7) Require(s.Quran.Contains("﴿١\u200c﴾") && s.Quran.Contains("﴿٤\u200c﴾") && !state.HasIncompleteQuran, "Historical completion failed");
                    });
                }
                Check("Historical replay: simulated REST end", "clear actual renderer", () => {
                    s.Receiver.EditorSimulateBroadcastStatus("[]");
                    Require(s.Receiver.EditorSimulationState.Ended && s.Text.OriginalText == "", "REST cleanup failed");
                });
            }
            using (var s = new WorshipperSimulation(template))
            {
                long seq = 0;
                var fatiha = (JArray)JObject.Parse(File.ReadAllText(Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Tests/Fixtures/SyntheticFatiha.json")))["ayahs"];
                Check("Synthetic initialization", "bound empty receiver without transport", () => Require(s.Quran == "" && s.Receiver.EditorSimulationState.BroadcastId == WorshipperSimulation.Broadcast, "Initialization mismatch"));
                Action<string,string> phrase = (stage, text) => Check(stage, "spoken overlay retains Quran and stream", () => {
                    string before = s.Quran;
                    var p = WorshipperSimulation.Phrase(++seq); p["text"] = text;
                    // State vocabulary is deliberately not invented for movements.
                    p["currentState"] = "";
                    s.Inject(p);
                    Require(s.Quran == before && s.Overlay.enabled && s.Overlay.OriginalText == text && !s.Receiver.EditorSimulationState.Ended, "Phrase routing corrupted display/session");
                });
                phrase("Synthetic opening Takbir", "الله أكبر");
                for (int rakah = 1; rakah <= 2; rakah++)
                {
                    int occurrence = rakah;
                    Check("Synthetic rakah " + rakah + " Basmala and Fatiha", "standalone Basmala then word-progressive Fatiha with verified completion markers", () => {
                        string expected = s.Quran;
                        s.Inject(WorshipperSimulation.Basmala(++seq));
                        Require(s.Quran == expected && s.Overlay.enabled, "Basmala corrupted Quran");
                        expected = ""; // Fatiha starts a fresh surah segment.
                        foreach (JObject verse in fatiha)
                        {
                            var words = ((string)verse["text"]).Split(' ');
                            if (expected.Length > 0) expected += " ";
                            for (int word = 0; word < words.Length; word++)
                            {
                                var p = WorshipperSimulation.QuranPacket(++seq, word, word + 1, words[word], words.Length, word == words.Length - 1, occurrence);
                                p["surah"] = 1; p["ayah"] = verse["ayah"];
                                s.Inject(p);
                                expected += (word == 0 ? "" : " ") + words[word];
                                if (word == words.Length - 1) expected += "\u00a0﴿" + "٠١٢٣٤٥٦٧٨٩"[(int)verse["ayah"]] + "\u200c﴾";
                                Require(s.Quran == expected, "Fatiha word order/completion mismatch");
                            }
                        }
                    });
                    Check("Synthetic rakah " + rakah + " recitation", "replay observed Al-Ikhlas spans with distinct occurrence, exact words/markers", () => {
                        string expected = "";
                        for (int i = 1; i < 8; i++)
                        {
                            var p = (JObject)historical[i]["payload"]["payload"].DeepClone();
                            var identity = WorshipperSimulation.Identity(++seq, "SHOW_QURAN", (string)p["text"]);
                            foreach (var field in identity.Properties().Where(f => f.Name != "currentState").ToArray()) p[field.Name] = field.Value.DeepClone();
                            p["recitationOccurrenceId"] = occurrence;
                            s.Inject(p);
                            expected += (i == 1 || i == 2 || i == 3 || i == 5 ? (expected.Length == 0 ? "" : " ") : " ") + (string)p["text"];
                            if ((bool)p["ayahComplete"]) expected += "\u00a0﴿" + "٠١٢٣٤٥٦٧٨٩"[(int)p["ayah"]] + "\u200c﴾";
                            Require(s.Quran == expected, "Progressive assembly mismatch at span " + i);
                        }
                        Require(!s.Overlay.enabled && !s.Receiver.EditorSimulationState.HasIncompleteQuran, "Quran did not restore/complete");
                    });
                    phrase("Synthetic rakah " + rakah + " ruku cue", "الله أكبر");
                    phrase("Synthetic rakah " + rakah + " rising cue", "سمع الله لمن حمده");
                    phrase("Synthetic rakah " + rakah + " tahmid", "ربنا ولك الحمد");
                    phrase("Synthetic rakah " + rakah + " first sujud cue", "الله أكبر");
                    phrase("Synthetic rakah " + rakah + " sitting supplication", "رب اغفر لي");
                    phrase("Synthetic rakah " + rakah + " second sujud cue", "الله أكبر");
                }
                phrase("Synthetic final tashahhud phrase", "التحيات لله والصلوات والطيبات");
                phrase("Synthetic first Taslim", "السلام عليكم ورحمة الله");
                phrase("Synthetic repeated Taslim", "السلام عليكم ورحمة الله");
                Check("Synthetic termination during overlay", "clear renderer/overlay and reject delayed Quran", () => {
                    s.Inject(WorshipperSimulation.Identity(++seq, "END_BROADCAST", ""));
                    s.Inject(WorshipperSimulation.QuranPacket(++seq, 0, 4, "لَمْ يَلِدْ وَلَمْ يُولَدْ", 4, true));
                    Require(s.Receiver.EditorSimulationState.Ended && s.Quran == "" && s.Text.OriginalText == "" && (s.Overlay == null || !s.Overlay.enabled), "Termination retained/accepted stale content");
                });
            }
        }
    }
}
#endif
