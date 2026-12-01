#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace LahdatNoor.EditorTesting
{
    // Local measurement only: existing receiver, formatter, RTL shaping and mesh.
    // No production scene is activated or saved. No transport is started.
    public static class Worshipper22WordMeasurements
    {
        private sealed class Passage
        {
            public int Surah, Ayah, Start, End;
            public string[] Words;
        }
        private sealed class Case
        {
            public string Name, Source;
            public List<Passage> Passages;
        }
        private sealed class Page
        {
            public string Case, Status, LogicalText, ShapedText, Font, Details;
            public int FontSize, PageIndex, ReceivedWords, VisibleWords, Lines, VisibleGlyphs;
            public float InkWidth, InkHeight, MinX, MaxX, MinY, MaxY;
            public bool Fits, WordsIntact, MarkersAttached, MarkerGlyphsPresent, MarkersFit, DiacriticsFit, Wrapping;
            public bool TextMatches, RectangleMatches, Overflow;
            public string[] OutsideGlyphs;
        }
        private static readonly List<Page> pages = new List<Page>();
        private static readonly List<string> errors = new List<string>();
        private static readonly List<string> warnings = new List<string>();
        private static bool running;
        private static string root;
        private static string config;
        private static readonly int[] sizes = new[] { 30 }.Concat(Enumerable.Range(35, 16)).ToArray();

        [MenuItem("Tools/Lahdat Noor/Measure 22-Word Quran Layout (Edit Mode)")]
        public static void RunMenu()
        {
            if (running || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Run 22-word measurements once at a time, outside Play Mode.");
                return;
            }
            running = true;
            pages.Clear(); errors.Clear(); warnings.Clear(); config = "";
            root = Directory.GetParent(Application.dataPath).FullName;
            string output = Path.Combine(root, "Tests/Results/Worshipper22WordLayout",
                DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ", CultureInfo.InvariantCulture));
            Application.logMessageReceived += CaptureLog;
            try
            {
                var template = WorshipperPreviewTemplate.Read();
                config = JsonUtility.ToJson(template, true);
                var cases = Cases();
                foreach (var item in cases)
                    foreach (int size in sizes)
                    {
                        try { Measure(item, size, template); }
                        catch (Exception e)
                        {
                            pages.Add(new Page { Case = item.Name, FontSize = size, Status = "ERROR", Details = e.ToString() });
                        }
                    }
                Write(output, cases);
            }
            catch (Exception e)
            {
                errors.Add(e.ToString());
                Write(output, new List<Case>());
            }
            finally
            {
                Application.logMessageReceived -= CaptureLog;
                running = false;
            }
            int failed = pages.Count(p => p.Status != "PASS");
            string summary = "22-word Quran measurements: " + pages.Count(p => p.Status == "PASS") +
                " page checks PASS, " + failed + " FAIL/ERROR; " + errors.Count +
                " captured Unity errors/exceptions. Game View and XREAL: NOT TESTED. Report: " + output;
            if (failed != 0 || errors.Count != 0) Debug.LogWarning(summary);
            else Debug.Log(summary);
        }

        private static void CaptureLog(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                errors.Add(message + "\n" + stack);
            else if (type == LogType.Warning) warnings.Add(message + "\n" + stack);
        }

        private static Passage Slice(string text, int surah, int ayah, int start, int length)
        {
            var words = text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            return new Passage { Surah = surah, Ayah = ayah, Words = words, Start = start, End = start + length };
        }
        private static List<Case> Cases()
        {
            string longText = WorshipperLayoutBaseline.LongAyah;
            string[] words = longText.Split(' ');
            if (words.Length <= 44) throw new InvalidOperationException("Existing long-ayah fixture is too short for >44-word coverage.");
            var windows = Enumerable.Range(0, words.Length - 21).ToArray();
            int longest = windows.OrderByDescending(i => string.Join(" ", words.Skip(i).Take(22)).Count(char.IsLetter)).First();
            int dense = windows.OrderByDescending(i => string.Join(" ", words.Skip(i).Take(22)).Count(IsMark)).First();
            Func<string, int, int, Case> window = (name, start, count) => new Case {
                Name = name, Source = "Existing WorshipperLayoutBaseline.LongAyah, Quran 2:255, canonical words [" + start + "," + (start + count) + ")",
                Passages = new List<Passage> { Slice(longText, 2, 255, start, count) }
            };
            var fatiha = (JArray)JObject.Parse(File.ReadAllText(Path.Combine(root, "Tests/Fixtures/SyntheticFatiha.json")))["ayahs"];
            var fatihaPassages = fatiha.Cast<JObject>().Select(v => {
                string text = (string)v["text"];
                return Slice(text, 1, (int)v["ayah"], 0, text.Split(' ').Length);
            }).ToList();
            var historical = WorshipperSimulation.Historical().Where(p => (string)p["displayType"] == "QURAN").ToList();
            var ikhlas = historical.GroupBy(p => (int)p["ayah"]).Select(group => {
                // Existing non-overlapping handoff fragments, in their original order.
                string text = string.Join(" ", group.Select(p => (string)p["text"]));
                return Slice(text, 112, group.Key, 0, text.Split(' ').Length);
            }).ToList();
            return new List<Case> {
                window("Normal page / boundary exactly 22 words", 0, 22),
                window("Longest-letter contiguous 22-word window", longest, 22),
                window("Densest-diacritic contiguous 22-word window", dense, 22),
                new Case { Name = "Multiple ayahs crossing pages", Source = "Existing SyntheticFatiha ayahs 2-7, then historical Al-Ikhlas 1-4", Passages = fatihaPassages.Concat(ikhlas).ToList() },
                new Case { Name = "Ayah completion markers", Source = "Historical Al-Ikhlas 1-4, unchanged words", Passages = ikhlas },
                new Case { Name = "Production inter-ayah separators", Source = "Existing SyntheticFatiha ayahs 2-7; inter-ayah spaces supplied by the production formatter experiment", Passages = fatihaPassages },
                new Case { Name = "Difficult multi-ayah and long-ayah sequence", Source = "Existing Fatiha 2-7, Al-Ikhlas 1-4, then full 2:255; all original words in recitation order", Passages = fatihaPassages.Concat(ikhlas).Concat(new[] { Slice(longText, 2, 255, 0, words.Length) }).ToList() },
                window("Boundary 21 words", 0, 21),
                window("Boundary 23 words", 0, 23),
                window("Boundary 45 words", 0, 45),
                window("Complete long ayah >44 words", 0, words.Length)
            };
        }

        private static string Number(int value)
        {
            return new string(value.ToString(CultureInfo.InvariantCulture).Select(c => (char)('\u0660' + c - '0')).ToArray());
        }
        private static bool IsMark(char c)
        {
            var category = char.GetUnicodeCategory(c);
            return (c >= '\uFE70' && c <= '\uFE7F') || category == UnicodeCategory.NonSpacingMark || category == UnicodeCategory.SpacingCombiningMark || category == UnicodeCategory.EnclosingMark;
        }
        private static bool IsMarker(char c) { return c == '\uFD3F' || c == '\uFD3E' || (c >= '\u0660' && c <= '\u0669'); }
        private static bool Inside(Vector3 v, Rect rect, Vector4 margin)
        {
            return v.x >= rect.xMin + margin.x - 0.1f && v.x <= rect.xMax - margin.z + 0.1f &&
                v.y >= rect.yMin + margin.w - 0.1f && v.y <= rect.yMax - margin.y + 0.1f;
        }

        private static void Measure(Case item, int size, WorshipperPreviewTemplate template)
        {
            using (var sim = new WorshipperSimulation(template))
            {
                // Only the temporary text object changes size; saved fonts/settings do not.
                sim.Text.fontSize = size;
                long sequence = 0;
                int received = 0, total = item.Passages.Sum(p => p.End - p.Start);
                string expected = "";
                bool matches = true;
                foreach (var passage in item.Passages)
                {
                    if (expected.Length > 0) expected += " ";
                    for (int index = passage.Start; index < passage.End; index++)
                    {
                        bool complete = passage.Start == 0 && index == passage.Words.Length - 1;
                        var packet = WorshipperSimulation.QuranPacket(++sequence, index, index + 1,
                            passage.Words[index], passage.Words.Length, complete);
                        packet["surah"] = passage.Surah; packet["ayah"] = passage.Ayah;
                        sim.Inject(packet);
                        expected += (index == passage.Start ? "" : " ") + passage.Words[index];
                        if (complete) expected += "\u00a0﴿" + Number(passage.Ayah) + "\u200c﴾";
                        received++;
                        string[] tokens = expected.Replace("\n", " \n").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                        int first = ((tokens.Length - 1) / 22) * 22;
                        string expectedPage = string.Join(" ", tokens.Skip(first).Take(22)).TrimStart('\r', '\n');
                        // Validate every update, including page transitions, independently of geometry.
                        matches &= sim.Quran == expected && sim.Text.OriginalText == expectedPage;
                        if (received % 22 == 0 || received == total)
                        {
                            var result = Inspect(sim, item.Name, size, received, first / 22, matches);
                            pages.Add(result);
                        }
                    }
                }
            }
        }

        private static Page Inspect(WorshipperSimulation sim, string name, int size, int received, int pageIndex, bool matches)
        {
            var mesh = WorshipperLayoutBaseline.Inspect(sim.Text);
            var text = sim.Text;
            var rect = text.rectTransform.rect;
            var margin = text.margin;
            var outside = new List<string>();
            float minX = float.PositiveInfinity, minY = float.PositiveInfinity, maxX = float.NegativeInfinity, maxY = float.NegativeInfinity;
            bool marksFit = true, diacriticsFit = true;
            var chars = text.textInfo.characterInfo.Take(text.textInfo.characterCount).ToArray();
            foreach (var c in chars.Where(c => c.isVisible))
            {
                var vertices = new[] { c.vertex_BL.position, c.vertex_TL.position, c.vertex_TR.position, c.vertex_BR.position };
                foreach (var v in vertices)
                {
                    minX = Mathf.Min(minX, v.x); maxX = Mathf.Max(maxX, v.x);
                    minY = Mathf.Min(minY, v.y); maxY = Mathf.Max(maxY, v.y);
                }
                if (vertices.Any(v => !Inside(v, rect, margin)))
                {
                    outside.Add("U+" + ((int)c.character).ToString("X4") + " line=" + c.lineNumber + " font=" + (c.fontAsset == null ? "null" : c.fontAsset.name));
                    if (IsMarker(c.character)) marksFit = false;
                    if (IsMark(c.character)) diacriticsFit = false;
                }
            }
            bool attached = true;
            // Check the shaped word+NBSP+marker cluster, regardless of RTL order.
            foreach (Match cluster in Regex.Matches(text.text ?? "", @"[^\s]+\u00a0[^\s]+"))
                if (cluster.Value.Any(IsMarker))
                    attached &= chars.Where(c => c.isVisible && c.index >= cluster.Index && c.index < cluster.Index + cluster.Length)
                        .Select(c => c.lineNumber).Distinct().Count() <= 1;
            var logical = text.OriginalText ?? "";
            bool markerGlyphsPresent = logical.Count(IsMarker) == chars.Count(c => c.isVisible && IsMarker(c.character));
            int wordCount = Regex.Replace(logical, @"\u00a0﴿[٠-٩]+\u200c﴾", "")
                .Split((char[])null, StringSplitOptions.RemoveEmptyEntries).Length;
            bool rectangleMatches = Mathf.Abs(rect.width - 1000) < 0.01f && Mathf.Abs(rect.height - 200) < 0.01f && margin == Vector4.zero;
            bool ok = matches && rectangleMatches && mesh.Fits && mesh.WordsIntact && attached && markerGlyphsPresent && marksFit && diacriticsFit;
            return new Page {
                Case = name, FontSize = size, PageIndex = pageIndex, ReceivedWords = received, VisibleWords = wordCount,
                LogicalText = logical, ShapedText = text.text, Font = text.font.name,
                Lines = mesh.Lines, VisibleGlyphs = mesh.VisibleGlyphs, Fits = mesh.Fits, WordsIntact = mesh.WordsIntact,
                MarkersAttached = attached, MarkerGlyphsPresent = markerGlyphsPresent, MarkersFit = marksFit, DiacriticsFit = diacriticsFit, Wrapping = mesh.Lines > logical.Count(c => c == '\n') + 1,
                MinX = mesh.HasGlyphs ? minX : 0, MaxX = mesh.HasGlyphs ? maxX : 0, MinY = mesh.HasGlyphs ? minY : 0, MaxY = mesh.HasGlyphs ? maxY : 0,
                InkWidth = mesh.HasGlyphs ? maxX - minX : 0, InkHeight = mesh.HasGlyphs ? maxY - minY : 0,
                TextMatches = matches, RectangleMatches = rectangleMatches, Overflow = !mesh.Fits,
                OutsideGlyphs = outside.ToArray(), Details = mesh.Details, Status = ok ? "PASS" : "FAIL"
            };
        }

        private static void Write(string output, List<Case> cases)
        {
            Directory.CreateDirectory(output);
            File.WriteAllText(Path.Combine(output, "measurements.json"), JsonConvert.SerializeObject(new {
                ExecutedUtc = DateTime.UtcNow.ToString("O"), UnityVersion = Application.unityVersion,
                EvidenceA = "Temporary saved-rectangle mesh measurements through actual receiver/formatter/RTL/TMP",
                EvidenceB = "Game View/production Canvas NOT TESTED", EvidenceC = "XREAL NOT TESTED",
                SavedTemplate = config, Cases = cases.Select(c => new { c.Name, c.Source, InputWords = c.Passages.Sum(p => p.End - p.Start) }),
                Pages = pages, UnityErrors = errors, UnityWarnings = warnings
            }, Formatting.Indented));
            var report = new StringBuilder("# Existing 22-word Quran layout measurements\n\n");
            report.AppendLine("Executed UTC: " + DateTime.UtcNow.ToString("O") + "; Unity " + Application.unityVersion + ".");
            report.AppendLine("\nA: actual shaped glyph vertices in temporary saved 1000x200 geometry. B: production Canvas/Game View NOT TESTED. C: XREAL NOT TESTED.");
            report.AppendLine("Saved parent panel is copied, but text bounds do not establish parent clipping or optical visibility. No production settings or pagination changed. Geometry tolerance: 0.1 local units.\n");
            report.AppendLine("Captured Unity errors/exceptions: " + errors.Count + ". Warnings: " + warnings.Count + ". See JSON for complete logs, text, source selection and per-glyph overflow evidence.");
            report.AppendLine("\nA case/font PASS requires every sampled full/last page to pass. Every accepted update is checked for retained text and expected latest-page selection; full pages are measured before advancing. Earlier pages are not claimed to be replayed after a burst.\n");
            report.Append("| Case | Input words |"); foreach (int size in sizes) report.Append(" " + size + " |");
            report.AppendLine(); report.Append("|---|---|"); foreach (int size in sizes) report.Append("---|"); report.AppendLine();
            foreach (var item in cases)
            {
                report.Append("| " + item.Name + " | " + item.Passages.Sum(p => p.End - p.Start) + " |");
                foreach (int size in sizes)
                {
                    var selected = pages.Where(p => p.Case == item.Name && p.FontSize == size).ToArray();
                    report.Append(" " + (selected.Length == 0 ? "NOT TESTED" : selected.All(p => p.Status == "PASS") ? "PASS" : "FAIL") + " |");
                }
                report.AppendLine();
            }
            report.AppendLine("\n| Case | Size | Page (0-based) | Received words | Visible words | Lines | Ink width | Ink height | Fits | Words intact | Markers attached/fit | Diacritics fit | Wrap beyond explicit breaks | Text matches | Status |\n|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|");
            foreach (var p in pages)
                report.AppendLine(string.Format(CultureInfo.InvariantCulture, "| {0} | {1} | {2} | {3} | {4} | {5} | {6:F2} | {7:F2} | {8} | {9} | {10}/{11} | {12} | {13} | {14} | {15} |",
                    p.Case, p.FontSize, p.PageIndex, p.ReceivedWords, p.VisibleWords, p.Lines, p.InkWidth, p.InkHeight, p.Fits, p.WordsIntact,
                    p.MarkersAttached, p.MarkersFit, p.DiacriticsFit, p.Wrapping, p.TextMatches, p.Status));
            report.AppendLine("\nExact failure examples and vertex bounds:\n");
            foreach (var p in pages.Where(p => p.Status != "PASS"))
                report.AppendLine("- " + p.Case + ", size " + p.FontSize + ", page " + p.PageIndex + ": " + p.Details + "; text: `" + (p.LogicalText ?? "").Replace("\n", " / ") + "`");
            File.WriteAllText(Path.Combine(output, "report.md"), report.ToString());
        }
    }
}
#endif
