using UnityEngine;

/// <summary>
/// Applies the explicit listener selected by AppBootstrapper. There is no independent startup
/// or discovery path: scene bindings and canonical rig identity are the sole authority.
/// </summary>
internal static class WorshipperAudioListenerOwnership
{
    /// <summary>
    /// Prepares exclusive ownership, including an inactive first-use rig. AppBootstrapper verifies
    /// active ownership after activation and all scene Awake/OnEnable callbacks have completed.
    /// </summary>
    internal static bool Apply(AudioListener owner)
    {
        if (owner == null)
        {
            Debug.LogError("[XrealLifecycle] Explicit AudioListener owner is missing; listener states unchanged.");
            return false;
        }
        foreach (AudioListener listener in Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (listener != owner) listener.enabled = false;
        owner.enabled = true;
        return true;
    }
    internal static int CountActive()
    {
        int count = 0;
        foreach (AudioListener listener in Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
            if (listener.isActiveAndEnabled) count++;
        return count;
    }
}
