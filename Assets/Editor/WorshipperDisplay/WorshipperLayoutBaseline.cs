#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using RTLTMPro;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace LahdatNoor.EditorTesting
{
    public static class WorshipperLayoutBaseline
    {
        // Local fixture only; this never claims to be recognized live audio.
        public const string LongAyah = "اللَّهُ لَا إِلَٰهَ إِلَّا هُوَ الْحَيُّ الْقَيُّومُ لَا تَأْخُذُهُ سِنَةٌ وَلَا نَوْمٌ لَهُ مَا فِي السَّمَاوَاتِ وَمَا فِي الْأَرْضِ مَنْ ذَا الَّذِي يَشْفَعُ عِنْدَهُ إِلَّا بِإِذْنِهِ يَعْلَمُ مَا بَيْنَ أَيْدِيهِمْ وَمَا خَلْفَهُمْ وَلَا يُحِيطُونَ بِشَيْءٍ مِنْ عِلْمِهِ إِلَّا بِمَا شَاءَ وَسِعَ كُرْسِيُّهُ السَّمَاوَاتِ وَالْأَرْضَ وَلَا يَئُودُهُ حِفْظُهُمَا وَهُوَ الْعَلِيُّ الْعَظِيمُ";
        private const string ShortAyah = "لَمْ يَلِدْ وَلَمْ يُولَدْ";
        [Serializable] public sealed class Result { public string name, status, details; }
        public sealed class MeshInspection
        {
            public bool HasGlyphs, Fits, WordsIntact;
            public int VisibleGlyphs, Lines;
            public string Details;
        }
        private static readonly List<Result> results = new List<Result>();
        private static WorshipperPreviewTemplate template;
        private static string output;
        private static string[] Words => LongAyah.Split(' ');

        private static void Require(bool condition, string detail) { if (!condition) throw new InvalidOperationException(detail); }
        private static void Test(string name, Action body)
        {
            try { body(); results.Add(new Result { name = name, status = "PASS", details = "Executed against actual receiver/components/TMP mesh; human appearance is not inferred." }); }
            catch (Exception e) { results.Add(new Result { name = name, status = "FAIL", details = e.GetBaseException().Message }); }
        }
        private static void Pending(string name, string reason) { results.Add(new Result { name = name, status = "NOT TESTED", details = reason }); }
        private static WorshipperSimulation Fixture(bool savedGeometry = false)
        {
            var sim = new WorshipperSimulation(template);
            if (!savedGeometry)
            {
                // Controlled temporary geometry isolates individual mesh checks.
                // The first baseline test uses unchanged saved geometry.
                sim.Text.margin = Vector4.zero; sim.Text.rectTransform.sizeDelta = new Vector2(1000, 300); sim.Text.fontSize = 40;
            }
            return sim;
        }
        private static JObject LongPacket(long seq, int start, int end)
        {
            var words = Words;
            var p = WorshipperSimulation.QuranPacket(seq, start, end, string.Join(" ", words, start, end - start), words.Length, end == words.Length);
            p["surah"] = 2; p["ayah"] = 255; return p;
        }
        private static void Short(WorshipperSimulation sim, long seq = 1) { sim.Inject(WorshipperSimulation.QuranPacket(seq, 0, 4, ShortAyah, 4, true)); }

        public static MeshInspection Inspect(RTLTextMeshPro text)
        {
            text.UpdateText(); text.ForceMeshUpdate(true, true);
            var info = text.textInfo;
            var rect = text.rectTransform.rect;
            var margin = text.margin;
            float left = rect.xMin + margin.x, right = rect.xMax - margin.z;
            float bottom = rect.yMin + margin.w, top = rect.yMax - margin.y;
            bool fits = right > left && top > bottom;
            int visible = 0;
            float minX = float.PositiveInfinity, minY = float.PositiveInfinity, maxX = float.NegativeInfinity, maxY = float.NegativeInfinity;
            for (int i = 0; i < info.characterCount; i++)
            {
                var c = info.characterInfo[i]; if (!c.isVisible) continue;
                visible++;
                // Actual generated vertices, including diacritics, not preferred size.
                foreach (var v in new[] { c.vertex_BL.position, c.vertex_TL.position, c.vertex_TR.position, c.vertex_BR.position })
                {
                    minX = Mathf.Min(minX, v.x); maxX = Mathf.Max(maxX, v.x);
                    minY = Mathf.Min(minY, v.y); maxY = Mathf.Max(maxY, v.y);
                    if (v.x < left - 0.1f || v.x > right + 0.1f || v.y < bottom - 0.1f || v.y > top + 0.1f) fits = false;
                }
            }
            bool intact = true;
            string fixedText = text.text ?? "";
            foreach (Match word in Regex.Matches(fixedText, @"\S+"))
            {
                var lines = new HashSet<int>();
                for (int i = 0; i < info.characterCount; i++)
                {
                    var c = info.characterInfo[i];
                    if (c.index >= word.Index && c.index < word.Index + word.Length) lines.Add(c.lineNumber);
                }
                if (lines.Count > 1) intact = false;
            }
            return new MeshInspection { HasGlyphs = visible > 0, Fits = fits && visible > 0, WordsIntact = intact,
                VisibleGlyphs = visible, Lines = info.lineCount,
                Details = $"glyphs={visible}, lines={info.lineCount}, usable=({left:F2},{bottom:F2})..({right:F2},{top:F2}), ink=({minX:F2},{minY:F2})..({maxX:F2},{maxY:F2}), wordIntegrity={intact}, fit={fits && visible > 0}" };
        }

        [MenuItem("Tools/Lahdat Noor/Run Worshipper Baseline Tests (Edit Mode)")]
        public static void RunMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("Run Edit Mode baselines after leaving Play Mode. Use the separate Play Mode check menu for real timers."); return; }
            Run();
            string summary = "Worshipper baseline: " + Summary() + ". Report: " + output;
            if (results.Any(r => r.status == "FAIL")) Debug.LogWarning(summary);
            else Debug.Log(summary);
        }
        public static void RunBatch()
        {
            try { Run(); Debug.Log("Worshipper baseline: " + Summary()); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }
        private static string Summary() { return string.Join(", ", results.GroupBy(r => r.status).Select(g => g.Count() + " " + g.Key)); }

        private static void Run()
        {
            results.Clear();
            output = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Tests/Results/WorshipperLayoutBaseline");
            Directory.CreateDirectory(output);
            template = WorshipperPreviewTemplate.Read();
            Test("Harness: no websocket or live transport created", () => {
                using (var s = Fixture()) {
                    Require(s.Receiver.EditorSimulationState.BroadcastId == WorshipperSimulation.Broadcast, "REST identity was not admitted.");
                    Require(typeof(WorshipperRealtimeReceiver).GetField("websocket", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(s.Receiver) == null, "Simulation created a websocket.");
                    Short(s); Require(s.Quran == ShortAyah + "\u00a0﴿٣\u200c﴾", "Actual receiver did not assemble the packet.");
                }
            });
            Test("Saved geometry: horizontal/vertical glyph containment", () => {
                using (var s = Fixture(true)) { Short(s); Capture(s, "saved-geometry.png"); var m = Inspect(s.Text); Require(m.Fits, m.Details); }
            });
            Test("Arabic word integrity across generated lines", () => {
                using (var s = Fixture()) { Short(s); var m = Inspect(s.Text); Require(m.HasGlyphs && m.WordsIntact, m.Details); }
            });
            Test("RTL mesh ordering within the first line", () => {
                using (var s = Fixture()) { Short(s);
                    var chars = s.Text.textInfo.characterInfo.Take(s.Text.textInfo.characterCount).Where(c => c.isVisible && c.lineNumber == 0 && char.IsLetter(c.character)).ToArray();
                    Require(s.Text.isRightToLeftText && chars.Length > 1, "No RTL letter mesh.");
                    Require(chars.Last().origin < chars.First().origin, "First-to-last processed RTL glyph origins are not right-to-left.");
                }
            });
            Test("Shaping/ligature/diacritic mesh smoke check", () => {
                using (var s = Fixture()) { s.Text.text = "لَا اللَّهُ الرَّحْمَٰنِ"; s.Flush();
                    var chars = s.Text.textInfo.characterInfo.Take(s.Text.textInfo.characterCount).ToArray();
                    Require(s.Text.text != s.Text.OriginalText && s.Text.text.Any(c => c >= '\uFB50' && c <= '\uFEFF'), "No shaped Arabic presentation forms.");
                    Require(s.Text.text.Any(c => c >= '\uFEF5' && c <= '\uFEFC'), "Lam-alef ligature was not generated.");
                    Require(chars.Any(c => c.character >= '\u064B' && c.character <= '\u0670' && c.isVisible), "No visible diacritic mesh.");
                    Capture(s, "controlled-shaping.png");
                }
            });
            Test("Diacritic-heavy text: actual vertex containment", () => {
                using (var s = Fixture()) { s.Text.text = "الرَّحْمَٰنِ السَّمَاوَاتِ"; s.Flush(); var m = Inspect(s.Text); Require(m.Fits, m.Details); }
            });
            Test("Diacritics at measured plain-word page boundary", () => {
                using (var s = Fixture()) {
                    s.Text.text = "الله"; float low = 1, high = 300;
                    for (int i = 0; i < 18; i++) { float h = (low + high) / 2; s.Text.rectTransform.sizeDelta = new Vector2(1000, h); s.Flush(); if (Inspect(s.Text).Fits) high = h; else low = h; }
                    s.Text.rectTransform.sizeDelta = new Vector2(1000, high + 0.2f); s.Text.text = "اللَّهُ"; s.Flush();
                    var m = Inspect(s.Text); Require(m.Fits, "Added diacritics exceed the page measured from the plain word. " + m.Details);
                }
            });
            Test("Long Quran word wider than line remains indivisible and visible", () => {
                using (var s = Fixture()) { s.Text.rectTransform.sizeDelta = new Vector2(35, 300); s.Text.text = "فَأَسْقَيْنَاكُمُوهُ"; s.Flush();
                    var m = Inspect(s.Text); Require(m.Fits && m.WordsIntact, m.Details); }
            });
            Test("Long ayah progressive pages retain every confirmed word", () => {
                using (var s = Fixture()) {
                    var seen = new HashSet<int>();
                    for (int i = 0; i < Words.Length; i++) {
                        s.Inject(LongPacket(i + 1, i, i + 1));
                        Require(s.Quran.StartsWith(string.Join(" ", Words.Take(i + 1))), "Confirmed order changed.");
                        int pageStart = (int)typeof(ArabicDisplay).GetField("pageStart", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(s.Display);
                        for (int j = pageStart; j <= i; j++) seen.Add(j);
                    }
                    Require(seen.Count == Words.Length && s.Quran == LongAyah + "\u00a0﴿٢٥٥\u200c﴾", "A confirmed word/marker was lost or duplicated.");
                }
            });
            Test("Long ayah: fixed page size remains exactly 22", () => {
                using (var s = Fixture()) {
                    s.Inject(LongPacket(1, 0, 22)); Require(s.Text.OriginalText.Trim() == string.Join(" ", Words.Take(22)), "22-word page differs.");
                    s.Inject(LongPacket(2, 22, 23)); Require(s.Text.OriginalText.Trim() == Words[22], "23rd word did not select the next fixed page.");
                }
            });
            Test("Exactly full line and one extra word — real mesh boundary", () => {
                using (var s = Fixture()) {
                    s.Text.text = "لَمْ يَلِدْ";
                    float low = 1, high = 1000;
                    for (int i = 0; i < 18; i++) { float middle = (low + high) / 2; s.Text.rectTransform.sizeDelta = new Vector2(middle, 300); s.Flush(); if (s.Text.textInfo.lineCount <= 1 && Inspect(s.Text).Fits) high = middle; else low = middle; }
                    s.Text.rectTransform.sizeDelta = new Vector2(high + 0.2f, 300); s.Flush();
                    Require(s.Text.textInfo.lineCount == 1 && Inspect(s.Text).Fits, "Measured exact line did not fit.");
                    s.Text.text = "لَمْ يَلِدْ وَلَمْ"; s.Flush(); var m = Inspect(s.Text);
                    Require(m.Lines > 1 && m.WordsIntact && m.Fits, m.Details);
                }
            });
            Test("Exactly full page and one extra word — geometric capacity", () => {
                using (var s = Fixture()) {
                    s.Text.text = "لَمْ يَلِدْ";
                    float low = 1, high = 1000;
                    for (int i = 0; i < 18; i++) { float width = (low + high) / 2; s.Text.rectTransform.sizeDelta = new Vector2(width, 300); s.Flush(); if (s.Text.textInfo.lineCount <= 1 && Inspect(s.Text).Fits) high = width; else low = width; }
                    float lineWidth = high + 0.2f;
                    low = 1; high = 300;
                    for (int i = 0; i < 18; i++) { float height = (low + high) / 2; s.Text.rectTransform.sizeDelta = new Vector2(lineWidth, height); s.Flush(); if (Inspect(s.Text).Fits) high = height; else low = height; }
                    s.Text.rectTransform.sizeDelta = new Vector2(lineWidth, high + 0.2f); s.Flush(); Require(Inspect(s.Text).Fits, "Measured ink-fit page did not fit.");
                    s.Text.text = "لَمْ يَلِدْ وَلَمْ"; s.Flush();
                    Require(Inspect(s.Text).Fits, "Additional content exceeds the actual page; fixed word count does not enforce geometric capacity. " + Inspect(s.Text).Details);
                }
            });
            foreach (int font in Enumerable.Range(35, 16).Concat(new[] { 30 }))
            {
                int captured = font;
                Test("Supported/saved font size " + font + ": saved rectangle fit", () => {
                    using (var s = Fixture(true)) { s.Text.fontSize = captured; Short(s); var m = Inspect(s.Text); Require(m.Fits && m.WordsIntact, m.Details); }
                });
            }
            Test("Font change during display retains content and fits", () => {
                using (var s = Fixture()) { s.Inject(LongPacket(1, 0, 22)); string before = s.Text.OriginalText; s.Text.fontSize = 50; s.Flush();
                    Require(s.Text.OriginalText == before, "Font change changed published content."); var m = Inspect(s.Text); Require(m.Fits && m.WordsIntact, m.Details); }
            });
            foreach (Vector2 dimensions in new[] { new Vector2(1000, 200), new Vector2(800, 200), new Vector2(400, 100), new Vector2(200, 50), new Vector2(1000, 400) })
            {
                var captured = dimensions;
                Test("Display dimensions " + dimensions + ": mesh fit", () => {
                    using (var s = Fixture()) { s.Text.rectTransform.sizeDelta = captured; s.Inject(LongPacket(1, 0, 22)); var m = Inspect(s.Text); Require(m.Fits && m.WordsIntact, m.Details); }
                });
            }
            Test("Rapid incoming burst retains Quran; latest fixed page selected", () => {
                using (var s = Fixture()) { for (int i = 0; i < Words.Length; i++) s.Inject(LongPacket(i + 1, i, i + 1));
                    Require(s.Quran == LongAyah + "\u00a0﴿٢٥٥\u200c﴾", "Burst lost confirmed words."); }
            });
            Test("Burst: all intermediate pages are presented", () => {
                using (var s = Fixture()) { s.Inject(LongPacket(1, 0, Words.Length));
                    Require(s.Text.OriginalText.Contains(Words[0]), "Single accepted burst immediately selects the last page; earlier confirmed pages were not presented."); }
            });
            Test("Duplicate and delayed packets through actual receiver", () => {
                using (var s = Fixture()) { var first = WorshipperSimulation.QuranPacket(1, 0, 1, "لَمْ", 4); s.Inject(first); s.Inject(first);
                    s.Inject(WorshipperSimulation.QuranPacket(3, 2, 4, "وَلَمْ يُولَدْ", 4, true)); string before = s.Quran;
                    s.Inject(WorshipperSimulation.QuranPacket(2, 1, 2, "يَلِدْ", 4)); Require(s.Quran == before && !s.Quran.Contains("﴿"), "Delayed packet rolled back/falsely completed content."); }
            });
            Test("Recovery repairs confirmed words without canonical backfill", () => {
                using (var s = Fixture()) { s.Inject(WorshipperSimulation.QuranPacket(1, 0, 1, "لَمْ", 4));
                    s.Inject(WorshipperSimulation.QuranPacket(2, 2, 4, "وَلَمْ يُولَدْ", 4, true)); Require(s.Quran == "لَمْ\nوَلَمْ يُولَدْ", "Gap filled implicitly.");
                    s.Inject(WorshipperSimulation.QuranPacket(3, 1, 2, "يَلِدْ", 4)); Require(s.Quran == ShortAyah + "\u00a0﴿٣\u200c﴾", "Recovery lost words/final evidence."); }
            });
            Test("Recovery preserves current reading anchor", () => {
                using (var s = Fixture()) { s.Inject(LongPacket(1, 1, 23)); string anchor = Words[1]; Require(s.Text.OriginalText.StartsWith(anchor), "Unexpected initial anchor.");
                    s.Inject(LongPacket(2, 0, 1)); Require(s.Text.OriginalText.StartsWith(anchor), "Prefix recovery shifted the fixed page away from its previous first visible canonical word."); }
            });
            Test("Empty/malformed inputs retain current display", () => {
                using (var s = Fixture()) { Short(s); string before = s.Quran; foreach (string input in new[] { "", "{broken", "{}", "null" }) s.InjectRaw(input);
                    var p = WorshipperSimulation.QuranPacket(2, 0, 4, "", 4); s.Inject(p); Require(s.Quran == before, "Malformed input erased confirmed content."); }
            });
            Test("Basmala actual overlay appearance geometry and restoration", () => {
                using (var s = Fixture()) { Short(s); string before = s.Quran; s.Inject(WorshipperSimulation.Basmala(2));
                    Require(s.Overlay != null && s.Overlay.enabled && !s.Text.enabled && s.Overlay.OriginalText.StartsWith("بِسْمِ"), "Basmala overlay did not appear.");
                    var m = Inspect(s.Overlay); Require(m.Fits, m.Details);
                    Short(s, 3); Require(s.Text.enabled && !s.Overlay.enabled && s.Quran == before, "Basmala corrupted/restored Quran incorrectly."); }
            });
            Test("PRAYER_EVENT actual overlay preserves Quran and has valid mesh", () => {
                using (var s = Fixture()) { Short(s); string before = s.Quran; s.Inject(WorshipperSimulation.Phrase(2));
                    Require(s.Overlay != null && s.Overlay.enabled && s.Overlay.OriginalText == "الله أكبر" && s.Quran == before, "Prayer overlay/content mismatch.");
                    var m = Inspect(s.Overlay); Require(m.Fits, m.Details); }
            });
            Test("Ayah numbering: exact style, glyph fallback, contiguous line and containment", () => {
                using (var s = Fixture()) { Short(s);
                    Require(s.Text.OriginalText.EndsWith("\u00a0﴿٣\u200c﴾"), "Existing numbering style changed.");
                    var chars = s.Text.textInfo.characterInfo.Take(s.Text.textInfo.characterCount).ToArray();
                    var brackets = chars.Where(c => c.character == '\uFD3F' || c.character == '\uFD3E').ToArray(); var digits = chars.Where(c => c.character == '٣').ToArray();
                    Require(brackets.Length == 2 && digits.Length == 1, "Brackets/digit not present in rendered character info.");
                    Require(brackets.All(c => c.textElement.unicode == c.character) && digits[0].textElement.unicode == 0x0663, "Bracket/digit substituted by missing-character glyph.");
                    Require(brackets.All(c => c.fontAsset != s.Text.font), "Expected bracket fallback font was not used.");
                    Require(brackets.All(c => c.lineNumber == digits[0].lineNumber), "Brackets and number split across lines.");
                    var m = Inspect(s.Text); Require(m.Fits, m.Details); Capture(s, "controlled-ayah-numbering.png");
                }
            });
            Test("Historical ﴿١\u200c﴾ ﴿٢\u200c﴾ ﴿٣\u200c﴾: each marker/digit cluster renders on its ayah line", () => {
                using (var s = Fixture()) {
                    var packets = WorshipperSimulation.Historical();
                    for (int i = 1; i <= 4; i++) s.Inject(packets[i]);
                    var chars = s.Text.textInfo.characterInfo.Take(s.Text.textInfo.characterCount).ToArray();
                    var markers = chars.Where(c => c.character == '\uFD3F' || c.character == '\uFD3E').ToArray();
                    Require(markers.Length == 6, "Expected exactly three rendered bracket pairs.");
                    for (int i = 0; i < 3; i++) {
                        char digit = (char)('١' + i);
                        Require(s.Text.OriginalText.Contains("﴿" + digit + "\u200c﴾"), "Approved bracket format missing.");
                        var number = chars.Single(c => c.character == digit);
                        Require(number.textElement.unicode == digit && number.isVisible, "Digit missing/substituted.");
                        Require(markers.Count(m => m.lineNumber == number.lineNumber && m.textElement.unicode == m.character && m.isVisible) == 2, "Bracket pair/number split or substituted.");
                    }
                    var mesh = Inspect(s.Text); Require(mesh.Fits, mesh.Details); Capture(s, "controlled-historical-numbering.png");
                }
            });
            Test("REST status validation and simulation termination cleanup", () => {
                using (var s = Fixture()) { Short(s); string before = s.Quran;
                    Require(s.Receiver.EditorSimulateBroadcastStatus("[{}]") == WorshipperDisplayState.BroadcastStatus.Invalid && s.Quran == before, "Malformed REST changed state.");
                    s.Receiver.EditorSimulateBroadcastStatus("[]"); Require(s.Receiver.EditorSimulationState.Ended && s.Text.OriginalText == "", "REST end did not clear real renderer."); }
            });
            Test("Scoped end through receiver clears renderer without navigation", () => {
                using (var s = Fixture()) { Short(s); var scene = SceneManager.GetActiveScene(); s.Inject(WorshipperSimulation.Identity(2, "END_BROADCAST", ""));
                    Require(s.Receiver.EditorSimulationState.Ended && s.Quran == "" && s.Text.OriginalText == "" && SceneManager.GetActiveScene() == scene, "Scoped end cleanup/navigation mismatch."); }
            });
            Pending("Human visual review: Arabic words, ligatures, diacritics and reading order", "Inspect generated PNGs and Play Mode Game View. Mesh checks cannot certify typographic correctness.");
            Pending("Human visual review: marker/digit end placement and fallback style", "Preserve ﴿١\u200c﴾/﴿٢\u200c﴾/﴿٣\u200c﴾; inspect glyph appearance and RTL placement in screenshots/Game View.");
            Pending("Real-time phrase expiration leaves Quran hidden after overlapping phrases", "Run Tools/Lahdat Noor/Run Worshipper Play Mode Checks while playing in an empty unsaved scene.");
            Pending("XREAL viewport, clipping, optical readability and device integration", "Requires XREAL with its supported host. Desktop geometry is not device acceptance.");
            WriteReport("editmode-baseline");
        }

        private static void Capture(WorshipperSimulation s, string filename)
        {
            var go = new GameObject("Owned baseline snapshot camera");
            SceneManager.MoveGameObjectToScene(go, s.Root.scene);
            var camera = go.AddComponent<Camera>(); camera.scene = s.Root.scene;
            camera.transform.position = new Vector3(0, 0, -10); camera.orthographic = true; camera.orthographicSize = 200;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(0.07f, 0.07f, 0.07f);
            var rt = new RenderTexture(1200, 400, 24); camera.targetTexture = rt;
            var old = RenderTexture.active; Texture2D image = null;
            try { s.Flush(); camera.Render(); RenderTexture.active = rt; image = new Texture2D(1200, 400, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, 1200, 400), 0, 0); image.Apply(); File.WriteAllBytes(Path.Combine(output, filename), image.EncodeToPNG()); }
            finally { RenderTexture.active = old; camera.targetTexture = null; rt.Release(); Object.DestroyImmediate(rt); if (image != null) Object.DestroyImmediate(image); Object.DestroyImmediate(go); }
        }
        private static void WriteReport(string filename)
        {
            var report = new StringBuilder("# Worshipper actual-mesh baseline\n\n");
            report.AppendLine("Executed in Unity " + Application.unityVersion + ". " + Summary() + ".");
            report.AppendLine("Execution time: " + DateTime.UtcNow.ToString("O") + " (UTC).");
            report.AppendLine("\nPASS means the named automated assertion passed. It does not certify human visual correctness. Controlled geometry overrides affect temporary test objects only. Existing baseline failures are not fixed.\n");
            report.AppendLine("| Test | Status | Evidence |\n|---|---|---|");
            foreach (var r in results) report.AppendLine("| " + r.name.Replace("|", "/") + " | " + r.status + " | " + r.details.Replace("|", "/").Replace("\n", " ") + " |");
            File.WriteAllText(Path.Combine(output, filename + ".md"), report.ToString());
            File.WriteAllText(Path.Combine(output, filename + ".json"), JsonConvert.SerializeObject(results, Formatting.Indented));
        }

        [MenuItem("Tools/Lahdat Noor/Run Worshipper Play Mode Checks")]
        public static void RunPlayMode()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("Enter Play Mode in an empty unsaved scene first. Open the simulator once in Edit Mode before entering Play Mode."); return; }
            if (playCheck != null) { Debug.LogWarning("Play Mode checks are already running."); return; }
            results.Clear(); template = WorshipperPreviewTemplate.Read();
            output = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Tests/Results/WorshipperLayoutBaseline"); Directory.CreateDirectory(output);
            playCheck = Fixture(); playStage = 0; playDeadline = Time.unscaledTimeAsDouble + 0.2;
            EditorApplication.update += PollPlayMode;
        }
        private static WorshipperSimulation playCheck;
        private static int playStage;
        private static double playDeadline;
        private static void PollPlayMode()
        {
            if (!EditorApplication.isPlaying) { FinishPlayMode("Interrupted before completion"); return; }
            if (Time.unscaledTimeAsDouble < playDeadline) return;
            try
            {
                var s = playCheck;
                if (playStage == 0) { Short(s); s.Inject(WorshipperSimulation.Phrase(2)); Require(s.Overlay.enabled && !s.Text.enabled, "Phrase not visible."); playDeadline = Time.unscaledTimeAsDouble + 2; }
                else if (playStage == 1) { s.Inject(WorshipperSimulation.Phrase(3)); playDeadline = Time.unscaledTimeAsDouble + 1.8; }
                else if (playStage == 2) { Require(s.Overlay.enabled && !s.Text.enabled, "Old expiry hid newer phrase."); playDeadline = Time.unscaledTimeAsDouble + 2; }
                else if (playStage == 3) {
                    Require(!s.Overlay.enabled && !s.Text.enabled && s.Quran == ShortAyah + "\u00a0﴿٣\u200c﴾", "Real-time expiry did not leave Quran hidden.");
                    results.Add(new Result { name = "Repeated PRAYER_EVENT: old timer cannot clear newer phrase; expiry leaves Quran hidden", status = "PASS", details = "Executed in Play Mode using real Time.unscaledTimeAsDouble and actual overlay components." });
                    s.Inject(WorshipperSimulation.Basmala(4)); Require(s.Overlay.enabled && !s.Text.enabled, "Basmala not visible.");
                    Short(s, 5); Require(s.Text.enabled && !s.Overlay.enabled, "Quran did not dismiss Basmala.");
                    results.Add(new Result { name = "Play Mode Basmala appearance/restoration", status = "PASS", details = "Real receiver/renderer visibility assertions." });
                    FinishPlayMode(null); return;
                }
                playStage++;
            }
            catch (Exception e) { FinishPlayMode(e.Message); }
        }
        private static void FinishPlayMode(string error)
        {
            EditorApplication.update -= PollPlayMode;
            if (error != null) results.Add(new Result { name = "Play Mode checks", status = "FAIL", details = error });
            playCheck?.Dispose(); playCheck = null;
            WriteReport("playmode-baseline"); Debug.Log("Worshipper Play Mode checks: " + Summary());
            WorshipperPlayModeBatch.Complete();
        }
    }
}
#endif
