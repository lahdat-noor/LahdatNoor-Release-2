#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Newtonsoft.Json.Linq;
using RTLTMPro;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace LahdatNoor.EditorTesting
{
    // This file is in an Editor folder AND compiler-guarded. No fixture, window,
    // simulator, or control is part of a player, including development players.
    [Serializable]
    public sealed class WorshipperPreviewTemplate
    {
        public const string ScenePath = "Assets/Authentication/Scenes/WorshipperARScene.unity";
        private const string CacheKey = "LahdatNoor.WorshipperPreviewTemplate";
        public string fontGuid, materialId;
        public Vector2 textSize, panelSize;
        public Vector4 margin;
        public Color color;
        public float fontSize, characterSpacing, wordSpacing, lineSpacing, paragraphSpacing;
        public int maxWords, alignment, wrapping, overflow, style;
        public bool preserveNumbers, farsi, fixTags, forceFix, richText;

        public static WorshipperPreviewTemplate Read()
        {
            if (EditorApplication.isPlaying)
            {
                string cached = SessionState.GetString(CacheKey, "");
                if (string.IsNullOrEmpty(cached)) throw new InvalidOperationException("Open the simulator in Edit Mode first to capture the saved layout.");
                return JsonUtility.FromJson<WorshipperPreviewTemplate>(cached);
            }
            var scene = EditorSceneManager.OpenPreviewScene(ScenePath);
            try
            {
                var display = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<ArabicDisplay>(true))
                    .Single(d => d.gameObject.name == "FloatingArabicText");
                var text = display.arabicText;
                var t = new WorshipperPreviewTemplate {
                    fontGuid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(text.font)),
                    materialId = GlobalObjectId.GetGlobalObjectIdSlow(text.fontSharedMaterial).ToString(),
                    textSize = text.rectTransform.rect.size,
                    panelSize = ((RectTransform)text.transform.parent).rect.size,
                    margin = text.margin, color = text.color, fontSize = text.fontSize, maxWords = display.maxWords,
                    characterSpacing = text.characterSpacing, wordSpacing = text.wordSpacing,
                    lineSpacing = text.lineSpacing, paragraphSpacing = text.paragraphSpacing,
                    alignment = (int)text.alignment, wrapping = (int)text.textWrappingMode,
                    overflow = (int)text.overflowMode, style = (int)text.fontStyle,
                    preserveNumbers = text.PreserveNumbers, farsi = text.Farsi,
                    fixTags = text.FixTags, forceFix = text.ForceFix, richText = text.richText
                };
                SessionState.SetString(CacheKey, JsonUtility.ToJson(t));
                return t;
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }

    public sealed class WorshipperSimulation : IDisposable
    {
        public const string Channel = "mosque-editor-rc1";
        public const string Session = "editor-only-rc1-session";
        public const string Broadcast = "editor-only-rc1-broadcast";
        public const string ActiveStatus = "[{\"id\":\"" + Broadcast + "\"}]";
        public readonly GameObject Root;
        public readonly RTLTextMeshPro Text;
        public readonly ArabicDisplay Display;
        public readonly WorshipperRealtimeReceiver Receiver;
        public readonly WorshipperPreviewTemplate Template;
        private readonly List<Object> clones = new List<Object>();
        private readonly Dictionary<TMP_FontAsset, TMP_FontAsset> fonts = new Dictionary<TMP_FontAsset, TMP_FontAsset>();
        private Scene previewScene;

        public WorshipperSimulation(WorshipperPreviewTemplate template, string channel = Channel, string activeStatus = ActiveStatus)
        {
            Template = template;
            Root = new GameObject("EDITOR ONLY — RC1 Worshipper Simulation", typeof(RectTransform), typeof(Canvas));
            Root.hideFlags = HideFlags.DontSave;
            Root.SetActive(false);
            if (!Application.isPlaying)
            {
                previewScene = EditorSceneManager.NewPreviewScene();
                SceneManager.MoveGameObjectToScene(Root, previewScene);
            }
            var canvas = Root.GetComponent<Canvas>();
            canvas.renderMode = Application.isPlaying ? RenderMode.ScreenSpaceOverlay : RenderMode.WorldSpace;
            canvas.sortingOrder = 32000;
            var panel = new GameObject("Saved panel geometry", typeof(RectTransform));
            panel.transform.SetParent(Root.transform, false);
            ((RectTransform)panel.transform).sizeDelta = template.panelSize;
            var textObject = new GameObject("FloatingArabicText simulation", typeof(RectTransform), typeof(CanvasRenderer));
            textObject.transform.SetParent(panel.transform, false);
            Text = textObject.AddComponent<RTLTextMeshPro>();
            Text.rectTransform.sizeDelta = template.textSize;
            Text.font = CloneFont(AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(template.fontGuid)));
            Text.fontSharedMaterial = Text.font.material;
            GlobalObjectId materialId;
            if (GlobalObjectId.TryParse(template.materialId, out materialId))
            {
                var material = GlobalObjectId.GlobalObjectIdentifierToObjectSlow(materialId) as Material;
                if (material != null)
                {
                    var copy = Object.Instantiate(material); copy.hideFlags = HideFlags.DontSave;
                    copy.mainTexture = Text.font.atlasTexture; clones.Add(copy); Text.fontSharedMaterial = copy;
                }
            }
            Text.fontSize = template.fontSize;
            Text.enableAutoSizing = false;
            Text.color = template.color; Text.margin = template.margin;
            Text.alignment = (TextAlignmentOptions)template.alignment;
            Text.textWrappingMode = (TextWrappingModes)template.wrapping;
            Text.overflowMode = (TextOverflowModes)template.overflow;
            Text.fontStyle = (FontStyles)template.style;
            Text.characterSpacing = template.characterSpacing; Text.wordSpacing = template.wordSpacing;
            Text.lineSpacing = template.lineSpacing; Text.paragraphSpacing = template.paragraphSpacing;
            Text.PreserveNumbers = template.preserveNumbers; Text.Farsi = template.farsi;
            Text.FixTags = template.fixTags; Text.ForceFix = template.forceFix; Text.richText = template.richText;
            Display = textObject.AddComponent<ArabicDisplay>();
            Display.arabicText = Text; Display.maxWords = template.maxWords;
            Receiver = Root.AddComponent<WorshipperRealtimeReceiver>();
            Receiver.arabicDisplay = Display;
            Receiver.EditorConfigureSimulation(channel, activeStatus);
            Root.SetActive(true);
            Text.text = "";
        }

        private TMP_FontAsset CloneFont(TMP_FontAsset source)
        {
            if (source == null) throw new InvalidOperationException("Saved Quran font asset is missing.");
            TMP_FontAsset copy;
            if (fonts.TryGetValue(source, out copy)) return copy;
            copy = Object.Instantiate(source); copy.hideFlags = HideFlags.DontSave;
            fonts.Add(source, copy); clones.Add(copy);
            // Dynamic glyph lookup must never dirty the saved atlas/material.
            copy.atlasTextures = source.atlasTextures.Select(texture => {
                // Static atlases are read-only. Sharing their pixels preserves
                // the exact saved SDF without cloning a non-readable texture.
                if (source.atlasPopulationMode == AtlasPopulationMode.Static) return texture;
                var atlas = new Texture2D(texture.width, texture.height, texture.format, texture.mipmapCount > 1);
                atlas.hideFlags = HideFlags.DontSave; atlas.name = texture.name + " (simulation copy)";
                Graphics.CopyTexture(texture, atlas); clones.Add(atlas); return atlas;
            }).ToArray();
            var material = Object.Instantiate(source.material); material.hideFlags = HideFlags.DontSave;
            material.mainTexture = copy.atlasTexture; clones.Add(material); copy.material = material;
            copy.fallbackFontAssetTable = source.fallbackFontAssetTable.Where(f => f != null).Select(CloneFont).ToList();
            return copy;
        }

        public string Quran => Receiver.EditorSimulationState.QuranText;
        public RTLTextMeshPro Overlay => Root.GetComponentsInChildren<RTLTextMeshPro>(true).FirstOrDefault(t => t != Text);
        public void Inject(JObject packet) { Receiver.ProcessIncomingData(Envelope(packet)); Flush(); }
        public void InjectRaw(string envelope) { Receiver.ProcessIncomingData(envelope); Flush(); }
        public void Flush() { Canvas.ForceUpdateCanvases(); Text.UpdateText(); Text.ForceMeshUpdate(true, true); if (Overlay != null) { Overlay.UpdateText(); Overlay.ForceMeshUpdate(true, true); } }
        public static string Envelope(JObject packet)
        {
            return new JObject { ["topic"] = "realtime:" + Channel, ["event"] = "broadcast",
                ["payload"] = new JObject { ["event"] = "prayer_packet", ["payload"] = packet.DeepClone() } }.ToString();
        }
        public static JObject Identity(long sequence, string action, string text)
        {
            return new JObject { ["action"] = action, ["text"] = text, ["currentState"] = "",
                ["sessionId"] = Session, ["broadcastSessionId"] = Broadcast,
                ["sequenceNumber"] = sequence * 2, ["fragmentIndex"] = 0,
                ["messageId"] = Session + ":" + sequence * 2 + ":0", ["displaySequence"] = sequence };
        }
        public static JObject QuranPacket(long sequence, int start, int end, string text, int count, bool complete = false, int occurrence = 0)
        {
            var p = Identity(sequence, "SHOW_QURAN", text);
            p["displayType"] = "QURAN"; p["contractVersion"] = 1; p["surah"] = 112; p["ayah"] = 3;
            p["wordStart"] = start; p["wordEnd"] = end; p["canonicalWordCount"] = count;
            p["ayahComplete"] = complete; p["recitationOccurrenceId"] = occurrence;
            return p;
        }
        public static JObject Basmala(long sequence)
        {
            var p = Identity(sequence, "SHOW_QURAN", "بِسْمِ اللَّهِ الرَّحْمَٰنِ الرَّحِيمِ");
            p["displayType"] = "STANDALONE"; p["standaloneType"] = "BASMALA"; p["contractVersion"] = 1; return p;
        }
        public static JObject Phrase(long sequence)
        {
            var p = Identity(sequence, "SHOW_INFO", "الله أكبر");
            p["contractVersion"] = 2; p["displayType"] = "PRAYER_EVENT"; p["eventType"] = "MOVEMENT";
            p["currentState"] = "BOWING"; p["presentationLayer"] = "TEMPORARY_PHRASE";
            p["durationMs"] = 3500; p["clearPolicy"] = "LOCAL_MESSAGE_TOKEN"; return p;
        }
        public static List<JObject> Historical()
        {
            string path = Path.Combine(Directory.GetParent(Application.dataPath).FullName,
                "Docs/DisplayContract/Marah_Display_Contract_v1_Handoff_20261027_Updated.zip");
            using (var zip = ZipFile.OpenRead(path))
            using (var reader = new StreamReader(zip.GetEntry("LIVE_INCOMING_PRAYER_PACKETS.json").Open()))
            {
                var packets = (JArray)JObject.Parse(reader.ReadToEnd())["packets"];
                return packets.Select(e => {
                    var p = (JObject)e["payload"]["payload"].DeepClone();
                    // Historical envelopes keep payload semantics; only identities
                    // are remapped to the explicitly isolated local stream.
                    if ((string)p["action"] != "END_BROADCAST") { p["sessionId"] = Session; p["broadcastSessionId"] = Broadcast; }
                    else { p = Identity(9, "END_BROADCAST", "انتهى البث"); }
                    return p;
                }).ToList();
            }
        }

        public void Dispose()
        {
            if (Root != null)
            {
                // Production overlay cleanup uses Destroy for Play Mode. Remove
                // owned overlay objects first for Edit Mode teardown only.
                foreach (var text in Root.GetComponentsInChildren<RTLTextMeshPro>(true).Where(t => t != Text).ToArray())
                    Object.DestroyImmediate(text.gameObject);
                Object.DestroyImmediate(Root);
            }
            // TMP_FontAsset.OnDestroy destroys its atlasTextures and material.
            // Static preview fonts borrow saved atlases for rendering, but never
            // own them. Detach dependencies before invoking TMP's destructor.
            // Track additional atlases that a dynamic clone may have generated.
            foreach (var font in fonts.Values)
            {
                if (font == null || EditorUtility.IsPersistent(font)) continue;
                foreach (var atlas in font.atlasTextures ?? Array.Empty<Texture2D>())
                    if (atlas != null && !EditorUtility.IsPersistent(atlas) && !clones.Contains(atlas)) clones.Add(atlas);
                font.atlasTextures = Array.Empty<Texture2D>();
                font.material = null;
            }
            foreach (var clone in clones.AsEnumerable().Reverse())
                if (clone != null && !EditorUtility.IsPersistent(clone)) Object.DestroyImmediate(clone);
            clones.Clear();
            fonts.Clear();
            if (previewScene.IsValid()) EditorSceneManager.ClosePreviewScene(previewScene);
        }
    }

    public sealed class WorshipperSimulationWindow : EditorWindow
    {
        private WorshipperSimulation simulation;
        private List<JObject> packets;
        private int index, scenario;
        private bool timed;
        private double nextAt;
        private float interval = 0.8f, size = 40;
        private Vector2 dimensions = new Vector2(1000, 200), scroll;
        private string message = "";
        private static readonly string[] Scenarios = { "Historical Quran + Basmala + scoped end", "Duplicates, delay, recovery + phrases", "Progressive long ayah (Quran 2:255)" };

        [MenuItem("Tools/Lahdat Noor/Worshipper RC1 Simulator")]
        public static void Open() { GetWindow<WorshipperSimulationWindow>("RC1 Simulator"); }
        private void OnEnable()
        {
            if (!EditorApplication.isPlaying) WorshipperPreviewTemplate.Read();
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += PlayModeChanged;
        }
        private void OnDisable() { Stop(); EditorApplication.update -= Tick; EditorApplication.playModeStateChanged -= PlayModeChanged; }
        private void PlayModeChanged(PlayModeStateChange state) { Stop(); }
        private void Stop() { timed = false; simulation?.Dispose(); simulation = null; }
        private void StartPreview()
        {
            Stop(); simulation = new WorshipperSimulation(WorshipperPreviewTemplate.Read());
            size = simulation.Text.fontSize; dimensions = simulation.Text.rectTransform.sizeDelta;
            packets = BuildScenario(scenario); index = 0; message = "Local-only simulation. No network connection.";
        }
        private static List<JObject> BuildScenario(int which)
        {
            if (which == 0) return WorshipperSimulation.Historical();
            if (which == 2)
            {
                string[] words = WorshipperLayoutBaseline.LongAyah.Split(' ');
                return words.Select((w, i) => { var p = WorshipperSimulation.QuranPacket(i + 1, i, i + 1, w, words.Length, i == words.Length - 1); p["surah"] = 2; p["ayah"] = 255; return p; }).ToList();
            }
            var first = WorshipperSimulation.QuranPacket(1, 0, 1, "لَمْ", 4);
            var delayed = WorshipperSimulation.QuranPacket(2, 1, 2, "يَلِدْ", 4);
            var tail = WorshipperSimulation.QuranPacket(3, 2, 4, "وَلَمْ يُولَدْ", 4, true);
            return new List<JObject> { first, (JObject)first.DeepClone(), tail, delayed,
                WorshipperSimulation.QuranPacket(4, 1, 2, "يَلِدْ", 4), WorshipperSimulation.Basmala(5),
                WorshipperSimulation.QuranPacket(6, 0, 4, "لَمْ يَلِدْ وَلَمْ يُولَدْ", 4, true),
                WorshipperSimulation.Phrase(7), WorshipperSimulation.Phrase(8),
                WorshipperSimulation.Identity(6, "CLEAR_SCREEN", ""), WorshipperSimulation.Identity(9, "GROUP_COMPLETE", ""),
                WorshipperSimulation.Identity(10, "END_BROADCAST", "") };
        }
        private void Step()
        {
            if (simulation == null || index >= packets.Count) { timed = false; return; }
            var p = packets[index++]; simulation.Inject(p);
            message = "Step " + index + ": " + (string)p["action"] + ", ordinal " + p["displaySequence"];
            Repaint();
        }
        private void Tick() { if (timed && EditorApplication.timeSinceStartup >= nextAt) { Step(); nextAt = EditorApplication.timeSinceStartup + interval; } }
        private void OnGUI()
        {
            EditorGUILayout.HelpBox("EDITOR ONLY. Use an empty unsaved scene for Play Mode so unrelated app components do not run. No saved scene is modified. Edit Mode supports mesh inspection; Game View and real timers require Play Mode.", MessageType.Info);
            scenario = EditorGUILayout.Popup("Scenario", scenario, Scenarios);
            if (GUILayout.Button("Create / Reset isolated preview")) StartPreview();
            using (new EditorGUI.DisabledScope(simulation == null))
            {
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Step")) Step();
                if (GUILayout.Button(timed ? "Pause" : "Timed playback")) { timed = !timed; nextAt = EditorApplication.timeSinceStartup; }
                if (GUILayout.Button("Burst remaining")) while (index < packets.Count) Step();
                EditorGUILayout.EndHorizontal();
                interval = EditorGUILayout.Slider("Event interval (s)", interval, 0.05f, 4);
                size = EditorGUILayout.Slider("Temporary font size", size, 35, 50);
                dimensions = EditorGUILayout.Vector2Field("Temporary text dimensions", dimensions);
                if (GUILayout.Button("Apply preview dimensions / size")) { simulation.Text.fontSize = size; simulation.Text.rectTransform.sizeDelta = dimensions; simulation.Flush(); }
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("REST: active")) simulation.Receiver.EditorSimulateBroadcastStatus(WorshipperSimulation.ActiveStatus);
                if (GUILayout.Button("REST: malformed")) simulation.Receiver.EditorSimulateBroadcastStatus("[{}]");
                if (GUILayout.Button("REST: ended")) simulation.Receiver.EditorSimulateBroadcastStatus("[]");
                EditorGUILayout.EndHorizontal();
            }
            if (GUILayout.Button("Run baseline mesh tests")) WorshipperLayoutBaseline.RunMenu();
            EditorGUILayout.LabelField(message);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            if (simulation != null)
            {
                EditorGUILayout.LabelField("Retained Quran (diagnostic)"); EditorGUILayout.SelectableLabel(simulation.Quran, GUILayout.Height(120));
                EditorGUILayout.LabelField("Visible page source (diagnostic)"); EditorGUILayout.SelectableLabel(simulation.Text.OriginalText, GUILayout.Height(90));
                EditorGUILayout.LabelField(WorshipperLayoutBaseline.Inspect(simulation.Text).Details, EditorStyles.wordWrappedLabel);
            }
            EditorGUILayout.EndScrollView();
            if (GUILayout.Button("Dispose temporary preview")) Stop();
        }
    }
}
#endif
