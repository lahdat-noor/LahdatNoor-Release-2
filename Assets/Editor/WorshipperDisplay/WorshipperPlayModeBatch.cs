#if UNITY_EDITOR
using System;
using System.Globalization;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LahdatNoor.EditorTesting
{
    // Resumes across the actual domain reload when batch tests enter Play Mode.
    // It never runs outside an explicitly requested Editor batch session.
    [InitializeOnLoad]
    public static class WorshipperPlayModeBatch
    {
        private const string Key = "LahdatNoor.WorshipperPlayModeBatch";
        private const string Started = Key + ".Started";
        static WorshipperPlayModeBatch()
        {
            EditorApplication.playModeStateChanged += Changed;
            EditorApplication.update += Watchdog;
        }
        public static void RunBatch()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Batch entry point only.");
            WorshipperPreviewTemplate.Read(); // Cache exact saved template before reload.
            SessionState.SetString(Key, "waiting");
            SessionState.SetString(Started, EditorApplication.timeSinceStartup.ToString(CultureInfo.InvariantCulture));
            // Temporary empty scene, never saved. No production scene scripts run.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorApplication.isPlaying = true;
        }
        private static void Changed(PlayModeStateChange state)
        {
            if (!Application.isBatchMode) return;
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetString(Key, "") == "waiting")
            {
                SessionState.SetString(Key, "running");
                EditorApplication.delayCall += WorshipperLayoutBaseline.RunPlayMode;
            }
            else if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetString(Key, "") == "complete")
            {
                SessionState.EraseString(Key); EditorApplication.Exit(0);
            }
        }
        public static void Complete()
        {
            if (!Application.isBatchMode || SessionState.GetString(Key, "") != "running") return;
            SessionState.SetString(Key, "complete"); EditorApplication.isPlaying = false;
        }
        private static void Watchdog()
        {
            if (!Application.isBatchMode || string.IsNullOrEmpty(SessionState.GetString(Key, ""))) return;
            double start;
            if (double.TryParse(SessionState.GetString(Started, ""), NumberStyles.Float, CultureInfo.InvariantCulture, out start)
                && EditorApplication.timeSinceStartup - start > 120)
            {
                SessionState.EraseString(Key); Debug.LogError("Worshipper Play Mode batch timed out; inspect the log. No visual pass is claimed."); EditorApplication.Exit(1);
            }
        }
    }
}
#endif
